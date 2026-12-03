using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Logging;

namespace LauncherGo.Services.Players;

internal enum JoinEvent { Identify, Fail, Join, Leave }

internal sealed partial record PlayerActivity(DateTime At, JoinEvent Kind, string Name, string? Uid, string? Client)
{
    public bool Identified { get; init; }
    [GeneratedRegex(@"^(?:Client (?<client>\d+) uid (?<uid>[\w-]+) attempting identification\. Name: (?<name>[\w-]+)|(?<name>[\w-]+) (?<fail>fails to join\b.*)|(?<name>[\w-]+) (?<join>joined\.)|Client (?<name>[\w-]+) disconnected\.)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Lifecycle();

    public static PlayerActivity? Parse(string line, DateTime time)
    {
        if (!LogFileParser.TrySplitServerOutput(line, out var level, out var message)) return null;
        var m = Lifecycle().Match(message.TrimEnd());
        if (!m.Success) return null;
        var name = m.Groups["name"].Value;
        var audit = level.Equals("Audit", StringComparison.OrdinalIgnoreCase);
        var gameplay = level.Equals("Event", StringComparison.OrdinalIgnoreCase);
        if (m.Groups["uid"].Success)
            return level.Equals("Notification", StringComparison.OrdinalIgnoreCase)
                ? new(time, JoinEvent.Identify, name, m.Groups["uid"].Value, m.Groups["client"].Value) : null;
        if (m.Groups["fail"].Success) return gameplay ? new(time, JoinEvent.Fail, name, null, null) : null;
        if (m.Groups["join"].Success) return audit ? new(time, JoinEvent.Join, name, null, null) : null;
        if (audit) return new(time, JoinEvent.Leave, name, null, null);
        return gameplay && name.All(char.IsAsciiDigit) ? new(time, JoinEvent.Leave, "", null, name) : null;
    }
}

internal sealed class ReviewLogFile
{
    private readonly LogFileCursor _cursor = new();
    public List<LogEntry> Entries { get; } = [];
    public int Revision { get; private set; }

    public void Read(LogFileSource source, Func<LogEntry, bool> include, CancellationToken token)
    {
        if (_cursor.Read(source, false, token, fromBeginning: true, include) is not { } change) return;
        int i = Entries.Count;
        while (i > 0 && Entries[i - 1].Offset >= change.ReplaceFrom) i--;
        if (Entries.Count - i == change.Entries.Count && Entries.Skip(i).SequenceEqual(change.Entries)) return;
        Entries.RemoveRange(i, Entries.Count - i);
        Entries.AddRange(change.Entries);
        Revision++;
    }
}

internal sealed partial class PlayerTimeline
{
    private readonly Dictionary<string, HashSet<string>> _owners = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PlayerActivity> _events;
    internal sealed record Session(string Name, string? Uid, string? Client, DateTime Start)
    {
        public DateTime? End { get; set; }
    }
    private readonly List<Session> _sessions = [];
    public IReadOnlyList<PlayerActivity> Events => _events;

    public PlayerTimeline(IEnumerable<NativePlayer> native, IEnumerable<PlayerActivity> events)
    {
        _events = events.Distinct().OrderBy(e => e.At).ThenBy(e => e.Kind).ToList();
        foreach (var p in native) AddOwner(p.Name, p.Uid);
        foreach (var e in _events)
            if (e.Uid != null) AddOwner(e.Name, e.Uid);

        var byName = new Dictionary<string, Session>(StringComparer.OrdinalIgnoreCase);
        var byClient = new Dictionary<string, Session>();
        for (var i = 0; i < _events.Count; i++)
        {
            var e = _events[i];
            if (e is { Kind: JoinEvent.Leave, Client: { } disconnected })
            {
                if (byClient.Remove(disconnected, out var connection) && connection.End == null)
                {
                    connection.End = e.At;
                    _events[i] = e with { Name = connection.Name, Uid = connection.Uid, Identified = true };
                }
                continue;
            }
            byName.TryGetValue(e.Name, out var current);
            if (e.Client != null && byClient.TryGetValue(e.Client, out var reused) && reused.End == null)
                reused.End = e.At;
            if (e.Kind == JoinEvent.Leave && current is { End: not null }) continue;
            if (e.Kind == JoinEvent.Identify || current is not { End: null })
            {
                if (current is { End: null }) current.End = e.At;
                current = new(e.Name, e.Uid ?? SoleOwner(e.Name), e.Client, e.At);
                _sessions.Add(current);
                byName[e.Name] = current;
                if (e.Client != null) byClient[e.Client] = current;
            }
            _events[i] = e with { Uid = current.Uid, Identified = current.Client != null };
            if (e.Kind is JoinEvent.Fail or JoinEvent.Leave) current.End = e.At;
        }
    }

    private void AddOwner(string name, string uid)
    {
        if (!_owners.TryGetValue(name, out var owners)) _owners[name] = owners = [];
        owners.Add(uid);
    }
    private string? SoleOwner(string name) => _owners.TryGetValue(name, out var owners) && owners.Count == 1 ? owners.First() : null;

    [GeneratedRegex(@"\bclient(?:\s+id)?\s*[#:=]?\s*(?<id>\d+)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ClientNumber();

    [GeneratedRegex(@"\b(?:player(?:name)?\s*[:=]\s*|player\s+)[\x22']?(?<name>\d+)(?![\w-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumericPlayerName();

    public Func<LogEntry, bool> Context(string? uid, IReadOnlyList<string> names, DateTime cutoff, Func<string, DateTime> nameCutoff)
    {
        var tokens = names.Append(uid ?? "").Where(s => s.Length > 0 && !s.All(char.IsDigit))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(s => s.Length).Select(Regex.Escape).ToArray();
        var named = tokens.Length == 0 ? null : new Regex(@"(?<![\w-])(?:" + string.Join("|", tokens) + @")(?![\w-])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        bool IsOwner(Session s) => s.Uid == uid && (uid != null || names.Contains(s.Name, StringComparer.OrdinalIgnoreCase));
        return entry =>
        {
            if (entry.Timestamp is not { } time || time <= cutoff) return false;
            var activity = PlayerActivity.Parse(entry.RawMessage, time);
            if (activity?.Uid != null) return activity.Uid == uid;
            var clientId = activity?.Client;
            if (activity == null &&
                LogFileParser.TrySplitServerOutput(entry.RawMessage, out var level, out _) &&
                !level.Equals("Audit", StringComparison.OrdinalIgnoreCase) && !level.Equals("Chat", StringComparison.OrdinalIgnoreCase))
                clientId = ClientNumber().Match(entry.Message).Groups["id"].Value;
            if (!string.IsNullOrEmpty(clientId))
                return _sessions.LastOrDefault(s => s.Client == clientId &&
                    s.Start <= time && (s.End == null || time <= s.End)) is { } connection && IsOwner(connection);

            var candidates = (named?.Matches(entry.Message).Select(m => m.Value) ?? [])
                .Concat(NumericPlayerName().Matches(entry.Message).Select(m => m.Groups["name"].Value));
            if (activity is { Name.Length: > 0 }) candidates = candidates.Append(activity.Name);
            foreach (var name in candidates.Where(n => n == uid || names.Contains(n, StringComparer.OrdinalIgnoreCase)))
            {
                if (name == uid && !name.All(char.IsDigit)) return true;
                var session = _sessions.LastOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                    s.Start <= time && (s.End == null || time <= s.End));
                if (session?.Client == null && time <= nameCutoff(name)) continue;
                if (session != null ? IsOwner(session) : SoleOwner(name) == uid &&
                    (uid != null || !_owners.ContainsKey(name))) return true;
            }
            return false;
        };
    }
}
