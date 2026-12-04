using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

public sealed class InstanceProfileService(
    ILauncherPreferencesService preferencesService,
    IServerBridgeService? serverBridgeService = null) : IInstanceProfileService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly object _gate = new();

    public IReadOnlyList<string> GetInstalledVersions()
    {
        var preferences = LoadPreferences();
        var versions = LauncherWorkspacePathHelper.InstalledVanillaDirectories(preferences.ServerDirectory)
            .Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(preferences.ServerDirectory))
        {
            foreach (var packagePath in EnumerateServerPackages(preferences.ServerDirectory))
            {
                var version = LauncherWorkspacePathHelper.TryExtractVersionFromPackageName(Path.GetFileName(packagePath));
                if (!string.IsNullOrWhiteSpace(version))
                {
                    versions.Add(version);
                }
            }
        }

        return versions
            .OrderByDescending(version => version, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<InstanceProfile> GetProfiles()
    {
        var preferences = LoadPreferences();
        lock (_gate)
        {
            var index = ReadIndex(preferences);
            var changed = false;
            foreach (var profile in index.Profiles)
            {
                changed |= NormalizeProfile(preferences, profile);
            }

            if (changed)
            {
                WriteIndex(preferences, index);
            }

            return index.Profiles
                .OrderByDescending(profile => profile.LastUpdatedUtc)
                .Select(Clone)
                .ToList();
        }
    }

    public InstanceProfile? GetProfileById(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            return null;
        }

        return GetProfiles()
            .FirstOrDefault(profile => profile.Id.Equals(profileId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public InstanceProfile CreateProfile(string profileName, string version)
    {
        return CreateProfile(profileName, version, string.Empty);
    }

    public InstanceProfile CreateProfile(string profileName, string version, string directoryPath)
        => CreateProfile(profileName, version, directoryPath, ServerEngine.Vanilla, "");

    public InstanceProfile CreateProfile(string profileName, string version, string directoryPath, ServerEngine engine, string build)
    {
        if (string.IsNullOrWhiteSpace(profileName))
        {
            throw new InvalidOperationException("档案名称不能为空。");
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidOperationException("请先选择服务端版本。");
        }

        var preferences = LoadPreferences();
        var selectedVersion = version.Trim();
        var requestedDirectory = string.IsNullOrWhiteSpace(directoryPath)
            ? null
            : Path.GetFullPath(directoryPath.Trim());

        lock (_gate)
        {
            var installPath = engine == ServerEngine.Stratum
                ? StratumInstallation.Resolve(preferences.ServerDirectory, selectedVersion, build)
                : EnsureVersionInstalled(selectedVersion);
            var profileId = Guid.NewGuid().ToString("N");
            var profileDirectory = requestedDirectory ?? LauncherWorkspacePathHelper.ProfileDataPath(preferences, profileId);
            var existingProfiles = ReadIndex(preferences).Profiles;
            if (existingProfiles.Any(existing => LauncherWorkspacePathHelper.NormalizePath(existing.DirectoryPath)
                    .Equals(LauncherWorkspacePathHelper.NormalizePath(profileDirectory), StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("该实例目录已被其他实例使用。");
            }

            if (Directory.Exists(profileDirectory) && Directory.EnumerateFileSystemEntries(profileDirectory).Any())
            {
                throw new InvalidOperationException("实例目录必须为空，或尚未创建。");
            }

            var profile = new InstanceProfile
            {
                Id = profileId,
                Name = profileName.Trim(),
                Version = selectedVersion,
                Engine = engine,
                StratumBuild = engine == ServerEngine.Stratum ? build : "",
                DirectoryPath = profileDirectory,
                SaveDirectory = Path.Combine(profileDirectory, "Saves"),
                ActiveSaveFile = Path.Combine(profileDirectory, "Saves", "default.vcdbs"),
                CreatedAtUtc = DateTimeOffset.UtcNow,
                LastUpdatedUtc = DateTimeOffset.UtcNow
            };

            PrepareNewProfile(installPath, profile, () =>
            {
                var index = ReadIndex(preferences);
                index.Profiles.Add(profile);
                WriteIndex(preferences, index);
            });

            return Clone(profile);
        }
    }

    private void PrepareNewProfile(string installPath, InstanceProfile profile, Action register)
    {
        var staged = Clone(profile);
        staged.DirectoryPath = Path.Combine(Path.GetFullPath(profile.DirectoryPath), ".launchergo-create-" + Guid.NewGuid().ToString("N"));
        staged.SaveDirectory = Path.Combine(staged.DirectoryPath, "Saves");
        Directory.CreateDirectory(staged.SaveDirectory);
        Directory.CreateDirectory(Path.Combine(staged.DirectoryPath, "Mods"));
        Directory.CreateDirectory(Path.Combine(staged.DirectoryPath, "Logs"));
        var published = new Stack<(string Source, string Destination, bool IsDirectory)>();
        try
        {
            ServerConfigBootstrapper.EnsureGenerated(installPath, staged);
            (serverBridgeService ?? new ServerBridgeService(new InstanceServerConfigService()))
                .EnsureServerBridgeModDeployedAsync(staged).GetAwaiter().GetResult();
            ServerConfigFileIO.UpdateTextFile(LauncherWorkspacePathHelper.ProfileConfigPath(staged), json =>
            {
                var config = JsonNode.Parse(json)!.AsObject();
                var paths = config["ModPaths"] as JsonArray ?? [];
                var stagedMods = Path.Combine(staged.DirectoryPath, "Mods");
                for (var i = 0; i < paths.Count; i++)
                    if (string.Equals(paths[i]?.GetValue<string>(), stagedMods, StringComparison.OrdinalIgnoreCase))
                        paths[i] = Path.Combine(profile.DirectoryPath, "Mods");
                return config.ToJsonString(JsonOptions);
            });
            foreach (var source in Directory.GetFileSystemEntries(staged.DirectoryPath))
            {
                var destination = Path.Combine(profile.DirectoryPath, Path.GetFileName(source));
                var isDirectory = Directory.Exists(source);
                if (isDirectory) Directory.Move(source, destination); else File.Move(source, destination);
                published.Push((source, destination, isDirectory));
            }
            register();
        }
        catch
        {
            while (published.TryPop(out var item))
                if (item.IsDirectory) Directory.Move(item.Destination, item.Source); else File.Move(item.Destination, item.Source);
            throw;
        }
        finally
        {
            if (LauncherWorkspacePathHelper.IsSameOrChildPath(staged.DirectoryPath, profile.DirectoryPath))
                Directory.Delete(staged.DirectoryPath, true);
        }
    }

    public InstanceProfile ImportProfile(string directoryPath) =>
        ImportProfile(directoryPath, ServerEngine.Vanilla, "", "");

    public InstanceProfile ImportProfile(string directoryPath, ServerEngine engine, string version, string build)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new InvalidOperationException("请选择档案目录。");
        }

        var fullPath = Path.GetFullPath(directoryPath.Trim());
        if (!Directory.Exists(fullPath))
        {
            throw new InvalidOperationException($"档案目录不存在：{fullPath}");
        }

        if (!File.Exists(Path.Combine(fullPath, "serverconfig.json")))
        {
            throw new InvalidOperationException("所选目录不是有效服务端档案目录，缺少 serverconfig.json。");
        }

        var preferences = LoadPreferences();
        lock (_gate)
        {
            var index = ReadIndex(preferences);
            var existing = index.Profiles.FirstOrDefault(profile =>
                LauncherWorkspacePathHelper.NormalizePath(profile.DirectoryPath)
                    .Equals(LauncherWorkspacePathHelper.NormalizePath(fullPath), StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                return Clone(existing);
            }

            var profileId = Guid.NewGuid().ToString("N");
            if (engine == ServerEngine.Stratum) StratumInstallation.Resolve(preferences.ServerDirectory, version, build);
            else if (string.IsNullOrWhiteSpace(version)) version = GetInstalledVersions().FirstOrDefault() ?? string.Empty;
            var saveDirectory = Path.Combine(fullPath, "Saves");
            var activeSaveFile = ResolveImportedActiveSaveFile(fullPath, saveDirectory);
            var profile = new InstanceProfile
            {
                Id = profileId,
                Name = Path.GetFileName(fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                Version = version,
                Engine = engine,
                StratumBuild = engine == ServerEngine.Stratum ? build : "",
                DirectoryPath = fullPath,
                SaveDirectory = Path.GetDirectoryName(activeSaveFile) ?? saveDirectory,
                ActiveSaveFile = activeSaveFile,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                LastUpdatedUtc = DateTimeOffset.UtcNow
            };

            Directory.CreateDirectory(profile.SaveDirectory);
            ServerConfigBootstrapper.ApplySaveLocation(Path.Combine(profile.DirectoryPath, "serverconfig.json"), profile.ActiveSaveFile);

            index.Profiles.Add(profile);
            WriteIndex(preferences, index);
            return Clone(profile);
        }
    }

    internal void RemoveStratumBuild(string build, CancellationToken token)
    {
        var preferences = LoadPreferences();
        lock (_gate)
        {
            var path = StratumInstallation.BuildPath(preferences.ServerDirectory, build);
            using var lease = CacheDirectoryLease.EnterRoot(Path.GetDirectoryName(path)!, wait: true, token);
            var profile = ReadIndex(preferences).Profiles.FirstOrDefault(p =>
                p.Engine == ServerEngine.Stratum && p.StratumBuild == build ||
                LauncherWorkspacePathHelper.IsSameOrChildPath(p.DirectoryPath, path) ||
                LauncherWorkspacePathHelper.IsSameOrChildPath(p.SaveDirectory, path));
            if (profile != null) throw new InvalidOperationException($"实例正在使用此构建 / Build in use: {profile.Name}");
            if (!Directory.Exists(path)) return;
            StratumInstallation.Resolve(preferences.ServerDirectory, StratumInstallation.BaseVersion(build), build);
            Directory.Delete(path, true);
        }
    }

    internal InstanceProfile SetEngine(string id, ServerEngine engine, string version, string build, bool hideBanner,
        string? name = null, bool running = false)
    {
        var preferences = LoadPreferences();
        lock (_gate)
        {
            var index = ReadIndex(preferences);
            var profile = index.Profiles.Single(p => p.Id == id);
            if (name != null) ArgumentException.ThrowIfNullOrWhiteSpace(name);
            bool changeBuild = profile.Engine != engine || profile.Version != version || profile.StratumBuild != build;
            if (running && (changeBuild || profile.HideStratumBanner != hideBanner))
                throw new InvalidOperationException("请先停止实例再更改服务端。 / Stop this instance before changing the server engine.");
            if (changeBuild)
            {
                if (profile.Engine != engine && profile.Version.Length > 0 && profile.Version != version)
                    throw new InvalidOperationException("切换服务端类型时请选择相同的游戏基础版本。 / Switch engines on the same base game version.");
                if (engine == ServerEngine.Stratum) StratumInstallation.Resolve(preferences.ServerDirectory, version, build);
                else EnsureVersionInstalled(version);
            }
            if (profile.Engine != engine) StratumConfiguration.TransferRoles(profile.DirectoryPath, engine);
            if (name != null) profile.Name = name.Trim();
            profile.Version = version;
            profile.Engine = engine;
            profile.StratumBuild = engine == ServerEngine.Stratum ? build : "";
            profile.HideStratumBanner = engine == ServerEngine.Stratum && hideBanner;
            profile.LastUpdatedUtc = DateTimeOffset.UtcNow;
            WriteIndex(preferences, index);
            return Clone(profile);
        }
    }

    public void UpdateProfile(InstanceProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.Id))
        {
            throw new InvalidOperationException("档案 ID 不能为空。");
        }

        var preferences = LoadPreferences();
        lock (_gate)
        {
            var index = ReadIndex(preferences);
            var existing = index.Profiles.FirstOrDefault(item =>
                item.Id.Equals(profile.Id, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                throw new InvalidOperationException("未找到要更新的档案。");
            }

            existing.Name = string.IsNullOrWhiteSpace(profile.Name) ? existing.Name : profile.Name.Trim();
            if (existing.Engine == ServerEngine.Stratum && existing.Version != profile.Version)
                throw new InvalidOperationException("Stratum 构建与基础版本必须一起切换。 / Change the Stratum build and base version together.");
            existing.Version = profile.Version;
            existing.DirectoryPath = profile.DirectoryPath;
            existing.SaveDirectory = profile.SaveDirectory;
            existing.ActiveSaveFile = profile.ActiveSaveFile;
            existing.LastUpdatedUtc = profile.LastUpdatedUtc == default ? DateTimeOffset.UtcNow : profile.LastUpdatedUtc;
            NormalizeProfile(preferences, existing);
            WriteIndex(preferences, index);
        }
    }

    public int DeleteProfiles(IReadOnlyCollection<string> profileIds, bool deleteData)
    {
        if (profileIds.Count == 0)
        {
            return 0;
        }

        var idSet = profileIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (idSet.Count == 0)
        {
            return 0;
        }

        var preferences = LoadPreferences();
        List<InstanceProfile> deleting;
        lock (_gate)
        {
            var index = ReadIndex(preferences);
            deleting = index.Profiles
                .Where(profile => idSet.Contains(profile.Id))
                .Select(Clone)
                .ToList();
            if (deleting.Count == 0)
            {
                return 0;
            }

            index.Profiles = index.Profiles
                .Where(profile => !idSet.Contains(profile.Id))
                .ToList();
            WriteIndex(preferences, index);
        }

        if (deleteData)
        {
            foreach (var profile in deleting)
            {
                TryDeleteOwnedDirectory(profile.DirectoryPath, preferences.ProfileDirectory);
                TryDeleteOwnedDirectory(profile.SaveDirectory, preferences.SaveDirectory);
            }
        }

        return deleting.Count;
    }

    public string GetDefaultSaveFilePath(string profileId)
    {
        var preferences = LoadPreferences();
        var profile = GetProfileById(profileId);
        if (profile is not null)
        {
            return Path.Combine(ResolveProfileSaveDirectory(preferences, profile), "default.vcdbs");
        }

        return LauncherWorkspacePathHelper.ProfileDefaultSaveFile(preferences, profileId);
    }

    public string EnsureVersionInstalled(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidOperationException("服务端版本不能为空。");
        }

        var preferences = LoadPreferences();
        var selectedVersion = version.Trim();
        var installPath = LauncherWorkspacePathHelper.ServerInstallPath(preferences, selectedVersion);
        var isInstalled = File.Exists(LauncherWorkspacePathHelper.ResolveServerExecutablePath(installPath));
        if (isInstalled)
        {
            return installPath;
        }

        var packagePath = FindPackagePath(preferences, selectedVersion);
        if (string.IsNullOrWhiteSpace(packagePath))
        {
            throw new InvalidOperationException($"未找到版本 {selectedVersion} 的官方服务端压缩包，请先下载或导入。");
        }

        var tempRoot = Path.Combine(
            LauncherWorkspacePathHelper.TempRoot(preferences),
            $"install-{LauncherWorkspacePathHelper.SanitizeFileName(selectedVersion)}-{Guid.NewGuid():N}");
        var extractRoot = Path.Combine(tempRoot, "extract");
        Directory.CreateDirectory(extractRoot);

        try
        {
            if (packagePath.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase))
            {
                using var archive = File.OpenRead(packagePath);
                using var gzip = new GZipStream(archive, CompressionMode.Decompress);
                TarFile.ExtractToDirectory(gzip, extractRoot, overwriteFiles: false);
            }
            else ZipFile.ExtractToDirectory(packagePath, extractRoot);
            var extractedExe = Directory
                .EnumerateFiles(extractRoot, LauncherWorkspacePathHelper.ServerEntryFileName, SearchOption.AllDirectories)
                .FirstOrDefault();
            if (string.IsNullOrWhiteSpace(extractedExe))
            {
                throw new InvalidOperationException($"压缩包内未找到 {LauncherWorkspacePathHelper.ServerEntryFileName}。");
            }

            var extractedServerDirectory = Path.GetDirectoryName(extractedExe)
                ?? throw new InvalidOperationException("无法识别服务端目录。");

            Directory.CreateDirectory(Path.GetDirectoryName(installPath)!);
            using var installationLock = CacheDirectoryLease.EnterRoot(installPath, wait: true);
            if (File.Exists(LauncherWorkspacePathHelper.ResolveServerExecutablePath(installPath))) return installPath;
            if (Directory.Exists(installPath))
            {
                SafeDeleteDirectory(installPath, LauncherWorkspacePathHelper.InstalledServerRoot(preferences));
            }

            Directory.Move(extractedServerDirectory, installPath);
            return installPath;
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private LauncherPreferences LoadPreferences()
    {
        var preferences = preferencesService.Load();
        LauncherWorkspacePathHelper.EnsureWorkspace(preferences);
        return preferences;
    }

    private static IEnumerable<string> EnumerateServerPackages(string directory) =>
        Directory.EnumerateFiles(directory, "vs_server_*").Where(path => LauncherWorkspacePathHelper.IsCurrentPlatformPackage(Path.GetFileName(path)));

    private static string? FindPackagePath(LauncherPreferences preferences, string version)
    {
        if (!Directory.Exists(preferences.ServerDirectory))
        {
            return null;
        }

        return EnumerateServerPackages(preferences.ServerDirectory)
            .Select(path => new
            {
                Path = path,
                Version = LauncherWorkspacePathHelper.TryExtractVersionFromPackageName(Path.GetFileName(path)),
                LastWrite = File.GetLastWriteTimeUtc(path)
            })
            .Where(item => item.Version?.Equals(version, StringComparison.OrdinalIgnoreCase) == true)
            .OrderByDescending(item => item.LastWrite)
            .Select(item => item.Path)
            .FirstOrDefault();
    }

    private static InstanceProfileIndex ReadIndex(LauncherPreferences preferences)
    {
        var path = LauncherWorkspacePathHelper.ProfilesIndexPath(preferences);
        if (!File.Exists(path))
        {
            return new InstanceProfileIndex();
        }

        try
        {
            return JsonSerializer.Deserialize<InstanceProfileIndex>(File.ReadAllText(path), JsonOptions)
                   ?? new InstanceProfileIndex();
        }
        catch
        {
            return new InstanceProfileIndex();
        }
    }

    private static void WriteIndex(LauncherPreferences preferences, InstanceProfileIndex index)
    {
        var path = LauncherWorkspacePathHelper.ProfilesIndexPath(preferences);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        ServerConfigFileIO.WriteAllTextAtomic(path, JsonSerializer.Serialize(index, JsonOptions));
    }

    private static bool NormalizeProfile(LauncherPreferences preferences, InstanceProfile profile)
    {
        var changed = false;
        if (string.IsNullOrWhiteSpace(profile.Id))
        {
            profile.Id = Guid.NewGuid().ToString("N");
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(profile.DirectoryPath))
        {
            profile.DirectoryPath = LauncherWorkspacePathHelper.ProfileDataPath(preferences, profile.Id);
            changed = true;
        }

        var preferredSaveDirectory = ResolveProfileSaveDirectory(preferences, profile);
        var saveDirectory = TryGetFullPath(profile.SaveDirectory);
        var activeSaveFile = TryGetFullPath(profile.ActiveSaveFile);
        var profileDirectory = TryGetFullPath(profile.DirectoryPath);

        if (!string.IsNullOrWhiteSpace(activeSaveFile) &&
            !string.IsNullOrWhiteSpace(profileDirectory) &&
            LauncherWorkspacePathHelper.IsSameOrChildPath(activeSaveFile, profileDirectory))
        {
            var activeSaveDirectory = Path.GetDirectoryName(activeSaveFile);
            if (!string.IsNullOrWhiteSpace(activeSaveDirectory) &&
                !LauncherWorkspacePathHelper.NormalizePath(activeSaveDirectory)
                    .Equals(LauncherWorkspacePathHelper.NormalizePath(profile.SaveDirectory), StringComparison.OrdinalIgnoreCase))
            {
                profile.SaveDirectory = activeSaveDirectory;
                changed = true;
            }

            if (!activeSaveFile.Equals(profile.ActiveSaveFile, StringComparison.OrdinalIgnoreCase))
            {
                profile.ActiveSaveFile = activeSaveFile;
                changed = true;
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(saveDirectory) ||
                !LauncherWorkspacePathHelper.IsSameOrChildPath(saveDirectory, profile.DirectoryPath))
            {
                profile.SaveDirectory = preferredSaveDirectory;
                saveDirectory = preferredSaveDirectory;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(activeSaveFile) ||
                !LauncherWorkspacePathHelper.IsSameOrChildPath(activeSaveFile, profile.DirectoryPath))
            {
                var migratedSaveFile = TryCopySaveIntoDirectory(activeSaveFile, profile.SaveDirectory);
                profile.ActiveSaveFile = migratedSaveFile
                                         ?? Path.Combine(
                                             profile.SaveDirectory,
                                             ResolveSaveFileName(activeSaveFile));
                changed = true;
            }
        }

        if (string.IsNullOrWhiteSpace(profile.SaveDirectory))
        {
            profile.SaveDirectory = preferredSaveDirectory;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(profile.ActiveSaveFile))
        {
            profile.ActiveSaveFile = Path.Combine(profile.SaveDirectory, "default.vcdbs");
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            profile.Name = $"Profile-{profile.Id[..Math.Min(6, profile.Id.Length)]}";
            changed = true;
        }

        return changed;
    }

    private static string ResolveProfileSaveDirectory(LauncherPreferences preferences, InstanceProfile profile)
    {
        return string.IsNullOrWhiteSpace(profile.DirectoryPath)
            ? LauncherWorkspacePathHelper.ProfileSaveDirectory(preferences, profile.Id)
            : Path.Combine(profile.DirectoryPath, "Saves");
    }

    private static string ResolveImportedActiveSaveFile(string profileDirectoryPath, string defaultSaveDirectory)
    {
        var defaultSaveFile = Path.Combine(defaultSaveDirectory, "default.vcdbs");
        var configuredSaveFile = TryReadConfiguredSaveFile(profileDirectoryPath);
        if (string.IsNullOrWhiteSpace(configuredSaveFile))
        {
            return defaultSaveFile;
        }

        var fullSaveFile = TryGetFullPath(
            Path.IsPathRooted(configuredSaveFile)
                ? configuredSaveFile
                : Path.Combine(profileDirectoryPath, configuredSaveFile));
        if (string.IsNullOrWhiteSpace(fullSaveFile))
        {
            return defaultSaveFile;
        }

        if (LauncherWorkspacePathHelper.IsSameOrChildPath(fullSaveFile, profileDirectoryPath))
        {
            return fullSaveFile;
        }

        return TryCopySaveIntoDirectory(fullSaveFile, defaultSaveDirectory)
               ?? Path.Combine(defaultSaveDirectory, ResolveSaveFileName(fullSaveFile));
    }

    private static string? TryReadConfiguredSaveFile(string profileDirectoryPath)
    {
        var configPath = Path.Combine(profileDirectoryPath, "serverconfig.json");
        if (!File.Exists(configPath))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(configPath));
            return document.RootElement.TryGetProperty("WorldConfig", out var worldConfig) &&
                   worldConfig.TryGetProperty("SaveFileLocation", out var saveFileLocation) &&
                   saveFileLocation.ValueKind == JsonValueKind.String
                ? saveFileLocation.GetString()
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? TryCopySaveIntoDirectory(string? sourceSaveFile, string targetDirectory)
    {
        if (string.IsNullOrWhiteSpace(sourceSaveFile) ||
            !sourceSaveFile.EndsWith(".vcdbs", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(sourceSaveFile))
        {
            return null;
        }

        var fileName = Path.GetFileName(sourceSaveFile);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = "default.vcdbs";
        }

        var targetSaveFile = Path.Combine(targetDirectory, fileName);
        try
        {
            Directory.CreateDirectory(targetDirectory);
            if (!File.Exists(targetSaveFile))
            {
                File.Copy(sourceSaveFile, targetSaveFile, overwrite: false);
            }

            return targetSaveFile;
        }
        catch
        {
            return null;
        }
    }

    private static string ResolveSaveFileName(string? saveFilePath)
    {
        var fileName = string.IsNullOrWhiteSpace(saveFilePath) ? string.Empty : Path.GetFileName(saveFilePath);
        return string.IsNullOrWhiteSpace(fileName) ? "default.vcdbs" : fileName;
    }

    private static string TryGetFullPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFullPath(path.Trim());
        }
        catch
        {
            return string.Empty;
        }
    }

    private static InstanceProfile Clone(InstanceProfile profile)
    {
        return new InstanceProfile
        {
            Id = profile.Id,
            Name = profile.Name,
            Version = profile.Version,
            Engine = profile.Engine,
            StratumBuild = profile.StratumBuild,
            HideStratumBanner = profile.HideStratumBanner,
            DirectoryPath = profile.DirectoryPath,
            SaveDirectory = profile.SaveDirectory,
            ActiveSaveFile = profile.ActiveSaveFile,
            CreatedAtUtc = profile.CreatedAtUtc,
            LastUpdatedUtc = profile.LastUpdatedUtc
        };
    }

    private static void TryDeleteOwnedDirectory(string directoryPath, string rootPath)
    {
        if (!LauncherWorkspacePathHelper.IsSameOrChildPath(directoryPath, rootPath))
        {
            return;
        }

        if (Directory.Exists(directoryPath))
        {
            Directory.Delete(directoryPath, recursive: true);
        }
    }

    private static void SafeDeleteDirectory(string directoryPath, string rootPath)
    {
        if (!LauncherWorkspacePathHelper.IsSameOrChildPath(directoryPath, rootPath))
        {
            throw new InvalidOperationException($"拒绝删除工作区外目录：{directoryPath}");
        }

        Directory.Delete(directoryPath, recursive: true);
    }
}
