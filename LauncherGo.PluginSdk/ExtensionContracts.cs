using Avalonia.Controls;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.PluginSdk;

public sealed record ExtensionManifest
{
    public int ApiVersion { get; init; } = 1;
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Version { get; init; } = "";
    public string Description { get; init; } = "";
    public string Author { get; init; } = "";
    public string? Icon { get; init; }
    public string EntryAssembly { get; init; } = "";
    public string? EntryType { get; init; }
    public string? ProjectFile { get; init; }
}

public sealed record LauncherGoExtensionPage(string Id, string Title, string Icon = "Puzzle")
{
    public string? ChineseTitle { get; init; }
}

public sealed record ExtensionDescriptor(
    string Id,
    string Name,
    string Version,
    string Description,
    string Author,
    string Source,
    bool Enabled,
    bool IsRunning,
    string? Error)
{
    public Uri? Icon { get; init; }
}

public sealed record ExtensionCatalogEntry
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Version { get; init; }
    public string Author { get; init; } = "";
    public string Description { get; init; } = "";
    public string Repository { get; init; } = "";
    public string Branch { get; init; } = "";
    public string Directory { get; init; } = "";
    public Uri? Icon { get; init; }
}

public sealed record ExtensionPageLink(string ExtensionId, string ExtensionName, LauncherGoExtensionPage Page);

public sealed record ExtensionCatalogResult(IReadOnlyList<ExtensionCatalogEntry> Entries, bool IsPartial);

public sealed record ExtensionCatalogFile(string Path, string Text);
public sealed record ExtensionCatalogDocuments(IReadOnlyList<ExtensionCatalogFile> Files, bool IsPartial = false);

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
    Button AddPageAction(string icon, string label, Func<Task> action);
    void OpenDrawer(string title, Control content);
    void OpenDrawer(string title, Control content, Button primaryAction);
    void CloseDrawer();
    Button IconButton(string icon, string label, Func<Task> action);
    Button MenuButton(string label, params (string Icon, string Label, Func<Task> Run)[] actions);
    Control Table((string Title, double Width)[] columns, IEnumerable<object?[]> rows, int fillColumn, string emptyMessage);
    Task<bool> ConfirmAsync(string title, string message, string accept, bool destructive = false);
    Task<string?> PickPathAsync(string title, bool directory = false);
    Control LogView();
}

public interface ILauncherGoExtensionApi
{
    string ExtensionId { get; }
    string DataDirectory { get; }
    string GetProfileDataDirectory(InstanceProfile profile);
    IReadOnlyList<ServerBridgeEvent> GetBridgeEvents(string profileId);
    bool CanRelayText(string sender, string text);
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
    Task ResumeAfterRestartAsync(IReadOnlyDictionary<string, string[]> connections, CancellationToken cancellationToken = default) =>
        InitializeAsync(cancellationToken);
    async Task PrepareForRestartAsync(Func<Dictionary<string, string[]>, Task> saveState, CancellationToken cancellationToken = default)
    {
        await saveState(new()).ConfigureAwait(false);
        await ShutdownAsync(cancellationToken).ConfigureAwait(false);
    }
    IReadOnlyList<ExtensionDescriptor> GetInstalled();
    IReadOnlyList<ExtensionCatalogEntry> GetBundledCatalog();
    Task<ExtensionCatalogResult> GetOnlineCatalogAsync(CancellationToken cancellationToken = default);
    IReadOnlyList<ExtensionCatalogFile> GetBundledCatalogFiles(ExtensionCatalogEntry entry) => [];
    Task<ExtensionCatalogDocuments> GetCatalogDocumentsAsync(ExtensionCatalogEntry entry, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ExtensionCatalogDocuments(GetBundledCatalogFiles(entry)));
    Task InstallFromCatalogAsync(ExtensionCatalogEntry entry, CancellationToken cancellationToken = default);
    IReadOnlyList<ExtensionPageLink> GetPages();
    Control CreatePage(string extensionId, string pageId, ILauncherGoExtensionUi ui);
    IReadOnlyList<ExtensionLogEntry> GetLogs();
    Task InstallFromGitAsync(string repository, string? branch = null, CancellationToken cancellationToken = default);
    Task InstallFromDirectoryAsync(string directory, CancellationToken cancellationToken = default);
    Task SetEnabledAsync(string extensionId, bool enabled, CancellationToken cancellationToken = default);
    Task RestartAsync(string extensionId, CancellationToken cancellationToken = default);
    Task RemoveAsync(string extensionId, CancellationToken cancellationToken = default);
}
