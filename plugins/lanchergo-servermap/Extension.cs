using System.Net;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;

namespace LauncherGo.ServerMap;

public sealed class ServerMapExtension : ILauncherGoExtension
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private ILauncherGoExtensionApi? _api;
    private HttpListener? _listener;
    private CancellationTokenSource? _mapCts;
    private Task? _mapTask;
    private InstanceProfile? _profile;
    private readonly object _logGate = new();
    private readonly Queue<string> _logLines = new();

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("servermap", "服务器地图", "Map")];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        Log("ServerMap 扩展已加载。");
        var profiles = api.Instances.GetProfiles();
        var settings = await LoadStoreAsync(cancellationToken);
        var autoProfile = profiles.FirstOrDefault(profile => settings.ForProfile(profile.Id).AutoStart)
            ?? (settings.AutoStart && profiles.Count > 0 ? profiles[0] : null);
        if (autoProfile is not null)
        {
            try { await StartMapAsync(autoProfile, settings.ForProfile(autoProfile.Id), cancellationToken); }
            catch (Exception ex) { Log("自动启动地图失败：" + ex.Message, "Error"); }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await StopMapAsync(cancellationToken);
        _api?.Log("ServerMap 扩展已停止。");
        _api = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "servermap") throw new ArgumentException("未知页面。", nameof(pageId));
        var profiles = api.Instances.GetProfiles();
        var picker = new ComboBox { ItemsSource = profiles, SelectedIndex = profiles.Count > 0 ? 0 : -1, HorizontalAlignment = HorizontalAlignment.Stretch };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var url = new TextBox { IsReadOnly = true };
        var players = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 160 };
        var logs = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var body = new StackPanel { Spacing = 12 };
        var refresh = new Button { Content = "刷新", MinWidth = 72 };
        var configure = new Button { Content = "配置", MinWidth = 72 };
        var start = new Button { Content = "启动", MinWidth = 80 };
        var stop = new Button { Content = "停止", MinWidth = 80 };
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto,Auto"), ColumnSpacing = 8 };
        heading.Children.Add(new TextBlock { Text = "服务器地图", FontSize = 22, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(refresh, 1); Grid.SetColumn(configure, 2); Grid.SetColumn(start, 3); Grid.SetColumn(stop, 4);
        heading.Children.Add(refresh); heading.Children.Add(configure); heading.Children.Add(start); heading.Children.Add(stop);
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 14 };
        root.Children.Add(new StackPanel { Spacing = 8, Children = { heading, Caption("实例", picker), status } });
        Grid.SetRow(body, 1); root.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });

        InstanceProfile? Selected() => picker.SelectedItem as InstanceProfile;
        async Task RenderAsync()
        {
            body.Children.Clear();
            var profile = Selected();
            var running = _mapTask is { IsCompleted: false } && _profile is not null;
            start.IsEnabled = !running && profile is not null;
            stop.IsEnabled = running;
            if (profile is null)
            {
                status.Text = "没有可用实例。";
                body.Children.Add(Message("请先创建或导入实例。"));
                return;
            }
            var settings = await LoadSettingsAsync(profile);
            status.Text = running && _profile?.Id.Equals(profile.Id, StringComparison.OrdinalIgnoreCase) == true
                ? $"{profile.Name} · 运行中 · {BuildUrl(settings)}"
                : $"{profile.Name} · 已停止 · 监听 {settings.ListenAddress}:{settings.ListenPort}";
            url.Text = BuildUrl(settings);
            var snapshot = api.Servers.GetOnlinePlayers().Where(x => x.ProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
            players.Text = snapshot.Length == 0 ? "当前没有在线玩家。" : string.Join(Environment.NewLine, snapshot.Select(x => $"{x.PlayerName}  {FormatPosition(x)}  Ping {x.PingMilliseconds?.ToString() ?? "-"}ms"));
            lock (_logGate) logs.Text = string.Join(Environment.NewLine, _logLines);
            body.Children.Add(Heading("运行状态", null));
            body.Children.Add(Caption("地图地址", url));
            body.Children.Add(Heading("在线玩家", null));
            body.Children.Add(players);
            body.Children.Add(Heading("运行日志", null));
            body.Children.Add(logs);
        }

        start.Click += async (_, _) =>
        {
            if (Selected() is not { } profile) return;
            start.IsEnabled = false;
            try { await StartMapAsync(profile, await LoadSettingsAsync(profile)); }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { await RenderAsync(); }
        };
        stop.Click += async (_, _) => { stop.IsEnabled = false; await StopMapAsync(); await RenderAsync(); };
        refresh.Click += async (_, _) => await RenderAsync();
        picker.SelectionChanged += async (_, _) => await RenderAsync();
        configure.Click += (_, _) => { if (Selected() is { } profile) _ = OpenSettingsAsync(profile, api, ui, status, RenderAsync); };
        _ = RenderAsync();
        return root;
    }

    private async Task StartMapAsync(InstanceProfile profile, MapSettings settings, CancellationToken cancellationToken = default)
    {
        await StopMapAsync(cancellationToken);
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
        Log($"地图服务已启动：{BuildUrl(settings)}（实例 {profile.Name}）。");
    }

    private async Task StopMapAsync(CancellationToken cancellationToken = default)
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
                    await WriteAsync(context, HtmlPage, "text/html; charset=utf-8", cancellationToken); break;
                case "/api/players":
                    var players = _api!.Servers.GetOnlinePlayers().Where(x => x.ProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)).Select(x => new
                    {
                        x.PlayerUid, x.PlayerName, x.PingMilliseconds, x.Dimension, x.X, x.Y, x.Z, x.Role, x.GameMode
                    });
                    await WriteAsync(context, JsonSerializer.Serialize(players, JsonOptions), "application/json; charset=utf-8", cancellationToken); break;
                case "/api/status":
                    await WriteAsync(context, JsonSerializer.Serialize(_api!.Servers.GetCurrentStatus(profile.Id), JsonOptions), "application/json; charset=utf-8", cancellationToken); break;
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

    private async Task OpenSettingsAsync(InstanceProfile profile, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var saved = await LoadSettingsAsync(profile);
        var enabled = new CheckBox { Content = "启用地图服务", IsChecked = saved.Enabled };
        var address = new TextBox { Text = saved.ListenAddress };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = saved.ListenPort, FormatString = "0", Width = 140 };
        var publicUrl = new TextBox { Text = saved.PublicUrl };
        var autoStart = new CheckBox { Content = "扩展启动时自动启动首个实例", IsChecked = saved.AutoStart };
        var refresh = new NumericUpDown { Minimum = 2, Maximum = 300, Value = saved.RefreshSeconds, FormatString = "0", Width = 140 };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("地图服务", null));
        form.Children.Add(enabled);
        form.Children.Add(Fields(("监听地址", address), ("监听端口", port), ("公开地址（可选）", publicUrl), ("网页刷新间隔（秒）", refresh)));
        form.Children.Add(autoStart);
        var cancel = new Button { Content = "取消", MinWidth = 72 };
        var save = new Button { Content = "保存", MinWidth = 88 };
        cancel.Click += (_, _) => ui.CloseDrawer();
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new MapSettings
                {
                    Enabled = enabled.IsChecked == true, ListenAddress = Text(address), ListenPort = (int)(port.Value ?? 5081),
                    PublicUrl = Text(publicUrl), AutoStart = autoStart.IsChecked == true, RefreshSeconds = (int)(refresh.Value ?? 10)
                };
                await SaveSettingsAsync(profile, next);
                ui.CloseDrawer();
                status.Text = "配置已保存。";
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        form.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { cancel, save } });
        ui.OpenDrawer($"服务器地图 · {profile.Name}", new ScrollViewer { Content = form, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
    }

    private async Task<MapSettingsStore> LoadStoreAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(SettingsPath)) return new MapSettingsStore();
        try { return JsonSerializer.Deserialize<MapSettingsStore>(await File.ReadAllTextAsync(SettingsPath, cancellationToken), JsonOptions) ?? new MapSettingsStore(); }
        catch (JsonException) { return new MapSettingsStore(); }
    }
    private async Task<MapSettings> LoadSettingsAsync(InstanceProfile profile) => (await LoadStoreAsync()).ForProfile(profile.Id);
    private async Task SaveSettingsAsync(InstanceProfile profile, MapSettings settings)
    {
        var store = await LoadStoreAsync(); store.Profiles[profile.Id] = settings;
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var temporary = SettingsPath + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(store, JsonOptions));
        File.Move(temporary, SettingsPath, true);
    }
    private string SettingsPath => Path.Combine(_api?.DataDirectory ?? AppContext.BaseDirectory, "settings.json");
    private static string BuildUrl(MapSettings settings) => string.IsNullOrWhiteSpace(settings.PublicUrl) ? $"http://{settings.ListenAddress}:{settings.ListenPort}/" : settings.PublicUrl.TrimEnd('/') + "/";
    private static string FormatPosition(ServerOnlinePlayerInfo player) => player.X.HasValue ? $"({player.X:0}, {player.Y:0}, {player.Z:0})" : "位置未知";
    private void Log(string message, string level = "Information") { _api?.Log(message, level); lock (_logGate) { if (_logLines.Count >= 300) _logLines.Dequeue(); _logLines.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}"); } }
    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
    private static StackPanel Caption(string title, Control control) => new() { Spacing = 4, Children = { new TextBlock { Text = title, Foreground = Brushes.Gray }, control } };
    private static StackPanel Fields(params (string Label, Control Control)[] fields) { var stack = new StackPanel { Spacing = 8 }; foreach (var field in fields) stack.Children.Add(Caption(field.Label, field.Control)); return stack; }
    private static DockPanel Heading(string title, Control? trailing) { var panel = new DockPanel { LastChildFill = true }; if (trailing is not null) { DockPanel.SetDock(trailing, Dock.Right); panel.Children.Add(trailing); } panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold }); return panel; }
    private static TextBlock Message(string text) => new() { Text = text, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap };

    private const string HtmlPage = """
<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>LauncherGo ServerMap</title>
<style>body{font:16px system-ui,sans-serif;margin:0;background:#10161d;color:#e8eef5}header{padding:18px 22px;background:#1b2733;position:sticky;top:0}main{padding:18px 22px;max-width:1100px;margin:auto}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(230px,1fr));gap:12px}.card{border:1px solid #344454;background:#17212b;padding:14px;border-radius:6px}table{width:100%;border-collapse:collapse}td,th{padding:9px;border-bottom:1px solid #344454;text-align:left}small{color:#9db0c2}</style></head>
<body><header><strong>LauncherGo ServerMap</strong><div id="status"><small>读取中...</small></div></header><main><div class="grid" id="cards"></div><div class="card"><table><thead><tr><th>玩家</th><th>位置</th><th>维度</th><th>Ping</th><th>角色</th></tr></thead><tbody id="players"></tbody></table></div></main>
<script>async function refresh(){try{const [s,p]=await Promise.all([fetch('/api/status').then(x=>x.json()),fetch('/api/players').then(x=>x.json())]);document.querySelector('#status').textContent=(s.isRunning?'运行中':'已停止')+' · 在线 '+(p.length);document.querySelector('#cards').innerHTML='<div class="card"><small>服务器</small><br>'+((s.message||'未提供状态'))+'</div><div class="card"><small>更新时间</small><br>'+new Date().toLocaleString()+'</div>';document.querySelector('#players').innerHTML=p.map(x=>'<tr><td>'+esc(x.playerName)+'</td><td>'+pos(x)+'</td><td>'+esc(x.dimension??'-')+'</td><td>'+esc(x.pingMilliseconds??'-')+' ms</td><td>'+esc(x.role||'-')+'</td></tr>').join('')||'<tr><td colspan="5">暂无在线玩家</td></tr>'}catch(e){document.querySelector('#status').textContent='读取失败'}}function esc(x){return String(x).replace(/[&<>\"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','\"':'&quot;',"'":'&#39;'}[c]))}function pos(x){return x.x==null?'未知':'('+[x.x,x.y,x.z].map(v=>Number(v).toFixed(0)).join(', ')+')'}refresh();setInterval(refresh,10000)</script></body></html>
""";

    private sealed class MapSettingsStore
    {
        public Dictionary<string, MapSettings> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public bool AutoStart { get; set; }
        public MapSettings ForProfile(string id) => Profiles.TryGetValue(id, out var settings) ? settings : new MapSettings { AutoStart = AutoStart };
    }
    private sealed class MapSettings
    {
        public bool Enabled { get; set; } = true;
        public string ListenAddress { get; set; } = "127.0.0.1";
        public int ListenPort { get; set; } = 5081;
        public string PublicUrl { get; set; } = string.Empty;
        public bool AutoStart { get; set; }
        public int RefreshSeconds { get; set; } = 10;
    }
}
