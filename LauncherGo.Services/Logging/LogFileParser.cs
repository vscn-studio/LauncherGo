using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services.Logging;

internal sealed record LogFileSource(string Path, string? Instance = null, string? InstanceId = null)
{
    public bool IsServer => Instance != null;
}

internal static partial class LogFileParser
{
    [GeneratedRegex(@"^\[(?<time>\d{4}-\d\d-\d\d \d\d:\d\d:\d\d(?:\.\d+)?) (?<level>[A-Z]+)\] \[[^\]]*\] \[(?<category>[^\]]*)\] (?:\[EventId=(?<event>[^\]]*)\] )?(?<message>.*)$")]
    private static partial Regex LauncherHeader();

    [GeneratedRegex(@"^(?<time>\d{1,2}\.\d{1,2}\.\d{4} \d{1,2}:\d\d:\d\d(?:\.\d+)?|\d{4}-\d\d-\d\d \d\d:\d\d:\d\d(?:\.\d+)?)\s+\[(?:Server )?(?<level>[^]]+)\]\s*(?<message>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex ServerHeader();

    [GeneratedRegex(@"^(?<time>\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d+)?Z)\s+(?<message>.*)$")]
    private static partial Regex StratumAuditHeader();

    [GeneratedRegex(@"^(?:(?:\d{1,2}\.\d{1,2}\.\d{4}|\d{4}-\d\d-\d\d) \d{1,2}:\d\d:\d\d(?:\.\d+)?\s+)?\[(?:Server )?(?<level>[^]\r\n]+)\]\s*(?<message>[^\r\n]*)", RegexOptions.IgnoreCase)]
    private static partial Regex ServerOutputHeader();

    internal static bool TrySplitServerOutput(string line, out string level, out string message)
    {
        var match = ServerOutputHeader().Match(line);
        level = match.Groups["level"].Value;
        message = match.Groups["message"].Value;
        return match.Success;
    }

    [GeneratedRegex(@"(?m)^[ \t]*(?:(?:--->\s*)?(?:[\w.+]+\.)*\w*Exception\b|at [\w.<]|在\s+[\w.]+\()")]
    private static partial Regex ExceptionStart();

    [GeneratedRegex("""\b(?:Object|ProfileId|ModId)=(?:"(?<value>[^"]+)"|'(?<value>[^']+)'|(?<value>[^,;\s]+))""", RegexOptions.IgnoreCase)]
    private static partial Regex RelatedObject();

    [GeneratedRegex(@"^\[(?<module>[\w.-]+)\]\s+")]
    private static partial Regex ModulePrefix();

    [GeneratedRegex(@"\bEventId=(?<value>[\w.-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex EventField();

    private static readonly string[] DateFormats =
        ["d.M.yyyy H:mm:ss", "d.M.yyyy H:mm:ss.FFFFFFF", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss.FFFFFFF"];

    internal static DateTime? GetServerOutputTime(string line) => ParseTime(ServerHeader().Match(line).Groups["time"].Value);

    private static DateTime? ParseTime(string? value) => DateTime.TryParseExact(value, DateFormats,
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;

    public static List<LogEntry> Read(Stream stream, LogFileSource file, long start, long end, CancellationToken token) =>
        Enumerate(stream, file, start, end, token).ToList();

    public static IEnumerable<LogEntry> Enumerate(Stream stream, LogFileSource file, long start, long end, CancellationToken token)
    {
        var raw = new StringBuilder();
        var audit = file.IsServer && Path.GetFileName(file.Path).Equals("stratum-audit.log", StringComparison.OrdinalIgnoreCase);
        var header = audit ? StratumAuditHeader() : file.IsServer ? ServerHeader() : LauncherHeader();
        Match? current = null;
        long offset = start;
        string separator = "";

        LogEntry Finish()
        {
            var text = raw.ToString();
            string? field(string name) => current?.Groups[name].Value is { Length: > 0 } value ? value : null;
            var timestamp = audit && DateTimeOffset.TryParse(field("time"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var utc)
                ? utc.LocalDateTime : ParseTime(field("time"));
            var message = current == null ? text : text[current.Groups["message"].Index..];
            var exception = ExceptionStart().Match(message);
            var stack = exception.Success ? message[exception.Index..] : null;
            if (exception.Index > 0) message = message[..exception.Index].TrimEnd('\r', '\n');
            else if (exception.Success) message = message.Split('\n', 2)[0].TrimEnd('\r');
            var obj = RelatedObject().Match(message);
            var category = field("category");
            if (file.IsServer)
            {
                var module = ModulePrefix().Match(message);
                category = module.Success ? module.Groups["module"].Value : Path.GetFileNameWithoutExtension(file.Path);
            }
            var eventId = field("event") ?? EventField().Match(message).Groups["value"].Value;
            return new LogEntry(timestamp, audit ? LogSeverity.Information : LogSeverityParser.FromLabel(field("level")), file.Instance ?? "LauncherGo",
                category,
                obj.Success ? obj.Groups["value"].Value.TrimEnd('.') : file.Instance, string.IsNullOrEmpty(eventId) ? null : eventId,
                message, stack, text, file.Path, offset) { InstanceId = file.InstanceId };
        }

        foreach (var line in ReadLines(stream, start, end, token))
        {
            var match = header.Match(line.Text);
            if (match.Success)
            {
                if (raw.Length > 0) yield return Finish();
                current = match;
                raw.Clear();
                offset = line.Offset;
            }
            if (raw.Length == 0 && !match.Success)
            {
                if (line.Text.Length == 0) continue;
                offset = line.Offset;
            }
            if (raw.Length > 0) raw.Append(separator);
            raw.Append(line.Text);
            separator = line.Separator;
        }
        if (raw.Length > 0) yield return Finish();
    }

    private static IEnumerable<(long Offset, string Text, string Separator)> ReadLines(
        Stream stream, long start, long end, CancellationToken token)
    {
        stream.Position = Math.Max(0, start - 1);
        bool skip = start > 0 && stream.ReadByte() != '\n';
        var buffer = new byte[32768];
        using var fragment = new MemoryStream();
        long offset = start;
        while (stream.Position < end)
        {
            token.ThrowIfCancellationRequested();
            long position = stream.Position;
            int count = stream.Read(buffer, 0, (int)Math.Min(end - position, buffer.Length));
            if (count == 0) break;
            for (int i = 0; i < count;)
            {
                int lf = Array.IndexOf(buffer, (byte)'\n', i, count - i);
                int until = lf < 0 ? count : lf;
                if (!skip) fragment.Write(buffer, i, until - i);
                if (lf < 0) break;
                if (!skip)
                {
                    var text = Encoding.UTF8.GetString(fragment.GetBuffer(), 0, (int)fragment.Length);
                    if (offset == 0) text = text.TrimStart('\uFEFF');
                    yield return text.EndsWith('\r') ? (offset, text[..^1], "\r\n") : (offset, text, "\n");
                }
                fragment.SetLength(0);
                skip = false;
                i = lf + 1;
                offset = position + i;
            }
        }
        if (!skip && fragment.Length > 0)
        {
            var text = Encoding.UTF8.GetString(fragment.GetBuffer(), 0, (int)fragment.Length);
            yield return (offset, offset == 0 ? text.TrimStart('\uFEFF') : text, "");
        }
    }
}
