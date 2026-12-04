using System.Globalization;
using System.Text.Json;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    private sealed record DailyBackup(string File, string Time);

    public string? BackupTime()
    {
        var file = Path.Combine(BackupDirectory, "schedule.json");
        return File.Exists(file) ? JsonSerializer.Deserialize<DailyBackup>(File.ReadAllText(file))?.Time : null;
    }

    public void SetBackupTime(string? time)
    {
        var file = Path.Combine(BackupDirectory, "schedule.json");
        if (string.IsNullOrWhiteSpace(time)) { if (File.Exists(file)) File.Delete(file); return; }
        if (!TimeOnly.TryParseExact(time, "HH:mm", CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
            throw new FormatException("HH:mm");
        Directory.CreateDirectory(BackupDirectory);
        var tmp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(new DailyBackup(Source, time)));
            File.Move(tmp, file, true);
        }
        finally { File.Delete(tmp); }
    }

    public static void RunScheduledBackups(string instanceDirectory, DateTime now, CancellationToken token, Action<string> log)
    {
        var root = Path.Combine(instanceDirectory, "Backups", "SaveEditor");
        if (!Directory.Exists(root)) return;
        foreach (var dir in Directory.EnumerateDirectories(root))
        {
            var config = Path.Combine(dir, "schedule.json");
            if (!File.Exists(config)) continue;
            try
            {
                var rule = JsonSerializer.Deserialize<DailyBackup>(File.ReadAllText(config));
                if (rule == null || !TimeOnly.TryParseExact(rule.Time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ||
                    TimeOnly.FromDateTime(now) < time) continue;
                var file = Path.Combine(dir, $"{now:yyyyMMdd}-scheduled.vcdbs");
                if (File.Exists(file)) continue;
                SaveDatabase.Snapshot(rule.File, file, token);
                log(file);
            }
            catch (Exception ex) when (!token.IsCancellationRequested) { log(ex.Message); }
        }
    }
}
