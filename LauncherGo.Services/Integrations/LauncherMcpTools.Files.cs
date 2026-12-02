using System.ComponentModel;
using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using ModelContextProtocol;

namespace LauncherGo.Services;

internal sealed partial class LauncherMcpTools
{
    private IInstanceSaveService Saves => Service<IInstanceSaveService>();
    private IInstanceModService Mods => Service<IInstanceModService>();
    private ILauncherPreferencesService Preferences => Service<ILauncherPreferencesService>();
    private static readonly Regex PackageName = new(@"^vs_server_(?<platform>[a-z0-9-]+)_[0-9]+(?:\.[0-9]+)+(?:[-+][a-z0-9.-]+)?\.(?:zip|tar\.gz)$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static bool SupportsPackage(string name)
    {
        var match = PackageName.Match(name);
        return match.Success && match.Length == name.Length && (!OperatingSystem.IsWindows() ||
            !match.Groups["platform"].Value.StartsWith("linux", StringComparison.OrdinalIgnoreCase));
    }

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
            ?? throw new McpException("Unknown package in the configured catalog.");
        var root = Directory.CreateDirectory(Preferences.Load().ServerDirectory).FullName;
        var temp = Path.Combine(root, Guid.NewGuid().ToString("N") + ".part");
        try
        {
            await service.DownloadByCdnAsync(entry.CdnUrl, temp, cancellationToken: token);
            if (entry.Md5.Length == 32)
            {
                await using var stream = File.OpenRead(temp);
                var hash = Convert.ToHexString(await System.Security.Cryptography.MD5.HashDataAsync(stream, token));
                if (!hash.Equals(entry.Md5, StringComparison.OrdinalIgnoreCase)) throw new McpException("Package MD5 mismatch.");
            }
            File.Move(temp, Path.Combine(root, fileName), true);
            return fileName;
        }
        finally { File.Delete(temp); }
    }

    [LauncherTool("delete_server_package", "删除本地安装包", Management = true, Destructive = true), Description("Delete a downloaded package by its exact file name. Registered instances are retained.")]
    public Task DeletePackage(string fileName, CancellationToken token)
    {
        if (!SupportsPackage(fileName)) throw new McpException("Invalid package file name.");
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
            throw new McpException("A save with this name already exists.");
        return Path.GetFileName(await Saves.CreateSaveAsync(p, name, token));
    }

    private async Task<SaveFileEntry> Save(InstanceProfile p, string fileName, CancellationToken token) =>
        (await Saves.GetSavesAsync(p, token)).FirstOrDefault(s => s.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
        ?? throw new McpException("Unknown save file for this instance.");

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
            throw new McpException("Select another save before deleting the active one.");
        return await Saves.DeleteSavesAsync(p, [entry.FullPath], token);
    }

    [LauncherTool("backup_save", "备份当前存档", Management = true), Description("Back up the active save. A running server queues a native /genbackup; a stopped server returns the completed backup path.")]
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

    [LauncherTool("list_mods", "查看已安装模组、依赖和问题"), Description("List installed mods, versions, enablement, dependency issues and package names.")]
    public async Task<object> ListMods(string instanceId, CancellationToken token) =>
        (await Mods.GetModsAsync(Instance(instanceId), token)).Select(m => new { m.ModId, m.Name, m.Version, enabled = !m.IsDisabled,
            m.Side, m.SizeBytes, m.Dependencies, m.DependencyIssues, fileName = Path.GetFileName(m.FilePath) }).ToArray();

    private async Task<ModEntry> Mod(InstanceProfile p, string modId, string? version, string? fileName, CancellationToken token)
    {
        var matches = (await Mods.GetModsAsync(p, token)).Where(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase) &&
            (version == null || m.Version == version) && (fileName == null || Path.GetFileName(m.FilePath) == fileName)).ToArray();
        if (matches.Length != 1) throw new McpException("Select one installed mod by modId, version and, for duplicates, fileName.");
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
    public async Task<object> CheckMod(string instanceId, string modId, CancellationToken token, string? version = null)
    {
        var check = await Service<IModUpdateService>().CheckAsync(await Mod(Instance(instanceId), modId, version, null, token), token);
        return new { check.ModId, check.CurrentVersion, check.LatestVersion, check.IsUpdateAvailable,
            releases = check.Releases.Select(r => new { r.Version, r.FileName, r.Created }).ToArray() };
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
        if (string.IsNullOrWhiteSpace(url)) throw new McpException("Unknown release.");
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
