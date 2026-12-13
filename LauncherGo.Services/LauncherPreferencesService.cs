using System.Text.Json;
using System.Text.Json.Serialization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

public sealed class LauncherPreferencesService : ILauncherPreferencesService
{
    private readonly string _path;
    private readonly string? _workspace;
    internal bool UsesSeparateWorkspacePreferences => _path != LauncherPathHelper.PreferencesFilePath;

    public LauncherPreferencesService() { _path = LauncherPathHelper.PreferencesFilePath; }

    private LauncherPreferencesService(string workspace, string preferencesPath)
    {
        _workspace = Path.GetFullPath(workspace);
        _path = Path.GetFullPath(preferencesPath);
    }

    public static LauncherPreferencesService ForWorkspace(string? workspace)
    {
        var defaults = ReadPreferences(LauncherPathHelper.PreferencesFilePath, migrateLegacy: false);
        if (string.IsNullOrWhiteSpace(workspace)) return new(defaults.WorkspaceRoot, LauncherPathHelper.PreferencesFilePath);
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspace));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var path = root.Equals(Path.TrimEndingDirectorySeparator(defaults.WorkspaceRoot), comparison)
            ? LauncherPathHelper.PreferencesFilePath : Path.Combine(root, ".launchergo-cli", "preferences.json");
        return new(root, path);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public LauncherPreferences Load() => Load(initializeUnconfigured: true);

    public LauncherPreferences LoadForStartup() => Load(initializeUnconfigured: false);

    private LauncherPreferences Load(bool initializeUnconfigured)
    {
        var preferences = ReadPreferences(_path, _workspace);
        if (initializeUnconfigured || preferences.IsOnboardingCompleted)
        {
            try
            {
                PrepareDirectories(preferences);
                WorkspacePathHelper.SetWorkspaceRoot(preferences.WorkspaceRoot);
            }
            catch (Exception ex) when (!initializeUnconfigured && ex is IOException or UnauthorizedAccessException)
            {
                // A disconnected or read-only workspace can be reselected at startup.
                preferences.IsOnboardingCompleted = false;
            }
        }
        return preferences;
    }

    internal static LauncherPreferences ReadPreferences(string path, string? workspace = null, bool migrateLegacy = true)
    {
        LauncherPreferences Defaults() => workspace == null ? LauncherPathHelper.BuildDefaults() :
            Normalize(new LauncherPreferences { WorkspaceRoot = workspace, IsOnboardingCompleted = true });
        if (!File.Exists(path)) return Defaults();

        try
        {
            var rawJson = File.ReadAllText(path);
            if (migrateLegacy && LegacyPreferences.NeedsUpgrade(rawJson))
            {
                ServerConfigFileIO.UpdateTextFile(path, current => LegacyPreferences.Upgrade(path, current));
                rawJson = File.ReadAllText(path);
            }
            var parsed = JsonSerializer.Deserialize<LauncherPreferences>(rawJson, JsonOptions);
            if (parsed is null) return Defaults();
            if (workspace != null) parsed.WorkspaceRoot = workspace;
            // Earlier 3.0 builds saved a configured workspace without setting the onboarding flag.
            if (!parsed.ResumeSetupAfterReset && !string.IsNullOrWhiteSpace(parsed.WorkspaceRoot)) parsed.IsOnboardingCompleted = true;
            return Normalize(parsed);
        }
        catch (JsonException)
        {
            return Defaults();
        }
    }

    public void Save(LauncherPreferences preferences)
    {
        var normalized = Normalize(preferences);
        PrepareDirectories(normalized);
        var json = JsonSerializer.Serialize(normalized, JsonOptions);
        ServerConfigFileIO.UpdateTextFile(_path, current =>
        {
            LegacyPreferences.Upgrade(_path, current);
            return json;
        });
        WorkspacePathHelper.SetWorkspaceRoot(normalized.WorkspaceRoot);
    }

    private static void PrepareDirectories(LauncherPreferences preferences)
    {
        LauncherPathHelper.EnsureBaseDirectories(preferences);
        WorkspacePathHelper.EnsureWorkspace(preferences.WorkspaceRoot);
    }

    private static LauncherPreferences Normalize(LauncherPreferences source)
    {
        var defaults = LauncherPathHelper.BuildDefaults();
        var workspaceRoot = LauncherPathHelper.GetWorkspaceRootOrDefault(source.WorkspaceRoot);
        var serverDirectory = LauncherPathHelper.GetServerDirectory(workspaceRoot);
        var profileDirectory = LauncherPathHelper.GetProfileDirectory(workspaceRoot);
        var saveDirectory = LauncherPathHelper.GetSaveDirectory(workspaceRoot);
        var defaultLaunchProfileIds = NormalizeProfileIds(source.DefaultLaunchProfileIds, source.DefaultLaunchProfileId);
        var autoStartServerProfileIds = NormalizeProfileIds(source.AutoStartServerProfileIds, source.AutoStartServerProfileId);

        return new LauncherPreferences
        {
            IsOnboardingCompleted = source.IsOnboardingCompleted,
            ResumeSetupAfterReset = source.ResumeSetupAfterReset && !source.IsOnboardingCompleted,
            Language = string.IsNullOrWhiteSpace(source.Language)
                ? defaults.Language
                : source.Language.Trim(),
            ThemeMode = Enum.IsDefined(source.ThemeMode) ? source.ThemeMode : ThemeMode.System,
            Appearance = (source.Appearance ?? new AppearanceSettings()).Normalize(),
            WorkspaceRoot = workspaceRoot,
            ServerDirectory = serverDirectory,
            ProfileDirectory = profileDirectory,
            SaveDirectory = saveDirectory,
            ServerDownloadCatalogUrl = NormalizeHttpUrlOrDefault(source.ServerDownloadCatalogUrl, defaults.ServerDownloadCatalogUrl),
            EnableChunkedDownloads = source.EnableChunkedDownloads,
            DownloadChunkCount = Math.Clamp(source.DownloadChunkCount <= 0 ? defaults.DownloadChunkCount : source.DownloadChunkCount, 1, 32),
            DownloadThreadCount = Math.Clamp(source.DownloadThreadCount <= 0 ? defaults.DownloadThreadCount : source.DownloadThreadCount, 1, 32),
            GitHubProxy = Enum.IsDefined(source.GitHubProxy) ? source.GitHubProxy : GitHubProxyKind.Direct,
            AutoCheckUpdates = source.AutoCheckUpdates,
            DefaultLaunchProfileId = string.Join(';', defaultLaunchProfileIds),
            DefaultLaunchProfileIds = defaultLaunchProfileIds,
            DefaultLaunchSaveFile = NormalizeFilePathOrEmpty(source.DefaultLaunchSaveFile),
            QuickCommands = NormalizeQuickCommands(source.QuickCommands),
            ConsoleLogFilters = ConsoleLogFilterRuleRules.NormalizeMany(source.ConsoleLogFilters),
            ModUpdateChecks = NormalizeModUpdateChecks(source.ModUpdateChecks),
            ModUpdateChecksWorkspaceRoot = source.ModUpdateChecks?.Count > 0
                ? source.ModUpdateChecksWorkspaceRoot ?? workspaceRoot : null,
            StartWithWindows = source.StartWithWindows,
            CloseToTrayOnExit = source.CloseToTrayOnExit,
            StartHiddenOnLaunch = source.StartHiddenOnLaunch,
            AutoStartServerOnLaunch = source.AutoStartServerOnLaunch,
            AutoRestartServerAfterCrash = source.AutoRestartServerAfterCrash,
            AutoStartServerProfileId = string.Join(';', autoStartServerProfileIds),
            AutoStartServerProfileIds = autoStartServerProfileIds,
            AutoStartFrpOnLaunch = source.AutoStartFrpOnLaunch,
            AutoStartThirdPartyFrpcOnLaunch = source.AutoStartThirdPartyFrpcOnLaunch,
            AutoStartEasyTierOnLaunch = source.AutoStartEasyTierOnLaunch,
            Mcp = new McpSettings
            {
                Port = source.Mcp?.Port is > 0 and <= 65535 ? source.Mcp.Port : 18765,
                Token = source.Mcp?.Token?.Trim() ?? "",
                StartOnLaunch = source.Mcp?.StartOnLaunch == true,
                AllowManagement = source.Mcp?.AllowManagement == true
            },
            Frp = NormalizeFrp(source.Frp),
            EasyTier = NormalizeEasyTier(source.EasyTier),
            SaveCompression = NormalizeSaveCompression(source.SaveCompression, workspaceRoot)
        };
    }

    private static SaveCompressionSettings NormalizeSaveCompression(
        SaveCompressionSettings? source,
        string workspaceRoot)
    {
        source ??= new SaveCompressionSettings();
        var defaultPath = LauncherPathHelper.GetSaveCompressionDirectory(workspaceRoot);
        var compressionPath = LauncherPathHelper.NormalizeDirectoryOrDefault(source.CompressionPath, defaultPath);

        return new SaveCompressionSettings
        {
            Enabled = source.Enabled,
            CompressionLevel = Math.Clamp(
                source.CompressionLevel <= 0 ? 3 : source.CompressionLevel,
                1,
                22),
            CompressionPath = compressionPath,
            UpdateMode = Enum.IsDefined(source.UpdateMode)
                ? source.UpdateMode
                : SaveCompressionUpdateMode.UpdateAndAdd,
            DeleteSourceFiles = source.DeleteSourceFiles
        };
    }

    private static List<string> NormalizeQuickCommands(IEnumerable<string>? source)
    {
        var commands = new List<string>();
        foreach (var command in source ?? [])
        {
            var normalized = command?.Trim();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                continue;
            }

            commands.Add(normalized);
        }

        return commands;
    }

    private static List<string> NormalizeProfileIds(IEnumerable<string>? values, string? legacyValue = null)
    {
        var result = new List<string>();
        foreach (var id in values ?? [])
        {
            AddProfileId(result, id);
        }

        if (!string.IsNullOrWhiteSpace(legacyValue))
        {
            foreach (var id in legacyValue.Split([';', ',', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                AddProfileId(result, id);
            }
        }

        return result;
    }

    private static void AddProfileId(List<string> result, string? id)
    {
        var normalized = id?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized) ||
            result.Any(existing => existing.Equals(normalized, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        result.Add(normalized);
    }

    private static FrpIntegrationSettings NormalizeFrp(FrpIntegrationSettings? source)
    {
        source ??= new FrpIntegrationSettings();
        var mode = Enum.IsDefined(source.ThirdPartyFrpcLaunchMode)
            ? source.ThirdPartyFrpcLaunchMode
            : ThirdPartyFrpcLaunchMode.ConfigFile;
        var thirdPartyDefault = mode == ThirdPartyFrpcLaunchMode.CommandOnly
            ? FrpIntegrationSettings.DefaultThirdPartyFrpcCommand
            : FrpIntegrationSettings.DefaultThirdPartyFrpcConfigCommand;

        return new FrpIntegrationSettings
        {
            FrpCommand = string.IsNullOrWhiteSpace(source.FrpCommand)
                ? FrpIntegrationSettings.DefaultFrpCommand
                : source.FrpCommand.Trim(),
            ThirdPartyFrpcLaunchMode = mode,
            ThirdPartyFrpcCommand = string.IsNullOrWhiteSpace(source.ThirdPartyFrpcCommand)
                ? thirdPartyDefault
                : source.ThirdPartyFrpcCommand.Trim()
        };
    }

    private static EasyTierIntegrationSettings NormalizeEasyTier(EasyTierIntegrationSettings? source)
    {
        source ??= new EasyTierIntegrationSettings();
        var roomPrefix = source.RoomPrefix?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(roomPrefix) || roomPrefix.Contains('-'))
        {
            roomPrefix = EasyTierIntegrationSettings.DefaultRoomPrefix;
        }

        var networkName = source.NetworkName?.Trim() ?? string.Empty;
        var networkSecret = source.NetworkSecret?.Trim() ?? string.Empty;

        var hostName = source.Hostname?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(hostName))
        {
            hostName = "LauncherGo-vs-server";
        }

        var ipv4Address = source.Ipv4Address?.Trim() ?? string.Empty;
        if (!System.Net.IPAddress.TryParse(ipv4Address, out var parsedAddress) ||
            parsedAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            ipv4Address = EasyTierIntegrationSettings.DefaultIpv4Address;
        }

        return new EasyTierIntegrationSettings
        {
            RoomPrefix = roomPrefix,
            PeerNodesText = NormalizeEasyTierPeerNodes(source.PeerNodesText),
            NetworkName = networkName,
            NetworkSecret = networkSecret,
            GamePort = Math.Clamp(
                source.GamePort <= 0 ? EasyTierIntegrationSettings.DefaultGamePort : source.GamePort,
                1,
                ushort.MaxValue),
            EnableUdp = source.EnableUdp,
            LatencyFirst = source.LatencyFirst,
            Compression = source.Compression,
            EnableKcpProxy = source.EnableKcpProxy,
            Hostname = hostName,
            Ipv4Address = ipv4Address
        };
    }

    private static string NormalizeEasyTierPeerNodes(string? value)
    {
        var entries = (value ?? string.Empty)
            .Split(['\r', '\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return entries.Count == 0 ? string.Empty : string.Join(Environment.NewLine, entries);
    }

    private static Dictionary<string, ModUpdateCheckCacheEntry> NormalizeModUpdateChecks(
        IDictionary<string, ModUpdateCheckCacheEntry>? source)
    {
        var result = new Dictionary<string, ModUpdateCheckCacheEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in source ?? new Dictionary<string, ModUpdateCheckCacheEntry>())
        {
            var key = pair.Key?.Trim() ?? string.Empty;
            var entry = pair.Value;
            if (string.IsNullOrWhiteSpace(key) ||
                entry is null ||
                string.IsNullOrWhiteSpace(entry.ProfileId) ||
                string.IsNullOrWhiteSpace(entry.ModId) ||
                string.IsNullOrWhiteSpace(entry.CurrentVersion) ||
                string.IsNullOrWhiteSpace(entry.Status))
            {
                continue;
            }

            result[key] = new ModUpdateCheckCacheEntry
            {
                ProfileId = entry.ProfileId.Trim(),
                ModId = entry.ModId.Trim(),
                CurrentVersion = entry.CurrentVersion.Trim(),
                Status = entry.Status.Trim(),
                Result = entry.Result,
                HasReleaseDetails = entry.HasReleaseDetails,
                Error = entry.Error,
                CheckedAtUtc = entry.CheckedAtUtc
            };
        }

        return result;
    }

    private static string NormalizeFilePathOrEmpty(string? path)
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

    private static string NormalizeHttpUrlOrDefault(string? value, string defaultValue)
    {
        var raw = string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
        return Uri.TryCreate(raw, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
               !string.IsNullOrWhiteSpace(uri.Host)
            ? uri.ToString()
            : defaultValue;
    }
}
