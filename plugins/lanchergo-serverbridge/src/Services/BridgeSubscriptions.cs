using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.ServerBridge.Services;

internal sealed class BridgeSubscriptions : IAsyncDisposable
{
    private readonly Dictionary<string, ServerBridgeSubscription> _active = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;

    public async Task SubscribeAsync(IServerBridgeService bridge, InstanceProfile profile, IReadOnlyCollection<string> events,
        Func<ServerBridgeEvent, Task> handler)
    {
        await _gate.WaitAsync();
        try
        {
            if (_disposed) return;
            if (_active.Remove(profile.Id, out var previous)) await previous.DisposeAsync();
            _active[profile.Id] = await bridge.SubscribeAsync(profile,
                new ServerBridgeSubscriptionOptions { Events = events, StartFromLatest = true, MaxQueueSize = 256 }, handler);
        }
        finally { _gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            _disposed = true;
            foreach (var subscription in _active.Values) await subscription.DisposeAsync();
            _active.Clear();
        }
        finally { _gate.Release(); }
    }
}
