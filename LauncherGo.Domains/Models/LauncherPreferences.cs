using System.Globalization;
using LauncherGo.Domains.Enums;

using System.Text.Json.Serialization;

namespace LauncherGo.Domains.Models;

public class LauncherPreferences
{
    // The launcher applies the saved language to CurrentUICulture after reading preferences.
    private static readonly string SystemLanguage = string.IsNullOrEmpty(CultureInfo.CurrentUICulture.Name)
        ? "en-US" : CultureInfo.CurrentUICulture.Name;

    public bool IsOnboardingCompleted { get; set; }

    // Older builds also wrote IsOnboardingCompleted=false for configured workspaces.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ResumeSetupAfterReset { get; set; }

    public string Language { get; set; } = SystemLanguage;

    public ThemeMode ThemeMode { get; set; } = ThemeMode.System;
    public AppearanceSettings Appearance { get; set; } = new();

    public string WorkspaceRoot { get; set; } = string.Empty;

    [JsonIgnore]
    public string ServerDirectory { get; set; } = string.Empty;

    [JsonIgnore]
    public string ProfileDirectory { get; set; } = string.Empty;

    [JsonIgnore]
    public string SaveDirectory { get; set; } = string.Empty;

    public string ServerDownloadCatalogUrl { get; set; } = string.Empty;

    public bool EnableChunkedDownloads { get; set; }

    public int DownloadChunkCount { get; set; } = 4;

    public int DownloadThreadCount { get; set; } = 4;

    public GitHubProxyKind GitHubProxy { get; set; } = GitHubProxyKind.Direct;

    public bool AutoCheckUpdates { get; set; } = true;

    public string DefaultLaunchProfileId { get; set; } = string.Empty;

    public string DefaultLaunchSaveFile { get; set; } = string.Empty;

    public List<string> DefaultLaunchProfileIds { get; set; } = [];

    public List<string> QuickCommands { get; set; } = [];

    public List<ConsoleLogFilterRule> ConsoleLogFilters { get; set; } = [];

    public Dictionary<string, ModUpdateCheckCacheEntry> ModUpdateChecks { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string? ModUpdateChecksWorkspaceRoot { get; set; }

    public bool StartWithWindows { get; set; }

    public bool CloseToTrayOnExit { get; set; }

    public bool StartHiddenOnLaunch { get; set; }

    public bool AutoStartServerOnLaunch { get; set; }

    public bool AutoRestartServerAfterCrash { get; set; }

    public string AutoStartServerProfileId { get; set; } = string.Empty;

    public List<string> AutoStartServerProfileIds { get; set; } = [];

    public void SetInstanceAutoStart(string profileId, bool enabled)
    {
        AutoStartServerProfileIds.RemoveAll(id => id.Equals(profileId, StringComparison.OrdinalIgnoreCase));
        if (enabled) AutoStartServerProfileIds.Add(profileId);
        AutoStartServerOnLaunch = AutoStartServerProfileIds.Count > 0 && (AutoStartServerOnLaunch || enabled);
        AutoStartServerProfileId = AutoStartServerProfileIds.FirstOrDefault() ?? "";
    }

    public bool AutoStartFrpOnLaunch { get; set; }

    public bool AutoStartThirdPartyFrpcOnLaunch { get; set; }

    public bool AutoStartEasyTierOnLaunch { get; set; }

    public McpSettings Mcp { get; set; } = new();

    public FrpIntegrationSettings Frp { get; set; } = new();

    public EasyTierIntegrationSettings EasyTier { get; set; } = new();

    public SaveCompressionSettings SaveCompression { get; set; } = new();
}
