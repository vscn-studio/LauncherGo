namespace LauncherGo.Ui.Controls;

internal sealed class ConsoleLogBuffer(Action scheduleFlush)
{
    private readonly Queue<(string ProfileId, string Line)> _pending = new();
    private bool _flushQueued;

    internal void Enqueue(string profileId, string line)
    {
        lock (_pending)
        {
            _pending.Enqueue((profileId, line));
            while (_pending.Count > LogTextEditor.MaxLines) _pending.Dequeue();
            if (_flushQueued) return;
            _flushQueued = true;
        }
        scheduleFlush();
    }

    internal (string ProfileId, string Line)[] Drain()
    {
        lock (_pending)
        {
            var lines = _pending.ToArray();
            _pending.Clear();
            _flushQueued = false;
            return lines;
        }
    }
}
