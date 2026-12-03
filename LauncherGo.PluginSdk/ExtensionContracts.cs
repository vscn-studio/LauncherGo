using Avalonia.Controls;
using LauncherGo.Abstractions.Services;

namespace LauncherGo.PluginSdk;

public sealed record ExtensionManifest
{
    public int ApiVersion { get; init; } = 1;
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Version { get; init; } = "";
    public string Description { get; init; } = "";
    public string Author { get; init; } = "";
    public string EntryAssembly { get; init; } = "";
    public string? EntryType { get; init; }
    public string? ProjectFile { get; init; }
}

public sealed record LauncherGoExtensionPage(string Id, string Title, string Icon = "Puzzle");

public sealed record ExtensionDescriptor(
    string Id,
    string Name,
    string Version,
    string Description,
    string Author,
    string Source,
    bool Enabled,
    bool IsRunning,
    string? Error);

public sealed record ExtensionPageLink(string ExtensionId, string ExtensionName, LauncherGoExtensionPage Page);

public sealed record ExtensionLogEntry(DateTimeOffset Timestamp, string ExtensionId, string Level, string Message);

public interface ILauncherGoExtension
{
    IReadOnlyList<LauncherGoExtensionPage> GetPages();
    Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
    Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui);
}

public interface ILauncherGoExtensionUi
{
    Button AddPageAction(string icon, string label);
    void OpenDrawer(string title, Control content);
    void OpenDrawer(string title, Control content, Button primaryAction);
    void CloseDrawer();
}

public interface ILauncherGoExtensionApi
{
    string ExtensionId { get; }
    string DataDirectory { get; }
    IServiceProvider Services { get; }
    IInstanceProfileService Instances { get; }
    IInstanceServerConfigService Configurations { get; }
    IServerProcessService Servers { get; }
    IServerAuthService Authentication { get; }
    IServerBridgeService ServerBridge { get; }
    IInstanceHookService Webhooks { get; }
    IMcpService Mcp { get; }
    IFrpService Frp { get; }
    IEasyTierService EasyTier { get; }
    IAutomationService Automation { get; }
    IAutomationSettingsService AutomationSettings { get; }
    IInstanceModService Mods { get; }
    IInstanceSaveService Saves { get; }
    IModUpdateService ModUpdates { get; }
    IServerPackageService ServerPackages { get; }
    IServerTransport ServerTransport { get; }
    T GetService<T>() where T : notnull;
    void Log(string message, string level = "Information");
}

public interface IExtensionManager
{
    string InstallDirectory { get; }
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task ShutdownAsync(CancellationToken cancellationToken = default);
    IReadOnlyList<ExtensionDescriptor> GetInstalled();
    IReadOnlyList<ExtensionPageLink> GetPages();
    Control CreatePage(string extensionId, string pageId, ILauncherGoExtensionUi ui);
    IReadOnlyList<ExtensionLogEntry> GetLogs();
    Task InstallFromGitAsync(string repository, string? branch = null, CancellationToken cancellationToken = default);
    Task InstallFromDirectoryAsync(string directory, CancellationToken cancellationToken = default);
    Task SetEnabledAsync(string extensionId, bool enabled, CancellationToken cancellationToken = default);
    Task RestartAsync(string extensionId, CancellationToken cancellationToken = default);
    Task RemoveAsync(string extensionId, CancellationToken cancellationToken = default);
}
