using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Logging;

namespace LauncherGo.Services.Players;

internal enum JoinEvent { Identify, Fail, Join, Leave }

internal sealed partial record PlayerActivity(DateTime At, JoinEvent Kind, string Name, string? Uid, string? Client)
{
    public bool Identified { get; init; }
    [GeneratedRegex(@"^(?:Client (?<client>\d+) uid (?<uid>[\w-]+) attempting identification\. Name: (?<name>[\w-]+)|(?<name>[\w-]+) fails to join\b.*|(?<name>[\w-]+) joined\.|Client (?<name>[\w-]+) disconnected\.)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Lifecycle();

    public static PlayerActivity? Parse(string message, DateTime time)
    {
        if (!message.StartsWith("Client ", StringComparison.OrdinalIgnoreCase) &&
            !message.Contains(" joined.", StringComparison.OrdinalIgnoreCase) &&
            !message.Contains(" fails to join", StringComparison.OrdinalIgnoreCase)) return null;
        var newline = message.IndexOf('\n');
        var m = Lifecycle().Match((newline < 0 ? message : message[..newline]).Trim());
        if (!m.Success) return null;
        var name = m.Groups["name"].Value;
        if (m.Groups["uid"].Success)
            return new(time, JoinEvent.Identify, name, m.Groups["uid"].Value, m.Groups["client"].Value);
        return new(time, message.StartsWith("Client ", StringComparison.OrdinalIgnoreCase) ? JoinEvent.Leave :
            message.Contains(" fails to join", StringComparison.OrdinalIgnoreCase) ? JoinEvent.Fail : JoinEvent.Join, name, null, null);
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
            byName.TryGetValue(e.Name, out var current);
            if (e.Client != null && byClient.TryGetValue(e.Client, out var reused) && reused.End == null)
                reused.End = e.At;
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

    public Func<LogEntry, bool> Context(string? uid, IReadOnlyList<string> names, DateTime cutoff, Func<string, DateTime> nameCutoff)
    {
        var tokens = names.Append(uid ?? "").Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(s => s.Length).Select(Regex.Escape);
        var named = new Regex(@"(?<![\w-])(?:" + string.Join("|", tokens) + @")(?![\w-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        bool IsOwner(Session s) => s.Uid == uid && (uid != null || names.Contains(s.Name, StringComparer.OrdinalIgnoreCase));
        return entry =>
        {
            if (entry.Timestamp is not { } time || time <= cutoff) return false;
            if (PlayerActivity.Parse(entry.Message, time) is { } e && e.Uid != null) return e.Uid == uid;
            foreach (Match match in named.Matches(entry.Message))
            {
                if (match.Value == uid) return true;
                var name = match.Value;
                var session = _sessions.LastOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                    s.Start <= time && (s.End == null || time <= s.End));
                if (session?.Client == null && time <= nameCutoff(name)) continue;
                if (session != null ? IsOwner(session) : SoleOwner(name) == uid &&
                    (uid != null || !_owners.ContainsKey(name))) return true;
            }
            var client = ClientNumber().Match(entry.Message);
            return client.Success && _sessions.LastOrDefault(s => s.Client == client.Groups["id"].Value &&
                s.Start <= time && (s.End == null || time <= s.End)) is { } connection && IsOwner(connection);
        };
    }
}
