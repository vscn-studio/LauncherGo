using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

internal sealed partial class RemoteControlService
{
    public IRemoteHostingClient Hosting(RemoteConnection connection) => new HostingClient(connection);

    private sealed class HostingClient(RemoteConnection connection) : IRemoteHostingClient
    {
        private Task<T> Read<T>(string path, CancellationToken token) => RequestAsync<T>(connection, "hosting/" + path, null, token);
        private Task Write(string path, object data, CancellationToken token) => RequestAsync<bool>(connection, "hosting/" + path, data, token);
        private Task Upload(string path, string fileName, Stream content, CancellationToken token) =>
            Write(path + "?fileName=" + Uri.EscapeDataString(fileName), new StreamContent(content), token);
        public Task<RemoteFrpProfile[]> FrpAsync(CancellationToken token) => Read<RemoteFrpProfile[]>("frp", token);
        public Task CreateFrpAsync(string name, string program, CancellationToken token) => Write("frp", new NewFrp(name, program), token);
        public Task ImportFrpAsync(string fileName, Stream content, CancellationToken token) => Upload("frp/import", fileName, content, token);
        public Task UpdateFrpAsync(RemoteFrpChange change, CancellationToken token) => Write($"frp/{change.Original.Id}/settings", change, token);
        public Task FrpActionAsync(Guid id, string action, CancellationToken token) => Write($"frp/{id}/action", new ServiceAction(action), token);
        public Task<RemoteRevision<string>> FrpConfigAsync(Guid id, CancellationToken token) => Read<RemoteRevision<string>>($"frp/{id}/config", token);
        public Task SaveFrpConfigAsync(Guid id, RemoteRevision<string> config, CancellationToken token) => Write($"frp/{id}/config", config, token);
        public Task<RemoteEasyTier> EasyTierAsync(CancellationToken token) => Read<RemoteEasyTier>("easytier", token);
        public Task SaveEasyTierAsync(RemoteRevision<RemoteEasyTierSettings> settings, CancellationToken token) => Write("easytier/settings", settings, token);
        public Task EasyTierActionAsync(string action, CancellationToken token) => Write("easytier/action", new ServiceAction(action), token);
        public Task ImportEasyTierAsync(string component, string hostPath, CancellationToken token) =>
            Write("easytier/import", new NamedAction(component, hostPath), token);
        public Task<RemoteExtension[]> ExtensionsAsync(CancellationToken token) => Read<RemoteExtension[]>("extensions", token);
        public Task<RemoteExtensionCatalog> ExtensionCatalogAsync(CancellationToken token) => Read<RemoteExtensionCatalog>("extensions/catalog", token);
        public Task<RemoteExtensionLog[]> ExtensionLogsAsync(string id, CancellationToken token) =>
            Read<RemoteExtensionLog[]>("extensions/" + Uri.EscapeDataString(id) + "/logs", token);
        public Task ExtensionActionAsync(string id, string action, string? version, CancellationToken token) =>
            Write("extensions/" + Uri.EscapeDataString(id) + "/action", new ServiceAction(action, version), token);
        public Task<RemotePackage[]> PackagesAsync(CancellationToken token) => Read<RemotePackage[]>("packages", token);
        public Task DownloadPackageAsync(string fileName, CancellationToken token) => Write("packages/download", new NamedAction("download", fileName), token);
        public Task ImportPackageAsync(string fileName, Stream content, CancellationToken token) => Upload("packages/import", fileName, content, token);
        public Task<RemoteEngineOptions> EngineOptionsAsync(string id, CancellationToken token) => Read<RemoteEngineOptions>(InstancePath(id) + "/engine", token);
        public Task SaveEngineAsync(string id, RemoteRevision<RemoteInstanceSettings> settings, CancellationToken token) => Write(InstancePath(id) + "/engine", settings, token);
        public Task UnregisterAsync(string id, CancellationToken token) => Write(InstancePath(id) + "/unregister", new { }, token);
        public Task<RemoteRevision<RemoteGameSettings>> GameSettingsAsync(string id, CancellationToken token) =>
            Read<RemoteRevision<RemoteGameSettings>>(InstancePath(id) + "/settings", token);
        public Task SaveGameSettingsAsync(string id, RemoteGameChanges changes, CancellationToken token) => Write(InstancePath(id) + "/settings", changes, token);
        public Task<bool> AutoStartAsync(string id, CancellationToken token) => Read<bool>(InstancePath(id) + "/autostart", token);
        public Task SetAutoStartAsync(string id, bool enabled, CancellationToken token) => Write(InstancePath(id) + "/autostart", enabled, token);
        public Task<RemoteRevision<AutomationSettings>> ScheduleAsync(string id, CancellationToken token) =>
            Read<RemoteRevision<AutomationSettings>>(InstancePath(id) + "/schedule", token);
        public Task SaveScheduleAsync(string id, RemoteRevision<AutomationSettings> schedule, CancellationToken token) =>
            Write(InstancePath(id) + "/schedule", schedule, token);
        public Task<RemoteSaveList> SavesAsync(string id, CancellationToken token) => Read<RemoteSaveList>(InstancePath(id) + "/saves", token);
        public Task<string> SaveActionAsync(string id, string action, string name, CancellationToken token) =>
            RequestAsync<string>(connection, "hosting/" + InstancePath(id) + "/saves/action", new NamedAction(action, name), token);
        public Task ImportSaveAsync(string id, string fileName, Stream content, CancellationToken token) => Upload(InstancePath(id) + "/saves/import", fileName, content, token);
        public async Task DownloadBackupAsync(string id, string fileName, Stream destination, CancellationToken token)
        {
            using var client = OpenClient(connection, TimeSpan.FromMinutes(30));
            using var response = await client.GetAsync("hosting/" + InstancePath(id) + "/backups/download?fileName=" + Uri.EscapeDataString(fileName),
                HttpCompletionOption.ResponseHeadersRead, token);
            await CheckResponse(response, token);
            await response.Content.CopyToAsync(destination, token);
        }
        public Task ImportModAsync(string id, string fileName, Stream content, CancellationToken token) => Upload(InstancePath(id) + "/mods/import", fileName, content, token);
        public Task<ModRelease[]> ModReleasesAsync(string id, string modId, CancellationToken token) =>
            Read<ModRelease[]>(InstancePath(id) + "/mods/releases?modId=" + Uri.EscapeDataString(modId), token);
        public Task ModActionAsync(string id, RemoteModAction action, CancellationToken token) => Write(InstancePath(id) + "/mods/action", action, token);
    }
}
