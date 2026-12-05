using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

/// <summary>
///     自动化设置持久化服务
/// </summary>
public class AutomationSettingsService : IAutomationSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string? _workspaceRoot;
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    public AutomationSettingsService() { }
    internal AutomationSettingsService(string workspaceRoot) => _workspaceRoot = workspaceRoot;

    private string WorkspaceRoot => _workspaceRoot ?? WorkspacePathHelper.WorkspaceRoot;
    private string LegacySettingsPath => Path.Combine(WorkspaceRoot, "automation-settings.json");
    private string SettingsRoot => Path.Combine(WorkspaceRoot, "automation");

    public async Task<AutomationSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        WorkspacePathHelper.EnsureWorkspace(WorkspaceRoot);
        if (!File.Exists(LegacySettingsPath))
            return BuildDefaults();

        try
        {
            var json = await File.ReadAllTextAsync(LegacySettingsPath, cancellationToken);
            var parsed = JsonSerializer.Deserialize<AutomationSettings>(json, JsonOptions) ?? BuildDefaults();
            return Normalize(parsed);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return BuildDefaults();
        }
    }

    public async Task<AutomationSettings> LoadAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
        (await ReadProfileAsync(profile, cancellationToken)).Settings;

    private async Task<(AutomationSettings Settings, string? Source)> ReadProfileAsync(InstanceProfile profile, CancellationToken token)
    {
        var settingsPath = GetSettingsPath(profile);
        var inherited = !File.Exists(settingsPath);
        var path = inherited ? LegacySettingsPath : settingsPath;
        string? source = null;
        AutomationSettings? settings = null;
        if (File.Exists(path))
        {
            try
            {
                source = await File.ReadAllTextAsync(path, token);
                settings = JsonSerializer.Deserialize<AutomationSettings>(source, JsonOptions);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
            if (inherited && !string.IsNullOrWhiteSpace(settings?.TargetProfileId) &&
                !profile.Id.Equals(settings.TargetProfileId, StringComparison.OrdinalIgnoreCase))
                (settings, source) = (null, null);
        }
        settings ??= BuildDefaults();
        settings.TargetProfileId = profile.Id;
        return (Normalize(settings), source);
    }

    internal async Task<RemoteRevision<AutomationSettings>> LoadRevisionAsync(InstanceProfile profile, CancellationToken token)
    {
        var (settings, source) = await ReadProfileAsync(profile, token);
        // Normalizing an unsaved or legacy schedule can generate IDs and dates on each read.
        var revision = source == null ? "default" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
        return new(revision, settings);
    }

    internal async Task<bool> TryEditAsync(InstanceProfile profile, string revision, Func<AutomationSettings, AutomationSettings> edit, CancellationToken token)
    {
        await _writeGate.WaitAsync(token);
        try
        {
            var current = await LoadRevisionAsync(profile, token);
            if (revision != current.Revision) return false;
            var next = edit(current.Value);
            next.TargetProfileId = profile.Id;
            await WriteSettingsAsync(GetSettingsPath(profile), next, token);
            return true;
        }
        finally { _writeGate.Release(); }
    }

    public async Task<IReadOnlyList<AutomationSettings>> LoadAllAsync(
        IReadOnlyList<InstanceProfile> profiles,
        CancellationToken cancellationToken = default)
    {
        var settings = new List<AutomationSettings>();
        foreach (var profile in profiles)
        {
            settings.Add(await LoadAsync(profile, cancellationToken));
        }

        return settings;
    }

    public async Task SaveAsync(AutomationSettings settings, CancellationToken cancellationToken = default)
    {
        WorkspacePathHelper.EnsureWorkspace(WorkspaceRoot);
        await SaveSettingsAsync(LegacySettingsPath, settings, cancellationToken);
    }

    public async Task SaveAsync(InstanceProfile profile, AutomationSettings settings, CancellationToken cancellationToken = default)
    {
        settings.TargetProfileId = profile.Id;
        await SaveSettingsAsync(GetSettingsPath(profile), settings, cancellationToken);
    }

    private async Task SaveSettingsAsync(string path, AutomationSettings settings, CancellationToken token)
    {
        await _writeGate.WaitAsync(token);
        try { await WriteSettingsAsync(path, settings, token); }
        finally { _writeGate.Release(); }
    }

    private static async Task WriteSettingsAsync(string path, AutomationSettings settings, CancellationToken token)
    {
        var json = JsonSerializer.Serialize(Normalize(settings), JsonOptions);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, json, token);
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }

    public string GetSettingsPath(InstanceProfile profile)
    {
        WorkspacePathHelper.EnsureWorkspace(WorkspaceRoot);
        Directory.CreateDirectory(SettingsRoot);
        var id = string.IsNullOrWhiteSpace(profile.Id) ? "default" : profile.Id.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            id = id.Replace(invalid, '_');
        }

        return Path.Combine(SettingsRoot, $"{id}.json");
    }

    private static AutomationSettings BuildDefaults()
    {
        return new AutomationSettings
        {
            RestartSchedulerEnabled = false,
            BackupEnabled = false,
            BroadcastEnabled = false,
            CommandEnabled = false,
            ExportLogEnabled = false,
            BackupBeforeShutdown = true,
            ExportBeforeShutdown = true,
            ExportIncludeChat = true,
            ExportIncludeServerInfo = true,
            ClearCacheBeforeStart = false,
            AutomationScriptsEnabled = false,
            AutomationScripts = [],
            ActionWindows =
            [
                new AutomationActionWindow
                {
                    ScheduleMode = AutomationScheduleMode.Weekly,
                    StartDayOfWeek = 1,
                    EndDayOfWeek = 5,
                    StartTime = "08:00",
                    EndTime = "23:00",
                    Action = AutomationActionType.Start,
                    Enabled = true
                },
                new AutomationActionWindow
                {
                    ScheduleMode = AutomationScheduleMode.Weekly,
                    StartDayOfWeek = 6,
                    EndDayOfWeek = 7,
                    StartTime = "00:00",
                    EndTime = "23:59",
                    Action = AutomationActionType.Stop,
                    Enabled = true
                }
            ],
            TimeWindows =
            [
                new DailyTimeWindow
                {
                    StartTime = "08:00",
                    EndTime = "23:00",
                    Enabled = true
                }
            ],
            BackupSchedules =
            [
                new BackupSchedule
                {
                    Type = BackupScheduleType.Daily,
                    Time = "03:00",
                    AnchorDate = DateTime.Now.ToString("yyyy-MM-dd")
                }
            ],
            BroadcastMessages =
            [
                new ScheduledBroadcastMessage
                {
                    Time = "12:00",
                    Message = "服务器例行播报",
                    Enabled = false
                }
            ],
            ScheduledCommands =
            [
                new ScheduledServerCommand
                {
                    Time = "12:00",
                    Command = "/time",
                    Enabled = false
                }
            ],
            ExportTimes = ["05:00"]
        };
    }

    internal static AutomationSettings Normalize(AutomationSettings settings)
    {
        var normalizedWindows = (settings.TimeWindows ?? [])
            .Where(window => window is not null)
            .Select(window => new DailyTimeWindow
            {
                StartTime = NormalizeTime(window.StartTime, "08:00"),
                EndTime = NormalizeTime(window.EndTime, "23:00"),
                Enabled = window.Enabled
            })
            .ToList();
        var normalizedActionWindows = NormalizeActionWindows(settings.ActionWindows);
        if (normalizedActionWindows.Count == 0)
        {
            normalizedActionWindows = MigrateLegacyTimeWindows(normalizedWindows);
        }

        var normalizedMessages = (settings.BroadcastMessages ?? [])
            .Where(item => item is not null)
            .Select(item => new ScheduledBroadcastMessage
            {
                Time = NormalizeTime(item.Time, "12:00"),
                Message = item.Message?.Trim() ?? string.Empty,
                Enabled = item.Enabled
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.Message))
            .ToList();

        var normalizedCommands = (settings.ScheduledCommands ?? [])
            .Where(item => item is not null)
            .Select(item =>
            {
                var sourceSchedule = item.Schedule ?? new BackupSchedule
                {
                    Enabled = item.Enabled,
                    Type = BackupScheduleType.Daily,
                    Time = item.Time,
                    AnchorDate = DateTime.Now.ToString("yyyy-MM-dd")
                };
                var schedule = BackupScheduleCalculator.Normalize(sourceSchedule, DateTime.Now);
                return new ScheduledServerCommand
                {
                    Time = schedule.Type == BackupScheduleType.Daily ? schedule.Time : NormalizeTime(item.Time, "12:00"),
                    Schedule = schedule,
                    Command = item.Command?.Trim() ?? string.Empty,
                    Enabled = item.Enabled
                };
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.Command))
            .ToList();

        var backupSources = settings.BackupSchedules ?? [];
        if (backupSources.Count == 0 && settings.BackupTimes is { Count: > 0 })
        {
            backupSources = settings.BackupTimes
                .Select(time => new BackupSchedule
                {
                    Type = BackupScheduleType.Daily,
                    Time = time,
                    AnchorDate = DateTime.Now.ToString("yyyy-MM-dd")
                })
                .ToList();
        }

        var normalizedBackupSchedules = backupSources
            .Where(schedule => schedule is not null)
            .Select(schedule => BackupScheduleCalculator.Normalize(schedule, DateTime.Now))
            .GroupBy(GetBackupScheduleKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(schedule => schedule.Type)
            .ThenBy(schedule => schedule.Time, StringComparer.OrdinalIgnoreCase)
            .ThenBy(schedule => schedule.Interval)
            .ToList();

        var normalizedExportTimes = (settings.ExportTimes ?? [])
            .Select(time => NormalizeTime(time, string.Empty))
            .Where(time => !string.IsNullOrWhiteSpace(time))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var normalizedScripts = (settings.AutomationScripts ?? [])
            .Where(script => script is not null)
            .Select(script => new AutomationScript
            {
                Enabled = script.Enabled,
                Trigger = Enum.IsDefined(script.Trigger)
                    ? script.Trigger
                    : AutomationScriptTrigger.BeforeStart,
                ScriptPath = script.ScriptPath?.Trim() ?? string.Empty
            })
            .Where(script => !string.IsNullOrWhiteSpace(script.ScriptPath))
            .Where(script => script.ScriptPath.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) ||
                             script.ScriptPath.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ||
                             script.ScriptPath.EndsWith(".sh", StringComparison.OrdinalIgnoreCase))
            .GroupBy(script => $"{script.Trigger}|{script.ScriptPath}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        return new AutomationSettings
        {
            TargetProfileId = settings.TargetProfileId?.Trim() ?? string.Empty,
            RestartSchedulerEnabled = settings.RestartSchedulerEnabled,
            BackupEnabled = settings.BackupEnabled,
            TimeWindows = normalizedWindows,
            ActionWindows = normalizedActionWindows,
            BackupSchedules = normalizedBackupSchedules,
            BackupRetentionCount = Math.Clamp(settings.BackupRetentionCount, 0, 100_000),
            BackupTimes = [],
            BackupBeforeShutdown = settings.BackupBeforeShutdown,
            BroadcastEnabled = settings.BroadcastEnabled,
            BroadcastMessages = normalizedMessages,
            CommandEnabled = settings.CommandEnabled,
            ScheduledCommands = normalizedCommands,
            ExportLogEnabled = settings.ExportLogEnabled,
            ExportTimes = normalizedExportTimes,
            ExportBeforeShutdown = settings.ExportBeforeShutdown,
            ExportIncludeChat = settings.ExportIncludeChat,
            ExportIncludeServerInfo = settings.ExportIncludeServerInfo,
            ClearCacheBeforeStart = settings.ClearCacheBeforeStart,
            AutomationScriptsEnabled = settings.AutomationScriptsEnabled,
            AutomationScripts = normalizedScripts
        };
    }

    private static string GetBackupScheduleKey(BackupSchedule schedule)
    {
        return string.Join(
            '|',
            schedule.Enabled,
            schedule.Type,
            schedule.DayOfMonth,
            schedule.DayOfWeek,
            schedule.Time,
            schedule.MinuteOfHour,
            schedule.Interval,
            schedule.AnchorDate);
    }

    private static string NormalizeTime(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        return TimeSpan.TryParse(value.Trim(), out var parsed)
            ? $"{parsed.Hours:00}:{parsed.Minutes:00}"
            : fallback;
    }

    private static List<AutomationActionWindow> NormalizeActionWindows(IReadOnlyList<AutomationActionWindow>? windows)
    {
        var normalized = (windows ?? [])
            .Where(window => window is not null)
            .Select(window => new AutomationActionWindow
            {
                ScheduleMode = window.ScheduleMode,
                StartDayOfWeek = NormalizeWeekDay(window.StartDayOfWeek, 1),
                EndDayOfWeek = NormalizeWeekDay(window.EndDayOfWeek, 7),
                StartDate = NormalizeDate(window.StartDate),
                EndDate = NormalizeDate(window.EndDate),
                StartTime = NormalizeTime(window.StartTime, "08:00"),
                EndTime = NormalizeTime(window.EndTime, "23:00"),
                Action = window.Action,
                Enabled = window.Enabled
            })
            .ToList();

        return normalized;
    }

    private static List<AutomationActionWindow> MigrateLegacyTimeWindows(IReadOnlyList<DailyTimeWindow> windows)
    {
        var migrated = new List<AutomationActionWindow>();
        foreach (var window in windows)
        {
            migrated.Add(new AutomationActionWindow
            {
                ScheduleMode = AutomationScheduleMode.Weekly,
                StartDayOfWeek = 1,
                EndDayOfWeek = 7,
                StartTime = NormalizeTime(window.StartTime, "08:00"),
                EndTime = NormalizeTime(window.EndTime, "23:00"),
                Action = AutomationActionType.Start,
                Enabled = window.Enabled
            });
        }

        return migrated;
    }

    private static int NormalizeWeekDay(int value, int fallback)
    {
        return value is >= 1 and <= 7 ? value : fallback;
    }

    private static string NormalizeDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return DateOnly.TryParse(value.Trim(), out var parsed)
            ? parsed.ToString("yyyy-MM-dd")
            : string.Empty;
    }
}

