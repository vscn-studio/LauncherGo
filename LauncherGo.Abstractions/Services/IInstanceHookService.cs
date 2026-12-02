using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IInstanceHookService
{
    Task OpenWorkspaceAsync(string workspace);
    IReadOnlyList<InstanceHook> GetRules();
    void Save(InstanceHook rule);
    void Remove(Guid id);
    IReadOnlyList<string> GetLog();
    Task TestAsync(Guid id, CancellationToken cancellationToken = default);
}
