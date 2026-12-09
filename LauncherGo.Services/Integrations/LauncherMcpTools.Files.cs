using System.ComponentModel;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using ModelContextProtocol;

namespace LauncherGo.Services;

internal sealed partial class LauncherMcpTools
{
    private IInstanceSaveService Saves => Service<IInstanceSaveService>();
    private IInstanceModService Mods => Service<IInstanceModService>();
    private ILauncherPreferencesService Preferences => Service<ILauncherPreferencesService>();
    private static bool SupportsPackage(string name) => Paths.LauncherWorkspacePathHelper.IsCurrentPlatformPackage(name);

    [LauncherTool("list_versions", "列出本地服务端版本"), Description("List locally available server versions usable when creating instances.")]
    public object ListVersions() => Profiles.GetInstalledVersions();

    [LauncherTool("list_server_packages", "列出已下载的服务端安装包"), Description("List downloaded packages for the current platform.")]
    public object ListPackages()
    {
        var root = Preferences.Load().ServerDirectory;
        if (!Directory.Exists(root)) return Array.Empty<object>();
        return new DirectoryInfo(root).EnumerateFiles().Where(f => SupportsPackage(f.Name)).Select(f => new { f.Name, sizeBytes = f.Length, f.LastWriteTimeUtc }).ToArray();
    }

    [LauncherTool("list_available_versions", "查询服务端下载目录", External = true), Description("Query the configured server download catalog for packages supported on this platform.")]
    public async Task<object> Catalog(CancellationToken token) =>
        (await Service<IServerPackageService>().GetServerDownloadEntriesAsync(token)).Where(p => SupportsPackage(p.FileName))
        .Select(p => new { p.FileName, p.Version, p.Platform, p.FileSizeBytes, p.Md5 }).ToArray();

    [LauncherTool("download_server_package", "下载目录中的服务端安装包", Management = true, External = true), Description("Download a package using its exact fileName from list_available_versions.")]
    public async Task<string> DownloadPackage(string fileName, CancellationToken token)
    {
        var service = Service<IServerPackageService>();
        var entry = (await service.GetServerDownloadEntriesAsync(token)).FirstOrDefault(p => p.FileName == fileName && SupportsPackage(fileName))
            ?? throw new McpException(ServiceMessages.Get("McpToolsUnknownPackageInTheConfiguredCatalog"));
        var root = Directory.CreateDirectory(Preferences.Load().ServerDirectory).FullName;
        var temp = Path.Combine(root, Guid.NewGuid().ToString("N") + ".part");
        try
        {
            await service.DownloadByCdnAsync(entry.CdnUrl, temp, cancellationToken: token);
            if (entry.Md5.Length == 32)
            {
                await using var stream = File.OpenRead(temp);
                var hash = Convert.ToHexString(await System.Security.Cryptography.MD5.HashDataAsync(stream, token));
                if (!hash.Equals(entry.Md5, StringComparison.OrdinalIgnoreCase)) throw new McpException(ServiceMessages.Get("McpToolsPackageMDMismatch"));
            }
            File.Move(temp, Path.Combine(root, fileName), true);
            return fileName;
        }
        finally { File.Delete(temp); }
    }

    [LauncherTool("delete_server_package", "删除本地安装包", Management = true, Destructive = true), Description("Delete a downloaded package by its exact file name. Registered instances are retained.")]
    public Task DeletePackage(string fileName, CancellationToken token)
    {
        if (!SupportsPackage(fileName)) throw new McpException(ServiceMessages.Get("McpToolsInvalidPackageFileName"));
        return Service<IServerPackageService>().DeleteServerPackageAsync(Preferences.Load().ServerDirectory, fileName, token);
    }

    [LauncherTool("list_saves", "查看存档、大小和启用状态"), Description("List an instance's saves with file names, timestamps, size and active state.")]
    public async Task<object> ListSaves(string instanceId, CancellationToken token)
    {
        var p = Instance(instanceId);
        return (await Saves.GetSavesAsync(p, token)).Select(s => new { s.FileName, s.SizeBytes, s.Exists, s.CreatedAtUtc, s.LastWriteTimeUtc,
            active = string.Equals(s.FullPath, p.ActiveSaveFile, StringComparison.OrdinalIgnoreCase) }).ToArray();
    }

    [LauncherTool("create_save", "创建并启用新存档", Management = true), Description("Create and select a new save for a stopped instance. The game generates the world on next start.")]
    public async Task<string> CreateSave(string instanceId, string name, CancellationToken token)
    {
        var p = StoppedInstance(instanceId);
        if ((await Saves.GetSavesAsync(p, token)).Any(s => Path.GetFileNameWithoutExtension(s.FileName).Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new McpException(ServiceMessages.Get("McpToolsASaveWithThisNameAlreadyExists"));
        return Path.GetFileName(await Saves.CreateSaveAsync(p, name, token));
    }

    private async Task<SaveFileEntry> Save(InstanceProfile p, string fileName, CancellationToken token) =>
        (await Saves.GetSavesAsync(p, token)).FirstOrDefault(s => s.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
        ?? throw new McpException(ServiceMessages.Get("McpToolsUnknownSaveFileForThisInstance"));

    [LauncherTool("activate_save", "切换实例存档", Management = true), Description("Select an existing save by its fileName for the next server start.")]
    public async Task ActivateSave(string instanceId, string fileName, CancellationToken token)
    {
        var p = StoppedInstance(instanceId);
        await Saves.SetActiveSaveAsync(p, (await Save(p, fileName, token)).FullPath, token);
    }

    [LauncherTool("delete_save", "删除未启用的存档", Management = true, Destructive = true), Description("Delete an inactive save by fileName. Select another save first if it is active.")]
    public async Task<int> DeleteSave(string instanceId, string fileName, CancellationToken token)
    {
        var p = Instance(instanceId);
        var entry = await Save(p, fileName, token);
        if (string.Equals(p.ActiveSaveFile, entry.FullPath, StringComparison.OrdinalIgnoreCase))
            throw new McpException(ServiceMessages.Get("McpToolsSelectAnotherSaveBeforeDeletingTheActive"));
        return await Saves.DeleteSavesAsync(p, [entry.FullPath], token);
    }

    [LauncherTool("backup_save", "备份当前存档。运行中的服务器会将 /genbackup 加入队列，已停止的服务器会返回备份文件路径。", Management = true), Description("Back up the active save. A running server queues a native /genbackup; a stopped server returns the completed backup path.")]
    public async Task<object> Backup(string instanceId, CancellationToken token)
    {
        var p = Instance(instanceId);
        if (Servers.GetCurrentStatus(p.Id).IsRunning)
        {
            var name = $"mcp-{Guid.NewGuid():N}.vcdbs";
            await Servers.SendCommandAsync(p.Id, "/genbackup " + name, token);
            return new { status = "requested", fileName = name };
        }
        return new { status = "completed", path = await Saves.BackupActiveSaveAsync(p, token) };
    }

    [LauncherTool("list_mods", "查看已安装模组、依赖和问题"), Description("List installed mods. Use compact=true for a fast inventory of names, IDs, versions and enabled state, with total and nextOffset. Use compact=false for dependencies, issues, sizes and filenames. Search matches name or ID.")]
    public async Task<object> ListMods(string instanceId, CancellationToken token, bool compact = false, int offset = 0, int? limit = null, string? search = null)
    {
        var profile = Instance(instanceId);
        if (offset < 0) throw new McpException("offset must be non-negative.");
        if (compact)
        {
            var mods = (await Mods.GetInventoryAsync(profile, token)).Where(m => Matches(m.Name, search) || Matches(m.ModId, search)).ToArray();
            int count = Limit(limit ?? 50);
            var rows = mods.Skip(offset).Take(count).ToArray();
            return new { total = mods.Length, offset, nextOffset = offset < mods.Length - rows.Length ? (int?)(offset + rows.Length) : null, mods = rows };
        }
        return (await Mods.GetModsAsync(profile, token)).Where(m => Matches(m.Name, search) || Matches(m.ModId, search)).Skip(offset)
            .Take(limit.HasValue ? Limit(limit.Value) : int.MaxValue).Select(m => new { m.ModId, m.Name, m.Version, enabled = !m.IsDisabled,
                m.Side, m.SizeBytes, m.Dependencies, m.DependencyIssues, fileName = Path.GetFileName(m.FilePath) }).ToArray();
    }

    private async Task<ModEntry> Mod(InstanceProfile p, string modId, string? version, string? fileName, CancellationToken token)
    {
        var matches = (await Mods.GetModsAsync(p, token)).Where(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase) &&
            (version == null || m.Version == version) && (fileName == null || Path.GetFileName(m.FilePath) == fileName)).ToArray();
        if (matches.Length != 1) throw new McpException(ServiceMessages.Get("McpToolsSelectOneInstalledModByModIdVersion"));
        return matches[0];
    }

    [LauncherTool("set_mod_enabled", "启用或禁用模组", Management = true), Description("Enable or disable a selected mod version in the instance configuration.")]
    public async Task SetModEnabled(string instanceId, string modId, bool enabled, CancellationToken token, string? version = null)
    {
        var p = Instance(instanceId);
        var m = await Mod(p, modId, version, null, token);
        await Mods.SetModEnabledAsync(p, m.ModId, m.Version, enabled, token);
    }

    [LauncherTool("check_mod_updates", "检查模组更新和可用版本", External = true), Description("Query the official mod database for updates and release versions for one installed mod.")]
    public async Task<object> CheckMod(string instanceId, string modId, CancellationToken token, string? version = null, bool summary = false)
    {
        var matches = (await Mods.GetInventoryAsync(Instance(instanceId), token)).Where(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase) &&
            (version == null || m.Version == version)).DistinctBy(m => m.Version).ToArray();
        if (matches is not [var mod]) throw new McpException(ServiceMessages.Get("McpToolsSelectOneInstalledModByModIdVersion"));
        var check = await CheckInventoryMod(mod, summary, token);
        if (summary) return new { check.ModId, check.CurrentVersion, check.LatestVersion, check.IsUpdateAvailable };
        return new { check.ModId, check.CurrentVersion, check.LatestVersion, check.IsUpdateAvailable, latestChangelog = check.Changelog,
            releases = check.Releases.Select(r => new { r.Version, r.FileName, r.Created }).ToArray() };
    }

    private Task<ModUpdateCheckResult> CheckInventoryMod(InstalledModInfo mod, bool summary, CancellationToken token)
    {
        var entry = new ModEntry { ModId = mod.ModId, Name = mod.Name, Version = mod.Version, Side = "", FilePath = "", Status = "" };
        var updates = Service<IModUpdateService>();
        return summary ? updates.CheckLatestAsync(entry, token) : updates.CheckAsync(entry, token);
    }

    [LauncherTool("check_mod_updates_batch", "批量检查实例模组更新", External = true),
     Description("Check a page of installed mod versions against ModDB in parallel. Use this for general update questions. Returns versions, updates, individual errors and nextOffset. Use get_mod_changelog for author notes.")]
    public async Task<object> CheckMods(string instanceId, CancellationToken token, int offset = 0, int limit = 20)
    {
        if (offset < 0 || limit is < 1 or > 40) throw new McpException("offset must be non-negative and limit must be 1–40.");
        var mods = (await Mods.GetInventoryAsync(Instance(instanceId), token))
            .DistinctBy(m => (m.ModId.ToUpperInvariant(), m.Version, File: m.ModId.Length == 0 ? m.Name : null)).ToArray();
        var page = mods.Skip(offset).Take(limit).ToArray();
        var results = new object[page.Length];
        await Parallel.ForEachAsync(Enumerable.Range(0, page.Length), new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = 4 }, async (i, ct) =>
        {
            var m = page[i];
            try
            {
                var check = await CheckInventoryMod(m, true, ct);
                results[i] = new { m.ModId, currentVersion = m.Version, check.LatestVersion, check.IsUpdateAvailable };
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            { results[i] = new { m.ModId, m.Name, currentVersion = m.Version, error = ex.Message }; }
        });
        return new { total = mods.Length, offset, nextOffset = offset < mods.Length - page.Length ? (int?)(offset + page.Length) : null, results };
    }

    [LauncherTool("list_mod_releases", "查询官方模组的可安装版本", External = true),
     Description("List ModDB releases for a modId, including mods not installed yet. Supply version to match an exact release, including an optional v prefix. Returns package file names and game compatibility. Use fileName to select among multiple packages of the same version.")]
    public async Task<object> ListModReleases(string instanceId, string modId, CancellationToken token, string? version = null, int limit = 50)
    {
        _ = Instance(instanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        var releases = await Service<IModUpdateService>().GetReleasesAsync(modId, token);
        return (version == null ? releases : ModRelease.ForVersion(releases, version)).Take(Limit(limit))
            .Select(r => new { r.Version, r.FileName, r.Created, r.GameVersions }).ToArray();
    }

    [LauncherTool("install_mod", "按模组 ID 和版本号安装官方模组", Management = true, Destructive = true, External = true),
     Description("Install an official ModDB mod by its modId and required version. If one copy is installed, switch it to this release while preserving its enabled state. Use list_mod_releases and fileName when the version has multiple packages. A running game loads changes on its next restart.")]
    public async Task<object> InstallMod(string instanceId, string modId, string version, CancellationToken token, string? fileName = null)
    {
        var profile = Instance(instanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        modId = modId.Trim();
        var releases = ModRelease.ForVersion(await Service<IModUpdateService>().GetReleasesAsync(modId, token), version)
            .Where(r => fileName == null || r.FileName.Equals(fileName, StringComparison.Ordinal)).ToArray();
        if (releases.Length == 0) throw new McpException(ServiceMessages.Get("McpToolsUnknownRelease"));
        if (releases is not [var release]) throw new McpException("Multiple packages match this version. Use list_mod_releases and supply fileName.");
        var installed = (await Mods.GetModsAsync(profile, token)).Where(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (installed.Length > 1) throw new McpException(ServiceMessages.Get("McpToolsSelectOneInstalledModByModIdVersion"));
        ModEntry result;
        if (installed is [var current])
        {
            var samePackage = ModRelease.SameVersion(current.Version, release.Version) &&
                (fileName == null || Path.GetFileName(current.FilePath).Equals(fileName, StringComparison.Ordinal));
            result = samePackage ? current : await Mods.UpdateModAsync(profile, current, release.DownloadUrl, token, release.Version);
        }
        else result = await Mods.InstallModAsync(profile, modId, release, token);
        return new { result.ModId, result.Name, result.Version, fileName = Path.GetFileName(result.FilePath), enabled = !result.IsDisabled };
    }

    [LauncherTool("update_mod", "安装官方模组更新或切换发布版本", Management = true, Destructive = true, External = true), Description("Replace an installed mod with an official release. Omit targetVersion to install the latest version.")]
    public async Task<string> UpdateMod(string instanceId, string modId, CancellationToken token, string? targetVersion = null, string? installedVersion = null)
    {
        var p = Instance(instanceId);
        var mod = await Mod(p, modId, installedVersion, null, token);
        var check = await Service<IModUpdateService>().CheckAsync(mod, token);
        var target = targetVersion ?? check.LatestVersion;
        if (target == mod.Version) return target;
        var url = target == check.LatestVersion ? check.DownloadUrl : check.Releases.FirstOrDefault(r => r.Version == target)?.DownloadUrl;
        if (string.IsNullOrWhiteSpace(url)) throw new McpException(ServiceMessages.Get("McpToolsUnknownRelease"));
        return (await Mods.UpdateModAsync(p, mod, url, token, target)).Version;
    }

    [LauncherTool("delete_mod", "删除指定模组安装项", Management = true, Destructive = true), Description("Remove one installed mod, optionally identifying a duplicate by its package file name.")]
    public async Task<int> DeleteMod(string instanceId, string modId, CancellationToken token, string? version = null, string? fileName = null)
    {
        var p = Instance(instanceId);
        return await Mods.DeleteModsAsync(p, [await Mod(p, modId, version, fileName, token)], token);
    }

    [LauncherTool("list_mod_configs", "列出模组配置文件及其归属"), Description("List discovered mod configuration file names, owners and modification times.")]
    public async Task<object> ModConfigs(string instanceId, CancellationToken token) =>
        (await Mods.GetConfigurationFilesAsync(Instance(instanceId), token)).Select(f => new { f.RelativePath, f.Created, f.Modified, modId = f.Owner?.ModId }).ToArray();
}
