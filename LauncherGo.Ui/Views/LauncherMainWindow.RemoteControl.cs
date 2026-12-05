using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IRemoteControlService _remote;
    private RemoteConnection? _selectedRemote;
    private RemoteHostInfo? _remoteInfo;
    private string? _remoteError;
    private int _remoteRead;
    private DateTime _nextRemoteRead;
    private bool _settingHost;
    private bool _remoteWriting;
    private CancellationTokenSource? _remoteLoad;
    private string RemoteWorkspace => _activeWorkspace ?? _preferencesService.Load().WorkspaceRoot;

    private static Button RemoteButton(string label, Func<Task> click)
    {
        var button = new Button { Content = label };
        button.Click += async (_, _) => { button.IsEnabled = false; try { await click(); } finally { button.IsEnabled = true; } };
        return button;
    }

    private void BuildRemoteAgentPane(StackPanel page)
    {
        var workspace = RemoteWorkspace;
        var settings = _remote.Settings(workspace);
        var ip = new TextBox { Text = settings.ListenAddress };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = settings.Port, FormatString = "0" };
        var access = new ComboBox { ItemsSource = new[] { L("只读", "Read only"), L("实例管理", "Instance management"), L("完全托管", "Full hosting") },
            SelectedIndex = settings.AllowHosting ? 2 : settings.AllowManagement ? 1 : 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        var description = new TextBlock { TextWrapping = TextWrapping.Wrap };
        void Explain() => description.Text = access.SelectedIndex switch
        {
            2 => L("完全托管密钥可管理实例、安装包、模组、存档、计划任务、FRP、EasyTier 和扩展。请将此密钥复制到需要托管权限的控制端。", "The hosting key grants access to instances, packages, mods, saves, schedules, FRP, EasyTier and extensions. Copy this key to the managing computer."),
            1 => L("可创建和启停实例、发送游戏指令，并查看日志和模组。", "Create and control instances, send game commands, and view logs and mods."),
            _ => L("可查看实例状态、日志和模组。", "View instance status, logs and mods.")
        };
        access.SelectionChanged += (_, _) => Explain();
        Explain();
        var fields = new StackPanel { Spacing = 8, Children = {
            EasyFields(3, 150, Caption(L("监听 IP", "Listen IP"), ip), Caption(L("监听端口", "Listen port"), port),
                Caption(L("连接权限", "Access"), access)), description } };
        var toggle = NetworkSwitch("LauncherGo Agent", () => _remote.IsRunning,
            async () => { await _remote.ConfigureAsync(workspace, new(true, ip.Text?.Trim() ?? "", (int)(port.Value ?? 0), access.SelectedIndex > 0, access.SelectedIndex == 2), _networkLifetime.Token); ShowNetworkPane(); },
            async () => { await _remote.ConfigureAsync(workspace, settings with { Enabled = false }, _networkLifetime.Token); ShowNetworkPane(); });
        page.Children.Add(ListHeading("LauncherGo Agent", toggle.Toggle));
        page.Children.Add(fields);
        _paintNetworkStatus = () => { toggle.ShowRunning(_remote.IsRunning); fields.IsEnabled = !_remote.IsRunning; };
        if (!_remote.IsRunning) return;
        var addresses = new[] { settings.ListenAddress };
        if (settings.ListenAddress is "0.0.0.0" or "::")
        {
            var family = settings.ListenAddress == "::" ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork;
            addresses = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(a => a.Address)
                .Where(a => a.AddressFamily == family && !IPAddress.IsLoopback(a) && !a.IsIPv6LinkLocal)
                .Select(a => a.ToString()).Distinct().DefaultIfEmpty(Dns.GetHostName()).ToArray();
        }
        foreach (var address in addresses)
            page.Children.Add(ShareField(L("连接地址", "Connection address"), new TextBox { Text = new UriBuilder("https", address, settings.Port).Uri.GetLeftPart(UriPartial.Authority), IsReadOnly = true }));
        var key = new TextBox { IsReadOnly = true, PasswordChar = '●' };
        page.Children.Add(ShareField(L("配对密钥", "Pairing key"), key));
        _ = RunAction("LauncherGo Agent", async () => key.Text = await _remote.PairingKeyAsync(workspace, false, _networkLifetime.Token));
        var rotate = L("重置配对密钥", "Rotate pairing key");
        page.Children.Add(RemoteButton(rotate, () => NetworkAction(async () =>
        {
            if (await ConfirmationWindow.Ask(this, rotate, L("已保存的远程连接需要输入新密钥。", "Saved connections will need the new key."), rotate, true))
                key.Text = await _remote.PairingKeyAsync(workspace, true, _networkLifetime.Token);
        }, rotate)));
    }

    private void SetRemoteHosts(Guid? selected, RemoteHostInfo? known = null)
    {
        IReadOnlyList<RemoteConnection> saved;
        try { saved = _remote.Connections(RemoteWorkspace); }
        catch (Exception ex) { saved = []; Report(L("读取远程连接失败", "Could not read remote connections"), ex.Message, true); }
        _settingHost = true;
        try
        {
            var choices = saved.Select(c => new ComboBoxItem { Content = c.Name, Tag = c }).Prepend(new ComboBoxItem { Content = L("本机", "This computer") }).ToArray();
            RemoteHostPicker.ItemsSource = choices;
            RemoteHostPicker.SelectedItem = choices.FirstOrDefault(x => x.Tag is RemoteConnection c && c.Id == selected) ?? choices[0];
            RemoteHostPicker.IsVisible = saved.Count > 0;
        }
        finally { _settingHost = false; }
        SelectRemoteHost(known);
    }

    private void OnRemoteHostSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (!_settingHost && RemoteHostPicker.SelectedItem != null) { CloseInstanceDrawers(); SelectRemoteHost(); }
    }

    private void SelectRemoteHost(RemoteHostInfo? known = null)
    {
        _selectedRemote = (RemoteHostPicker.SelectedItem as ComboBoxItem)?.Tag as RemoteConnection;
        _remoteLoad?.Cancel();
        _remoteRead++;
        _remoteInfo = known;
        _remoteError = null;
        var local = _selectedRemote == null;
        LocalInstancesPanel.IsVisible = ProfileColumnsButton.IsVisible = local;
        RemoteInstancesPanel.IsVisible = !local;
        InstancesCreateButton.IsEnabled = local;
        if (!local) RemoteInstancesPanel.Content = null;
        if (_selectedRemote != null && known != null)
        {
            _nextRemoteRead = DateTime.UtcNow.AddSeconds(15);
            RenderRemoteInstances();
        }
        else if (_selectedRemote is { } connection) _ = RefreshRemoteAsync(connection);
        else RemoteInstancesPanel.Content = null;
    }

    private async Task RefreshRemoteAsync(RemoteConnection connection)
    {
        if (connection != _selectedRemote) return;
        _remoteLoad?.Cancel();
        using var load = CancellationTokenSource.CreateLinkedTokenSource(_networkLifetime.Token);
        _remoteLoad = load;
        int read = ++_remoteRead;
        _remoteError = null;
        if (_remoteInfo == null) RenderRemoteInstances();
        try
        {
            var info = await _remote.InspectAsync(connection, load.Token);
            if (read == _remoteRead) _remoteInfo = info;
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested) { }
        catch (Exception ex) { if (read == _remoteRead) { _remoteInfo = null; _remoteError = ex.GetBaseException().Message; } }
        finally
        {
            if (_remoteLoad == load) _remoteLoad = null;
            if (read == _remoteRead) { _nextRemoteRead = DateTime.UtcNow.AddSeconds(15); RenderRemoteInstances(); }
        }
    }

    private void OnAddRemoteConnection(object? sender, RoutedEventArgs e) => OpenRemoteConnection(null);

    private void OpenRemoteConnection(RemoteConnection? existing)
    {
        var workspace = RemoteWorkspace;
        var name = new TextBox { Text = existing?.Name };
        var url = new TextBox { Text = existing?.Endpoint, PlaceholderText = "https://192.168.1.10:18766" };
        var key = new TextBox { Text = existing?.PairingKey, PasswordChar = '●' };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = L(
            "在主机的「网络服务 → 远程控制」开启 LauncherGo Agent，然后复制连接地址和配对密钥。",
            "On the host, enable LauncherGo Agent under Network services → Remote control, then copy its address and pairing key.") };
        var form = new StackPanel { Spacing = 12, Children = { hint, Caption(L("连接名称", "Connection name"), name),
            Caption(L("Agent 地址", "Agent address"), url), Caption(L("配对密钥", "Pairing key"), key), status } };
        var id = existing?.Id ?? Guid.NewGuid();
        int attempt = 0;
        url.TextChanging += (_, _) => { ++attempt; status.Text = ""; };
        key.TextChanging += (_, _) => { ++attempt; status.Text = ""; };
        async Task Connect(bool save)
        {
            var item = new RemoteConnection(id, name.Text?.Trim() ?? "", url.Text?.Trim() ?? "", key.Text?.Trim() ?? "");
            var serial = ++attempt;
            status.Text = L("连接中…", "Connecting…");
            try
            {
                var info = await _remote.InspectAsync(item, _networkLifetime.Token);
                if (serial != attempt || AdministrationDrawerContent.Content != form || workspace != RemoteWorkspace) return;
                if (!save)
                {
                    status.Text = string.Join(" · ", new[] { info.Name, info.Platform, RemoteAccessLabel(info),
                        string.Format(L("{0} 个实例", "{0} instances"), info.Instances.Length) }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    return;
                }
                item = item with { Name = string.IsNullOrWhiteSpace(name.Text) ? info.Name : name.Text.Trim() };
                await _remote.SaveConnectionAsync(workspace, item, _networkLifetime.Token);
                if (AdministrationDrawerContent.Content != form || workspace != RemoteWorkspace) return;
                CloseAdministrationDrawer();
                SetRemoteHosts(item.Id, info);
            }
            catch (Exception ex) { if (serial == attempt) status.Text = L("连接失败", "Connection failed") + " · " + ex.GetBaseException().Message; }
        }
        form.Children.Insert(form.Children.Count - 1, RemoteButton(L("测试连接", "Test connection"), () => Connect(false)));
        var connect = RemoteButton(L("连接", "Connect"), () => Connect(true));
        OpenAdministrationDrawer(existing == null ? L("添加远程连接", "Add remote connection") : L("编辑远程连接", "Edit remote connection"), form, connect);
    }

    private string RemoteAccessLabel(RemoteHostInfo info) => info.AllowHosting ? L("完全托管", "Full hosting")
        : info.AllowManagement ? L("实例管理", "Instance management") : L("只读连接", "Read-only connection");

    private void RenderRemoteInstances()
    {
        if (_selectedRemote is not { } c) return;
        var info = _remoteInfo;
        bool write = info?.AllowManagement == true && !_remoteWriting;
        InstancesCreateButton.IsEnabled = write && info!.Versions.Length > 0;
        var refresh = DetailButton(LucideIconKind.RefreshCw, L("刷新", "Refresh"), () => RefreshRemoteAsync(c));
        var edit = DetailButton(LucideIconKind.Pencil, L("编辑连接", "Edit connection"), () => { OpenRemoteConnection(c); return Task.CompletedTask; });
        var remove = DeleteButton(L("移除远程连接", "Forget connection"), c.Name, async () =>
        {
            await _remote.ForgetAsync(RemoteWorkspace, c.Id, _networkLifetime.Token);
            SetRemoteHosts(null);
        });
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(ListHeading(c.Name + " · " + c.Endpoint, refresh, edit, remove));
        if (info == null) panel.Children.Add(LabeledText(_remoteError ?? L("连接中…", "Connecting…")));
        else
        {
            panel.Children.Add(RemoteText(string.Join(" · ", new[] { info.Name, info.Platform, RemoteAccessLabel(info) }.Where(s => !string.IsNullOrWhiteSpace(s)))));
            if (info.AllowHosting)
            {
                var tools = new WrapPanel { ItemSpacing = 8, LineSpacing = 6 };
                tools.Children.Add(RemoteButton(L("服务端安装包", "Server packages"), () => OpenRemotePackages(c)));
                tools.Children.Add(RemoteButton("FRP", () => OpenRemoteFrp(c)));
                tools.Children.Add(RemoteButton("EasyTier", () => OpenRemoteEasyTier(c)));
                tools.Children.Add(RemoteButton(L("扩展", "Extensions"), () => OpenRemoteExtensions(c)));
                panel.Children.Add(tools);
            }
            else if (!info.SupportsHosting)
                panel.Children.Add(new TextBlock { Text = L("升级主机上的 LauncherGo 后，可启用完全托管。", "Update LauncherGo on the host to enable full hosting."), TextWrapping = TextWrapping.Wrap });
            var table = CreateDetailTable((L("实例", "Instance"), 150), (L("版本", "Version"), 95), (L("状态", "Status"), 100),
                (L("在线玩家", "Players"), 80), (L("操作", "Actions"), info.AllowHosting ? 234 : 174));
            var query = ProfileSearch.Text?.Trim() ?? "";
            foreach (var row in info.Instances.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Id.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                var start = DetailButton(row.Running ? LucideIconKind.Square : LucideIconKind.Play, row.Running ? L("停服", "Stop") : L("开服", "Start"),
                    write ? () => RunRemoteAction(c, row, row.Running ? "stop" : "start") : null);
                var restart = DetailButton(LucideIconKind.RotateCw, L("重启", "Restart"), write && row.Running ? () => RunRemoteAction(c, row, "restart") : null);
                var console = DetailButton(LucideIconKind.Terminal, L("控制台和日志", "Console and logs"), () => OpenRemoteDetails(c, row, false));
                var mods = DetailButton(LucideIconKind.Puzzle, L("模组", "Mods"), () => info.AllowHosting ? OpenRemoteMods(c, row) : OpenRemoteDetails(c, row, true));
                var actions = Actions(start, restart, console, mods);
                if (info.AllowHosting)
                {
                    actions.Children.Add(DetailButton(LucideIconKind.Settings, L("实例设置和计划任务", "Instance settings and schedules"), () => OpenRemoteSettings(c, row)));
                    actions.Children.Add(DetailButton(LucideIconKind.Archive, L("存档与备份", "Saves and backups"), () => OpenRemoteSaves(c, row)));
                }
                AddDetailRow(table, row.Name, row.Version, row.Running ? L("运行中", "Running") : L("已停止", "Stopped"), row.Players.ToString(), actions);
            }
            if (table.RowDefinitions.Count == 1) AddTableMessage(table, L("没有匹配的实例", "No matching instances"));
            panel.Children.Add(EditTable(table, 0));
        }
        RemoteInstancesPanel.Content = new ScrollViewer { Content = panel };
    }

    private async Task RunRemoteAction(RemoteConnection c, RemoteInstance row, string action, string? command = null)
    {
        if (_selectedRemote != c || _remoteWriting) return;
        if (action is "stop" or "restart" && !await ConfirmationWindow.Ask(this, row.Name,
                action == "stop" ? L("停止此远程实例？", "Stop this remote instance?") : L("重启此远程实例？", "Restart this remote instance?"),
                action == "stop" ? L("停服", "Stop") : L("重启", "Restart"), true)) return;
        _remoteWriting = true;
        RenderRemoteInstances();
        try { await _remote.ExecuteAsync(c, row.Id, new(action, command), _networkLifetime.Token); }
        finally
        {
            _remoteWriting = false;
            if (_selectedRemote == c) await RefreshRemoteAsync(c);
            else RenderRemoteInstances();
        }
    }

    private async Task OpenRemoteDetails(RemoteConnection c, RemoteInstance row, bool mods)
    {
        var host = new StackPanel { Spacing = 10 };
        var body = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        async Task Read()
        {
            body.Text = L("加载中…", "Loading…");
            var lines = mods ? (await _remote.ModsAsync(c, row.Id, _networkLifetime.Token)).Select(m =>
                $"{m.Name} ({m.ModId}) · {m.Version}" + (m.Enabled ? "" : L(" · 已停用", " · Disabled"))).ToArray() :
                await _remote.LogsAsync(c, row.Id, _networkLifetime.Token);
            body.Text = lines.Length == 0 ? L("暂无记录", "No entries") : string.Join(Environment.NewLine, lines);
        }
        host.Children.Add(ListHeading(mods ? L("模组", "Mods") : L("最近 100 条日志", "Latest 100 log entries"),
            DetailButton(LucideIconKind.RefreshCw, L("刷新", "Refresh"), Read)));
        if (!mods && row.Running && _remoteInfo?.AllowManagement == true)
        {
            var command = new TextBox { PlaceholderText = L("游戏控制台指令", "Game console command") };
            var send = RemoteButton(L("发送", "Send"), () => RunAction(row.Name, async () =>
            {
                if (string.IsNullOrWhiteSpace(command.Text)) return;
                await RunRemoteAction(c, row, "command", command.Text);
                command.Clear();
                await Read();
            }));
            var input = new DockPanel();
            DockPanel.SetDock(send, Dock.Right); input.Children.Add(send); input.Children.Add(command);
            host.Children.Add(input);
        }
        host.Children.Add(body);
        OpenAdministrationDrawer(c.Name + " / " + row.Name, new ScrollViewer { Content = host });
        await Read();
    }

    private void OpenRemoteCreate(RemoteConnection c)
    {
        if (_remoteInfo is not { AllowManagement: true } info) return;
        var name = new TextBox();
        var versions = new ComboBox { ItemsSource = info.Versions, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        var form = new StackPanel { Spacing = 12, Children = { Caption(L("实例名称", "Instance name"), name), Caption(L("主机已安装版本", "Versions installed on the host"), versions) } };
        var create = L("创建实例", "Create instance");
        OpenAdministrationDrawer(c.Name + " / " + create, form, RemoteButton(create, () => RunAction(create, async () =>
        {
            if (versions.SelectedItem is not string v || string.IsNullOrWhiteSpace(name.Text)) return;
            await _remote.CreateAsync(c, new(name.Text.Trim(), v), _networkLifetime.Token);
            if (AdministrationDrawerContent.Content == form) CloseAdministrationDrawer();
            await RefreshRemoteAsync(c);
        })));
    }
}
