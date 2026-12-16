using System.ComponentModel;
using System.Globalization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using ModelContextProtocol;

namespace LauncherGo.Services;

internal sealed partial class LauncherMcpTools
{
    [LauncherTool("list_mod_snapshots", "列出实例的开服模组版本清单"),
     Description("List launch inventories newest first. Identical consecutive starts share one interval, so a requested time can fall inside a snapshot whose StartedAtUtc is earlier. When the user asks about a specific time, pass it as at and use the returned matching period directly. Periods include StartedAtUtc and exclusive UntilUtc. Without at, this returns the newest limit periods. Snapshot ID 0 means current mods on disk; it is not evidence that the game loaded them.")]
    public object ModSnapshots(string instanceId, int limit = 50, string? at = null)
    {
        var periods = Service<IModVersionHistory>().List(Instance(instanceId));
        if (string.IsNullOrWhiteSpace(at)) return periods.Take(Limit(limit)).ToArray();
        if (!DateTimeOffset.TryParse(at, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var instant))
            throw new McpException("Invalid timestamp. Supply an ISO 8601 timestamp with a UTC offset.");
        var match = periods.FirstOrDefault(period => period.StartedAtUtc <= instant &&
            (period.UntilUtc is null || instant < period.UntilUtc));
        return new { queriedAt = instant, snapshot = match };
    }

    [LauncherTool("compare_mod_snapshots", "比较开服清单或当前目录中的模组版本"),
     Description("Compare IDs from list_mod_snapshots. Use the most recent launch and toId=0 for changes since startup, or compare two launch intervals. Returns additions, removals and changed versions, including duplicate installations.")]
    public object CompareMods(string instanceId, long fromId, CancellationToken token, long toId = 0)
    {
        var profile = Instance(instanceId);
        var history = Service<IModVersionHistory>();
        var before = history.Read(profile, fromId, token);
        var after = toId == fromId ? before : history.Read(profile, toId, token);
        return ModVersionDifference.Compare(before, after).Where(m => m.Change != "unchanged")
            .Select(m => new { m.Mod.ModId, m.Mod.Name, m.Change, m.Before, m.After }).ToArray();
    }

    [LauncherTool("get_mod_changelog", "读取模组指定版本的作者更新日志和游戏兼容版本", External = true),
     Description("Read the author's ModDB notes and game compatibility for an exact release. For upgrades, supply fromVersion to include intervening releases (old version excluded). Use snapshotId for a historical mod no longer on disk. Blank notes mean the author supplied none. A downgrade returns notes for the target release only.")]
    public async Task<object> ModChangelog(string instanceId, string modId, string version, CancellationToken token,
        string? fromVersion = null, long snapshotId = 0)
    {
        var mods = Service<IModVersionHistory>().Read(Instance(instanceId), snapshotId, token);
        if (string.IsNullOrWhiteSpace(modId) || !mods.Any(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase)))
            throw new McpException("Mod not found in the selected inventory.");
        var releases = await Service<IModUpdateService>().GetReleasesAsync(modId, token);
        var targets = ModRelease.ForVersion(releases, version);
        if (targets.Length == 0)
            throw new McpException($"ModDB has no release for {modId} {version}.");
        var upgrade = !string.IsNullOrWhiteSpace(fromVersion) && ModUpdateService.CompareVersions(fromVersion, version) < 0;
        return releases.Where(r => targets.Contains(r) || upgrade &&
                ModUpdateService.CompareVersions(r.Version, fromVersion!) > 0 && ModUpdateService.CompareVersions(r.Version, version) < 0)
            .Select(r => new { r.Version, r.FileName, r.Created, r.GameVersions, r.Changelog }).ToArray();
    }
}
