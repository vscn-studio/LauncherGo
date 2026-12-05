using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IRemoteControlService
{
    bool IsRunning { get; }
    RemoteAgentSettings Settings(string workspace);
    IReadOnlyList<RemoteConnection> Connections(string workspace);
    Task<string> PairingKeyAsync(string workspace, bool rotate, CancellationToken token);
    Task ConfigureAsync(string workspace, RemoteAgentSettings settings, CancellationToken token);
    Task ResumeAsync(string workspace, CancellationToken token);
    Task StopAsync();
    Task SaveConnectionAsync(string workspace, RemoteConnection connection, CancellationToken token);
    Task ForgetAsync(string workspace, Guid id, CancellationToken token);
    Task<RemoteHostInfo> InspectAsync(RemoteConnection connection, CancellationToken token);
    Task<string[]> LogsAsync(RemoteConnection connection, string instanceId, CancellationToken token);
    Task<InstalledModInfo[]> ModsAsync(RemoteConnection connection, string instanceId, CancellationToken token);
    Task ExecuteAsync(RemoteConnection connection, string instanceId, RemoteInstanceAction action, CancellationToken token);
    Task CreateAsync(RemoteConnection connection, RemoteInstanceCreation request, CancellationToken token);
    IRemoteHostingClient Hosting(RemoteConnection connection);
}
