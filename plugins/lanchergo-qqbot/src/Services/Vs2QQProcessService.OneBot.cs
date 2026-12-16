using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;

using LauncherGo.QQBot.Configuration;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal sealed partial class Vs2QQProcessService
{
    internal sealed class Vs2QQOneBotClient : IAsyncDisposable
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = false
        };

        private readonly Uri _wsUri;
        private readonly string? _accessToken;
        private readonly int _reconnectIntervalSec;
        private readonly bool _nativeMarkdown;
        private readonly Action<string> _log;
        private readonly Func<JsonObject, CancellationToken, Task> _eventHandler;
        private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonObject>> _echoWaiters = new();
        private readonly ConcurrentDictionary<(long GroupId, long UserId), GroupMemberDisplayNameCacheEntry> _groupMemberDisplayNames = new();
        private readonly SemaphoreSlim _sendGate = new(1, 1);
        private readonly object _socketGate = new();
        private readonly Action<bool> _connectionChanged;
        private ClientWebSocket? _socket;

        public Vs2QQOneBotClient(
            string wsUrl,
            string? accessToken,
            int reconnectIntervalSec,
            bool nativeMarkdown,
            Action<string> log,
            Func<JsonObject, CancellationToken, Task> eventHandler,
            Action<bool> connectionChanged)
        {
            _wsUri = new Uri(wsUrl, UriKind.Absolute);
            _accessToken = accessToken;
            _reconnectIntervalSec = reconnectIntervalSec;
            _nativeMarkdown = nativeMarkdown;
            _log = log;
            _eventHandler = eventHandler;
            _connectionChanged = connectionChanged;
        }

        public bool IsConnected => GetSocket()?.State == WebSocketState.Open;

        public async Task RunForeverAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using var socket = new ClientWebSocket();
                if (!string.IsNullOrWhiteSpace(_accessToken))
                {
                    socket.Options.SetRequestHeader("Authorization", $"Bearer {_accessToken}");
                }

                bool connected = false;
                try
                {
                    _log($"[onebot] Connecting {_wsUri.Host}:{_wsUri.Port} ...");
                    await socket.ConnectAsync(_wsUri, cancellationToken);
                    SetSocket(socket);
                    connected = true;
                    _connectionChanged(true);
                    _log("[onebot] Connected.");
                    await RunConnectionAsync(socket, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _log($"[onebot] Disconnected: {ex.Message}");
                }
                finally
                {
                    SetSocket(null);
                    if (connected) _connectionChanged(false);
                    FailPendingWaiters(new InvalidOperationException("OneBot connection closed."));
                }

                await Task.Delay(TimeSpan.FromSeconds(_reconnectIntervalSec), cancellationToken);
            }
        }

        public Task SendGroupMsgAsync(long groupId, JsonNode message, CancellationToken cancellationToken, bool literal = false) =>
            SendMessageAsync("send_group_msg", "group_id", groupId, message, cancellationToken, literal);

        public Task SendPrivateMsgAsync(long userId, JsonNode message, CancellationToken cancellationToken, bool literal = false) =>
            SendMessageAsync("send_private_msg", "user_id", userId, message, cancellationToken, literal);

        private async Task SendMessageAsync(string action, string target, long id, JsonNode message, CancellationToken token, bool literal)
        {
            var markdown = _nativeMarkdown && !literal ? RobotOneBotMessageBuilder.BuildNativeMessage(message) : null;
            Task Send(JsonNode body)
            {
                var parameters = new JsonObject { [target] = id, ["message"] = body.DeepClone() };
                if (body is JsonValue) parameters["auto_escape"] = true;
                return CallActionAsync(action, parameters, TimeSpan.FromSeconds(20), token);
            }
            if (markdown != null)
            {
                try
                {
                    await Send(markdown);
                    return;
                }
                catch (ActionRejectedException) when (!token.IsCancellationRequested)
                {
                    _log("[warn] OneBot rejected QQ Markdown. Retrying once as plain text.");
                }
            }
            await Send(message);
        }

        private sealed class ActionRejectedException(string message, string? backpressureCode = null) : InvalidOperationException(message)
        {
            public string? BackpressureCode { get; } = backpressureCode;
        }

        // NotRainMeow reports these before publishing the file. A generic retcode 100 can also
        // mean that storage succeeded but the subsequent chat notification failed.
        private static readonly Regex GroupUploadBackpressure = new(
            @"^(?:upload_group_file failed:\s*)?highway upload error_code=(102902|302902)\s+\(cmdId=71\b",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        internal TimeSpan GroupUploadRetryDelay { get; init; } = TimeSpan.FromSeconds(10);

        private static string UploadErrorDetail(JsonObject response)
        {
            var details = new[] { "wording", "message", "msg" }
                .Select(key => GetString(response, key).Trim())
                .Where(value => value.Length > 0)
                .Select(value => value.Split(['\r', '\n'], 2)[0])
                .Distinct(StringComparer.Ordinal);
            var detail = string.Join(" · ", details);
            return detail.Length > 512 ? detail[..512] + "…" : detail;
        }

        // True means that either the upload action or the group file listing confirmed delivery.
        public async Task<bool> UploadGroupFileAsync(long groupId, string path, string name, CancellationToken cancellationToken)
        {
            var file = new FileInfo(path);
            var size = file.Length;
            var started = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var socket = GetSocket();

            async Task<bool?> VerifyAsync()
            {
                try
                {
                    var listing = await CallActionAsync("get_group_root_files", new JsonObject { ["group_id"] = groupId },
                        TimeSpan.FromSeconds(10), cancellationToken);
                    if (listing is JsonObject root && root["files"] is JsonArray)
                        return ContainsUploadedFile(listing, name, size, started);
                    _log($"[onebot] Missing group file listing · {groupId} · {name}");
                }
                catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or WebSocketException)
                {
                    _log($"[onebot] Could not verify group upload · {groupId} · {ex.Message}");
                }
                return null;
            }

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await CallActionAsync("upload_group_file", new JsonObject
                    {
                        ["group_id"] = groupId,
                        ["file"] = file.FullName,
                        ["name"] = name
                    }, TimeSpan.FromMinutes(3), cancellationToken);
                    return true;
                }
                catch (ActionRejectedException ex) when (attempt == 1 && ex.BackpressureCode != null)
                {
                    _log($"[onebot] Highway backpressure {ex.BackpressureCode} · {groupId} · {name} · {size} bytes · checking delivery in {GroupUploadRetryDelay.TotalSeconds}s");
                    await Task.Delay(GroupUploadRetryDelay, cancellationToken);
                    if (GetSocket() != socket) throw;
                    var delivered = await VerifyAsync();
                    if (delivered == true) return true;
                    if (delivered == null || GetSocket() != socket) throw;
                    _log($"[onebot] Retrying group upload once · {groupId} · {name}");
                }
                catch (TimeoutException)
                {
                    // The WebSocket request was sent. Retrying it could create a duplicate group file.
                    if (await VerifyAsync() == true) return true;
                    cancellationToken.ThrowIfCancellationRequested();
                    _log($"[onebot] Group upload awaiting confirmation · {groupId} · {name}");
                    try
                    {
                        await SendGroupMsgAsync(groupId, string.Format(L("已提交文件「{0}」，OneBot 尚未确认上传结果，请查看群文件。",
                            "Upload submitted for {0}. OneBot has not confirmed delivery. Please check the group files."), name), cancellationToken);
                    }
                    catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or WebSocketException)
                    {
                        _log($"[onebot] Could not confirm delivery of the upload status message · {groupId} · {ex.Message}");
                    }
                    return false;
                }
            }
        }

        internal static bool ContainsUploadedFile(JsonNode? listing, string name, long size, long started) =>
            listing is JsonObject root && root["files"] is JsonArray files && files.OfType<JsonObject>().Any(file =>
                GetString(file, "file_name") == name && GetInt64(file, "file_size", -1) == size &&
                GetInt64(file, "upload_time") >= started);

        public async Task UploadPrivateFileAsync(long userId, string path, string name, CancellationToken cancellationToken)
        {
            var parameters = new JsonObject
            {
                ["user_id"] = userId,
                ["file"] = path,
                ["name"] = name
            };
            await CallActionAsync("upload_private_file", parameters, TimeSpan.FromSeconds(30), cancellationToken);
        }

        public async Task<string> GetGroupMemberDisplayNameAsync(
            long groupId,
            long userId,
            CancellationToken cancellationToken)
        {
            var cacheKey = (groupId, userId);
            if (_groupMemberDisplayNames.TryGetValue(cacheKey, out var cached))
            {
                if (cached.ExpiresAtUtc > DateTimeOffset.UtcNow)
                {
                    return cached.DisplayName;
                }

                _groupMemberDisplayNames.TryRemove(cacheKey, out _);
            }

            var parameters = new JsonObject
            {
                ["group_id"] = groupId,
                ["user_id"] = userId,
                ["no_cache"] = false
            };
            var data = await CallActionAsync(
                "get_group_member_info",
                parameters,
                TimeSpan.FromSeconds(5),
                cancellationToken);
            if (data is not JsonObject memberInfo)
            {
                return string.Empty;
            }

            var displayName = GetSafeAtDisplayName(
                memberInfo,
                userId.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                _groupMemberDisplayNames[cacheKey] = new GroupMemberDisplayNameCacheEntry(
                    displayName,
                    DateTimeOffset.UtcNow.Add(GroupMemberDisplayNameCacheDuration));
            }

            return displayName;
        }

        public async Task<JsonNode?> CallActionAsync(
            string action,
            JsonObject parameters,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            var echo = Guid.NewGuid().ToString("N");
            var waiter = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (!_echoWaiters.TryAdd(echo, waiter))
            {
                throw new InvalidOperationException("Cannot create action waiter.");
            }

            try
            {
                var payload = new JsonObject
                {
                    ["action"] = action,
                    ["params"] = parameters,
                    ["echo"] = echo
                };

                await SendTextAsync(payload.ToJsonString(JsonOptions), cancellationToken);

                var delayTask = Task.Delay(timeout, cancellationToken);
                var completed = await Task.WhenAny(waiter.Task, delayTask);
                cancellationToken.ThrowIfCancellationRequested();
                if (!ReferenceEquals(completed, waiter.Task))
                {
                    throw new TimeoutException(
                        $"OneBot action timeout: {action}. " +
                        L("OneBot 无响应，请检查 WebSocket 地址、Access Token 和协议版本。",
                            "OneBot did not reply. Check the WebSocket address, access token and protocol version."));
                }

                var response = await waiter.Task;
                var status = response["status"]?.ToString();
                if (!string.Equals(status, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    var retCode = GetInt64(response, "retcode", -1);
                    var error = $"OneBot action failed: action={action}, retcode={retCode}";
                    string? backpressureCode = null;
                    if (action is "upload_group_file" or "upload_private_file")
                    {
                        // Command handlers may forward the exception message to QQ. Keep paths and
                        // other provider diagnostics local.
                        var detail = UploadErrorDetail(response);
                        _log($"[warn] {error} · {detail}");
                        if (action == "upload_group_file" && retCode == 100 &&
                            GroupUploadBackpressure.Match(detail) is { Success: true } match)
                        {
                            backpressureCode = match.Groups[1].Value;
                            error = string.Format(L("QQ 群文件上传暂时受阻（{0}），请稍后再试。",
                                "QQ group file upload temporarily blocked ({0}). Please try again later."), backpressureCode);
                        }
                    }
                    else if (response["msg"] is { } msg)
                        error += $", msg={msg}";
                    if (string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase))
                        throw new ActionRejectedException(error, backpressureCode);
                    throw new InvalidOperationException(error);
                }

                return response["data"];
            }
            finally
            {
                _echoWaiters.TryRemove(echo, out _);
            }
        }

        private async Task RunConnectionAsync(ClientWebSocket socket, CancellationToken lifetime)
        {
            using var events = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            using var reader = new CancellationTokenSource();
            var handlers = new List<Task>();
            var receive = ConsumeMessagesAsync(socket, handlers, events.Token, reader.Token);
            try { await receive.WaitAsync(lifetime).ConfigureAwait(false); }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                try
                {
                    await _sendGate.WaitAsync(deadline.Token).ConfigureAwait(false);
                    try { await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "shutdown", deadline.Token).ConfigureAwait(false); }
                    finally { _sendGate.Release(); }
                    await receive.WaitAsync(deadline.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or InvalidOperationException) { }
            }
            finally
            {
                events.Cancel();
                reader.Cancel();
                try { await receive.ConfigureAwait(false); }
                finally { await Task.WhenAll(handlers).ConfigureAwait(false); }
            }
        }

        public ValueTask DisposeAsync()
        {
            _sendGate.Dispose();
            return ValueTask.CompletedTask;
        }

        private void SetSocket(ClientWebSocket? socket)
        {
            lock (_socketGate)
            {
                _socket = socket;
            }
        }

        private ClientWebSocket? GetSocket()
        {
            lock (_socketGate)
            {
                return _socket;
            }
        }

        private async Task SendTextAsync(string text, CancellationToken cancellationToken)
        {
            var socket = GetSocket();
            if (socket is null || socket.State != WebSocketState.Open)
            {
                throw new InvalidOperationException("OneBot is not connected.");
            }

            await _sendGate.WaitAsync(cancellationToken);
            try
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                await socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    cancellationToken);
            }
            finally
            {
                _sendGate.Release();
            }
        }

        private async Task ConsumeMessagesAsync(ClientWebSocket socket, List<Task> handlers, CancellationToken events, CancellationToken reader)
        {
            while (socket.State is WebSocketState.Open or WebSocketState.CloseSent)
            {
                var text = await ReceiveTextAsync(socket, reader).ConfigureAwait(false);
                if (text is null)
                {
                    break;
                }

                JsonNode? node;
                try
                {
                    node = JsonNode.Parse(text);
                }
                catch
                {
                    continue;
                }

                if (node is not JsonObject payload)
                {
                    continue;
                }

                var echoValue = payload["echo"]?.ToString();
                if (!string.IsNullOrWhiteSpace(echoValue)
                    && _echoWaiters.TryGetValue(echoValue, out var waiter))
                {
                    waiter.TrySetResult(payload);
                    continue;
                }

                if (!events.IsCancellationRequested && GetString(payload, "post_type") == "message")
                {
                    handlers.RemoveAll(static task => task.IsCompleted);
                    handlers.Add(Task.Run(async () =>
                    {
                        try
                        {
                            await _eventHandler(payload, events).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (events.IsCancellationRequested)
                        {
                            // Normal shutdown.
                        }
                        catch (Exception ex)
                        {
                            _log(string.Format(L("[warn] OneBot 事件处理失败。{0}", "[warn] Could not handle the OneBot event. {0}"), ex.Message));
                        }
                    }));
                }
            }
        }

        private static async Task<string?> ReceiveTextAsync(ClientWebSocket socket, CancellationToken cancellationToken)
        {
            var buffer = new byte[8 * 1024];
            using var stream = new MemoryStream();

            while (true)
            {
                var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    try
                    {
                        if (socket.State == WebSocketState.CloseReceived)
                        {
                            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "close-received", cancellationToken);
                        }
                    }
                    catch
                    {
                        // Ignore close errors.
                    }

                    return null;
                }

                if (result.Count > 0)
                {
                    await stream.WriteAsync(buffer.AsMemory(0, result.Count), cancellationToken);
                }

                if (result.EndOfMessage)
                {
                    break;
                }
            }

            if (stream.Length == 0)
            {
                return string.Empty;
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private void FailPendingWaiters(Exception exception)
        {
            foreach (var item in _echoWaiters.Values)
            {
                item.TrySetException(exception);
            }

            _echoWaiters.Clear();
        }
    }
}
