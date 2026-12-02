using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IMcpService
{
    bool IsRunning { get; }
    IReadOnlyList<string> GetLog();
    Task StartAsync(McpSettings settings, CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
