using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services.Logging;

internal sealed record LogFileSource(string Path, string? Instance = null)
{
    public bool IsServer => Instance != null;
}

internal static partial class LogFileParser
{
    [GeneratedRegex(@"^\[(?<time>\d{4}-\d\d-\d\d \d\d:\d\d:\d\d(?:\.\d+)?) (?<level>[A-Z]+)\] \[[^\]]*\] \[(?<category>[^\]]*)\] (?:\[EventId=(?<event>[^\]]*)\] )?(?<message>.*)$")]
    private static partial Regex LauncherHeader();

    [GeneratedRegex(@"^(?<time>\d{1,2}\.\d{1,2}\.\d{4} \d{1,2}:\d\d:\d\d(?:\.\d+)?|\d{4}-\d\d-\d\d \d\d:\d\d:\d\d(?:\.\d+)?)\s+\[(?:Server )?(?<level>[^]]+)\]\s*(?<message>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex ServerHeader();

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

    public static List<LogEntry> Read(Stream stream, LogFileSource file, long start, long end, CancellationToken token)
    {
        var entries = new List<LogEntry>();
        var raw = new StringBuilder();
        var header = file.IsServer ? ServerHeader() : LauncherHeader();
        Match? current = null;
        long offset = start;
        string separator = "";

        void Finish()
        {
            if (raw.Length == 0) return;
            var text = raw.ToString();
            string? field(string name) => current?.Groups[name].Value is { Length: > 0 } value ? value : null;
            var timestamp = DateTime.TryParseExact(field("time"), DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed) ? parsed : (DateTime?)null;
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
            entries.Add(new LogEntry(timestamp, Severity(field("level")), file.IsServer ? "Vintage Story" : "LauncherGo",
                category,
                obj.Success ? obj.Groups["value"].Value.TrimEnd('.') : file.Instance, string.IsNullOrEmpty(eventId) ? null : eventId,
                message, stack, text, file.Path, offset));
        }

        foreach (var line in ReadLines(stream, start, end, token))
        {
            var match = header.Match(line.Text);
            if (match.Success)
            {
                Finish();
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
        Finish();
        return entries;
    }

    private static LogSeverity Severity(string? level) => level?.ToUpperInvariant() switch
    {
        "VRB" or "TRACE" or "VERBOSE" or "VERBOSEDEBUG" => LogSeverity.Trace,
        "DBG" or "DEBUG" => LogSeverity.Debug,
        "INF" or "INFO" or "INFORMATION" or "NOTIFICATION" or "EVENT" or "AUDIT" or "BUILD" or "CHAT" or "WORLDGEN" or "STORYEVENT" => LogSeverity.Information,
        "WRN" or "WARN" or "WARNING" => LogSeverity.Warning,
        "ERR" or "ERROR" => LogSeverity.Error,
        "FTL" or "FATAL" or "CRITICAL" => LogSeverity.Fatal,
        _ => LogSeverity.Unknown
    };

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
