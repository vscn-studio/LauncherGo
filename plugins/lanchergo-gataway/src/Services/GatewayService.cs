using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using LauncherGo.PluginSdk;
using LauncherGo.Gateway.Configuration;

namespace LauncherGo.Gateway.Services;

internal sealed class GatewayService(ILauncherGoExtensionApi api)
{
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

    public ExtensionSettingsFile<GatewaySettings> Settings { get; } = new(api.DataDirectory, GatewaySettings.Default);

    public GatewayStatus GetStatus() => new(
        _acceptTask is { IsCompleted: false } && _settings is { } settings ? $"{settings.ListenAddress}:{settings.ListenPort}" : null,
        _activeConnections, _accepted, _rejected, _failed, _clientBytes, _backendBytes);

    public IEnumerable<RouteEntry> RecentRoutes => _history.Take(100);

    public string GetLogText()
    {
        lock (_logGate) return string.Join(Environment.NewLine, _logs);
    }

    public async Task StartAsync(GatewaySettings settings, CancellationToken cancellationToken = default)
    {
        await StopAsync(cancellationToken);
        settings.Validate();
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

    public async Task StopAsync(CancellationToken cancellationToken = default)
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
            if (_settings is not { } settings || !GatewayAccessRules.Allow(ip, settings))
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

    private void MarkHealthy(string id, bool healthy) => _runtime.GetOrAdd(id, _ => new BackendRuntime()).Healthy = healthy;
    public bool GetHealthy(string id) => _runtime.TryGetValue(id, out var runtime) && runtime.Healthy;

    private void AddHistory(string client, string backend, string action, string details)
    {
        while (_history.Count >= 500 && _history.TryDequeue(out _)) { }
        _history.Enqueue(new RouteEntry(DateTimeOffset.Now, client, backend, action, details));
    }

    public void Log(string message, string level = "Information")
    {
        api.Log(message, level);
        lock (_logGate)
        {
            if (_logs.Count >= 300) _logs.Dequeue();
            _logs.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }

    private sealed class BackendRuntime
    {
        public bool Healthy { get; set; }
        public int Active { get; set; }
    }
}
