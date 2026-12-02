using System.Net;
using System.Net.Sockets;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private void BuildEasyPane(StackPanel page)
    {
        var preferences = _preferencesService.Load();
        var settings = preferences.EasyTier;
        void CheckSettings()
        {
            if (page.GetVisualDescendants().OfType<TextBox>().Any(DataValidationErrors.GetHasErrors))
                throw new InvalidDataException(L("请先修正标记的房间设置。", "Correct the highlighted room settings first."));
        }
        async Task Stop()
        {
            await _easyTier.StopAsync(NetworkStopTimeout);
            _startedEasyTier = false;
        }
        var (run, showRunning) = NetworkSwitch(L("启停 EasyTier", "Start / stop EasyTier"), () => _easyTier.GetCurrentStatus().IsRunning,
            () => { CheckSettings(); return StartEasyTier(); }, Stop);
        var restart = NetworkButton(LucideIconKind.RotateCw, L("重启 EasyTier", "Restart EasyTier"), async () =>
        {
            CheckSettings();
            await Stop();
            await StartEasyTier();
        });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        page.Children.Add(ListHeading(L("运行状态", "Service status"), restart, run));
        page.Children.Add(status);

        var room = new TextBox { IsReadOnly = true };
        var address = new TextBox { IsReadOnly = true };
        var roomField = ShareField(L("房间码", "Room code"), room);
        var addressField = ShareField(L("游戏地址", "Game address"), address);
        var share = EasyFields(2, 230, roomField, addressField);
        page.Children.Add(share);

        page.Children.Add(ListHeading(L("房间配置", "Room settings")));
        var prefixLabel = L("房间前缀", "Room prefix");
        var prefix = NetworkText(prefixLabel, settings.RoomPrefix, value =>
        {
            if (value.Length == 0 || value.Contains('-'))
                throw new InvalidDataException(L("房间前缀不能为空或包含连字符。", "Enter a room prefix without hyphens."));
            SaveEasy(s => s with { RoomPrefix = value });
        });
        var nameLabel = L("网络名称", "Network name");
        var secretLabel = L("网络密钥", "Network secret");
        TextBox? name = null, secret = null;
        void SaveCredentials(string _)
        {
            var n = name!.Text?.Trim() ?? "";
            var key = secret!.Text?.Trim() ?? "";
            if ((n.Length == 0) != (key.Length == 0))
                throw new InvalidDataException(L("自定义网络名称与密钥须同时填写。", "Enter both a network name and a secret."));
            SaveEasy(s => s with { NetworkName = n, NetworkSecret = key });
            DataValidationErrors.ClearErrors(name);
            DataValidationErrors.ClearErrors(secret);
        }
        name = NetworkText(nameLabel, settings.NetworkName, SaveCredentials);
        secret = NetworkText(secretLabel, settings.NetworkSecret, SaveCredentials);
        secret.PasswordChar = '●';
        secret.Classes.Add("revealPasswordButton");
        var hostLabel = L("主机名", "Hostname");
        var hostname = NetworkText(hostLabel, settings.Hostname, v => SaveEasy(s => s with { Hostname = v }));
        var ipLabel = L("虚拟 IPv4", "Virtual IPv4");
        var ip = NetworkText(ipLabel, settings.Ipv4Address, v =>
        {
            if (!IPAddress.TryParse(v, out var parsed) || parsed.AddressFamily != AddressFamily.InterNetwork || v.Split('.').Length != 4)
                throw new InvalidDataException(L("请输入有效的 IPv4 地址。", "Enter a valid IPv4 address."));
            SaveEasy(s => s with { Ipv4Address = v });
        });
        var portLabel = L("游戏端口", "Game port");
        var port = ScheduleNumber(portLabel, settings.GamePort, 1, 65535, v =>
        {
            try { SaveEasy(s => s with { GamePort = v }); }
            catch (Exception ex) { Report(portLabel, ex.Message, true); }
        });
        page.Children.Add(EasyFields(3, 160, Caption(prefixLabel, prefix), Caption(nameLabel, name), Caption(secretLabel, secret),
            Caption(hostLabel, hostname), Caption(ipLabel, ip), Caption(portLabel, port)));
        page.Children.Add(EasyFields(5, 136,
            CheckOption(L("随启动器启动", "Start with launcher"), preferences.AutoStartEasyTierOnLaunch, value =>
            {
                var prefs = _preferencesService.Load();
                prefs.AutoStartEasyTierOnLaunch = value;
                _preferencesService.Save(prefs);
            }),
            CheckOption("UDP", settings.EnableUdp, v => SaveEasy(s => s with { EnableUdp = v })),
            CheckOption(L("低延迟优先", "Prefer low latency"), settings.LatencyFirst, v => SaveEasy(s => s with { LatencyFirst = v })),
            CheckOption(L("压缩", "Compression"), settings.Compression, v => SaveEasy(s => s with { Compression = v })),
            CheckOption(L("KCP 代理", "KCP proxy"), settings.EnableKcpProxy, v => SaveEasy(s => s with { EnableKcpProxy = v }))));

        BuildEasyPeers(page, settings.PeerNodesText);
        Button Import(string label, Func<string, CancellationToken, Task> import) =>
            NetworkButton(LucideIconKind.Import, label, async () =>
            {
                if (await PickNetworkFile(label, OperatingSystem.IsWindows() ? "*.exe" : "*") is { } path)
                    await import(path, _networkLifetime.Token);
            });
        var importCore = Import(L("导入 EasyTier Core", "Import EasyTier Core"), _easyTier.ImportCoreExecutableAsync);
        var importCli = Import(L("导入 EasyTier CLI", "Import EasyTier CLI"), _easyTier.ImportCliExecutableAsync);
        var binaries = CreateDetailTable((L("组件", "Component"), 148), (L("文件", "File"), 184), (L("操作", "Actions"), 58));
        AddDetailRow(binaries, "EasyTier Core", DirectoryCell(_easyTier.CoreExecutablePath, Path.GetDirectoryName(_easyTier.CoreExecutablePath)), importCore);
        AddDetailRow(binaries, "EasyTier CLI", DirectoryCell(_easyTier.CliExecutablePath, Path.GetDirectoryName(_easyTier.CliExecutablePath)), importCli);
        page.Children.Add(ListHeading(L("客户端组件", "Client components")));
        page.Children.Add(EditTable(binaries, 1));
        _paintNetworkStatus = () =>
        {
            var state = _easyTier.GetCurrentStatus();
            showRunning(state.IsRunning);
            restart.IsEnabled = state.IsRunning;
            importCore.IsEnabled = importCli.IsEnabled = !state.IsRunning;
            status.Text = state.IsRunning ? (state.IsReady ? L("已就绪", "Ready") : L("启动中", "Starting")) +
                $" · PID {state.ProcessId} · " + L($"节点 {state.ConnectedPeerCount} · 玩家 {state.ConnectedPlayerCount}",
                    $"Peers {state.ConnectedPeerCount} · Players {state.ConnectedPlayerCount}") : L("已停止", "Stopped");
            if (!string.IsNullOrEmpty(state.LastError)) status.Text += " · " + state.LastError;
            room.Text = state.RoomCode;
            address.Text = state.GameAddress;
            roomField.IsVisible = !string.IsNullOrEmpty(state.RoomCode);
            addressField.IsVisible = !string.IsNullOrEmpty(state.GameAddress);
            share.IsVisible = roomField.IsVisible || addressField.IsVisible;
        };
    }

    private void SaveEasy(Func<EasyTierIntegrationSettings, EasyTierIntegrationSettings> update)
    {
        var prefs = _preferencesService.Load();
        var settings = update(prefs.EasyTier);
        if (settings == prefs.EasyTier) return;
        prefs.EasyTier = settings;
        _preferencesService.Save(prefs);
    }

    private static StackPanel Caption(string title, Control field) =>
        new() { Spacing = 4, Children = { LabeledText(title), field } };

    private StackPanel ShareField(string label, TextBox field)
    {
        AutomationProperties.SetName(field, label);
        var copy = TableIconButton(LucideIconKind.Copy, L("复制", "Copy") + " · " + label);
        copy.Click += (_, e) => { copy.Tag = field.Text; OnCopyValue(copy, e); };
        var panel = new DockPanel();
        DockPanel.SetDock(copy, Dock.Right);
        panel.Children.Add(copy);
        panel.Children.Add(field);
        return Caption(label, panel);
    }

    private static UniformGrid EasyFields(int maxColumns, int minWidth, params Control[] fields)
    {
        var grid = new UniformGrid { Columns = 1, ColumnSpacing = 12, RowSpacing = 8 };
        foreach (var field in fields) grid.Children.Add(field);
        grid.SizeChanged += (_, e) => grid.Columns = Math.Clamp((int)((e.NewSize.Width + grid.ColumnSpacing) /
            (minWidth + grid.ColumnSpacing)), 1, maxColumns);
        return grid;
    }

    private CheckBox CheckOption(string label, bool value, Action<bool> save)
    {
        var check = new CheckBox { Content = label, IsChecked = value, Height = 32,
            VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
        check.IsCheckedChanged += (_, _) =>
        {
            bool next = check.IsChecked == true;
            if (next == value) return;
            try { save(next); value = next; }
            catch (Exception ex) { check.IsChecked = value; Report(label, ex.Message, true); }
        };
        return check;
    }

    private void BuildEasyPeers(StackPanel page, string saved)
    {
        var peers = EasyTierPeer.Read(saved);
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Persist(IEnumerable<EasyTierPeer> rows)
        {
            var text = EasyTierPeer.Write(rows.Where(p => p.Address.Length > 0));
            SaveEasy(s => s with { PeerNodesText = text });
        }
        void Refresh()
        {
            var table = CreateDetailTable((L("启用", "Enabled"), 60), (L("节点或订阅地址", "Peer or subscription address"), 220), (L("操作", "Actions"), 58));
            foreach (var peer in peers)
            {
                var remove = RemoveDraftButton(L("删除节点", "Delete peer"), () => peer.Address, () =>
                {
                    FlushNetworkEdits();
                    Persist(peers.Where(p => p != peer));
                    peers.Remove(peer);
                    Refresh();
                });
                if (peer.IsComment) { AddDetailRow(table, "#", LabeledText(peer.Address), remove); continue; }
                var address = NetworkText(L("节点地址", "Peer address"), peer.Address, v =>
                {
                    if (v.Length == 0 && peer.Address.Length != 0)
                        throw new InvalidDataException(L("请输入地址，或使用删除按钮移除此节点。", "Enter an address or remove this peer with Delete."));
                    var previous = peer.Address;
                    peer.Address = v;
                    try { Persist(peers); }
                    catch { peer.Address = previous; throw; }
                });
                var toggle = DetailSwitch(peer.Enabled, L("启用节点", "Enable peer"));
                toggle.IsCheckedChanged += (_, _) =>
                {
                    bool enabled = toggle.IsChecked == true;
                    if (enabled == peer.Enabled) return;
                    peer.Enabled = enabled;
                    try { Persist(peers); }
                    catch (Exception ex) { peer.Enabled = !enabled; toggle.IsChecked = peer.Enabled; Report("EasyTier", ex.Message, true); }
                };
                AddDetailRow(table, toggle, address, remove);
            }
            if (peers.Count == 0) AddTableMessage(table, L("暂无节点", "No peers"));
            host.Content = EditTable(table, 1);
        }
        page.Children.Add(ListHeading(L("引导节点与订阅", "Bootstrap peers and subscriptions"), AddListButton(L("添加节点", "Add peer"), () =>
        {
            FlushNetworkEdits();
            peers.Add(new());
            Refresh();
        })));
        page.Children.Add(host);
        Refresh();
    }
}
