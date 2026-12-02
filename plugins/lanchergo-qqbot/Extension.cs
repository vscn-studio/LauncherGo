using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;

namespace LauncherGo.QQBot;

public sealed class QQBotExtension : ILauncherGoExtension
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private readonly Dictionary<string, ServerBridgeSubscription> _subscriptions = new(StringComparer.OrdinalIgnoreCase);
    private ILauncherGoExtensionApi? _api;
    private OneBotClient? _client;
    private CancellationTokenSource? _runCts;
    private Task? _runTask;
    private readonly object _logGate = new();
    private readonly Queue<string> _output = new();

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("qqbot", "QQ 机器人", "MessageCircle")];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        Log("QQ 机器人扩展已加载。 ");
        var settings = await LoadSettingsAsync(cancellationToken);
        if (settings.AutoStart)
        {
            try { await StartBotAsync(settings, cancellationToken); }
            catch (Exception ex) { Log("自动启动失败：" + ex.Message, "Error"); }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await StopBotAsync(cancellationToken);
        _api?.Log("QQ 机器人扩展已停止。 ");
        _api = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "qqbot") throw new ArgumentException("未知页面。", nameof(pageId));
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 14 };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var logBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 260 };
        var body = new StackPanel { Spacing = 12 };
        var reload = new Button { Content = "刷新", MinWidth = 72 };
        var configure = new Button { Content = "配置", MinWidth = 72 };
        var start = new Button { Content = "启动", MinWidth = 80 };
        var stop = new Button { Content = "停止", MinWidth = 80 };
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto,Auto"), ColumnSpacing = 8 };
        heading.Children.Add(new TextBlock { Text = "QQ 机器人", FontSize = 22, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(reload, 1); Grid.SetColumn(configure, 2); Grid.SetColumn(start, 3); Grid.SetColumn(stop, 4);
        heading.Children.Add(reload); heading.Children.Add(configure); heading.Children.Add(start); heading.Children.Add(stop);
        var header = new StackPanel { Spacing = 8, Children = { heading, status } };
        root.Children.Add(header);
        Grid.SetRow(body, 1);
        root.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });

        void Render()
        {
            var running = _runTask is { IsCompleted: false };
            status.Text = running ? $"运行中 · {( _client?.IsConnected == true ? "OneBot 已连接" : "等待 OneBot 连接")}" : "未运行";
            start.IsEnabled = !running;
            stop.IsEnabled = running;
            lock (_logGate) logBox.Text = string.Join(Environment.NewLine, _output);
            body.Children.Clear();
            body.Children.Add(Heading("运行状态", null));
            body.Children.Add(new TextBlock { Text = "OneBot WebSocket 客户端会在断开后按配置间隔自动重连。", Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });
            body.Children.Add(Heading("机器人日志", null));
            body.Children.Add(logBox);
        }

        async Task RefreshAsync()
        {
            var settings = await LoadSettingsAsync();
            status.Text = _runTask is { IsCompleted: false }
                ? $"运行中 · {(_client?.IsConnected == true ? "OneBot 已连接" : "等待 OneBot 连接")} · 群 {settings.GroupIds.Count}"
                : $"未运行 · WebSocket {settings.WebSocketUrl}";
            Render();
        }

        start.Click += async (_, _) =>
        {
            start.IsEnabled = false;
            try { await StartBotAsync(await LoadSettingsAsync()); }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { Render(); }
        };
        stop.Click += async (_, _) =>
        {
            stop.IsEnabled = false;
            try { await StopBotAsync(); }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { Render(); }
        };
        reload.Click += async (_, _) => await RefreshAsync();
        configure.Click += (_, _) => _ = OpenSettingsAsync(api, ui, status, RefreshAsync);
        _ = RefreshAsync();
        Render();
        return root;
    }

    private async Task StartBotAsync(BotSettings settings, CancellationToken cancellationToken = default)
    {
        if (_runTask is { IsCompleted: false }) return;
        if (!Uri.TryCreate(settings.WebSocketUrl.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("ws" or "wss"))
            throw new InvalidOperationException("OneBot WebSocket 地址必须是 ws:// 或 wss://。 ");
        if (_api is null) throw new InvalidOperationException("扩展宿主尚未准备好。 ");
        await StopBotAsync(cancellationToken);
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        OneBotClient? client = null;
        client = new OneBotClient(uri, settings.AccessToken, Math.Clamp(settings.ReconnectIntervalSeconds, 1, 300), message => Log(message), payload => HandleEventAsync(client!, payload));
        _client = client;
        _runTask = Task.Run(() => client.RunForeverAsync(_runCts.Token), CancellationToken.None);
        await ConfigureSubscriptionsAsync(settings, _runCts.Token);
        Log($"QQ 机器人已启动，OneBot 地址 {uri}。 ");
    }

    private async Task StopBotAsync(CancellationToken cancellationToken = default)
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
        if (_api is null) return;
        foreach (var binding in settings.Bindings.Where(x => !string.IsNullOrWhiteSpace(x.ProfileId) && x.GroupId > 0))
        {
            var profile = _api.Instances.GetProfileById(binding.ProfileId);
            if (profile is null) continue;
            try
            {
                if (_subscriptions.Remove(profile.Id, out var previous)) await previous.DisposeAsync();
                var subscription = await _api.ServerBridge.SubscribeAsync(profile,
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
        var settings = await LoadSettingsAsync();
        if (_client is null || !settings.RelayServerEvents) return;
        var text = evt.Data.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
        if (text.Length > 900) text = text[..900] + "…";
        try { await _client.SendGroupMessageAsync(groupId, $"[{profile.Name}] {evt.Event}\n{text}"); }
        catch (Exception ex) { Log("事件转发失败：" + ex.Message, "Warning"); }
    }

    private async Task HandleEventAsync(OneBotClient client, JsonObject payload)
    {
        if (_api is null || !string.Equals(Text(payload["post_type"]), "message", StringComparison.OrdinalIgnoreCase)) return;
        var settings = await LoadSettingsAsync();
        var groupId = Number(payload["group_id"]);
        var userId = Number(payload["user_id"]);
        var isGroup = groupId > 0;
        if (isGroup && settings.GroupIds.Count > 0 && !settings.GroupIds.Contains(groupId)) return;
        if (!isGroup && settings.AdminIds.Count > 0 && !settings.AdminIds.Contains(userId)) return;
        var message = ExtractMessage(payload);
        if (string.IsNullOrWhiteSpace(message)) return;
        var profile = ResolveProfile(settings, groupId, _api.Instances.GetProfiles());
        var (command, arguments) = ParseCommand(message);
        if (!string.IsNullOrWhiteSpace(command))
        {
            await HandleCommandAsync(client, settings, payload, userId, groupId, profile, command, arguments);
            return;
        }
        if (isGroup && settings.RelayGroupChatToServer && profile is not null)
        {
            var sender = Text(payload["sender"]?["card"]) ?? Text(payload["sender"]?["nickname"]) ?? userId.ToString();
            var forwarded = $"[QQ群 {groupId}] {sender}: {message}";
            try { await _api.Servers.SendCommandAsync(profile.Id, "/announce " + forwarded); }
            catch (Exception ex) { Log("群消息转发失败：" + ex.Message, "Warning"); }
        }
    }

    private async Task HandleCommandAsync(OneBotClient client, BotSettings settings, JsonObject payload, long userId,
        long groupId, InstanceProfile? profile, string command, string arguments)
    {
        var target = groupId > 0 ? $"群 {groupId}" : $"用户 {userId}";
        switch (command)
        {
            case "help":
                await ReplyAsync(client, groupId, userId, HelpText(), payload); break;
            case "myinfo":
                await ReplyAsync(client, groupId, userId, $"QQ：{userId}\n群：{(groupId > 0 ? groupId.ToString() : "私聊")}", payload); break;
            case "send":
                if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); break; }
                if (string.IsNullOrWhiteSpace(arguments)) { await ReplyAsync(client, groupId, userId, "用法：/send <服务器指令>", payload); break; }
                await _api!.Servers.SendCommandAsync(profile.Id, arguments.StartsWith('/') ? arguments : "/" + arguments);
                await ReplyAsync(client, groupId, userId, "指令已发送。", payload); break;
            case "server":
                await HandleServerCommandAsync(client, payload, userId, groupId, profile, arguments); break;
            case "bind":
                await HandleBindCommandAsync(client, settings, payload, userId, groupId, arguments); break;
            case "tp":
                if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); break; }
                if (string.IsNullOrWhiteSpace(arguments)) { await ReplyAsync(client, groupId, userId, "用法：/tp <设置点名称>", payload); break; }
                await _api!.Servers.SendCommandAsync(profile.Id, "/tp " + arguments);
                await ReplyAsync(client, groupId, userId, "传送指令已发送。", payload); break;
            case "modslist":
                if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); break; }
                var mods = await _api!.Mods.GetModsAsync(profile);
                var modText = mods.Count == 0 ? "没有已安装模组。" : string.Join('\n', mods.Select(x => $"{x.Name} {x.Version}"));
                await ReplyAsync(client, groupId, userId, Limit(modText, 1700), payload); break;
            default:
                await ReplyAsync(client, groupId, userId, "未知指令，发送 /help 查看帮助。", payload); break;
        }
        Log($"{target} 执行 /{command}。 ");
    }

    private async Task HandleServerCommandAsync(OneBotClient client, JsonObject payload, long userId, long groupId,
        InstanceProfile? profile, string arguments)
    {
        var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) { await ReplyAsync(client, groupId, userId, "用法：/server status|players|start|stop", payload); return; }
        if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); return; }
        if (parts.Length > 1)
        {
            profile = _api!.Instances.GetProfiles().FirstOrDefault(x =>
                x.Id.Equals(parts[1], StringComparison.OrdinalIgnoreCase) ||
                x.Name.Equals(parts[1], StringComparison.OrdinalIgnoreCase));
            if (profile is null) { await ReplyAsync(client, groupId, userId, "找不到目标实例。", payload); return; }
        }
        var sub = parts[0].ToLowerInvariant();
        switch (sub)
        {
            case "status":
                var status = _api!.Servers.GetCurrentStatus(profile.Id);
                await ReplyAsync(client, groupId, userId, $"{profile.Name}\n状态：{(status.IsRunning ? "运行中" : "已停止")}\n在线玩家：{status.OnlinePlayers}\n{status.Message}", payload); break;
            case "players":
                var players = _api!.Servers.GetOnlinePlayers().Where(x => x.ProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
                await ReplyAsync(client, groupId, userId, players.Length == 0 ? "当前没有在线玩家。" : "在线玩家：\n" + string.Join('\n', players.Select(x => x.PlayerName)), payload); break;
            case "password":
                var serverSettings = await _api!.Configurations.LoadServerSettingsAsync(profile);
                await ReplyAsync(client, groupId, userId, string.IsNullOrWhiteSpace(serverSettings.Password) ? "服务器未设置加入密码。" : $"服务器加入密码：{serverSettings.Password}", payload); break;
            case "start":
                await _api!.Servers.StartAsync(profile);
                await ReplyAsync(client, groupId, userId, "服务器启动指令已发送。", payload); break;
            case "stop":
                await _api!.Servers.StopAsync(profile.Id, TimeSpan.FromSeconds(15));
                await ReplyAsync(client, groupId, userId, "服务器停止指令已发送。", payload); break;
            default:
                await ReplyAsync(client, groupId, userId, "用法：/server status|players|start|stop", payload); break;
        }
    }

    private async Task HandleBindCommandAsync(OneBotClient client, BotSettings settings, JsonObject payload, long userId,
        long groupId, string arguments)
    {
        if (groupId <= 0 || !settings.AdminIds.Contains(userId))
        {
            await ReplyAsync(client, groupId, userId, "只有群管理员或配置中的管理员 QQ 可以绑定实例。", payload); return;
        }
        var profile = _api!.Instances.GetProfiles().FirstOrDefault(x => x.Id.Equals(arguments, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(arguments, StringComparison.OrdinalIgnoreCase));
        if (profile is null) { await ReplyAsync(client, groupId, userId, "找不到实例，请使用实例 ID 或名称。", payload); return; }
        var next = await LoadSettingsAsync();
        next.Bindings.RemoveAll(x => x.GroupId == groupId);
        next.Bindings.Add(new BindingSetting { ProfileId = profile.Id, GroupId = groupId });
        await SaveSettingsAsync(next);
        if (_runCts is not null) await ConfigureSubscriptionsAsync(next, _runCts.Token);
        await ReplyAsync(client, groupId, userId, $"已将群绑定到实例 {profile.Name}。", payload);
    }

    private static async Task ReplyAsync(OneBotClient client, long groupId, long userId, string text, JsonObject payload)
    {
        if (groupId > 0) await client.SendGroupMessageAsync(groupId, Limit(text, 1800));
        else await client.SendPrivateMessageAsync(userId, Limit(text, 1800));
    }

    private async Task OpenSettingsAsync(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var saved = await LoadSettingsAsync();
        var ws = new TextBox { Text = saved.WebSocketUrl };
        var token = new TextBox { Text = saved.AccessToken, PasswordChar = '●' };
        var groups = new TextBox { Text = string.Join(", ", saved.GroupIds), PlaceholderText = "每行或逗号分隔" };
        var admins = new TextBox { Text = string.Join(", ", saved.AdminIds), PlaceholderText = "每行或逗号分隔" };
        var bindings = new TextBox { Text = string.Join(Environment.NewLine, saved.Bindings.Select(x => $"{x.ProfileId}={x.GroupId}")), AcceptsReturn = true, MinHeight = 90 };
        var reconnect = new TextBox { Text = saved.ReconnectIntervalSeconds.ToString() };
        var autoStart = new CheckBox { Content = "扩展启动时自动启动机器人", IsChecked = saved.AutoStart };
        var relayChat = new CheckBox { Content = "转发群聊到服务器", IsChecked = saved.RelayGroupChatToServer };
        var relayEvents = new CheckBox { Content = "转发 ServerBridge 事件到群", IsChecked = saved.RelayServerEvents };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("OneBot 连接", null));
        form.Children.Add(Fields(("WebSocket 地址", ws), ("Access Token", token), ("重连间隔（秒）", reconnect)));
        form.Children.Add(Heading("权限和实例", null));
        form.Children.Add(Fields(("群号", groups), ("管理员 QQ", admins), ("实例绑定（实例 ID=群号）", bindings)));
        form.Children.Add(new StackPanel { Spacing = 6, Children = { autoStart, relayChat, relayEvents } });
        var cancel = new Button { Content = "取消", MinWidth = 72 };
        var save = new Button { Content = "保存", MinWidth = 88 };
        cancel.Click += (_, _) => ui.CloseDrawer();
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new BotSettings
                {
                    WebSocketUrl = Text(ws), AccessToken = Text(token), GroupIds = ParseLongs(Text(groups)).ToList(), AdminIds = ParseLongs(Text(admins)).ToList(),
                    Bindings = ParseBindings(Text(bindings)), ReconnectIntervalSeconds = Math.Clamp(int.TryParse(Text(reconnect), out var seconds) ? seconds : 5, 1, 300),
                    AutoStart = autoStart.IsChecked == true, RelayGroupChatToServer = relayChat.IsChecked == true, RelayServerEvents = relayEvents.IsChecked == true
                };
                await SaveSettingsAsync(next);
                ui.CloseDrawer();
                status.Text = "配置已保存。";
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        form.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { cancel, save } });
        ui.OpenDrawer("QQ 机器人配置", new ScrollViewer { Content = form, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
    }

    private async Task<BotSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        var path = SettingsPath;
        if (!File.Exists(path)) return new BotSettings();
        try { return JsonSerializer.Deserialize<BotSettings>(await File.ReadAllTextAsync(path, cancellationToken), JsonOptions) ?? new BotSettings(); }
        catch (JsonException) { return new BotSettings(); }
    }

    private async Task SaveSettingsAsync(BotSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var temporary = SettingsPath + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporary, SettingsPath, true);
    }

    private string SettingsPath => Path.Combine(_api?.DataDirectory ?? AppContext.BaseDirectory, "settings.json");

    private void Log(string message, string level = "Information")
    {
        _api?.Log(message, level);
        lock (_logGate)
        {
            if (_output.Count >= 300) _output.Dequeue();
            _output.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }

    private InstanceProfile? ResolveProfile(BotSettings settings, long groupId, IReadOnlyList<InstanceProfile> profiles)
    {
        var id = settings.Bindings.FirstOrDefault(x => x.GroupId == groupId)?.ProfileId;
        return profiles.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? (profiles.Count == 1 ? profiles[0] : null);
    }

    private static (string Command, string Arguments) ParseCommand(string message)
    {
        var value = message.Trim();
        if (!value.StartsWith('/')) return (string.Empty, string.Empty);
        var space = value.IndexOf(' ');
        var command = (space < 0 ? value[1..] : value[1..space]).Trim().ToLowerInvariant();
        var args = space < 0 ? string.Empty : value[(space + 1)..].Trim();
        return (command, args);
    }

    private static string ExtractMessage(JsonObject payload)
    {
        var raw = Text(payload["raw_message"]);
        if (!string.IsNullOrWhiteSpace(raw)) return raw;
        if (payload["message"] is JsonArray array)
            return string.Concat(array.Select(item => item is JsonObject node && Text(node["type"]) == "text" ? Text(node["data"]?["text"]) : string.Empty));
        return Text(payload["message"]);
    }

    private static string HelpText() => "/help\n/send <指令>\n/server status|players|password|start|stop [实例]\n/bind <实例 ID或名称>\n/myinfo\n/tp <设置点>\n/modslist";
    private static string Limit(string text, int max) => text.Length <= max ? text : text[..Math.Max(0, max - 1)] + "…";
    private static string Text(JsonNode? node) => node?.ToString() ?? string.Empty;
    private static long Number(JsonNode? node) => long.TryParse(Text(node), out var value) ? value : 0;
    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
    private static IReadOnlyList<long> ParseLongs(string text) => text.Split([',', '，', ';', '；', '\n', '\r', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => long.TryParse(x, out var id) ? id : 0).Where(x => x > 0).Distinct().ToArray();
    private static List<BindingSetting> ParseBindings(string text) => text.Split(['\n', '\r', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line => line.Split('=', 2)).Where(parts => parts.Length == 2 && long.TryParse(parts[1].Trim(), out var group) && group > 0 && !string.IsNullOrWhiteSpace(parts[0])).Select(parts => new BindingSetting { ProfileId = parts[0].Trim(), GroupId = long.Parse(parts[1].Trim()) }).ToList();
    private static StackPanel Caption(string title, Control control) => new() { Spacing = 4, Children = { new TextBlock { Text = title, Foreground = Brushes.Gray }, control } };
    private static StackPanel Fields(params (string Label, Control Control)[] fields) { var stack = new StackPanel { Spacing = 8 }; foreach (var field in fields) stack.Children.Add(Caption(field.Label, field.Control)); return stack; }
    private static DockPanel Heading(string title, Control? trailing) { var panel = new DockPanel { LastChildFill = true }; if (trailing is not null) { DockPanel.SetDock(trailing, Dock.Right); panel.Children.Add(trailing); } panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold }); return panel; }

    private sealed class BotSettings
    {
        public string WebSocketUrl { get; set; } = "ws://127.0.0.1:3001/";
        public string AccessToken { get; set; } = string.Empty;
        public List<long> GroupIds { get; set; } = [];
        public List<long> AdminIds { get; set; } = [];
        public List<BindingSetting> Bindings { get; set; } = [];
        public int ReconnectIntervalSeconds { get; set; } = 5;
        public bool AutoStart { get; set; }
        public bool RelayGroupChatToServer { get; set; } = true;
        public bool RelayServerEvents { get; set; } = true;
    }

    private sealed class BindingSetting
    {
        public string ProfileId { get; set; } = string.Empty;
        public long GroupId { get; set; }
    }

    private sealed class OneBotClient : IAsyncDisposable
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
                if (!string.Equals(Text(response["status"]), "ok", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"OneBot 动作失败：{Text(response["msg"])}");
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
                var echo = Text(payload["echo"]);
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
}
