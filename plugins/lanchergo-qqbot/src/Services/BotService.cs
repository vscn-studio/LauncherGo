using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal sealed partial class BotService(ILauncherGoExtensionApi api)
{
    private readonly Dictionary<string, ServerBridgeSubscription> _subscriptions = new(StringComparer.OrdinalIgnoreCase);
    private OneBotClient? _client;
    private CancellationTokenSource? _runCts;
    private Task? _runTask;
    private readonly object _logGate = new();
    private readonly Queue<string> _output = new();

    public ExtensionSettingsFile<BotSettings> Settings { get; } = new(api.DataDirectory, () => new BotSettings());
    public bool IsRunning => _runTask is { IsCompleted: false };
    public bool IsConnected => _client?.IsConnected == true;

    public string GetLogText()
    {
        lock (_logGate) return string.Join(Environment.NewLine, _output);
    }

    public async Task StartAsync(BotSettings settings, CancellationToken cancellationToken = default)
    {
        if (_runTask is { IsCompleted: false }) return;
        if (!Uri.TryCreate(settings.WebSocketUrl.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("ws" or "wss"))
            throw new InvalidOperationException("OneBot WebSocket 地址必须是 ws:// 或 wss://。 ");
        await StopAsync(cancellationToken);
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        OneBotClient? client = null;
        client = new OneBotClient(uri, settings.AccessToken, Math.Clamp(settings.ReconnectIntervalSeconds, 1, 300), message => Log(message), payload => HandleEventAsync(client!, payload));
        _client = client;
        _runTask = Task.Run(() => client.RunForeverAsync(_runCts.Token), CancellationToken.None);
        await ConfigureSubscriptionsAsync(settings, _runCts.Token);
        Log($"QQ 机器人已启动，OneBot 地址 {uri}。 ");
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        foreach (var item in _subscriptions.Values.ToArray()) await item.DisposeAsync();
        _subscriptions.Clear();
        _runCts?.Cancel();
        if (_runTask is not null)
        {
            try { await _runTask.WaitAsync(TimeSpan.FromSeconds(3), cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (TimeoutException) { Log("等待 OneBot 客户端停止超时。", "Warning"); }
            catch (Exception ex) { Log("OneBot 客户端停止失败：" + ex.Message, "Warning"); }
        }
        if (_client is not null) await _client.DisposeAsync();
        _client = null;
        _runTask = null;
        _runCts?.Dispose();
        _runCts = null;
    }

    private async Task ConfigureSubscriptionsAsync(BotSettings settings, CancellationToken cancellationToken)
    {
        foreach (var binding in settings.Bindings.Where(x => !string.IsNullOrWhiteSpace(x.ProfileId) && x.GroupId > 0))
        {
            var profile = api.Instances.GetProfileById(binding.ProfileId);
            if (profile is null) continue;
            try
            {
                if (_subscriptions.Remove(profile.Id, out var previous)) await previous.DisposeAsync();
                var subscription = await api.ServerBridge.SubscribeAsync(profile,
                    new ServerBridgeSubscriptionOptions
                    {
                        Events = ["chat", "player.join", "player.leave", "player.death", "server.notification"],
                        StartFromLatest = true,
                        MaxQueueSize = 256
                    }, evt => RelayBridgeEventAsync(binding.GroupId, profile, evt), cancellationToken);
                _subscriptions[profile.Id] = subscription;
            }
            catch (Exception ex) { Log($"实例 {profile.Name} 事件订阅失败：{ex.Message}", "Warning"); }
        }
    }

    private async Task RelayBridgeEventAsync(long groupId, InstanceProfile profile, ServerBridgeEvent evt)
    {
        var settings = await Settings.LoadAsync();
        if (_client is null || !settings.RelayServerEvents) return;
        var text = evt.Data.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
        if (text.Length > 900) text = text[..900] + "…";
        try { await _client.SendGroupMessageAsync(groupId, $"[{profile.Name}] {evt.Event}\n{text}"); }
        catch (Exception ex) { Log("事件转发失败：" + ex.Message, "Warning"); }
    }

    public void Log(string message, string level = "Information")
    {
        api.Log(message, level);
        lock (_logGate)
        {
            if (_output.Count >= 300) _output.Dequeue();
            _output.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
