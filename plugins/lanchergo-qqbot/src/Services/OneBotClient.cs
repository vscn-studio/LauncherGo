using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

namespace LauncherGo.QQBot.Services;

internal sealed class OneBotClient : IAsyncDisposable
{
    private readonly Uri _uri;
    private readonly string _accessToken;
    private readonly int _reconnectSeconds;
    private readonly Action<string> _log;
    private readonly Func<JsonObject, Task> _events;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonObject>> _waiters = new();
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private readonly object _socketGate = new();
    private ClientWebSocket? _socket;

    public OneBotClient(Uri uri, string accessToken, int reconnectSeconds, Action<string> log, Func<JsonObject, Task> events)
    { _uri = uri; _accessToken = accessToken; _reconnectSeconds = reconnectSeconds; _log = log; _events = events; }
    public bool IsConnected { get { lock (_socketGate) return _socket?.State == WebSocketState.Open; } }

    public async Task RunForeverAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            using var socket = new ClientWebSocket();
            if (!string.IsNullOrWhiteSpace(_accessToken)) socket.Options.SetRequestHeader("Authorization", "Bearer " + _accessToken);
            try
            {
                _log($"连接 OneBot {_uri}。 ");
                await socket.ConnectAsync(_uri, cancellationToken);
                lock (_socketGate) _socket = socket;
                _log("OneBot 已连接。 ");
                await ConsumeAsync(socket, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _log("OneBot 连接断开：" + ex.Message); }
            finally
            {
                lock (_socketGate) if (ReferenceEquals(_socket, socket)) _socket = null;
                FailWaiters(new InvalidOperationException("OneBot 连接已关闭。"));
            }
            try { await Task.Delay(TimeSpan.FromSeconds(_reconnectSeconds), cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
        }
    }

    public Task SendGroupMessageAsync(long groupId, string message, CancellationToken cancellationToken = default) => CallAsync("send_group_msg", new JsonObject { ["group_id"] = groupId, ["message"] = message }, cancellationToken);
    public Task SendPrivateMessageAsync(long userId, string message, CancellationToken cancellationToken = default) => CallAsync("send_private_msg", new JsonObject { ["user_id"] = userId, ["message"] = message }, cancellationToken);

    private async Task CallAsync(string action, JsonObject parameters, CancellationToken cancellationToken)
    {
        var echo = Guid.NewGuid().ToString("N");
        var waiter = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        _waiters[echo] = waiter;
        try
        {
            await SendAsync(new JsonObject { ["action"] = action, ["params"] = parameters, ["echo"] = echo }.ToJsonString(), cancellationToken);
            var completed = await Task.WhenAny(waiter.Task, Task.Delay(TimeSpan.FromSeconds(20), cancellationToken));
            cancellationToken.ThrowIfCancellationRequested();
            if (!ReferenceEquals(completed, waiter.Task)) throw new TimeoutException("OneBot 动作等待超时：" + action);
            var response = await waiter.Task;
            if (!string.Equals(response["status"]?.ToString(), "ok", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"OneBot 动作失败：{response["msg"]?.ToString()}");
        }
        finally { _waiters.TryRemove(echo, out _); }
    }

    private async Task SendAsync(string text, CancellationToken cancellationToken)
    {
        ClientWebSocket? socket;
        lock (_socketGate) socket = _socket;
        if (socket?.State != WebSocketState.Open) throw new InvalidOperationException("OneBot 尚未连接。 ");
        await _sendGate.WaitAsync(cancellationToken);
        try { await socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, cancellationToken); }
        finally { _sendGate.Release(); }
    }

    private async Task ConsumeAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            var text = await ReceiveAsync(socket, cancellationToken);
            if (text is null) break;
            JsonObject? payload;
            try { payload = JsonNode.Parse(text) as JsonObject; } catch { continue; }
            if (payload is null) continue;
            var echo = payload["echo"]?.ToString();
            if (!string.IsNullOrWhiteSpace(echo) && _waiters.TryGetValue(echo, out var waiter)) { waiter.TrySetResult(payload); continue; }
            if (payload["post_type"] is not null)
            {
                _ = Task.Run(async () =>
                {
                    try { await _events(payload); }
                    catch (Exception ex) { _log("OneBot 事件处理失败：" + ex.Message); }
                }, cancellationToken);
            }
        }
    }

    private static async Task<string?> ReceiveAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close) return null;
            stream.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) return Encoding.UTF8.GetString(stream.ToArray());
        }
    }

    private void FailWaiters(Exception exception) { foreach (var waiter in _waiters.Values) waiter.TrySetException(exception); _waiters.Clear(); }
    public async ValueTask DisposeAsync()
    {
        ClientWebSocket? socket;
        lock (_socketGate) { socket = _socket; _socket = null; }
        FailWaiters(new OperationCanceledException("客户端已释放。"));
        if (socket is not null)
        {
            try { if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived) await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "dispose", CancellationToken.None); }
            catch { }
            socket.Dispose();
        }
    }
}
