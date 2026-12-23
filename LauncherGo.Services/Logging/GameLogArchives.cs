using System.Globalization;

namespace LauncherGo.Services.Logging;

internal static class GameLogArchives
{
    // Vintage Story rotates Logs at startup. Its count and size limits can discard
    // whole sessions before LauncherGo gets a chance to apply the age policy.
    internal static readonly string[] LaunchArguments =
    [
        "--archiveLogFileCount", int.MaxValue.ToString(CultureInfo.InvariantCulture),
        "--archiveLogFileMaxSizeMb", int.MaxValue.ToString(CultureInfo.InvariantCulture)
    ];

    // The game rewrites serverconfig.json and drops keys outside its own schema.
    private static string SettingsPath(string profile) =>
        Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile), ".launchergo", "log-archive-days");

    internal static int ReadDays(string profile)
    {
        var path = SettingsPath(profile);
        return File.Exists(path) && int.TryParse(File.ReadAllText(path), CultureInfo.InvariantCulture, out var days)
            ? Math.Max(0, days) : 0;
    }

    internal static Task SaveDaysAsync(string profile, int days, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(days);
        return days == ReadDays(profile) ? Task.CompletedTask :
            ServerConfigFileIO.WriteAllTextAtomicAsync(SettingsPath(profile), days.ToString(CultureInfo.InvariantCulture), token);
    }

    internal static async Task WatchAsync(string profile, CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
                Prune(profile, DateTime.UtcNow);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    internal static void Prune(string profile, DateTime utcNow)
    {
        try
        {
            var days = ReadDays(profile);
            if (days == 0) return;
            foreach (var session in Sessions(WorkspacePathHelper.GetProfileLogsPath(profile)))
            {
                try
                {
                    // The folder name records session start, which may be weeks before its last event.
                    var files = session.GetFiles();
                    if (files.Length == 0 || files.Any(file => !IsGameLog(file) ||
                        (utcNow - file.LastWriteTimeUtc).TotalDays < days) || session.EnumerateDirectories().Any())
                        continue;
                    foreach (var file in files) file.Delete();
                    session.Delete(recursive: false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Console.Error.WriteLine($"Cannot clean game log archive {session.Name}: {ex.Message}");
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Cannot check game log retention: {ex.Message}");
        }
    }

    private static bool IsLink(FileSystemInfo item) => item.Attributes.HasFlag(FileAttributes.ReparsePoint);

    internal static IEnumerable<DirectoryInfo> Sessions(string logs)
    {
        var archive = new DirectoryInfo(Path.Combine(logs, "Archive"));
        if (!archive.Exists || IsLink(new DirectoryInfo(logs)) || IsLink(archive)) yield break;
        foreach (var folder in archive.EnumerateDirectories())
            if (!IsLink(folder) && DateTime.TryParseExact(folder.Name, "yyyy-MM-dd_HH_mm_ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                yield return folder;
    }

    internal static bool IsGameLog(FileInfo file) => !IsLink(file) && file.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase) &&
        (file.Name.StartsWith("server-", StringComparison.OrdinalIgnoreCase) ||
         file.Name.StartsWith("stratum-", StringComparison.OrdinalIgnoreCase));
}
