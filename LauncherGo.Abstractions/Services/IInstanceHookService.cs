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
    Task<IReadOnlyList<InstanceHookEvent>> GetAvailableEventsAsync(string profileId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<InstanceHookEvent>>([]);
    IDisposable RegisterEvent(InstanceHookEvent definition, Func<InstanceProfile, CancellationToken, Task<bool>> supports) =>
        throw new NotSupportedException();
    void PublishEvent(string eventId, string profileId, string? player = null, string? message = null) { }
}
