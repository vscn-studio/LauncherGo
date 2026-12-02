using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IFrpService _frp;
    private readonly IThirdPartyFrpcService _vendor;
    private readonly IEasyTierService _easyTier;
    private bool _restoreNetworkSidebar, _easySelected, _networkBusy, _networkClosed;
    private int _networkViewVersion;
    private Action? _paintNetworkStatus;
    private FrpClientDocument? _frpDocument;
    private string? _frpParseError;
    private FrpIntegrationSettings? _frpOptions;
    private EasyTierIntegrationSettings? _easyOptions;
    private bool _frpAuto, _vendorAuto, _easyAuto;
    private readonly CancellationTokenSource _networkLifetime = new();
    private readonly HashSet<string> _networkInUse = [];

    private void NavigateNetwork(bool open)
    {
        if (open == NetworkPage.IsVisible) return;
        NetworkPage.IsVisible = open;
        if (open)
        {
            _restoreNetworkSidebar = !_sidebarCollapsed;
            SetSidebarCollapsed(true);
            _ = ShowNetworkPaneAsync();
        }
        else
        {
            _networkViewVersion++;
            _paintNetworkStatus = null;
            if (_restoreNetworkSidebar) SetSidebarCollapsed(false);
            _restoreNetworkSidebar = false;
        }
    }

    private void OnNetworkTab(object? sender, RoutedEventArgs e)
    {
        if (_networkBusy || _easySelected == (sender == EasyTierNav)) return;
        _easySelected = sender == EasyTierNav;
        _ = ShowNetworkPaneAsync();
    }

    private void ResetNetworkDrafts()
    {
        _networkViewVersion++;
        _frpOptions = null;
        _easyOptions = null;
        _paintNetworkStatus = null;
        if (NetworkPage.IsVisible) _ = ShowNetworkPaneAsync();
    }

    private async Task ShowNetworkPaneAsync(bool reload = false)
    {
        var version = ++_networkViewVersion;
        _paintNetworkStatus = null;
        NetworkMessage.Text = "";
        NetworkBody.Content = null;
        NetworkApply.IsEnabled = false;
        FrpNav.Classes.Set("active", !_easySelected);
        EasyTierNav.Classes.Set("active", _easySelected);
        NetworkTitle.Text = _easySelected ? "EasyTier" : "FRP";
        try
        {
            var prefs = _preferencesService.Load();
            var content = new StackPanel { Spacing = 12 };
            if (_easySelected)
            {
                if (_easyOptions == null || reload) LoadEasyDraft(prefs);
                BuildEasyPane(content);
            }
            else
            {
                if (_frpOptions == null || reload)
                {
                    var source = await _frp.LoadConfigAsync(_networkLifetime.Token);
                    if (version != _networkViewVersion) return;
                    _frpOptions = prefs.Frp with { };
                    _frpAuto = prefs.AutoStartFrpOnLaunch;
                    _vendorAuto = prefs.AutoStartThirdPartyFrpcOnLaunch;
                    _frpDiskSource = source;
                    _vendorSource = _vendorText = null;
                    ReadFrpDocument(source);
                }
                BuildFrpPane(content);
            }
            NetworkBody.Content = new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            NetworkApply.IsEnabled = !_networkBusy;
            _paintNetworkStatus?.Invoke();
        }
        catch (Exception ex)
        {
            if (version == _networkViewVersion && !_networkClosed)
                NetworkMessage.Text = ex.Message;
        }
    }

    private void OnFrpStatus(object? sender, FrpRuntimeStatus status) => QueueNetworkStatus();
    private void OnEasyTierStatus(object? sender, EasyTierRuntimeStatus status) => QueueNetworkStatus();
    private void QueueNetworkStatus() => Dispatcher.UIThread.Post(() =>
    {
        if (!_networkClosed && NetworkPage.IsVisible) _paintNetworkStatus?.Invoke();
    });

    private void OnNetworkReload(object? sender, RoutedEventArgs e) => _ = ReloadNetworkAsync();
    private async Task ReloadNetworkAsync()
    {
        await NetworkAction(async () =>
        {
            if (NetworkDraftChanged() && !await ConfirmationWindow.Ask(this, L("重新加载配置？", "Reload configuration?"),
                L("将放弃当前页面尚未应用的修改。", "Discard unapplied changes on this page?"), L("重新加载", "Reload"))) return;
            await ShowNetworkPaneAsync(true);
        });
    }

    private void OnNetworkApply(object? sender, RoutedEventArgs e) => _ = NetworkAction(async () =>
    {
        if (_easySelected) await SaveEasyDraftAsync();
        else await SaveFrpDraftAsync();
    });

    private async Task NetworkAction(Func<Task> action, string? actionName = null)
    {
        if (_networkBusy) return;
        _networkBusy = true;
        WorkspaceBrowse.IsEnabled = NetworkBody.IsEnabled = NetworkApply.IsEnabled = FrpNav.IsEnabled = EasyTierNav.IsEnabled = NetworkReload.IsEnabled = false;
        NetworkMessage.Text = "";
        try { await action(); }
        catch (Exception ex)
        {
            NetworkMessage.Text = ex.Message;
            Report(actionName ?? (_easySelected ? "EasyTier" : "FRP"), ex.Message, isError: true);
        }
        finally
        {
            _networkBusy = false;
            WorkspaceBrowse.IsEnabled = NetworkBody.IsEnabled = FrpNav.IsEnabled = EasyTierNav.IsEnabled = NetworkReload.IsEnabled = true;
            NetworkApply.IsEnabled = NetworkBody.Content != null;
            _paintNetworkStatus?.Invoke();
        }
    }

    private static ScrollViewer EditTable(Grid table, int fill)
    {
        var column = table.ColumnDefinitions[fill];
        column.MinWidth = column.Width.Value;
        column.Width = GridLength.Star;
        var viewer = new ScrollViewer { Content = table, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        void Fit() => table.Width = Math.Max(viewer.Viewport.Width, table.ColumnDefinitions.Sum(c => c.Width.IsAbsolute ? c.Width.Value : c.MinWidth));
        viewer.ScrollChanged += (_, e) => { if (e.ViewportDelta.X != 0) Fit(); };
        foreach (var col in table.ColumnDefinitions)
            col.PropertyChanged += (_, e) => { if (e.Property == ColumnDefinition.WidthProperty) Fit(); };
        Fit();
        return viewer;
    }

    private DockPanel ListHeading(string title, params Control[] tools)
    {
        var header = new DockPanel();
        var actions = Actions(tools);
        DockPanel.SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        header.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        return header;
    }

    private Button AddListButton(string label, Action add)
    {
        var button = TableIconButton(LucideIconKind.Plus, label);
        button.Click += (_, _) => add();
        return button;
    }

    private Button RemoveDraftButton(string label, Func<string> subject, Action remove)
    {
        var button = TableIconButton(LucideIconKind.Trash, label);
        button.Click += async (_, _) =>
        {
            if (await ConfirmationWindow.Ask(this, label, subject(), L("删除", "Delete"), true)) remove();
        };
        return button;
    }

    private static StackPanel FieldCaption(string title, Control input, double width = 168)
    {
        AutomationProperties.SetName(input, title);
        return new StackPanel { Spacing = 4, Width = width, Children = { LabeledText(title), input } };
    }

    private static WrapPanel FieldLine(params Control[] fields)
    {
        var line = new WrapPanel { ItemSpacing = 12, LineSpacing = 8 };
        foreach (var field in fields) line.Children.Add(field);
        return line;
    }

    private Button ImportClientButton(string label, Func<string, CancellationToken, Task> import)
    {
        var button = TableIconButton(LucideIconKind.Import, label);
        button.Click += async (_, _) => await NetworkAction(async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = label,
                FileTypeFilter = [new("Executable") { Patterns = OperatingSystem.IsWindows() ? ["*.exe"] : ["*"] }] });
            if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path) return;
            await import(path, _networkLifetime.Token);
            NetworkMessage.Text = L("已导入客户端", "Client imported");
        });
        return button;
    }

    private static readonly TimeSpan NetworkStopTimeout = TimeSpan.FromSeconds(5);

    private ToggleSwitch NetworkSwitch(string label, Func<bool> isRunning, Func<Task> start, Func<Task> stop)
    {
        var toggle = DetailSwitch(isRunning(), label);
        toggle.IsCheckedChanged += async (_, _) =>
        {
            bool requested = toggle.IsChecked == true;
            if (!_networkBusy && requested != isRunning())
                await NetworkAction(requested ? start : stop);
        };
        return toggle;
    }

    private async Task StopFrpAsync(IFrpService service)
    {
        await service.StopAsync(NetworkStopTimeout);
        if (service.GetCurrentStatus().IsRunning)
            throw new IOException(L("客户端尚未停止，请重试。", "The client is still running. Try stopping it again."));
    }

    private async Task<bool> StopNetworkForWorkspaceChangeAsync()
    {
        var running = new List<(string Name, Func<Task> Stop)>();
        if (_frp.GetCurrentStatus().IsRunning) running.Add(("FRP", () => StopFrpAsync(_frp)));
        if (_vendor.GetCurrentStatus().IsRunning) running.Add(("frpc", () => StopFrpAsync(_vendor)));
        if (_easyTier.GetCurrentStatus().IsRunning) running.Add(("EasyTier", () => _easyTier.StopAsync(NetworkStopTimeout)));
        if (running.Count == 0) return true;
        if (!await ConfirmationWindow.Ask(this, L("停止网络服务并切换工作区？", "Stop network services and switch workspace?"),
            string.Join(", ", running.Select(item => item.Name)), L("停止并切换", "Stop and switch"))) return false;
        await Task.WhenAll(running.Select(item => item.Stop()));
        return true;
    }

    private async Task StartNetwork(string name, Func<CancellationToken, Task> start)
    {
        _networkInUse.Add(name);
        await start(_networkLifetime.Token);
    }

    private async void StartNetworkServicesOnLaunch(LauncherPreferences prefs)
    {
        if (!prefs.AutoStartFrpOnLaunch && !prefs.AutoStartThirdPartyFrpcOnLaunch && !prefs.AutoStartEasyTierOnLaunch) return;
        await NetworkAction(async () =>
        {
            var startups = new List<Task>();
            if (prefs.AutoStartFrpOnLaunch) startups.Add(RunAction("FRP", () => StartNetwork("FRP", _frp.StartAsync)));
            if (prefs.AutoStartThirdPartyFrpcOnLaunch) startups.Add(RunAction("frpc", () => StartNetwork("frpc", _vendor.StartAsync)));
            if (prefs.AutoStartEasyTierOnLaunch) startups.Add(RunAction("EasyTier", () => StartNetwork("EasyTier", _easyTier.StartAsync)));
            await Task.WhenAll(startups);
        });
    }

    private void CloseNetworkServices()
    {
        _networkClosed = true;
        _networkViewVersion++;
        _networkLifetime.Cancel();
        _frp.StatusChanged -= OnFrpStatus;
        _vendor.StatusChanged -= OnFrpStatus;
        _easyTier.StatusChanged -= OnEasyTierStatus;
        if (_networkInUse.Contains("FRP")) _ = _frp.StopAsync(NetworkStopTimeout);
        if (_networkInUse.Contains("frpc")) _ = _vendor.StopAsync(NetworkStopTimeout);
        if (_networkInUse.Contains("EasyTier")) _ = _easyTier.StopAsync(NetworkStopTimeout);
    }
}
