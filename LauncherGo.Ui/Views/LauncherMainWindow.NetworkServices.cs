using LauncherGo.PluginSdk.Hosting;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IFrpService _frp;
    private readonly IEasyTierService _easyTier;
    private enum NetworkTab { Frp, EasyTier, Remote }
    private NetworkTab _networkTab;
    private bool _restoreNetworkSidebar, _networkBusy, _networkClosed, _startedEasyTier;
    private readonly HashSet<Guid> _ownedFrp = [];
    private readonly CancellationTokenSource _networkLifetime = new();
    private TaskCompletionSource? _networkIdle;
    private static readonly TimeSpan NetworkStopTimeout = TimeSpan.FromSeconds(5);
    private Action? _paintNetworkStatus;
    private readonly Dictionary<TextBox, Action> _pendingNetworkEdits = [];
    private DispatcherTimer? _networkEditTimer;

    private void NavigateNetwork(bool open)
    {
        if (open == NetworkPage.IsVisible) return;
        FlushNetworkEdits();
        NetworkPage.IsVisible = open;
        if (open)
        {
            _restoreNetworkSidebar = !_sidebarCollapsed;
            SetSidebarCollapsed(true);
            ShowNetworkPane();
        }
        else
        {
            _paintNetworkStatus = null;
            NetworkBody.Content = null;
            if (_restoreNetworkSidebar) SetSidebarCollapsed(false);
            _restoreNetworkSidebar = false;
        }
    }

    private void OnNetworkTab(object? sender, RoutedEventArgs e)
    {
        var tab = sender == EasyTierNav ? NetworkTab.EasyTier : sender == RemoteControlNav ? NetworkTab.Remote : NetworkTab.Frp;
        if (_networkBusy || _networkTab == tab) return;
        FlushNetworkEdits();
        _networkTab = tab;
        ShowNetworkPane();
    }

    private void ShowNetworkPane()
    {
        FlushNetworkEdits();
        _paintNetworkStatus = null;
        FrpNav.Classes.Set("active", _networkTab == NetworkTab.Frp);
        EasyTierNav.Classes.Set("active", _networkTab == NetworkTab.EasyTier);
        RemoteControlNav.Classes.Set("active", _networkTab == NetworkTab.Remote);
        NetworkTitle.Text = _networkTab switch { NetworkTab.EasyTier => "EasyTier", NetworkTab.Remote => L("远程控制", "Remote control"), _ => "FRP" };
        var content = new StackPanel { Spacing = 12 };
        try
        {
            if (_networkTab == NetworkTab.Remote) BuildRemoteAgentPane(content);
            else if (_networkTab == NetworkTab.EasyTier) BuildEasyPane(content);
            else BuildFrpPane(content);
        }
        catch (Exception ex) { content.Children.Add(new SelectableTextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap }); }
        NetworkBody.Content = new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        _paintNetworkStatus?.Invoke();
    }

    private void OnEasyTierStatus(object? sender, EasyTierRuntimeStatus status) => Dispatcher.UIThread.Post(() =>
    {
        if (!_networkClosed && NetworkPage.IsVisible && _networkTab == NetworkTab.EasyTier) _paintNetworkStatus?.Invoke();
    });

    private async Task NetworkAction(Func<Task> action, string? name = null, bool propagateErrors = false)
    {
        if (_networkBusy || _networkClosed) return;
        FlushNetworkEdits();
        _networkBusy = true;
        _networkIdle = new(TaskCreationOptions.RunContinuationsAsynchronously);
        WorkspaceBrowse.IsEnabled = NetworkBody.IsEnabled = FrpNav.IsEnabled = EasyTierNav.IsEnabled = RemoteControlNav.IsEnabled = false;
        try { await action(); }
        catch (OperationCanceledException) when (_networkClosed) { }
        catch (Exception ex) when (!propagateErrors) { Report(name ?? NetworkTitle.Text ?? "FRP", ex.Message, isError: true); }
        finally
        {
            _networkBusy = false;
            _networkIdle.SetResult();
            _networkIdle = null;
            WorkspaceBrowse.IsEnabled = NetworkBody.IsEnabled = FrpNav.IsEnabled = EasyTierNav.IsEnabled = RemoteControlNav.IsEnabled = true;
            _paintNetworkStatus?.Invoke();
        }
    }

    private TextBox NetworkText(string label, string value, Action<string> save)
    {
        var box = new TextBox { Text = value, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(box, label);
        void Commit()
        {
            if (!_pendingNetworkEdits.Remove(box)) return;
            try
            {
                save(box.Text?.Trim() ?? "");
                DataValidationErrors.ClearErrors(box);
            }
            catch (Exception ex)
            {
                DataValidationErrors.SetErrors(box, [ex.Message]);
                Report(label, ex.Message, isError: true);
            }
        }
        box.TextChanging += (_, _) =>
        {
            _pendingNetworkEdits[box] = Commit;
            if (_networkEditTimer == null)
            {
                _networkEditTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
                _networkEditTimer.Tick += (_, _) => FlushNetworkEdits();
            }
            _networkEditTimer.Stop();
            _networkEditTimer.Start();
        };
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        return box;
    }

    private void FlushNetworkEdits()
    {
        _networkEditTimer?.Stop();
        foreach (var commit in _pendingNetworkEdits.Values.ToArray()) commit();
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
            if (!await ConfirmationWindow.Ask(this, label, subject(), L("删除", "Delete"), true)) return;
            try { remove(); }
            catch (Exception ex) { Report(label, ex.Message, true); }
        };
        return button;
    }

    private async Task<string?> PickNetworkFile(string label, params string[] patterns)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = label,
            FileTypeFilter = [new FilePickerFileType(label) { Patterns = patterns }] });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    private (ToggleSwitch Toggle, Action<bool> ShowRunning) NetworkSwitch(string label, Func<bool> isRunning, Func<Task> start, Func<Task> stop)
    {
        var toggle = DetailSwitch(isRunning(), label);
        bool updating = false;
        toggle.IsCheckedChanged += async (_, _) =>
        {
            bool requested = toggle.IsChecked == true;
            if (!updating && !_networkBusy && requested != isRunning()) await NetworkAction(requested ? start : stop, label);
        };
        void ShowRunning(bool running)
        {
            updating = true;
            try { toggle.IsChecked = running; }
            finally { updating = false; }
        }
        return (toggle, ShowRunning);
    }

    private async Task StartFrp(Guid id)
    {
        if (!await _frp.StartAsync(id, _networkLifetime.Token)) return;
        if (_networkClosed) await _frp.StopAsync(id);
        else _ownedFrp.Add(id);
    }

    private async Task StartEasyTier()
    {
        await _easyTier.StartAsync(_networkLifetime.Token);
        if (_networkClosed) await _easyTier.StopAsync(NetworkStopTimeout);
        else _startedEasyTier = true;
    }

    private async Task<bool> StopNetworkForWorkspaceChangeAsync(Window owner)
    {
        var running = _frp.GetProfiles().Where(p => _frp.GetCurrentStatus(p.Id).IsRunning).ToArray();
        bool easyRunning = _easyTier.GetCurrentStatus().IsRunning;
        if (running.Length == 0 && !easyRunning) return true;
        var names = running.Select(p => p.Name).ToList();
        if (easyRunning) names.Add("EasyTier");
        if (!await ConfirmationWindow.Ask(owner, L("停止网络服务并切换工作区？", "Stop network services and switch workspace?"),
                string.Join(", ", names), L("停止并切换", "Stop and switch"))) return false;
        foreach (var p in running) await _frp.StopAsync(p.Id);
        if (easyRunning) await _easyTier.StopAsync(NetworkStopTimeout);
        return true;
    }

    private Task StartNetworkServicesOnLaunch(LauncherPreferences prefs, LauncherRestartState? restart)
    {
        return NetworkAction(async () =>
        {
            var tasks = new List<Task>();
            if (restart?.EasyTier ?? prefs.AutoStartEasyTierOnLaunch) tasks.Add(RunAction("EasyTier", StartEasyTier));
            try
            {
                foreach (var p in LauncherRestartState.ProfilesToStart(_frp.GetProfiles(), restart))
                {
                    if (restart != null && _frp.GetCurrentStatus(p.Id).IsRunning) _ownedFrp.Add(p.Id);
                    else tasks.Add(RunAction(p.Name, () => StartFrp(p.Id), p.Id));
                }
            }
            finally { await Task.WhenAll(tasks); }
        }, L("启动网络服务", "Start network services"));
    }

    private void CloseNetworkServices()
    {
        _networkClosed = true;
        _networkLifetime.Cancel();
        _easyTier.StatusChanged -= OnEasyTierStatus;
        _networkEditTimer?.Stop();
    }
}
