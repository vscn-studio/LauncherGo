using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private Task OpenHosting(RemoteConnection connection, string title, Func<HostingDrawer, Task> load, Func<Task>? back = null)
    {
        if (_selectedRemote != connection || _remoteInfo?.AllowHosting != true) return Task.CompletedTask;
        var drawer = new HostingDrawer(this, connection, title, load, back);
        return drawer.Open();
    }

    private sealed class HostingDrawer
    {
        private readonly LauncherMainWindow _window;
        private readonly RemoteConnection _connection;
        private readonly string _title;
        private readonly Func<HostingDrawer, Task> _load;
        private readonly Grid _root = new() { RowDefinitions = new("Auto,Auto,*"), RowSpacing = 8 };
        private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
        private readonly ScrollViewer _scroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        private readonly WrapPanel _toolbar = new() { ItemSpacing = 8, LineSpacing = 6 };
        private bool _busy;
        public StackPanel Body { get; private set; } = new();
        public IRemoteHostingClient Api { get; }
        public CancellationToken Token => _window._networkLifetime.Token;
        public bool Active => _window._selectedRemote == _connection && _window.AdministrationDrawerContent.Content == _root;

        public HostingDrawer(LauncherMainWindow window, RemoteConnection connection, string title, Func<HostingDrawer, Task> load, Func<Task>? back)
        {
            _window = window;
            _connection = connection;
            _title = connection.Name + " / " + title;
            _load = load;
            Api = window._remote.Hosting(connection);
            if (back != null) _toolbar.Children.Add(window.DetailButton(LucideIconKind.ArrowLeft, window.L("返回", "Back"), back));
            _toolbar.Children.Add(window.DetailButton(LucideIconKind.RefreshCw, window.L("刷新", "Refresh"), Refresh));
            Grid.SetRow(_status, 1);
            Grid.SetRow(_scroll, 2);
            _root.Children.Add(_toolbar);
            _root.Children.Add(_status);
            _root.Children.Add(_scroll);
        }
        public async Task Open()
        {
            _window.OpenAdministrationDrawer(_title, _root);
            await Refresh();
        }
        private Task Refresh() => Run(_window.L("加载中…", "Loading…"), () => Task.CompletedTask, true);
        public Button Button(string label, Func<Task> action, bool reload = true) =>
            RemoteButton(label, () => Run(label, action, reload));
        public Button Icon(LucideIconKind kind, string label, Func<Task> action, bool reload = true) =>
            _window.DetailButton(kind, label, () => Run(label, action, reload));
        public Button Remove(string label, string target, Func<Task> action) =>
            _window.DeleteButton(label, _title + Environment.NewLine + target, () => Run(label, action, true));
        public bool Current => Active && _window._remoteInfo?.AllowHosting == true;

        private async Task Run(string label, Func<Task> action, bool reload)
        {
            if (!Current || _busy) return;
            _busy = true;
            _root.IsEnabled = false;
            _status.Text = label;
            try
            {
                await action();
                if (!Current) return;
                if (reload)
                {
                    Body = new StackPanel { Spacing = 10 };
                    await _load(this);
                    if (!Current) return;
                    _scroll.Content = Body;
                }
                _status.Text = "";
            }
            catch (OperationCanceledException) when (Token.IsCancellationRequested) { }
            catch (Exception ex) { if (Active) _status.Text = ex.Message; }
            finally { _root.IsEnabled = true; _busy = false; }
        }
    }

    private static WrapPanel RemoteActions(params Control[] controls)
    {
        var actions = new WrapPanel { ItemSpacing = 8, LineSpacing = 4 };
        foreach (var control in controls) actions.Children.Add(control);
        return actions;
    }
    private static TextBlock RemoteText(string value) => new() { Text = value, TextWrapping = TextWrapping.Wrap };
    private static TextBox RemoteTextEditor(string value) => new() { Text = value, AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 420 };
    private async Task PickRemoteUpload(HostingDrawer d, string label, string[] patterns, Func<string, Stream, CancellationToken, Task> upload)
    {
        var path = await PickNetworkFile(label, patterns);
        if (path == null || !d.Current) return;
        await using var input = File.OpenRead(path);
        await upload(Path.GetFileName(path), input, d.Token);
    }

    private Task OpenRemoteFrp(RemoteConnection c) => OpenHosting(c, "FRP", async d =>
    {
        var profiles = await d.Api.FrpAsync(d.Token);
        d.Body.Children.Add(RemoteActions(d.Button(L("新建启动配置", "New launch profile"), () => EditRemoteFrp(c, null), false),
            d.Button(L("导入 FRP 配置", "Import FRP configuration"), () => PickRemoteUpload(d, L("选择 FRP 配置文件", "Select FRP configuration"),
                ["*.toml", "*.ini", "*.json", "*.yaml", "*.yml", "*.conf", "*.cfg"], d.Api.ImportFrpAsync))));
        foreach (var item in profiles)
        {
            var p = item.Profile;
            d.Body.Children.Add(ListHeading(p.Name,
                d.Icon(item.Status.IsRunning ? LucideIconKind.Square : LucideIconKind.Play, item.Status.IsRunning ? L("停止", "Stop") : L("启动", "Start"),
                    () => d.Api.FrpActionAsync(p.Id, item.Status.IsRunning ? "stop" : "start", d.Token)),
                d.Icon(LucideIconKind.RotateCw, L("重启", "Restart"), () => d.Api.FrpActionAsync(p.Id, "restart", d.Token)),
                d.Icon(LucideIconKind.Pencil, L("编辑启动配置", "Edit launch profile"), () => EditRemoteFrp(c, p), false),
                d.Remove(L("移除启动配置", "Remove launch profile"), p.Name, () => d.Api.FrpActionAsync(p.Id, "remove", d.Token))));
            d.Body.Children.Add(RemoteText((item.Status.IsRunning ? L("运行中", "Running") + $" · PID {item.Status.ProcessId}" : L("已停止", "Stopped")) +
                (p.AutoStart ? " · " + L("自动启动", "Autostart") : "") + Environment.NewLine + p.ExecutablePath));
            if (p.ConfigPath.Length > 0)
                d.Body.Children.Add(d.Button(L("编辑配置文件", "Edit configuration file") + " · " + p.ConfigPath, () => OpenRemoteFrpConfig(c, p), false));
        }
        if (profiles.Length == 0) d.Body.Children.Add(RemoteText(L("暂无 FRP 启动配置", "No FRP launch profiles")));
        else
        {
            async Task<FrpConnections> Read(FrpProfile profile)
            {
                try
                {
                    var config = await d.Api.FrpConfigAsync(profile.Id, d.Token);
                    return ReadFrpConnections(profile, () => config.Value);
                }
                catch (HttpRequestException ex) { return new(profile.Name, null, ex.Message); }
            }
            var connections = new List<FrpConnections>();
            foreach (var batch in FrpConnectionProfiles(profiles.Select(p => p.Profile)).Chunk(4))
            {
                if (!d.Current) return;
                connections.AddRange(await Task.WhenAll(batch.Select(Read)));
            }
            d.Body.Children.Add(ListHeading(L("连接信息", "Connections")));
            d.Body.Children.Add(EditTable(FrpConnectionsTable(connections), 0));
        }
    });

    private Task EditRemoteFrp(RemoteConnection c, FrpProfile? p) => OpenHosting(c, "FRP", d =>
    {
        var name = new TextBox { Text = p?.Name ?? "FRP" };
        d.Body.Children.Add(Caption(L("配置名称", "Profile name"), name));
        var program = new TextBox { Text = p?.ExecutablePath, PlaceholderText = L("留空使用主机工作区中的 frpc", "Leave blank for frpc in the host workspace") };
        d.Body.Children.Add(Caption(L("主机上的 FRP 程序", "FRP executable on host"), program));
        var auto = new CheckBox { Content = L("随启动器启动", "Start with launcher"), IsChecked = p?.AutoStart == true };
        if (p != null) d.Body.Children.Add(auto);
        d.Body.Children.Add(d.Button(L("保存", "Save"), async () =>
        {
            if (p == null) await d.Api.CreateFrpAsync(name.Text ?? "", program.Text ?? "", d.Token);
            else await d.Api.UpdateFrpAsync(new(p, name.Text ?? "", auto.IsChecked == true, program.Text), d.Token);
            if (d.Current) await OpenRemoteFrp(c);
        }, false));
        return Task.CompletedTask;
    }, () => OpenRemoteFrp(c));

    private Task OpenRemoteFrpConfig(RemoteConnection c, FrpProfile p) => OpenHosting(c, "FRP / " + p.Name, async d =>
    {
        var config = await d.Api.FrpConfigAsync(p.Id, d.Token);
        var editor = RemoteTextEditor(config.Value);
        d.Body.Children.Add(Caption(p.ConfigPath, editor));
        d.Body.Children.Add(d.Button(L("保存配置文件", "Save configuration file"),
            () => d.Api.SaveFrpConfigAsync(p.Id, config with { Value = editor.Text ?? "" }, d.Token)));
    }, () => OpenRemoteFrp(c));

    private Task OpenRemoteEasyTier(RemoteConnection c) => OpenHosting(c, "EasyTier", async d =>
    {
        var result = await d.Api.EasyTierAsync(d.Token);
        var runtime = result.Status;
        var room = result.Settings.Value.Room;
        d.Body.Children.Add(ListHeading(runtime.IsRunning ? runtime.IsReady ? L("已就绪", "Ready") : L("启动中", "Starting") : L("已停止", "Stopped"),
            d.Icon(runtime.IsRunning ? LucideIconKind.Square : LucideIconKind.Play, runtime.IsRunning ? L("停止", "Stop") : L("启动", "Start"),
                () => d.Api.EasyTierActionAsync(runtime.IsRunning ? "stop" : "start", d.Token)),
            d.Icon(LucideIconKind.RotateCw, L("重启", "Restart"), () => d.Api.EasyTierActionAsync("restart", d.Token))));
        if (runtime.LastError.Length > 0) d.Body.Children.Add(RemoteText(runtime.LastError));
        if (runtime.IsRunning)
        {
            d.Body.Children.Add(RemoteText($"PID {runtime.ProcessId} · " + string.Format(L("节点 {0} · 玩家 {1}", "Peers {0} · Players {1}"), runtime.ConnectedPeerCount, runtime.ConnectedPlayerCount)));
            foreach (var (label, value) in new[] { (L("房间码", "Room code"), runtime.RoomCode), (L("游戏地址", "Game address"), runtime.GameAddress) })
                if (value.Length > 0) d.Body.Children.Add(ShareField(label, new TextBox { Text = value, IsReadOnly = true }));
        }
        var prefix = new TextBox { Text = room.RoomPrefix };
        var name = new TextBox { Text = room.NetworkName };
        var secret = new TextBox { Text = room.NetworkSecret, PasswordChar = '●' };
        var hostname = new TextBox { Text = room.Hostname };
        var ip = new TextBox { Text = room.Ipv4Address };
        var port = new NumericUpDown { Value = room.GamePort, Minimum = 1, Maximum = 65535, FormatString = "0" };
        d.Body.Children.Add(EasyFields(2, 160, Caption(L("房间前缀", "Room prefix"), prefix), Caption(L("主机名", "Hostname"), hostname),
            Caption(L("网络名称", "Network name"), name), Caption(L("网络密钥", "Network secret"), secret),
            Caption(L("虚拟 IPv4", "Virtual IPv4"), ip), Caption(L("游戏端口", "Game port"), port)));
        var peers = RemoteTextEditor(room.PeerNodesText);
        d.Body.Children.Add(Caption(L("引导节点与订阅（每行一个）", "Bootstrap peers and subscriptions (one per line)"), peers));
        CheckBox Option(string label, bool value) => new() { Content = label, IsChecked = value };
        var auto = Option(L("随启动器启动", "Start with launcher"), result.Settings.Value.AutoStart);
        var udp = Option("UDP", room.EnableUdp);
        var latency = Option(L("低延迟优先", "Prefer low latency"), room.LatencyFirst);
        var compression = Option(L("压缩", "Compression"), room.Compression);
        var kcp = Option(L("KCP 代理", "KCP proxy"), room.EnableKcpProxy);
        d.Body.Children.Add(RemoteActions(auto, udp, latency, compression, kcp));
        d.Body.Children.Add(d.Button(L("保存房间设置", "Save room settings"), () =>
        {
            var next = room with { RoomPrefix = prefix.Text?.Trim() ?? "", NetworkName = name.Text?.Trim() ?? "", NetworkSecret = secret.Text?.Trim() ?? "",
                Hostname = hostname.Text?.Trim() ?? "", Ipv4Address = ip.Text?.Trim() ?? "", GamePort = (int)(port.Value ?? 0),
                PeerNodesText = peers.Text ?? "", EnableUdp = udp.IsChecked == true, LatencyFirst = latency.IsChecked == true,
                Compression = compression.IsChecked == true, EnableKcpProxy = kcp.IsChecked == true };
            return d.Api.SaveEasyTierAsync(result.Settings with { Value = new(next, auto.IsChecked == true) }, d.Token);
        }));
        foreach (var (component, installed) in new[] { ("core", result.CoreInstalled), ("cli", result.CliInstalled) })
        {
            var path = new TextBox { PlaceholderText = L("主机上的程序路径", "Executable path on host") };
            var label = "EasyTier " + component.ToUpperInvariant();
            d.Body.Children.Add(Caption(label + " · " + (installed ? L("已安装", "Installed") : L("未安装", "Missing")), path));
            var import = d.Button(L("从主机导入", "Import from host") + " " + label,
                () => d.Api.ImportEasyTierAsync(component, path.Text ?? "", d.Token));
            import.IsEnabled = !runtime.IsRunning;
            d.Body.Children.Add(import);
        }
    });

    private Task OpenRemoteExtensions(RemoteConnection c) => OpenHosting(c, L("扩展", "Extensions"), async d =>
    {
        var installed = await d.Api.ExtensionsAsync(d.Token);
        d.Body.Children.Add(d.Button(L("浏览扩展库", "Browse catalog"), () => OpenRemoteCatalog(c), false));
        foreach (var e in installed)
        {
            d.Body.Children.Add(ListHeading(e.Name + " · " + e.Version,
                d.Icon(e.Enabled ? LucideIconKind.Square : LucideIconKind.Play, e.Enabled ? L("停用", "Disable") : L("启用", "Enable"),
                    () => d.Api.ExtensionActionAsync(e.Id, e.Enabled ? "disable" : "enable", null, d.Token)),
                d.Icon(LucideIconKind.RotateCw, L("重启", "Restart"), () => d.Api.ExtensionActionAsync(e.Id, "restart", null, d.Token)),
                d.Icon(LucideIconKind.ScrollText, L("日志", "Logs"), () => OpenRemoteExtensionLogs(c, e), false),
                d.Remove(L("卸载扩展", "Uninstall extension"), e.Name, () => d.Api.ExtensionActionAsync(e.Id, "remove", null, d.Token))));
            d.Body.Children.Add(RemoteText(string.Join(Environment.NewLine, new[] { e.Running ? L("运行中", "Running") :
                e.Enabled ? L("已启用", "Enabled") : L("已停用", "Disabled"), e.Description, e.Error }.Where(s => !string.IsNullOrWhiteSpace(s)))));
        }
        if (installed.Length == 0) d.Body.Children.Add(RemoteText(L("主机尚未安装扩展。", "The host has no installed extensions.")));
    });

    private Task OpenRemoteExtensionLogs(RemoteConnection c, RemoteExtension extension) => OpenHosting(c, extension.Name + " / " + L("日志", "Logs"), async d =>
    {
        var entries = await d.Api.ExtensionLogsAsync(extension.Id, d.Token);
        d.Body.Children.Add(new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, Text = entries.Length == 0 ? L("暂无日志", "No logs") :
            string.Join(Environment.NewLine, entries.Select(e => $"{e.Timestamp:yyyy-MM-dd HH:mm:ss zzz} [{e.Level}] {e.Message}")) });
    }, () => OpenRemoteExtensions(c));

    private Task OpenRemoteCatalog(RemoteConnection c) => OpenHosting(c, L("扩展库", "Extension catalog"), async d =>
    {
        var catalog = await d.Api.ExtensionCatalogAsync(d.Token);
        var installed = (await d.Api.ExtensionsAsync(d.Token)).ToDictionary(e => e.Id);
        if (catalog.IsPartial) d.Body.Children.Add(RemoteText(L("部分扩展未能获取最新信息。", "Some catalog entries could not be refreshed.")));
        foreach (var e in catalog.Entries)
        {
            installed.TryGetValue(e.Id, out var local);
            var install = d.Button(local == null ? L("安装", "Install") : local.Version == e.Version ? L("已安装", "Installed") : L("更新", "Update"),
                () => d.Api.ExtensionActionAsync(e.Id, "install", e.Version, d.Token));
            install.IsEnabled = local?.Version != e.Version;
            d.Body.Children.Add(ListHeading(e.Name + " · " + e.Version, install));
            d.Body.Children.Add(RemoteText(e.Description));
        }
    }, () => OpenRemoteExtensions(c));
}
