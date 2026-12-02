using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private List<EasyTierPeer> _easyPeers = [];

    private void LoadEasyDraft(LauncherPreferences prefs)
    {
        _easyOptions = prefs.EasyTier with { };
        _easyPeers = EasyTierPeer.Read(_easyOptions.PeerNodesText);
        _easyAuto = prefs.AutoStartEasyTierOnLaunch;
    }

    private static CheckBox CheckOption(string label, bool value, Action<bool> change)
    {
        var check = new CheckBox { Content = label, IsChecked = value };
        check.IsCheckedChanged += (_, _) => change(check.IsChecked == true);
        return check;
    }

    private void BuildEasyPane(StackPanel page)
    {
        var settings = _easyOptions!;
        var status = LabeledText("");
        var run = NetworkSwitch(L("启停 EasyTier", "Start / stop EasyTier"), () => _easyTier.GetCurrentStatus().IsRunning,
            async () => { if (await SaveEasyDraftAsync()) await StartNetwork("EasyTier", _easyTier.StartAsync); },
            async () => { await _easyTier.StopAsync(NetworkStopTimeout); _networkInUse.Remove("EasyTier"); });
        var importCore = ImportClientButton(L("导入 EasyTier Core", "Import EasyTier Core"), _easyTier.ImportCoreExecutableAsync);
        var importCli = ImportClientButton(L("导入 EasyTier CLI", "Import EasyTier CLI"), _easyTier.ImportCliExecutableAsync);
        var binaries = CreateDetailTable((L("组件", "Component"), 150), (L("文件", "File"), 220), (L("操作", "Actions"), 58));
        AddDetailRow(binaries, "EasyTier Core", DirectoryCell(_easyTier.CoreExecutablePath, Path.GetDirectoryName(_easyTier.CoreExecutablePath)), importCore);
        AddDetailRow(binaries, "EasyTier CLI", DirectoryCell(_easyTier.CliExecutablePath, Path.GetDirectoryName(_easyTier.CliExecutablePath)), importCli);
        page.Children.Add(ListHeading(L("运行状态", "Service status"), run));
        page.Children.Add(status);
        var room = new TextBox { IsReadOnly = true };
        var address = new TextBox { IsReadOnly = true };
        DockPanel Share(TextBox field, string label)
        {
            var copy = TableIconButton(LucideIconKind.Copy, label);
            copy.Click += (_, e) => { copy.Tag = field.Text; OnCopyValue(copy, e); };
            var panel = new DockPanel();
            DockPanel.SetDock(copy, Dock.Right);
            panel.Children.Add(copy); panel.Children.Add(field);
            return panel;
        }
        var roomField = FieldCaption(L("房间码", "Room code"), Share(room, L("复制房间码", "Copy room code")), 250);
        var addressField = FieldCaption(L("游戏地址", "Game address"), Share(address, L("复制游戏地址", "Copy game address")), 220);
        var share = FieldLine(roomField, addressField);
        page.Children.Add(share);
        _paintNetworkStatus = () =>
        {
            var state = _easyTier.GetCurrentStatus();
            run.IsChecked = state.IsRunning;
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
        page.Children.Add(ListHeading(L("房间配置", "Room settings")));
        var secret = ScheduleText(L("网络密钥", "Network secret"), settings.NetworkSecret, v => settings.NetworkSecret = v);
        secret.PasswordChar = '●';
        secret.Classes.Add("revealPasswordButton");
        page.Children.Add(FieldLine(
            FieldCaption(L("房间前缀", "Room prefix"), ScheduleText("Room prefix", settings.RoomPrefix, v => settings.RoomPrefix = v), 120),
            FieldCaption(L("网络名称", "Network name"), ScheduleText("Network name", settings.NetworkName, v => settings.NetworkName = v)),
            FieldCaption(L("网络密钥", "Network secret"), secret)));
        page.Children.Add(FieldLine(
            FieldCaption(L("主机名", "Hostname"), ScheduleText("Hostname", settings.Hostname, v => settings.Hostname = v), 202),
            FieldCaption(L("虚拟 IPv4", "Virtual IPv4"), ScheduleText("IPv4", settings.Ipv4Address, v => settings.Ipv4Address = v)),
            FieldCaption(L("游戏端口", "Game port"), ScheduleNumber("Game port", settings.GamePort, 1, 65535, v => settings.GamePort = v), 100)));
        page.Children.Add(FieldLine(CheckOption(L("随启动器启动", "Start with launcher"), _easyAuto, v => _easyAuto = v),
            CheckOption("UDP", settings.EnableUdp, v => settings.EnableUdp = v),
            CheckOption(L("低延迟优先", "Prefer low latency"), settings.LatencyFirst, v => settings.LatencyFirst = v),
            CheckOption(L("压缩", "Compression"), settings.Compression, v => settings.Compression = v),
            CheckOption(L("KCP 代理", "KCP proxy"), settings.EnableKcpProxy, v => settings.EnableKcpProxy = v)));

        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Refresh()
        {
            var table = CreateDetailTable((L("启用", "Enabled"), 60), (L("节点或订阅地址", "Peer or subscription address"), 220), (L("操作", "Actions"), 58));
            foreach (var peer in _easyPeers)
            {
                var remove = RemoveDraftButton(L("删除节点", "Delete peer"), () => peer.Address,
                    () => { _easyPeers.Remove(peer); Refresh(); });
                AddDetailRow(table, peer.IsComment ? LabeledText("#") : ScheduleToggle(L("启用节点", "Enable peer"), peer.Enabled, v => peer.Enabled = v),
                    peer.IsComment ? LabeledText(peer.Address) : ScheduleText(L("节点地址", "Peer address"), peer.Address, v => peer.Address = v), remove);
            }
            if (_easyPeers.Count == 0) AddTableMessage(table, L("暂无节点", "No peers"));
            host.Content = EditTable(table, 1);
        }
        page.Children.Add(ListHeading(L("引导节点与订阅", "Bootstrap peers and subscriptions"), AddListButton(L("添加节点", "Add peer"), () =>
        {
            _easyPeers.Add(new()); Refresh();
        })));
        page.Children.Add(host);
        Refresh();
        page.Children.Add(ListHeading(L("客户端组件", "Client components")));
        page.Children.Add(EditTable(binaries, 1));
    }

    private bool EasyDraftChanged(LauncherPreferences prefs)
    {
        try { _easyOptions!.PeerNodesText = EasyTierPeer.Write(_easyPeers); }
        catch (InvalidDataException) { return true; }
        return _easyAuto != prefs.AutoStartEasyTierOnLaunch || _easyOptions != prefs.EasyTier;
    }

    private async Task<bool> SaveEasyDraftAsync()
    {
        var settings = _easyOptions!;
        settings.PeerNodesText = EasyTierPeer.Write(_easyPeers);
        if (string.IsNullOrWhiteSpace(settings.NetworkName) != string.IsNullOrWhiteSpace(settings.NetworkSecret))
            throw new InvalidDataException(L("自定义网络名称和密钥须同时填写。", "Enter both a network name and a secret."));
        if (settings.RoomPrefix.Contains('-') || !IPAddress.TryParse(settings.Ipv4Address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            throw new InvalidDataException(L("请检查虚拟 IPv4 地址和房间前缀。", "Check the virtual IPv4 address and room prefix."));
        var prefs = _preferencesService.Load();
        bool restart = _easyTier.GetCurrentStatus().IsRunning && prefs.EasyTier != settings;
        if (restart && !await ConfirmNetworkRestart("EasyTier")) return false;
        prefs = _preferencesService.Load();
        if (prefs.EasyTier != settings || prefs.AutoStartEasyTierOnLaunch != _easyAuto)
        {
            prefs.EasyTier = settings with { };
            prefs.AutoStartEasyTierOnLaunch = _easyAuto;
            _preferencesService.Save(prefs);
        }
        if (restart)
        {
            await _easyTier.StopAsync(NetworkStopTimeout);
            await StartNetwork("EasyTier", _easyTier.StartAsync);
        }
        NetworkMessage.Text = L("配置已应用", "Configuration applied");
        return true;
    }
}
