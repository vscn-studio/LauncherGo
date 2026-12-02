using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.PluginSdk;

namespace LauncherGo.Gateway;

public sealed class GatewayExtension : ILauncherGoExtension
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private ILauncherGoExtensionApi? _api;
    private TcpListener? _listener;
    private CancellationTokenSource? _gatewayCts;
    private Task? _acceptTask;
    private Task? _healthTask;
    private GatewaySettings? _settings;
    private int _activeConnections;
    private long _accepted;
    private long _rejected;
    private long _failed;
    private long _clientBytes;
    private long _backendBytes;
    private readonly ConcurrentDictionary<string, int> _connectionsByIp = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, BackendRuntime> _runtime = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<RouteEntry> _history = new();
    private readonly object _logGate = new();
    private readonly Queue<string> _logs = new();

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("gateway", "TCP 网关", "Network")];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        Log("TCP 网关扩展已加载。");
        var settings = await LoadSettingsAsync(cancellationToken);
        if (settings.AutoStart)
        {
            try { await StartGatewayAsync(settings, cancellationToken); }
            catch (Exception ex) { Log("自动启动网关失败：" + ex.Message, "Error"); }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await StopGatewayAsync(cancellationToken);
        _api?.Log("TCP 网关扩展已停止。");
        _api = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "gateway") throw new ArgumentException("未知页面。", nameof(pageId));
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var logBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 180 };
        var historyBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var body = new StackPanel { Spacing = 12 };
        var refresh = new Button { Content = "刷新", MinWidth = 72 };
        var configure = new Button { Content = "配置", MinWidth = 72 };
        var start = new Button { Content = "启动", MinWidth = 80 };
        var stop = new Button { Content = "停止", MinWidth = 80 };
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto,Auto"), ColumnSpacing = 8 };
        heading.Children.Add(new TextBlock { Text = "TCP 网关", FontSize = 22, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(refresh, 1); Grid.SetColumn(configure, 2); Grid.SetColumn(start, 3); Grid.SetColumn(stop, 4);
        heading.Children.Add(refresh); heading.Children.Add(configure); heading.Children.Add(start); heading.Children.Add(stop);
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 14 };
        root.Children.Add(new StackPanel { Spacing = 8, Children = { heading, status } });
        Grid.SetRow(body, 1); root.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });

        async Task RenderAsync()
        {
            var settings = await LoadSettingsAsync();
            var running = _acceptTask is { IsCompleted: false };
            start.IsEnabled = !running;
            stop.IsEnabled = running;
            status.Text = running
                ? $"运行中 · {_settings?.ListenAddress}:{_settings?.ListenPort} · 活跃连接 {_activeConnections} · 接受 {_accepted} · 拒绝 {_rejected}"
                : $"已停止 · 监听 {settings.ListenAddress}:{settings.ListenPort} · 后端 {settings.Backends.Count}";
            lock (_logGate) logBox.Text = string.Join(Environment.NewLine, _logs);
            historyBox.Text = string.Join(Environment.NewLine, _history.Take(100).Select(x => $"[{x.OccurredAt:HH:mm:ss}] {x.Client} -> {x.Backend} {x.Action} {x.Details}"));
            body.Children.Clear();
            body.Children.Add(Heading("网关状态", null));
            body.Children.Add(new TextBlock { Text = $"客户端→后端 {FormatBytes(_clientBytes)} · 后端→客户端 {FormatBytes(_backendBytes)} · 失败 {_failed}", Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });
            body.Children.Add(Heading("后端", null));
            body.Children.Add(new TextBlock { Text = string.Join(Environment.NewLine, settings.Backends.Select(x => $"{x.Name}  {x.Host}:{x.Port}  {x.State}  权重 {x.Weight}  {(GetHealthy(x.Id) ? "健康" : "离线")}")), TextWrapping = TextWrapping.Wrap });
            body.Children.Add(Heading("路由历史", null));
            body.Children.Add(historyBox);
            body.Children.Add(Heading("运行日志", null));
            body.Children.Add(logBox);
        }

        start.Click += async (_, _) =>
        {
            start.IsEnabled = false;
            try { await StartGatewayAsync(await LoadSettingsAsync()); }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { await RenderAsync(); }
        };
        stop.Click += async (_, _) => { stop.IsEnabled = false; await StopGatewayAsync(); await RenderAsync(); };
        refresh.Click += async (_, _) => await RenderAsync();
        configure.Click += (_, _) => _ = OpenSettingsAsync(api, ui, status, RenderAsync);
        _ = RenderAsync();
        return root;
    }

    private async Task StartGatewayAsync(GatewaySettings settings, CancellationToken cancellationToken = default)
    {
        await StopGatewayAsync(cancellationToken);
        ValidateSettings(settings);
        var address = settings.ListenAddress is "*" or "0.0.0.0" ? IPAddress.Any : IPAddress.Parse(settings.ListenAddress);
        var listener = new TcpListener(address, settings.ListenPort);
        listener.Start();
        _listener = listener;
        _settings = settings;
        _gatewayCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runtime.Clear();
        foreach (var backend in settings.Backends) _runtime[backend.Id] = new BackendRuntime();
        await RefreshHealthAsync(settings, _gatewayCts.Token);
        _acceptTask = Task.Run(() => AcceptLoopAsync(listener, _gatewayCts.Token), CancellationToken.None);
        _healthTask = Task.Run(() => HealthLoopAsync(settings, _gatewayCts.Token), CancellationToken.None);
        Log($"网关已启动：{settings.ListenAddress}:{settings.ListenPort}，后端 {settings.Backends.Count} 个。");
    }

    private async Task StopGatewayAsync(CancellationToken cancellationToken = default)
    {
        _gatewayCts?.Cancel();
        try { _listener?.Stop(); } catch { }
        foreach (var task in new[] { _acceptTask, _healthTask }.Where(x => x is not null))
        {
            try { await task!.WaitAsync(TimeSpan.FromSeconds(4), cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (TimeoutException) { Log("等待网关停止超时。", "Warning"); }
        }
        _listener = null;
        _acceptTask = null;
        _healthTask = null;
        _gatewayCts?.Dispose();
        _gatewayCts = null;
        _settings = null;
        _connectionsByIp.Clear();
        Interlocked.Exchange(ref _activeConnections, 0);
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await listener.AcceptTcpClientAsync(cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException ex) { Log("接受连接失败：" + ex.Message, "Warning"); break; }
            _ = Task.Run(() => HandleClientAsync(client, cancellationToken), cancellationToken);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        var remote = client.Client.RemoteEndPoint as IPEndPoint;
        var ip = remote?.Address ?? IPAddress.None;
        var ipText = ip.ToString();
        var countedActive = false;
        try
        {
            if (_settings is not { } settings || !IsAllowed(ip, settings))
            {
                Interlocked.Increment(ref _rejected);
                AddHistory(ipText, "-", "reject", "访问控制");
                client.Close();
                return;
            }
            if (Volatile.Read(ref _activeConnections) >= settings.MaxConnections)
            {
                Interlocked.Increment(ref _rejected);
                AddHistory(ipText, "-", "reject", "已达到最大连接数");
                client.Close();
                return;
            }
            var ipCount = _connectionsByIp.AddOrUpdate(ipText, 1, (_, count) => count + 1);
            if (ipCount > settings.MaxConnectionsPerIp)
            {
                _connectionsByIp.AddOrUpdate(ipText, 0, (_, count) => Math.Max(0, count - 1));
                Interlocked.Increment(ref _rejected);
                AddHistory(ipText, "-", "reject", "已达到单 IP 连接数");
                client.Close();
                return;
            }
            var backend = SelectBackend(settings);
            if (backend is null)
            {
                _connectionsByIp.AddOrUpdate(ipText, 0, (_, count) => Math.Max(0, count - 1));
                Interlocked.Increment(ref _rejected);
                AddHistory(ipText, "-", "reject", "没有健康后端");
                client.Close();
                return;
            }
            using (client)
            using (var target = new TcpClient())
            {
                client.NoDelay = true;
                using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                connectCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.ConnectTimeoutSeconds, 1, 120)));
                try { await target.ConnectAsync(backend.Host, backend.Port, connectCts.Token); }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref _failed);
                    MarkHealthy(backend.Id, false);
                    AddHistory(ipText, backend.Name, "fail", ex.Message);
                    return;
                }
                Interlocked.Increment(ref _activeConnections);
                countedActive = true;
                Interlocked.Increment(ref _accepted);
                _runtime.GetOrAdd(backend.Id, _ => new BackendRuntime()).Active++;
                AddHistory(ipText, backend.Name, "connect", $"{backend.Host}:{backend.Port}");
                using var relayCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var clientToBackend = CopyAsync(client.GetStream(), target.GetStream(), true, relayCts.Token);
                var backendToClient = CopyAsync(target.GetStream(), client.GetStream(), false, relayCts.Token);
                await Task.WhenAny(clientToBackend, backendToClient);
                relayCts.Cancel();
                try { await Task.WhenAll(clientToBackend, backendToClient); } catch { }
            }
            AddHistory(ipText, backend.Name, "disconnect", "连接关闭");
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _failed);
            Log($"连接 {ipText} 处理失败：{ex.Message}", "Warning");
        }
        finally
        {
            _connectionsByIp.AddOrUpdate(ipText, 0, (_, count) => Math.Max(0, count - 1));
            if (countedActive) Interlocked.Decrement(ref _activeConnections);
        }
    }

    private async Task CopyAsync(NetworkStream source, NetworkStream destination, bool clientToBackend, CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];
        while (!cancellationToken.IsCancellationRequested)
        {
            var count = await source.ReadAsync(buffer.AsMemory(), cancellationToken);
            if (count == 0) break;
            await destination.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
            if (clientToBackend) Interlocked.Add(ref _clientBytes, count); else Interlocked.Add(ref _backendBytes, count);
        }
    }

    private async Task HealthLoopAsync(GatewaySettings settings, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(settings.HealthCheckIntervalSeconds, 1, 300)), cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            await RefreshHealthAsync(settings, cancellationToken);
        }
    }

    private async Task RefreshHealthAsync(GatewaySettings settings, CancellationToken cancellationToken)
    {
        foreach (var backend in settings.Backends.Where(x => x.State is not "Disabled"))
        {
            try
            {
                using var client = new TcpClient();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.ConnectTimeoutSeconds, 1, 120)));
                await client.ConnectAsync(backend.Host, backend.Port, timeout.Token);
                MarkHealthy(backend.Id, true);
            }
            catch { MarkHealthy(backend.Id, false); }
        }
    }

    private BackendSetting? SelectBackend(GatewaySettings settings)
    {
        var candidates = settings.Backends.Where(x => x.State == "Online" && GetHealthy(x.Id)).ToArray();
        if (candidates.Length == 0) return null;
        var total = candidates.Sum(x => Math.Max(1, x.Weight));
        var value = Random.Shared.Next(0, total);
        foreach (var backend in candidates)
        {
            value -= Math.Max(1, backend.Weight);
            if (value < 0) return backend;
        }
        return candidates[^1];
    }

    private static void ValidateSettings(GatewaySettings settings)
    {
        if (settings.ListenPort is < 1 or > 65535) throw new InvalidOperationException("网关监听端口必须在 1 到 65535 之间。");
        if (settings.Backends.Count == 0) throw new InvalidOperationException("至少配置一个网关后端。");
        if (settings.MaxConnections < 1 || settings.MaxConnectionsPerIp < 1) throw new InvalidOperationException("连接限制必须大于 0。");
        foreach (var backend in settings.Backends)
            if (string.IsNullOrWhiteSpace(backend.Host) || backend.Port is < 1 or > 65535) throw new InvalidOperationException($"后端 {backend.Name} 的地址或端口无效。");
    }

    private static bool IsAllowed(IPAddress address, GatewaySettings settings)
    {
        var blocked = ParseRules(settings.BlockListText);
        if (blocked.Any(rule => Matches(address, rule))) return false;
        var allowed = ParseRules(settings.AllowListText);
        return allowed.Count == 0 || allowed.Any(rule => Matches(address, rule));
    }

    private static List<(IPAddress Address, int Prefix)> ParseRules(string text) => text.Split(['\n', '\r', ',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(token =>
    {
        var parts = token.Split('/', 2);
        if (!IPAddress.TryParse(parts[0], out var address)) return (IPAddress.None, -1);
        var maxPrefix = address.GetAddressBytes().Length * 8;
        var prefix = parts.Length == 1 ? maxPrefix : int.TryParse(parts[1], out var value) ? value : -1;
        if (prefix < 0 || prefix > maxPrefix) return (IPAddress.None, -1);
        return (address, prefix);
    }).Where(x => x.Item2 >= 0).ToList();

    private static bool Matches(IPAddress address, (IPAddress Address, int Prefix) rule)
    {
        var left = address.GetAddressBytes();
        var right = rule.Address.GetAddressBytes();
        if (left.Length != right.Length) return false;
        var bytes = rule.Prefix / 8;
        var bits = rule.Prefix % 8;
        for (var index = 0; index < bytes; index++) if (left[index] != right[index]) return false;
        return bits == 0 || (left[bytes] & (byte)(0xff << (8 - bits))) == (right[bytes] & (byte)(0xff << (8 - bits)));
    }

    private void MarkHealthy(string id, bool healthy) => _runtime.GetOrAdd(id, _ => new BackendRuntime()).Healthy = healthy;
    private bool GetHealthy(string id) => _runtime.TryGetValue(id, out var runtime) && runtime.Healthy;
    private void AddHistory(string client, string backend, string action, string details) { while (_history.Count >= 500 && _history.TryDequeue(out _)) { } _history.Enqueue(new RouteEntry(DateTimeOffset.Now, client, backend, action, details)); }
    private void Log(string message, string level = "Information") { _api?.Log(message, level); lock (_logGate) { if (_logs.Count >= 300) _logs.Dequeue(); _logs.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}"); } }
    private string SettingsPath => Path.Combine(_api?.DataDirectory ?? AppContext.BaseDirectory, "settings.json");
    private async Task<GatewaySettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(SettingsPath)) return GatewaySettings.Default();
        try { return JsonSerializer.Deserialize<GatewaySettings>(await File.ReadAllTextAsync(SettingsPath, cancellationToken), JsonOptions) ?? GatewaySettings.Default(); }
        catch (JsonException) { return GatewaySettings.Default(); }
    }
    private async Task SaveSettingsAsync(GatewaySettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var temporary = SettingsPath + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporary, SettingsPath, true);
    }

    private async Task OpenSettingsAsync(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var saved = await LoadSettingsAsync();
        var address = new TextBox { Text = saved.ListenAddress };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = saved.ListenPort, FormatString = "0", Width = 140 };
        var max = new NumericUpDown { Minimum = 1, Maximum = 100000, Value = saved.MaxConnections, FormatString = "0", Width = 140 };
        var perIp = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = saved.MaxConnectionsPerIp, FormatString = "0", Width = 140 };
        var timeout = new NumericUpDown { Minimum = 1, Maximum = 120, Value = saved.ConnectTimeoutSeconds, FormatString = "0", Width = 140 };
        var health = new NumericUpDown { Minimum = 1, Maximum = 300, Value = saved.HealthCheckIntervalSeconds, FormatString = "0", Width = 140 };
        var allow = new TextBox { Text = saved.AllowListText, AcceptsReturn = true, MinHeight = 60 };
        var block = new TextBox { Text = saved.BlockListText, AcceptsReturn = true, MinHeight = 60 };
        var backends = new TextBox { Text = string.Join(Environment.NewLine, saved.Backends.Select(FormatBackend)), AcceptsReturn = true, MinHeight = 150 };
        var autoStart = new CheckBox { Content = "扩展启动时自动启动网关", IsChecked = saved.AutoStart };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("监听和限制", null));
        form.Children.Add(Fields(("监听地址", address), ("监听端口", port), ("最大连接数", max), ("单 IP 最大连接数", perIp), ("连接超时（秒）", timeout), ("健康检查间隔（秒）", health)));
        form.Children.Add(Heading("访问控制", null));
        form.Children.Add(Fields(("白名单（每行一个 IP 或 CIDR）", allow), ("黑名单（每行一个 IP 或 CIDR）", block)));
        form.Children.Add(Heading("后端（名称|地址|端口|权重|状态|实例 ID）", null));
        form.Children.Add(backends);
        form.Children.Add(autoStart);
        var cancel = new Button { Content = "取消", MinWidth = 72 };
        var save = new Button { Content = "保存", MinWidth = 88 };
        cancel.Click += (_, _) => ui.CloseDrawer();
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new GatewaySettings
                {
                    ListenAddress = Text(address), ListenPort = (int)(port.Value ?? 42421), MaxConnections = (int)(max.Value ?? 200),
                    MaxConnectionsPerIp = (int)(perIp.Value ?? 4), ConnectTimeoutSeconds = (int)(timeout.Value ?? 8),
                    HealthCheckIntervalSeconds = (int)(health.Value ?? 5), AllowListText = Text(allow), BlockListText = Text(block),
                    Backends = ParseBackends(Text(backends)), AutoStart = autoStart.IsChecked == true
                };
                ValidateSettings(next);
                await SaveSettingsAsync(next);
                ui.CloseDrawer();
                status.Text = "配置已保存，监听参数将在下次启动时生效。";
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        form.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { cancel, save } });
        ui.OpenDrawer("TCP 网关配置", new ScrollViewer { Content = form, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
    }

    private static string FormatBackend(BackendSetting backend) => string.Join('|', backend.Name, backend.Host, backend.Port, backend.Weight, backend.State, backend.ProfileId);
    private static List<BackendSetting> ParseBackends(string text) => text.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line => line.Split('|')).Where(parts => parts.Length >= 3 && int.TryParse(parts[2].Trim(), out var port) && port > 0).Select(parts => new BackendSetting
    {
        Id = Guid.NewGuid().ToString("N"), Name = parts[0].Trim(), Host = parts[1].Trim(), Port = int.Parse(parts[2].Trim()),
        Weight = parts.Length > 3 && int.TryParse(parts[3], out var weight) ? Math.Max(1, weight) : 1,
        State = parts.Length > 4 && parts[4].Trim() is "Draining" or "Disabled" ? parts[4].Trim() : "Online",
        ProfileId = parts.Length > 5 ? parts[5].Trim() : string.Empty
    }).ToList();
    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
    private static string FormatBytes(long value) => value switch { < 1024 => value + " B", < 1024 * 1024 => $"{value / 1024d:0.0} KiB", _ => $"{value / 1024d / 1024d:0.0} MiB" };
    private static StackPanel Caption(string title, Control control) => new() { Spacing = 4, Children = { new TextBlock { Text = title, Foreground = Brushes.Gray }, control } };
    private static StackPanel Fields(params (string Label, Control Control)[] fields) { var stack = new StackPanel { Spacing = 8 }; foreach (var field in fields) stack.Children.Add(Caption(field.Label, field.Control)); return stack; }
    private static DockPanel Heading(string title, Control? trailing) { var panel = new DockPanel { LastChildFill = true }; if (trailing is not null) { DockPanel.SetDock(trailing, Dock.Right); panel.Children.Add(trailing); } panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold }); return panel; }

    private sealed class GatewaySettings
    {
        public bool AutoStart { get; set; }
        public string ListenAddress { get; set; } = "0.0.0.0";
        public int ListenPort { get; set; } = 42421;
        public int MaxConnections { get; set; } = 200;
        public int MaxConnectionsPerIp { get; set; } = 4;
        public int ConnectTimeoutSeconds { get; set; } = 8;
        public int HealthCheckIntervalSeconds { get; set; } = 5;
        public string AllowListText { get; set; } = string.Empty;
        public string BlockListText { get; set; } = string.Empty;
        public List<BackendSetting> Backends { get; set; } = [];
        public static GatewaySettings Default() => new() { Backends = [new BackendSetting { Name = "默认服务器", Host = "127.0.0.1", Port = 42420 }] };
    }
    private sealed class BackendSetting
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "服务器";
        public string Host { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 42420;
        public int Weight { get; set; } = 1;
        public string State { get; set; } = "Online";
        public string ProfileId { get; set; } = string.Empty;
    }
    private sealed class BackendRuntime
    {
        public bool Healthy { get; set; }
        public int Active { get; set; }
    }
    private sealed record RouteEntry(DateTimeOffset OccurredAt, string Client, string Backend, string Action, string Details);
}
