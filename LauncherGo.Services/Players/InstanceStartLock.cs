using System.Collections.Concurrent;

namespace LauncherGo.Services.Players;

// Prevent a scheduled or manual start from loading a character while its files are being edited.
internal sealed class InstanceStartLock : IDisposable
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<SemaphoreSlim> _held = [];

    public static async Task<InstanceStartLock> AcquireAsync(IEnumerable<string> ids, CancellationToken token = default)
    {
        var lease = new InstanceStartLock();
        try
        {
            foreach (var id in ids.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase))
            {
                var gate = Locks.GetOrAdd(id, _ => new(1, 1));
                await gate.WaitAsync(token).ConfigureAwait(false);
                lease._held.Add(gate);
            }
            return lease;
        }
        catch { lease.Dispose(); throw; }
    }

    public void Dispose()
    {
        foreach (var gate in _held) gate.Release();
        _held.Clear();
    }
}
