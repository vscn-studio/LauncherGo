namespace LauncherGo.Services;

internal sealed class IntegrationLog
{
    private readonly Queue<string> _lines = new();

    public void Add(string message, bool error = false)
    {
        lock (_lines)
        {
            if (_lines.Count >= 500) _lines.Dequeue();
            _lines.Enqueue($"[{DateTime.Now:HH:mm:ss}] [{(error ? "Error" : "Info")}] {message}");
        }
    }

    public IReadOnlyList<string> Snapshot()
    {
        lock (_lines) return _lines.ToArray();
    }

    public void Clear()
    {
        lock (_lines) _lines.Clear();
    }
}
