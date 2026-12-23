using System.Text;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerAuth.Services;

public static class ServerAuthReload
{
    // The relay can accept commands before the game starts processing its console queue.
    internal static TimeSpan ReceiptTimeout(ServerRuntimeStatus status, DateTimeOffset now)
    {
        var normal = TimeSpan.FromSeconds(10);
        if (status.IsReady || status.StartedAtUtc is not { } started) return normal;
        var uptime = now - started;
        var startup = TimeSpan.FromSeconds(90);
        return uptime >= TimeSpan.Zero && uptime < startup ? normal + (startup - uptime) : normal;
    }

    public static Task<bool> ReloadAsync(ILauncherGoExtensionApi api, InstanceProfile profile,
        CancellationToken cancellationToken = default) =>
        ReloadAsync(api.Servers, profile.Id, cancellationToken,
            mainLogPath: Path.Combine(api.GetProfileDataDirectory(profile), "Logs", "server-main.log"));

    public static async Task<bool> ReloadAsync(
        IServerProcessService processService,
        string profileId,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null,
        string? mainLogPath = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var status = processService.GetCurrentStatus(profileId);
        if (!status.IsRunning)
            return false;
        if (!status.CanSendCommands)
            throw new InvalidOperationException(L("服务器命令通道不可用。", "The server command channel is unavailable."));

        var requestId = Guid.NewGuid().ToString("N");
        var marker = "[SERVER-AUTH] reload " + requestId + " ";
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void CheckReceipt(string line)
        {
            var index = line.IndexOf(marker, StringComparison.Ordinal);
            if (index < 0)
                return;
            var result = line[(index + marker.Length)..].Trim();
            if (result == "OK")
                completion.TrySetResult(true);
            else if (result.StartsWith("ERROR ", StringComparison.Ordinal))
                completion.TrySetException(new InvalidOperationException(result[6..]));
        }
        void OnOutput(object? sender, ServerOutputLine output)
        {
            if (string.Equals(output.ProfileId, profileId, StringComparison.OrdinalIgnoreCase))
                CheckReceipt(output.Line);
        }

        // ServerHost and Server Bridge can echo the command without forwarding game output.
        // Capture the offset before sending, including when a reply arrives during SendCommandAsync.
        var log = mainLogPath == null ? null : new ReceiptLog(mainLogPath);
        processService.ProfileOutputReceived += OnOutput;
        try
        {
            await processService.SendCommandAsync(profileId, "/serverauth reload " + requestId, cancellationToken).ConfigureAwait(false);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(timeout ?? ReceiptTimeout(status, DateTimeOffset.UtcNow));
            try
            {
                while (log != null && !completion.Task.IsCompleted)
                {
                    deadline.Token.ThrowIfCancellationRequested();
                    await log.ReadNewLinesAsync(CheckReceipt, deadline.Token).ConfigureAwait(false);
                    if (!completion.Task.IsCompleted)
                        await Task.WhenAny(completion.Task, Task.Delay(150, deadline.Token)).ConfigureAwait(false);
                }
                return await completion.Task.WaitAsync(deadline.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
            {
                throw new TimeoutException(L(
                    $"未能确认认证重载。请在该实例的 Logs/server-main.log 中查找请求 {requestId}，并确认服务端已加载 ServerAuth 1.1.2 或更高版本。",
                    $"Could not confirm the reload. Check this instance's Logs/server-main.log for request {requestId} and verify that ServerAuth 1.1.2 or later is loaded."));
            }
        }
        finally
        {
            processService.ProfileOutputReceived -= OnOutput;
        }
    }

    private sealed class ReceiptLog
    {
        private readonly string _path;
        private readonly byte[] _buffer = new byte[16384];
        private long _position;

        public ReceiptLog(string path)
        {
            _path = path;
            try { _position = new FileInfo(path).Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        public async Task ReadNewLinesAsync(Action<string> check, CancellationToken token)
        {
            try
            {
                using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.Asynchronous);
                var end = stream.Length;
                if (end < _position) _position = 0;
                stream.Position = _position;
                while (_position < end)
                {
                    var count = await stream.ReadAsync(_buffer.AsMemory(0, (int)Math.Min(end - _position, _buffer.Length)), token).ConfigureAwait(false);
                    if (count == 0) break;
                    // Retry a partially written line on the next read, including split UTF-8 characters.
                    var complete = _buffer.AsSpan(0, count).LastIndexOf((byte)'\n') + 1;
                    if (complete == 0)
                    {
                        if (count < _buffer.Length) break;
                        _position += count;
                        continue;
                    }
                    foreach (var line in Encoding.UTF8.GetString(_buffer, 0, complete).Split('\n'))
                        check(line);
                    _position += complete;
                    stream.Position = _position;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A missing or rotating log must not prevent a console acknowledgement.
            }
        }
    }
}
