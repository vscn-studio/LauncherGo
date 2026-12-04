using System.ComponentModel;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using ModelContextProtocol;

namespace LauncherGo.Services;

internal sealed partial class LauncherMcpTools
{
    private IPlayerReviewService Players => Service<IPlayerReviewService>();
    private IAutomationSettingsService Schedules => Service<IAutomationSettingsService>();
    private IAutomationHistory History => Service<IAutomationHistory>();

    private static int Limit(int limit) => limit is > 0 and <= 500 ? limit : throw new McpException(ServiceMessages.Get("McpToolsLimitMustBeBetweenAnd"));

    private static bool Matches(string? text, string? search) => string.IsNullOrEmpty(search) ||
        text?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;

    private static object LogRows(IEnumerable<LogEntry> rows, string? search, string? level, int limit)
    {
        var severity = level == null ? (LogSeverity?)null : Enum.TryParse<LogSeverity>(level, true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed : throw new McpException(ServiceMessages.Get("McpToolsUnknownLevelUseTraceDebugInformationWarning"));
        return rows.Where(r => (severity == null || r.Level == severity) && Matches(r.RawMessage, search))
            .OrderByDescending(r => r.Timestamp).ThenByDescending(r => r.Offset).Take(Limit(limit))
            .Select(r => new { r.Timestamp, level = r.Level.ToString(), r.InstanceId, r.Source, r.Category, r.Object, r.EventId, r.Message, r.Exception,
                r.RawMessage, fileName = Path.GetFileName(r.FilePath) }).ToArray();
    }

    [LauncherTool("read_logs", "搜索启动器和实例日志"), Description("Search recent log tails, newest first. Set instanceId to a registered ID, 'launcher' for launcher only, or omit for all. fileName and level are optional exact filters.")]
    public object ReadLogs(CancellationToken token, string? instanceId = null, string? level = null, string? search = null, string? fileName = null, int limit = 100)
    {
        bool launcher = instanceId == "launcher";
        var profiles = launcher ? [] : instanceId == null ? Profiles.GetProfiles() : [Instance(instanceId)];
        var result = Service<ILogBrowserSession>().Read(profiles, false, token);
        var rows = result.Changes.SelectMany(c => c.Entries).Where(r => (instanceId == null || (launcher ? r.InstanceId == null : r.InstanceId == profiles[0].Id))
            && (fileName == null || Path.GetFileName(r.FilePath).Equals(fileName, StringComparison.OrdinalIgnoreCase)));
        return new { entries = LogRows(rows, search, level, limit), result.HasEarlier, result.Errors };
    }

    [LauncherTool("list_players", "查询玩家、游戏时间、入服成功率与封禁状态"), Description("List reviewed players across instances or for a specific instance. Search by player name, alias or UID.")]
    public object ListPlayers(CancellationToken token, string? instanceId = null, string? search = null, int limit = 100) =>
        Players.Read(instanceId == null ? Profiles.GetProfiles() : [Instance(instanceId)], token)
            .Where(p => Matches(p.Name, search) || Matches(p.Uid, search) || p.Names.Any(n => Matches(n, search)))
            .Take(Limit(limit)).Select(p => new { p.Uid, p.Name, p.Names, p.Created, p.Updated, p.GameTime, p.Attempts, p.Joins,
                successRate = p.Attempts == 0 ? (double?)null : (double)p.Joins / p.Attempts, p.Banned, instances = p.Instances.Select(i => i.Id) }).ToArray();

    private ReviewedPlayer Player(string uid, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uid);
        return Players.Read(Profiles.GetProfiles(), token).FirstOrDefault(p => string.Equals(p.Uid, uid, StringComparison.Ordinal)) ??
            throw new McpException(ServiceMessages.Get("McpToolsUnknownVerifiedPlayerUID"));
    }

    [LauncherTool("read_player_logs", "按玩家 UID 查看带上下文的日志"), Description("Read a verified player's audit history, including associated context, across registered instances.")]
    public object PlayerLogs(string uid, CancellationToken token, string? search = null, string? level = null, int limit = 100) =>
        LogRows(Players.ReadLogs(Player(uid, token), token), search, level, limit);

    [LauncherTool("set_player_banned", "按 UID 封禁或解禁玩家", Management = true, Destructive = true), Description("Change the workspace-wide access ban of a verified player.")]
    public Task Ban(string uid, bool banned, CancellationToken token) => Players.SetBannedAsync(Player(uid, token), banned);

    [LauncherTool("delete_player", "清除玩家原生档案、存档角色与审查历史", Management = true, Destructive = true),
     Description("Remove native records, save character data and review history for a UID across registered instances. Raw logs and backups are retained.")]
    public Task DeletePlayer(string uid, CancellationToken token) => Players.DeleteAsync(Player(uid, token), Profiles.GetProfiles());

    private static JsonObject ScheduleFields(AutomationSettings s)
    {
        var fields = Fields(s);
        foreach (var hidden in ScheduleReadOnly) fields.Remove(hidden);
        return fields;
    }
    private static readonly string[] ScheduleReadOnly = ["targetProfileId", "automationScripts", "automationScriptsEnabled", "timeWindows", "backupTimes"];

    [LauncherTool("get_schedule", "查看实例计划任务与最近执行时间"), Description("Read editable schedules for server lifecycle, backup, broadcast, game commands and log export. Includes last execution and enabled local script count.")]
    public async Task<object> GetSchedule(string instanceId, CancellationToken token)
    {
        var p = Instance(instanceId);
        var s = await Schedules.LoadAsync(p, token);
        return new { settings = ScheduleFields(s), lastExecution = History.LastExecution(p),
            enabledLocalScripts = s.AutomationScriptsEnabled ? s.AutomationScripts.Count(script => script.Enabled) : 0 };
    }

    [LauncherTool("update_schedule", "保存实例计划任务并重载调度器", Management = true, Destructive = true),
     Description("Patch settings returned by get_schedule. Provide complete arrays for lists being changed; omitted lists are preserved. Local lifecycle scripts can be edited in the launcher.")]
    public async Task<object> UpdateSchedule(string instanceId, JsonObject changes, CancellationToken token)
    {
        var p = Instance(instanceId);
        var current = await Schedules.LoadAsync(p, token);
        var updated = Merge(current, changes, ScheduleReadOnly);
        if (changes.ContainsKey("actionWindows")) updated.TimeWindows = [];
        await Schedules.SaveAsync(p, updated, token);
        await Service<IAutomationService>().ReloadAsync(token);
        return ScheduleFields(await Schedules.LoadAsync(p, token));
    }

    [LauncherTool("read_schedule_logs", "查看实例的计划任务执行日志"), Description("Read the execution history of one instance's automation rules.")]
    public object ScheduleLogs(string instanceId, string? search = null, string? level = null, int limit = 100) =>
        LogRows(History.Read(Instance(instanceId)), search, level, limit);
}
