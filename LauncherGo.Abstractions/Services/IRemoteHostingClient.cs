using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IRemoteHostingClient
{
    Task<RemoteFrpProfile[]> FrpAsync(CancellationToken token);
    Task CreateFrpAsync(string name, string program, CancellationToken token);
    Task ImportFrpAsync(string fileName, Stream content, CancellationToken token);
    Task UpdateFrpAsync(RemoteFrpChange change, CancellationToken token);
    Task FrpActionAsync(Guid id, string action, CancellationToken token);
    Task<RemoteRevision<string>> FrpConfigAsync(Guid id, CancellationToken token);
    Task SaveFrpConfigAsync(Guid id, RemoteRevision<string> config, CancellationToken token);
    Task<RemoteEasyTier> EasyTierAsync(CancellationToken token);
    Task SaveEasyTierAsync(RemoteRevision<RemoteEasyTierSettings> settings, CancellationToken token);
    Task EasyTierActionAsync(string action, CancellationToken token);
    Task ImportEasyTierAsync(string component, string hostPath, CancellationToken token);
    Task<RemoteExtension[]> ExtensionsAsync(CancellationToken token);
    Task<RemoteExtensionCatalog> ExtensionCatalogAsync(CancellationToken token);
    Task<RemoteExtensionLog[]> ExtensionLogsAsync(string id, CancellationToken token);
    Task ExtensionActionAsync(string id, string action, string? version, CancellationToken token);
    Task<RemotePackage[]> PackagesAsync(CancellationToken token);
    Task DownloadPackageAsync(string fileName, CancellationToken token);
    Task ImportPackageAsync(string fileName, Stream content, CancellationToken token);
    Task<RemoteEngineOptions> EngineOptionsAsync(string id, CancellationToken token);
    Task SaveEngineAsync(string id, RemoteRevision<RemoteInstanceSettings> settings, CancellationToken token);
    Task UnregisterAsync(string id, CancellationToken token);
    Task<RemoteRevision<RemoteGameSettings>> GameSettingsAsync(string id, CancellationToken token);
    Task SaveGameSettingsAsync(string id, RemoteGameChanges changes, CancellationToken token);
    Task<bool> AutoStartAsync(string id, CancellationToken token);
    Task SetAutoStartAsync(string id, bool enabled, CancellationToken token);
    Task<RemoteRevision<AutomationSettings>> ScheduleAsync(string id, CancellationToken token);
    Task SaveScheduleAsync(string id, RemoteRevision<AutomationSettings> schedule, CancellationToken token);
    Task<RemoteSaveList> SavesAsync(string id, CancellationToken token);
    Task<string> SaveActionAsync(string id, string action, string name, CancellationToken token);
    Task ImportSaveAsync(string id, string fileName, Stream content, CancellationToken token);
    Task DownloadBackupAsync(string id, string fileName, Stream destination, CancellationToken token);
    Task ImportModAsync(string id, string fileName, Stream content, CancellationToken token);
    Task<ModRelease[]> ModReleasesAsync(string id, string modId, CancellationToken token);
    Task ModActionAsync(string id, RemoteModAction action, CancellationToken token);
}
