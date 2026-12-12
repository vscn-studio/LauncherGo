using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

/// <summary>
///     实例模组服务
/// </summary>
public interface IInstanceModService
{
    Task<IReadOnlyList<ModConfigurationFile>> GetConfigurationFilesAsync(InstanceProfile profile, CancellationToken token = default);
    Task DeleteConfigurationFileAsync(InstanceProfile profile, ModConfigurationFile file, CancellationToken token = default);

    Task<IReadOnlyList<ModEntry>> GetModsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default);

    async Task<IReadOnlyList<InstalledModInfo>> GetInventoryAsync(InstanceProfile profile, CancellationToken token = default) =>
        (await GetModsAsync(profile, token)).Select(m => new InstalledModInfo(m.ModId, m.Name, m.Version, !m.IsDisabled)).ToArray();

    Task<ModEntry> ImportModZipAsync(
        InstanceProfile profile,
        string zipPath,
        CancellationToken cancellationToken = default);

    Task<ModEntry> InstallModAsync(InstanceProfile profile, string modId, ModRelease release,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<ModEntry> UpdateModAsync(InstanceProfile profile, ModEntry installedMod, ModRelease release,
        CancellationToken cancellationToken = default, IProgress<DownloadProgress>? transfer = null) =>
        UpdateModAsync(profile, installedMod, release.DownloadUrl, cancellationToken, release.Version, transfer);

    Task<ModEntry> UpdateModAsync(
        InstanceProfile profile,
        ModEntry installedMod,
        string downloadUrl,
        CancellationToken cancellationToken = default,
        string? expectedVersion = null);

    Task<ModEntry> UpdateModAsync(InstanceProfile profile, ModEntry installedMod, string downloadUrl,
        CancellationToken cancellationToken, string? expectedVersion, IProgress<DownloadProgress>? transfer) =>
        UpdateModAsync(profile, installedMod, downloadUrl, cancellationToken, expectedVersion);

    Task<ModEntry> ReplaceModFromZipAsync(InstanceProfile profile, ModEntry installedMod, string zipPath,
        string expectedVersion, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    /// <summary>
    ///     导入一个或多个 Mod ZIP 文件或模组文件夹。
    /// </summary>
    Task<IReadOnlyList<ModEntry>> ImportModsAsync(
        InstanceProfile profile,
        IReadOnlyCollection<string> sourcePaths,
        CancellationToken cancellationToken = default);

    [Obsolete("Mod filenames are preserved.")]
    Task<int> NormalizeModNamesAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
        cancellationToken.IsCancellationRequested ? Task.FromCanceled<int>(cancellationToken) : Task.FromResult(0);

    Task SetModEnabledAsync(
        InstanceProfile profile,
        string modId,
        string version,
        bool enabled,
        CancellationToken cancellationToken = default);

    Task<int> DeleteModsAsync(
        InstanceProfile profile,
        IReadOnlyCollection<ModEntry> mods,
        CancellationToken cancellationToken = default);
}

