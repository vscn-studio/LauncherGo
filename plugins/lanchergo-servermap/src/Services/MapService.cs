using System.Net;
using System.Text;
using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Configuration;

namespace LauncherGo.ServerMap.Services;

internal sealed class MapService(ILauncherGoExtensionApi api)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private HttpListener? _listener;
    private CancellationTokenSource? _mapCts;
    private Task? _mapTask;
    private InstanceProfile? _profile;
    private readonly object _logGate = new();
    private readonly Queue<string> _logLines = new();

    public ExtensionSettingsFile<MapSettingsStore> Settings { get; } = new(api.DataDirectory, () => new MapSettingsStore());
    public string? ActiveProfileId => _mapTask is { IsCompleted: false } ? _profile?.Id : null;

    public async Task<MapSettings> LoadSettingsAsync(InstanceProfile profile) => (await Settings.LoadAsync()).ForProfile(profile.Id);

    public async Task SaveSettingsAsync(InstanceProfile profile, MapSettings settings)
    {
        var store = await Settings.LoadAsync();
        store.Profiles[profile.Id] = settings;
        await Settings.SaveAsync(store);
    }

    public string GetLogText()
    {
        lock (_logGate) return string.Join(Environment.NewLine, _logLines);
    }

    public void Log(string message, string level = "Information")
    {
        api.Log(message, level);
        lock (_logGate)
        {
            if (_logLines.Count >= 300) _logLines.Dequeue();
            _logLines.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }

    public async Task StartAsync(InstanceProfile profile, MapSettings settings, CancellationToken cancellationToken = default)
    {
        await StopAsync(cancellationToken);
        if (!settings.Enabled) throw new InvalidOperationException("请先在配置中启用地图服务。");
        if (settings.ListenPort is < 1 or > 65535) throw new InvalidOperationException("地图端口必须在 1 到 65535 之间。");
        var host = settings.ListenAddress is "0.0.0.0" or "::" ? "+" : settings.ListenAddress;
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://{host}:{settings.ListenPort}/");
        listener.Start();
        _listener = listener;
        _profile = profile;
        _mapCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _mapTask = Task.Run(() => ServeAsync(listener, profile, _mapCts.Token), CancellationToken.None);
        Log($"地图服务已启动：{settings.GetUrl()}（实例 {profile.Name}）。");
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _mapCts?.Cancel();
        try { _listener?.Stop(); } catch { }
        if (_mapTask is not null)
        {
            try { await _mapTask.WaitAsync(TimeSpan.FromSeconds(3), cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (TimeoutException) { Log("等待地图服务停止超时。", "Warning"); }
        }
        _listener?.Close();
        _listener = null;
        _mapTask = null;
        _mapCts?.Dispose();
        _mapCts = null;
        _profile = null;
    }

    private async Task ServeAsync(HttpListener listener, InstanceProfile profile, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && listener.IsListening)
        {
            HttpListenerContext context;
            try { context = await listener.GetContextAsync(); }
            catch (HttpListenerException) when (cancellationToken.IsCancellationRequested || !listener.IsListening) { break; }
            catch (ObjectDisposedException) { break; }
            _ = Task.Run(() => HandleRequestAsync(context, profile, cancellationToken), cancellationToken);
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext context, InstanceProfile profile, CancellationToken cancellationToken)
    {
        try
        {
            context.Response.Headers["Access-Control-Allow-Origin"] = "*";
            switch (context.Request.Url?.AbsolutePath.TrimEnd('/').ToLowerInvariant())
            {
                case "":
                    using (var page = typeof(MapService).Assembly.GetManifestResourceStream("LauncherGo.ServerMap.index.html")!)
                    {
                        context.Response.ContentType = "text/html; charset=utf-8";
                        context.Response.ContentLength64 = page.Length;
                        await page.CopyToAsync(context.Response.OutputStream, cancellationToken);
                    }
                    break;
                case "/api/players":
                    var players = api.Servers.GetOnlinePlayers().Where(x => x.ProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)).Select(x => new
                    {
                        x.PlayerUid, x.PlayerName, x.PingMilliseconds, x.Dimension, x.X, x.Y, x.Z, x.Role, x.GameMode
                    });
                    await WriteAsync(context, JsonSerializer.Serialize(players, JsonOptions), "application/json; charset=utf-8", cancellationToken); break;
                case "/api/status":
                    await WriteAsync(context, JsonSerializer.Serialize(api.Servers.GetCurrentStatus(profile.Id), JsonOptions), "application/json; charset=utf-8", cancellationToken); break;
                case "/health":
                    await WriteAsync(context, "{\"ok\":true}", "application/json; charset=utf-8", cancellationToken); break;
                default:
                    context.Response.StatusCode = 404;
                    await WriteAsync(context, "{\"error\":\"not found\"}", "application/json; charset=utf-8", cancellationToken); break;
            }
        }
        catch (Exception ex)
        {
            Log("地图请求失败：" + ex.Message, "Warning");
            try { context.Response.StatusCode = 500; await WriteAsync(context, "{\"error\":\"internal error\"}", "application/json; charset=utf-8", CancellationToken.None); } catch { }
        }
        finally { context.Response.Close(); }
    }

    private static async Task WriteAsync(HttpListenerContext context, string content, string contentType, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        context.Response.ContentType = contentType;
        context.Response.ContentLength64 = bytes.Length;
        await context.Response.OutputStream.WriteAsync(bytes, cancellationToken);
    }
}
