using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services.Logging;

public sealed class AutomationHistory(IAutomationSettingsService settings) : IAutomationHistory
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (DateTime Written, long Length, DateTime? Last)> _last = [];
    private sealed record Event(DateTimeOffset Time, LogSeverity Level, string Message);
    private string PathFor(InstanceProfile profile) => Path.ChangeExtension(settings.GetSettingsPath(profile), ".history.jsonl");

    public void Record(InstanceProfile profile, string message, LogSeverity level = LogSeverity.Information)
    {
        var path = PathFor(profile);
        lock (_gate)
        {
            var item = new Event(DateTimeOffset.UtcNow, level, message);
            File.AppendAllText(path, JsonSerializer.Serialize(item) + Environment.NewLine);
            var info = new FileInfo(path);
            _last[path] = (info.LastWriteTimeUtc, info.Length, item.Time.LocalDateTime);
        }
    }

    public DateTime? LastExecution(InstanceProfile profile)
    {
        var path = PathFor(profile);
        lock (_gate)
        {
            var info = new FileInfo(path);
            if (!info.Exists) return null;
            if (_last.TryGetValue(path, out var cached) && cached.Written == info.LastWriteTimeUtc && cached.Length == info.Length)
                return cached.Last;
            var last = ReadEvents(path).LastOrDefault()?.Time.LocalDateTime;
            _last[path] = (info.LastWriteTimeUtc, info.Length, last);
            return last;
        }
    }

    public IReadOnlyList<LogEntry> Read(InstanceProfile profile)
    {
        var path = PathFor(profile);
        var entries = new List<LogEntry>();
        lock (_gate)
        {
            if (!File.Exists(path)) return entries;
            foreach (var item in ReadEvents(path))
            {
                var time = item.Time.LocalDateTime;
                var raw = $"[{time:yyyy-MM-dd HH:mm:ss} {item.Level}] {item.Message}";
                entries.Add(new(time, item.Level, profile.Name, "Automation", profile.Id, null, item.Message, null, raw, path, entries.Count)
                    { InstanceId = profile.Id });
            }
        }
        return entries;
    }

    private static IEnumerable<Event> ReadEvents(string path)
    {
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0) continue;
            Event? item;
            try { item = JsonSerializer.Deserialize<Event>(line); }
            catch (JsonException) { continue; } // A crash can leave a partial last line.
            if (item != null) yield return item;
        }
    }
}
