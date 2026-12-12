using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Services;

/// <summary>
///     实例模组服务默认实现
/// </summary>
public partial class InstanceModService(IInstanceServerConfigService serverConfigService) : IInstanceModService
{
    private static readonly HttpClient UpdateHttpClient = CreateUpdateHttpClient();
    private static readonly JsonDocumentOptions ModInfoJsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
        MaxDepth = 64
    };

    private static readonly HashSet<string> BuiltInDependencyIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "game",
        "creative",
        "survival",
        "vssurvivalmod",
        "vsessentials"
    };

    private static readonly Dictionary<string, string[]> ModConfigAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["launchergoauth"] = ["serverauth"]
    };

    /// <inheritdoc />
    public async Task<IReadOnlyList<ModEntry>> GetModsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        var modConfigPath = Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), "ModConfig");
        Directory.CreateDirectory(modsPath);

        var disabledSet = await LoadDisabledModSetAsync(profile, cancellationToken);
        var entries = new List<ModEntry>();

        entries.AddRange(ReadInstalledMods(modsPath, disabledSet, modConfigPath, cancellationToken));

        var enabledModIds = entries
            .Where(static mod => !mod.IsDisabled)
            .Select(static mod => mod.ModId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var normalized = entries.Select(mod =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (size, added, updated) = ReadInstallStats(mod.FilePath, cancellationToken);
            var issues = new List<string>(mod.DependencyIssues);
            foreach (var dependency in mod.Dependencies)
            {
                if (BuiltInDependencyIds.Contains(dependency.ModId)) continue;
                if (enabledModIds.Contains(dependency.ModId)) continue;

                issues.Add(
                    $"缺少依赖: {dependency.ModId}" +
                    (string.IsNullOrWhiteSpace(dependency.Version) ? string.Empty : $"@{dependency.Version}"));
            }

            var status = issues.Count > 0 ? "MissingDependency" : mod.Status;
            var sameId = string.IsNullOrWhiteSpace(mod.ModId)
                ? []
                : entries.Where(other => other.ModId.Equals(mod.ModId, StringComparison.OrdinalIgnoreCase)).ToList();
            var duplicate = sameId.Count > 1;
            var versionConflict = sameId.Select(static other => other.Version)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            if (duplicate)
                issues.Add("重复模组");
            if (versionConflict)
                issues.Add("版本冲突");
            return new ModEntry
            {
                Name = mod.Name,
                ModId = mod.ModId,
                Version = mod.Version,
                Side = mod.Side,
                FilePath = mod.FilePath,
                IconAssetPath = mod.IconAssetPath,
                SizeBytes = size,
                AddedAt = added,
                UpdatedAt = updated,
                ConfigPath = mod.ConfigPath,
                ConfigFiles = FindConfigFiles(modConfigPath, mod.ModId),
                MetadataJson = mod.MetadataJson,
                Status = status,
                IsDisabled = mod.IsDisabled,
                IsDuplicate = duplicate,
                IsVersionConflict = versionConflict,
                Dependencies = mod.Dependencies,
                DependencyIssues = issues
            };
        }).OrderBy(static mod => mod.ModId, StringComparer.OrdinalIgnoreCase).ToList();

        return normalized;
    }

    private static IEnumerable<FileSystemInfo> InstalledPackages(string root, CancellationToken token)
    {
        foreach (var item in new DirectoryInfo(root).EnumerateFileSystemInfos())
        {
            token.ThrowIfCancellationRequested();
            var name = item.Name;
            if (name.StartsWith(".launchergoupdate-", StringComparison.OrdinalIgnoreCase) ||
                name.Contains(".launchergobak-", StringComparison.OrdinalIgnoreCase)) continue;
            if (item is DirectoryInfo || item.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase)) yield return item;
        }
    }

    private static IEnumerable<ModEntry> ReadInstalledMods(string root, HashSet<string> disabled, string configs, CancellationToken token) =>
        InstalledPackages(root, token).Select(item => ReadMod(item.FullName, item is DirectoryInfo, disabled, configs));

    internal static ModVersionItem[] ReadInstalledVersions(string dataPath, CancellationToken token, bool tolerateUnavailable = false)
    {
        var root = WorkspacePathHelper.GetProfileModsPath(dataPath);
        ModVersionItem ReadPackage(FileSystemInfo item)
        {
            try
            {
                var identity = ReadManifest(item.FullName, item is DirectoryInfo, (node, _) => ReadIdentity(node));
                if (identity != null) return identity;
            }
            catch (Exception ex) when (tolerateUnavailable && ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                // A package can be locked during an update. A live listing can still return the other mods.
            }
            return new("", item.Name, "unknown");
        }

        try
        {
            return InstalledPackages(root, token).Select(ReadPackage)
                .OrderBy(m => m.Key, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Version, StringComparer.Ordinal).ToArray();
        }
        catch (DirectoryNotFoundException) when (!Directory.Exists(root)) { return []; }
    }

    public async Task<IReadOnlyList<InstalledModInfo>> GetInventoryAsync(InstanceProfile profile, CancellationToken token = default)
    {
        var disabled = await LoadDisabledModSetAsync(profile, token);
        return ReadInstalledVersions(profile.DirectoryPath, token, tolerateUnavailable: true).Select(m => new InstalledModInfo(m.ModId, m.Name, m.Version,
            !disabled.Contains(m.ModId.Length == 0 ? Path.GetFileNameWithoutExtension(m.Name) : m.ModId) &&
            !disabled.Contains($"{m.ModId}@{m.Version}"))).ToArray();
    }

    private static (long? Size, DateTimeOffset? Added, DateTimeOffset? Updated) ReadInstallStats(
        string path, CancellationToken cancellationToken)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                var file = new FileInfo(path);
                return (file.Length, file.CreationTimeUtc, file.LastWriteTimeUtc);
            }
            var directory = new DirectoryInfo(path);
            long total = 0;
            var latest = directory.LastWriteTimeUtc;
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var file in directory.EnumerateFiles("*", options))
            {
                cancellationToken.ThrowIfCancellationRequested();
                total += file.Length;
                if (file.LastWriteTimeUtc > latest) latest = file.LastWriteTimeUtc;
            }
            return (total, directory.CreationTimeUtc, latest);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (null, null, null);
        }
    }

    /// <inheritdoc />
    public async Task<ModEntry> ImportModZipAsync(
        InstanceProfile profile,
        string zipPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModModZIPFileNotFound"));
        if (!Path.GetExtension(zipPath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModSelectAModInZIPFormat"));
        var imported = await ImportModsAsync(profile, [zipPath], cancellationToken);
        return imported.Count == 1
            ? imported[0]
            : throw new InvalidOperationException(ServiceMessages.Get("InstanceModTheZIPFileDoesNotContainA"));
    }

    /// <inheritdoc />
    public Task<ModEntry> UpdateModAsync(InstanceProfile profile, ModEntry installedMod, ModRelease release,
        CancellationToken cancellationToken = default, IProgress<DownloadProgress>? transfer = null)
        => ReplaceModAsync(profile, installedMod,
            target => DownloadModPackageAsync(release.DownloadUrl, target, cancellationToken, transfer, release.FileName),
            release.Version, cancellationToken, transfer);

    public Task<ModEntry> UpdateModAsync(InstanceProfile profile, ModEntry installedMod, string downloadUrl,
        CancellationToken cancellationToken = default, string? expectedVersion = null) =>
        UpdateModAsync(profile, installedMod, downloadUrl, cancellationToken, expectedVersion, null);

    public Task<ModEntry> UpdateModAsync(
        InstanceProfile profile,
        ModEntry installedMod,
        string downloadUrl,
        CancellationToken cancellationToken,
        string? expectedVersion,
        IProgress<DownloadProgress>? transfer)
        => ReplaceModAsync(profile, installedMod,
            target => DownloadModPackageAsync(downloadUrl, target, cancellationToken, transfer),
            expectedVersion, cancellationToken, transfer);

    private static void ValidatePackageFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            fileName.Contains('/') || fileName.Contains('\\') || !fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
            fileName.StartsWith(".launchergoupdate-", StringComparison.OrdinalIgnoreCase) || fileName.Contains(".launchergobak-", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(ServiceMessages.Get("InstanceModInvalidPackageFileName"));
    }

    private static async Task<string?> DownloadModPackageAsync(string downloadUrl, Stream target,
        CancellationToken cancellationToken, IProgress<DownloadProgress>? transfer = null, string? fileName = null)
    {
        if (!string.IsNullOrWhiteSpace(fileName)) ValidatePackageFileName(fileName);
        if (!Uri.TryCreate(downloadUrl?.Trim(), UriKind.Absolute, out var downloadUri) ||
            downloadUri.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModInvalidModDownloadURL"));
        }
        using var response = await UpdateHttpClient.GetAsync(downloadUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (string.IsNullOrWhiteSpace(fileName))
        {
            var disposition = response.Content.Headers.ContentDisposition;
            var suggested = (disposition?.FileNameStar ?? disposition?.FileName)?.Trim('"');
            var finalUri = response.RequestMessage?.RequestUri ?? downloadUri;
            fileName = suggested?.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) == true
                ? suggested : Uri.UnescapeDataString(Path.GetFileName(finalUri.AbsolutePath));
            if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) ValidatePackageFileName(fileName);
            else fileName = null;
        }
        await Downloads.HttpDownloadStream.CopyAsync(response.Content, target, cancellationToken, transfer);
        return fileName;
    }

    public async Task<ModEntry> InstallModAsync(InstanceProfile profile, string modId, ModRelease release,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentNullException.ThrowIfNull(release);
        ArgumentException.ThrowIfNullOrWhiteSpace(release.Version);
        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        Directory.CreateDirectory(modsPath);
        var modConfigPath = Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), "ModConfig");
        var temporary = Path.Combine(modsPath, $".launchergoupdate-{Guid.NewGuid():N}.zip");
        try
        {
            string fileName;
            await using (var target = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                fileName = await DownloadModPackageAsync(release.DownloadUrl, target, cancellationToken, fileName: release.FileName)
                    ?? throw new InvalidDataException(ServiceMessages.Get("InstanceModInvalidPackageFileName"));
            var downloaded = ReadModFromZip(temporary, [], modConfigPath);
            ValidateDownloadedMod(downloaded, modId.Trim(), release.Version);

            using var guard = await BackgroundHostFiles.AcquireControlAsync(
                Path.Combine(Path.GetDirectoryName(modsPath)!, ".launchergo-mods"), cancellationToken);
            var disabled = await LoadDisabledModSetAsync(profile, cancellationToken);
            var installed = ReadInstalledMods(modsPath, disabled, modConfigPath, cancellationToken)
                .Where(m => m.ModId.Equals(downloaded.ModId, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (installed is [var existing] && ModRelease.SameVersion(existing.Version, downloaded.Version)) return existing;
            if (installed.Length > 0)
                throw new InvalidOperationException(ServiceMessages.Get("InstanceModAlreadyInstalled"));

            var destination = Path.Combine(modsPath, fileName);
            if (File.Exists(destination) || Directory.Exists(destination))
                throw new InvalidOperationException(ServiceMessages.Format("InstanceModAnotherModIsUsingTheTargetName", fileName));
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination);
            return ReadModFromZip(destination, disabled, modConfigPath);
        }
        finally { TryDeletePath(temporary); }
    }

    private static void ValidateDownloadedMod(ModEntry downloaded, string modId, string? expectedVersion)
    {
        if (downloaded.Status.Equals("InvalidMetadata", StringComparison.OrdinalIgnoreCase) ||
            !downloaded.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(downloaded.Version) || downloaded.Version.Equals("unknown", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModTheDownloadedPackageDoesNotMatchThe"));
        if (expectedVersion != null && !ModRelease.SameVersion(downloaded.Version, expectedVersion))
            throw new InvalidDataException(ServiceMessages.Format("InstanceModTheDownloadedModVersionIsTheSelected", downloaded.Version, expectedVersion));
    }

    public Task<ModEntry> ReplaceModFromZipAsync(InstanceProfile profile, ModEntry installedMod, string zipPath,
        string expectedVersion, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedVersion);
        if (!File.Exists(zipPath)) throw new FileNotFoundException(ServiceMessages.Get("InstanceModModZIPFileNotFound"), zipPath);
        if (!Path.GetExtension(zipPath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModSelectAModInZIPFormat"));
        return ReplaceModAsync(profile, installedMod, async target =>
        {
            await using var source = File.OpenRead(zipPath);
            await source.CopyToAsync(target, cancellationToken);
            return null;
        }, expectedVersion, cancellationToken);
    }

    private async Task<ModEntry> ReplaceModAsync(InstanceProfile profile, ModEntry installedMod, Func<Stream, Task<string?>> copyPackage,
        string? expectedVersion, CancellationToken cancellationToken, IProgress<DownloadProgress>? transfer = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(installedMod);
        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        Directory.CreateDirectory(modsPath);
        var modsRoot = EnsureDirectoryPrefix(modsPath);
        var existingPath = Path.GetFullPath(installedMod.FilePath);
        if (!IsWithinDirectory(existingPath, modsRoot) ||
            (!File.Exists(existingPath) && !Directory.Exists(existingPath)))
        {
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModThePreviousModFileIsMissingOr"));
        }

        var modConfigPath = Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), "ModConfig");
        var tempPath = Path.Combine(modsPath, $".launchergoupdate-{Guid.NewGuid():N}.zip");
        var extractedPath = Path.Combine(Path.GetDirectoryName(modsPath)!, $".launchergoupdate-{Guid.NewGuid():N}");
        var backupPath = existingPath + $".launchergobak-{Guid.NewGuid():N}";

        try
        {
            string? fileName;
            await using (var target = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                fileName = await copyPackage(target);
            transfer?.Report(DownloadProgress.Preparing);

            var downloadedMod = ReadModFromZip(tempPath, [], modConfigPath);
            ValidateDownloadedMod(downloadedMod, installedMod.ModId, expectedVersion);

            using var guard = await BackgroundHostFiles.AcquireControlAsync(Path.Combine(Path.GetDirectoryName(modsPath)!, ".launchergo-mods"), cancellationToken);
            var updateDirectory = Directory.Exists(existingPath);
            var disabledSet = await LoadDisabledModSetAsync(profile, cancellationToken);
            var current = ReadMod(existingPath, updateDirectory, disabledSet, modConfigPath);
            if (!current.ModId.Equals(installedMod.ModId, StringComparison.OrdinalIgnoreCase) ||
                !current.Version.Equals(installedMod.Version, StringComparison.Ordinal))
                throw new InvalidOperationException(ServiceMessages.Get("InstanceModChangedBeforeReplace"));
            var destination = existingPath;
            string? extractedModRoot = null;
            if (updateDirectory)
            {
                extractedModRoot = ExtractModDirectory(tempPath, extractedPath, installedMod.ModId);
            }
            else if (fileName != null)
            {
                destination = Path.Combine(modsPath, fileName);
                if (!PathsEqual(existingPath, destination) && (File.Exists(destination) || Directory.Exists(destination)))
                    throw new InvalidOperationException(ServiceMessages.Format("InstanceModAnotherModIsUsingTheTargetName", fileName));
            }

            MoveToBackup(existingPath, backupPath);
            var placed = false;
            try
            {
                if (updateDirectory)
                    Directory.Move(extractedModRoot!, destination);
                else
                    File.Move(tempPath, destination);
                placed = true;
                await WriteEnabledStateAsync(profile, downloadedMod.ModId, downloadedMod.Version,
                    !current.IsDisabled, current.Version, cancellationToken);
            }
            catch
            {
                if (placed) TryDeletePath(destination);
                TryRestoreBackup(backupPath, existingPath);
                throw;
            }

            TryDeletePath(backupPath);
            return new ModEntry
            {
                Name = downloadedMod.Name,
                ModId = downloadedMod.ModId,
                Version = downloadedMod.Version,
                Side = downloadedMod.Side,
                FilePath = destination,
                IconAssetPath = updateDirectory ? ReadModFromDirectory(destination, disabledSet, modConfigPath).IconAssetPath : downloadedMod.IconAssetPath,
                ConfigPath = downloadedMod.ConfigPath,
                Status = downloadedMod.Status,
                IsDisabled = current.IsDisabled,
                Dependencies = downloadedMod.Dependencies,
                DependencyIssues = downloadedMod.DependencyIssues,
                IsDuplicate = downloadedMod.IsDuplicate,
                IsVersionConflict = downloadedMod.IsVersionConflict
            };
        }
        finally
        {
            TryDeletePath(tempPath);
            TryDeletePath(extractedPath);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ModEntry>> ImportModsAsync(
        InstanceProfile profile,
        IReadOnlyCollection<string> sourcePaths,
        CancellationToken cancellationToken = default)
    {
        if (sourcePaths is null || sourcePaths.Count == 0)
            return [];

        var candidates = DiscoverModSources(sourcePaths, cancellationToken);
        if (candidates.Count == 0)
            return [];

        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        Directory.CreateDirectory(modsPath);
        var disabledSet = await LoadDisabledModSetAsync(profile, cancellationToken);
        var modConfigPath = Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), "ModConfig");
        var imported = new List<ModEntry>(candidates.Count);

        foreach (var sourcePath in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var isDirectory = Directory.Exists(sourcePath);
            var sourceMod = isDirectory
                ? ReadModFromDirectory(sourcePath, disabledSet, modConfigPath)
                : ReadModFromZip(sourcePath, disabledSet, modConfigPath);
            if (sourceMod.Status == "InvalidMetadata")
                continue;

            var destination = Path.Combine(modsPath, Path.GetFileName(Path.TrimEndingDirectorySeparator(sourcePath)));
            if (!PathsEqual(sourcePath, destination))
            {
                var stagedPath = Path.Combine(Path.GetDirectoryName(modsPath)!,
                    $".launchergoimport-{Guid.NewGuid():N}" + (isDirectory ? string.Empty : ".zip"));
                try
                {
                    if (isDirectory)
                        CopyDirectory(sourcePath, stagedPath, cancellationToken);
                    else
                        File.Copy(sourcePath, stagedPath);

                    var destinationExists = File.Exists(destination) || Directory.Exists(destination);
                    if (destinationExists)
                    {
                        var existingMod = Directory.Exists(destination)
                            ? ReadModFromDirectory(destination, disabledSet, modConfigPath)
                            : ReadModFromZip(destination, disabledSet, modConfigPath);
                        if (!existingMod.ModId.Equals(sourceMod.ModId, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException(ServiceMessages.Format("InstanceModAnotherModIsUsingTheTargetName", Path.GetFileName(destination)));
                    }

                    var backupPath = destination + $".launchergobak-{Guid.NewGuid():N}";
                    if (destinationExists)
                        MoveToBackup(destination, backupPath);
                    try
                    {
                        if (isDirectory)
                            Directory.Move(stagedPath, destination);
                        else
                            File.Move(stagedPath, destination);
                    }
                    catch
                    {
                        TryRestoreBackup(backupPath, destination);
                        throw;
                    }

                    TryDeletePath(backupPath);
                }
                finally
                {
                    TryDeletePath(stagedPath);
                }
            }

            imported.Add(isDirectory
                ? ReadModFromDirectory(destination, disabledSet, modConfigPath)
                : ReadModFromZip(destination, disabledSet, modConfigPath));
        }

        return imported;
    }

    /// <inheritdoc />
    public Task SetModEnabledAsync(
        InstanceProfile profile,
        string modId,
        string version,
        bool enabled,
        CancellationToken cancellationToken = default) =>
        WriteEnabledStateAsync(profile, modId, version, enabled, null, cancellationToken);

    private async Task WriteEnabledStateAsync(InstanceProfile profile, string modId, string version,
        bool enabled, string? replacedVersion, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(modId))
            throw new InvalidOperationException(ServiceMessages.Get("InstanceModTheModIsMissingAValidModid"));
        var rawJson = await serverConfigService.LoadRawJsonAsync(profile, cancellationToken);
        var root = JsonNode.Parse(rawJson) as JsonObject
                   ?? throw new InvalidOperationException(ServiceMessages.Get("InstanceModInvalidConfigurationFormat"));

        var disabledArray = GetOrCreateDisabledModsArray(root);
        var modVersionKey = $"{modId}@{version}";

        var values = disabledArray
            .Where(static item => item is not null)
            .Select(static item => item!.GetValue<string>())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool expandWildcard = enabled && values.Remove(modId);
        string? replacedKey = replacedVersion == null ? null : $"{modId}@{replacedVersion}";
        if (expandWildcard || replacedKey != null && values.Contains(replacedKey))
        {
            var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
            var installed = ReadInstalledMods(modsPath, [], string.Empty, cancellationToken)
                .Where(m => m.ModId.Equals(modId, StringComparison.OrdinalIgnoreCase))
                .Select(m => $"{modId}@{m.Version}").ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (expandWildcard) values.UnionWith(installed);
            if (replacedKey != null && !installed.Contains(replacedKey)) values.Remove(replacedKey);
        }
        if (enabled) values.Remove(modVersionKey);
        else if (!values.Contains(modId)) values.Add(modVersionKey);

        disabledArray.Clear();
        foreach (var value in values)
            disabledArray.Add(value);

        await serverConfigService.SaveRawJsonAsync(
            profile,
            root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> DeleteModsAsync(
        InstanceProfile profile,
        IReadOnlyCollection<ModEntry> mods,
        CancellationToken cancellationToken = default)
    {
        if (mods.Count == 0) return 0;

        var modsRoot = EnsureDirectoryPrefix(WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath));
        var deleted = 0;
        var deletedModIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deletedVersionKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var mod in mods.Where(static mod => mod is not null))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(mod.FilePath);
            }
            catch
            {
                continue;
            }

            if (!IsWithinDirectory(fullPath, modsRoot))
                continue;

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            else if (Directory.Exists(fullPath))
            {
                Directory.Delete(fullPath, recursive: true);
            }
            else
            {
                continue;
            }

            deleted++;
            deletedModIds.Add(mod.ModId);
            deletedVersionKeys.Add($"{mod.ModId}@{mod.Version}");
        }

        if (deleted > 0)
            await RemoveDeletedModsFromDisabledListAsync(
                profile,
                deletedModIds,
                deletedVersionKeys,
                cancellationToken);

        return deleted;
    }

    private static T? ReadManifest<T>(string path, bool directory, Func<JsonObject, Func<string, string?>, T?> read) where T : class
    {
        // Vintage Story accepts comments and trailing commas in modinfo.json.
        T? Parse(string json, Func<string, string?> findIcon) =>
            JsonNode.Parse(json, documentOptions: ModInfoJsonOptions) is JsonObject node ? read(node, findIcon) : null;
        try
        {
            if (directory)
            {
                string json;
                try { json = File.ReadAllText(Path.Combine(path, "modinfo.json")); }
                catch (FileNotFoundException) { return null; }
                return Parse(json, asset => File.Exists(Path.Combine(path, asset)) ? asset : null);
            }
            using var archive = ZipFile.OpenRead(path);
            var modInfo = archive.Entries.Where(entry => entry.Name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase))
                .MinBy(entry => entry.FullName.Length);
            if (modInfo is null) return null;
            using var stream = modInfo.Open();
            using var reader = new StreamReader(stream);
            var prefix = modInfo.FullName[..^modInfo.Name.Length];
            return Parse(reader.ReadToEnd(), asset => archive.Entries
                .FirstOrDefault(e => e.FullName.Equals(prefix + asset, StringComparison.OrdinalIgnoreCase))?.FullName);
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    private static ModVersionItem? ReadIdentity(JsonObject node)
    {
        var id = ReadMetadataString(GetMetadataProperty(node, "modid"));
        if (string.IsNullOrWhiteSpace(id)) return null;
        var name = ReadMetadataString(GetMetadataProperty(node, "name"));
        var version = ReadMetadataString(GetMetadataProperty(node, "version")) ?? "unknown";
        return new(id, string.IsNullOrWhiteSpace(name) ? id : name.Trim(), version);
    }

    private static ModEntry ReadModFromDirectory(string path, HashSet<string> disabled, string configs) => ReadMod(path, true, disabled, configs);
    private static ModEntry ReadModFromZip(string path, HashSet<string> disabled, string configs) => ReadMod(path, false, disabled, configs);

    private static ModEntry ReadMod(string path, bool directory, HashSet<string> disabled, string configs)
    {
        try
        {
            var entry = ReadManifest(path, directory, (node, findIcon) => BuildEntryFromModInfo(node, path, disabled, configs, findIcon));
            if (entry != null) return entry;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException) { }
        return BuildFallbackEntry(path, "InvalidMetadata", disabled, configs);
    }

    private static ModEntry? BuildEntryFromModInfo(
        JsonObject node,
        string filePath,
        HashSet<string> disabledSet,
        string modConfigPath, Func<string, string?> findIcon)
    {
        var identity = ReadIdentity(node);
        if (identity is null) return null;
        var (modId, name, version) = identity;
        var side = ReadMetadataString(GetMetadataProperty(node, "side"));
        var dependencies = ReadDependencies(GetMetadataProperty(node, "dependencies"));
        var disabled = disabledSet.Contains(modId) || disabledSet.Contains($"{modId}@{version}");

        return new ModEntry
        {
            Name = name,
            MetadataJson = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
            ModId = modId,
            Version = version,
            Side = NormalizeModSide(side),
            FilePath = filePath,
            IconAssetPath = ModIconSource.RelativeAssetPath(ReadMetadataString(GetMetadataProperty(node, "iconpath"))) is { } path ? findIcon(path) : null,
            ConfigPath = ResolveModConfigPath(modConfigPath, modId),
            Status = "OK",
            IsDisabled = disabled,
            Dependencies = dependencies,
            DependencyIssues = []
        };
    }

    private static ModEntry BuildFallbackEntry(
        string filePath,
        string status,
        HashSet<string> disabledSet,
        string modConfigPath)
    {
        var fallbackName = Directory.Exists(filePath)
            ? Path.GetFileName(filePath)
            : Path.GetFileNameWithoutExtension(filePath);
        return new ModEntry
        {
            Name = fallbackName,
            ModId = string.Empty,
            Version = "unknown",
            Side = "Universal",
            FilePath = filePath,
            ConfigPath = ResolveModConfigPath(modConfigPath, fallbackName),
            Status = status,
            IsDisabled = disabledSet.Contains(fallbackName),
            Dependencies = [],
            DependencyIssues = []
        };
    }

    private static IReadOnlyList<ModDependency> ReadDependencies(JsonNode? dependenciesNode)
    {
        var dependencies = new List<ModDependency>();
        switch (dependenciesNode)
        {
            case JsonObject dependencyObject:
                foreach (var pair in dependencyObject)
                {
                    if (string.IsNullOrWhiteSpace(pair.Key)) continue;
                    dependencies.Add(new ModDependency
                    {
                        ModId = pair.Key,
                        Version = ReadMetadataString(pair.Value)
                    });
                }

                break;
            case JsonArray dependenciesArray:
                foreach (var dependencyNode in dependenciesArray)
                {
                    if (dependencyNode is not JsonObject dependencyItem) continue;
                    var modId = ReadMetadataString(GetMetadataProperty(dependencyItem, "modid"));
                    if (string.IsNullOrWhiteSpace(modId)) continue;

                    dependencies.Add(new ModDependency
                    {
                        ModId = modId,
                        Version = ReadMetadataString(GetMetadataProperty(dependencyItem, "version"))
                    });
                }

                break;
        }

        return dependencies;
    }

    private static string NormalizeModSide(string? side) => side?.Trim().ToLowerInvariant() switch
    {
        "client" => "Client",
        "server" => "Server",
        "universal" or "both" => "Universal",
        _ => "Universal"
    };

    private static List<string> DiscoverModSources(
        IEnumerable<string> sourcePaths,
        CancellationToken cancellationToken)
    {
        var candidates = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawPath in sourcePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(rawPath))
                continue;

            string path;
            try
            {
                path = Path.GetFullPath(rawPath.Trim());
            }
            catch
            {
                continue;
            }

            if (File.Exists(path))
            {
                if (Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase) && HasModInfoInZip(path))
                    AddCandidate(path, candidates, seen);
                continue;
            }

            if (Directory.Exists(path) && File.Exists(Path.Combine(path, "modinfo.json")))
                AddCandidate(path, candidates, seen);
        }

        return candidates;
    }

    private static bool HasModInfoInZip(string zipPath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(zipPath);
            return archive.Entries.Any(entry =>
                entry.FullName.TrimEnd('/').EndsWith("modinfo.json", StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return false;
        }
    }

    private static void AddCandidate(string path, List<string> candidates, HashSet<string> seen)
    {
        var fullPath = Path.GetFullPath(path);
        if (seen.Add(fullPath))
            candidates.Add(fullPath);
    }

    private static bool PathsEqual(string left, string right) =>
        string.Equals(
            Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);

    private static JsonNode? GetMetadataProperty(JsonObject node, string propertyName)
    {
        foreach (var property in node)
        {
            if (property.Key.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        return null;
    }

    internal static string ExtractModDirectory(string zipPath, string destinationPath, string expectedModId)
    {
        ZipFile.ExtractToDirectory(zipPath, destinationPath);
        return Directory.EnumerateFiles(destinationPath, "*", SearchOption.AllDirectories)
            .Where(path => Path.GetFileName(path).Equals("modinfo.json", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetDirectoryName)
            .FirstOrDefault(path => path is not null &&
                ReadModFromDirectory(path, [], string.Empty).ModId.Equals(
                    expectedModId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(ServiceMessages.Get("InstanceModTheDownloadedPackageHasNoModDirectory"));
    }

    private static void CopyDirectory(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(destinationPath);
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(sourcePath, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                Directory.CreateDirectory(Path.Combine(destinationPath, Path.GetRelativePath(sourcePath, directory)));
            }

            foreach (var file in Directory.EnumerateFiles(sourcePath, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                File.Copy(file, Path.Combine(destinationPath, Path.GetRelativePath(sourcePath, file)));
            }
        }
        catch
        {
            Directory.Delete(destinationPath, recursive: true);
            throw;
        }
    }

    private static string? ReadMetadataString(JsonNode? value)
    {
        if (value is null)
            return null;

        return value switch
        {
            JsonValue jsonValue when jsonValue.TryGetValue<string>(out var text) => text,
            JsonValue jsonValue when jsonValue.TryGetValue<int>(out var integer) => integer.ToString(System.Globalization.CultureInfo.InvariantCulture),
            JsonValue jsonValue when jsonValue.TryGetValue<long>(out var longValue) => longValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
            JsonValue jsonValue when jsonValue.TryGetValue<double>(out var number) => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            JsonValue jsonValue when jsonValue.TryGetValue<bool>(out var boolean) => boolean ? "true" : "false",
            _ => null
        };
    }

    private static string ResolveModConfigPath(string modConfigPath, string modId)
    {
        if (string.IsNullOrEmpty(modConfigPath)) return "-";
        try
        {
            var fullModConfigPath = Path.GetFullPath(modConfigPath);
            if (!Directory.Exists(fullModConfigPath))
            {
                return fullModConfigPath;
            }

            var candidates = Directory
                .EnumerateFileSystemEntries(fullModConfigPath, "*", SearchOption.TopDirectoryOnly)
                .Where(path => IsModConfigMatch(path, modId))
                .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                .ToList();

            return candidates.Count switch
            {
                0 => fullModConfigPath,
                1 => candidates[0],
                _ => string.Join(" | ", candidates)
            };
        }
        catch
        {
            return modConfigPath;
        }
    }

    private static IReadOnlyList<string> FindConfigFiles(string root, string modId)
    {
        if (string.IsNullOrWhiteSpace(modId) || !Directory.Exists(root)) return [];
        var options = new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };
        var matches = Directory.EnumerateFileSystemEntries(root, "*", options)
            .Where(path => IsModConfigMatch(path, modId)).ToArray();
        options.RecurseSubdirectories = true;
        return matches.SelectMany(path => Directory.Exists(path)
                ? Directory.EnumerateFiles(path, "*", options) : new[] { path })
            .Where(IsConfigurationFile)
            .Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool IsModConfigMatch(string candidatePath, string modId)
    {
        var candidateName = Path.GetFileNameWithoutExtension(candidatePath);
        if (string.IsNullOrWhiteSpace(candidateName)) return false;

        var normalizedCandidate = NormalizeConfigToken(candidateName);
        foreach (var token in EnumerateConfigMatchTokens(modId))
        {
            if (normalizedCandidate.Equals(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (token.Length == 0) continue;
            // A mod can own several files, such as modid-client.json or ModIdSettings.json.
            var firstPart = candidateName.Split(['-', '_', '.', ' '], 2)[0];
            if (NormalizeConfigToken(firstPart).Equals(token, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!normalizedCandidate.StartsWith(token, StringComparison.OrdinalIgnoreCase)) continue;
            var suffix = normalizedCandidate.AsSpan(token.Length);
            int end = suffix.Length;
            while (end > 0 && char.IsAsciiDigit(suffix[end - 1])) end--;
            if (end < suffix.Length && end > 0 && suffix[end - 1] is 'v' or 'V') end--;
            if (suffix[..end].ToString().ToLowerInvariant() is "" or "config" or "settings" or "client" or "server"
                or "clientconfig" or "serverconfig" or "clientsettings" or "serversettings") return true;
        }

        return false;
    }

    private static string NormalizeConfigToken(string value)
    {
        return new string(value
            .Where(static ch => char.IsLetterOrDigit(ch))
            .ToArray());
    }

    private static IEnumerable<string> EnumerateConfigMatchTokens(string modId)
    {
        yield return NormalizeConfigToken(modId);

        if (!ModConfigAliases.TryGetValue(modId, out var aliases))
        {
            yield break;
        }

        foreach (var alias in aliases)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                continue;
            }

            yield return NormalizeConfigToken(alias);
        }
    }

    private async Task<HashSet<string>> LoadDisabledModSetAsync(InstanceProfile profile, CancellationToken cancellationToken)
    {
        try
        {
            var rawJson = await serverConfigService.LoadRawJsonAsync(profile, cancellationToken);
            var root = JsonNode.Parse(rawJson) as JsonObject;
            var disabledArray = root?["WorldConfig"]?["DisabledMods"] as JsonArray;
            if (disabledArray is null) return [];

            return disabledArray
                .Where(static item => item is not null)
                .Select(static item => item!.GetValue<string>())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return [];
        }
    }

    private static JsonArray GetOrCreateDisabledModsArray(JsonObject root)
    {
        if (root["WorldConfig"] is not JsonObject worldConfig)
        {
            worldConfig = new JsonObject();
            root["WorldConfig"] = worldConfig;
        }

        if (worldConfig["DisabledMods"] is JsonArray disabledMods) return disabledMods;

        disabledMods = new JsonArray();
        worldConfig["DisabledMods"] = disabledMods;
        return disabledMods;
    }

    private async Task RemoveDeletedModsFromDisabledListAsync(
        InstanceProfile profile,
        HashSet<string> deletedModIds,
        HashSet<string> deletedVersionKeys,
        CancellationToken cancellationToken)
    {
        if (deletedModIds.Count == 0) return;

        try
        {
            var rawJson = await serverConfigService.LoadRawJsonAsync(profile, cancellationToken);
            var root = JsonNode.Parse(rawJson) as JsonObject
                       ?? throw new InvalidOperationException(ServiceMessages.Get("InstanceModInvalidConfigurationFormat"));

            var disabledArray = GetOrCreateDisabledModsArray(root);
            var originalValues = disabledArray
                .Where(static item => item is not null)
                .Select(static item => item!.GetValue<string>())
                .ToList();

            var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
            foreach (var installed in ReadInstalledMods(modsPath, [], string.Empty, cancellationToken))
            {
                deletedModIds.Remove(installed.ModId);
                deletedVersionKeys.Remove($"{installed.ModId}@{installed.Version}");
            }
            var cleaned = originalValues
                .Where(value =>
                {
                    if (deletedModIds.Contains(value)) return false;
                    return !deletedVersionKeys.Contains(value);
                })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (cleaned.Count == originalValues.Count) return;

            disabledArray.Clear();
            foreach (var value in cleaned)
                disabledArray.Add(value);

            await serverConfigService.SaveRawJsonAsync(
                profile,
                root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }),
                cancellationToken);
        }
        catch
        {
            // 删除模组已完成；配置清理失败时不阻断主流程。
        }
    }

    private static string EnsureDirectoryPrefix(string path)
    {
        var fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return fullPath + Path.DirectorySeparatorChar;
    }

    private static bool IsWithinDirectory(string candidatePath, string directoryPrefix)
    {
        var fullCandidate = Path.GetFullPath(candidatePath);
        return fullCandidate.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase);
    }

    private static void MoveToBackup(string sourcePath, string backupPath)
    {
        if (File.Exists(sourcePath))
        {
            File.Move(sourcePath, backupPath);
            return;
        }

        Directory.Move(sourcePath, backupPath);
    }

    private static void TryRestoreBackup(string backupPath, string destinationPath)
    {
        try
        {
            if (File.Exists(backupPath))
                File.Move(backupPath, destinationPath);
            else if (Directory.Exists(backupPath))
                Directory.Move(backupPath, destinationPath);
        }
        catch
        {
            // Preserve the original update error; a leftover backup is preferable to data loss.
        }
    }

    private static void TryDeletePath(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
            else if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Cleanup is best effort and must not hide the update result.
        }
    }

    private static HttpClient CreateUpdateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LauncherGo/1.0");
        return client;
    }
}

