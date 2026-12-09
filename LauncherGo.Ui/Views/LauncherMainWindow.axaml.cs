using LauncherGo.PluginSdk.Hosting;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow : Window
{
    private readonly ILauncherPreferencesService _preferencesService;
    private readonly IInstanceProfileService _profileService;
    private readonly IInstanceServerConfigService _configService;
    private readonly IServerProcessService _serverProcessService;
    private readonly ILogTailService _logTailService;
    private readonly ConsoleLogBuffer _consoleLogs;
    private int _statusRefreshQueued;
    private readonly ObservableCollection<InstanceProfile> _profiles = [];
    private InstanceProfile? _selectedProfile;
    private CancellationTokenSource? _selectionLoad;
    private bool _exitRequested;
    private bool _preserveServicesOnExit;
    private Task _startingServices = Task.CompletedTask;
    public static ProcessStartInfo? RelaunchAfterExit { get; private set; }

    public LauncherMainWindow()
        : this(
            ServiceLocator.GetRequiredService<ILauncherPreferencesService>(),
            ServiceLocator.GetRequiredService<IInstanceProfileService>(),
            ServiceLocator.GetRequiredService<IInstanceServerConfigService>(),
            ServiceLocator.GetRequiredService<IServerProcessService>(),
            ServiceLocator.GetRequiredService<ILogTailService>(),
            ServiceLocator.GetRequiredService<IServerPackageService>(),
            ServiceLocator.GetRequiredService<IInstanceSaveService>(),
            ServiceLocator.GetRequiredService<ILauncherUpdateService>(),
            ServiceLocator.GetRequiredService<IInstanceModService>(),
            ServiceLocator.GetRequiredService<IModVersionHistory>(),
            ServiceLocator.GetRequiredService<IModUpdateService>(),
            ServiceLocator.GetRequiredService<IAutomationSettingsService>(),
            ServiceLocator.GetRequiredService<IAutomationService>(),
            ServiceLocator.GetRequiredService<IAutomationHistory>(),
            ServiceLocator.GetRequiredService<IPlayerReviewService>(),
            ServiceLocator.GetRequiredService<IFrpService>(),
            ServiceLocator.GetRequiredService<IEasyTierService>(),
            ServiceLocator.GetRequiredService<IMcpService>(),
            ServiceLocator.GetRequiredService<IInstanceHookService>(),
            ServiceLocator.GetRequiredService<IExtensionManager>())
    {
    }

    public LauncherMainWindow(
        ILauncherPreferencesService preferencesService,
        IInstanceProfileService profileService,
        IInstanceServerConfigService configService,
        IServerProcessService serverProcessService,
        ILogTailService logTailService, IServerPackageService packages,
        IInstanceSaveService saves, ILauncherUpdateService updates,
        IInstanceModService mods, IModVersionHistory modHistory, IModUpdateService modUpdates,
        IAutomationSettingsService automationSettings, IAutomationService automation,
        IAutomationHistory automationHistory, IPlayerReviewService playerReview,
        IFrpService frp, IEasyTierService easyTier, IMcpService mcp, IInstanceHookService hooks, IExtensionManager extensions)
    {
        _preferencesService = preferencesService;
        _modHistory = modHistory;
        _profileService = profileService;
        _configService = configService;
        _serverProcessService = serverProcessService;
        _logTailService = logTailService;
        _consoleLogs = new ConsoleLogBuffer(() => Dispatcher.UIThread.Post(FlushConsoleLogs, DispatcherPriority.Background));
        _packages = packages;
        _saves = saves;
        _updates = updates;
        _mods = mods;
        _modUpdates = modUpdates;
        _automationSettings = automationSettings;
        _automation = automation;
        _automationHistory = automationHistory;
        _playerReview = playerReview;
        _mcp = mcp;
        _hooks = hooks;
        _extensions = extensions;
        _frp = frp;
        _easyTier = easyTier;

        ExtensionLayout.Localize = _localization.Resolve;
        InitializeComponent();
        InitializeInstanceMetrics();
        InitializeAppearanceSettings();
        InitializeColumnMenus();
        ObserveFormEditors(SettingsContentGrid, UpdateSettingsApply);
        TroubleTarget.ItemsSource = _profiles;
        _easyTier.StatusChanged += OnEasyTierStatus;
        ApplyLanguage();
        _localization.LanguageChanged += OnLanguageChanged;
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, ReleaseSidebarToggleOnPointerMove, RoutingStrategies.Tunnel);
        ProfilesTable.AddHandler(PointerPressedEvent, OnProfileTablePointerPressed, RoutingStrategies.Tunnel);
        ProfilesListBox.ItemsSource = _profiles;
        NotificationItems.ItemsSource = _notifications;
        ModCheckItems.ItemsSource = _modCheckNotifications;
        InitializeDownloads();
        _serverProcessService.ProfileOutputReceived += OnServerOutput;
        _serverProcessService.StatusChanged += OnServerStatusChanged;
        _logTailService.ProfileLogLineReceived += OnProfileLogLineReceived;
        Opened += OnWindowOpened;
        Closed += OnWindowClosed;
        Closing += OnWindowClosing;
    }

    public void RequestExit()
    {
        _exitRequested = true;
        Close();
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e) =>
        WindowState = Avalonia.Controls.WindowState.Minimized;

    private void OnMaximizeRestoreClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == Avalonia.Controls.WindowState.Maximized
            ? Avalonia.Controls.WindowState.Normal
            : Avalonia.Controls.WindowState.Maximized;
        var isMaximized = WindowState == Avalonia.Controls.WindowState.Maximized;
        MaximizeIcon.IsVisible = !isMaximized;
        RestoreIcon.IsVisible = isMaximized;
    }

    private void OnCloseTitleBarClick(object? sender, RoutedEventArgs e) => Close();

    private async void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        FlushNetworkEdits();
        if (_extensionCloseComplete) return;
        if (!_exitRequested && e.CloseReason is not (WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown) &&
            _preferencesService.Load().CloseToTrayOnExit)
        {
            e.Cancel = true;
            ShowInTaskbar = false;
            Hide();
            return;
        }
        e.Cancel = true;
        if (_extensionClosePending) return;
        _extensionClosePending = true;
        IsEnabled = false;
        try
        {
            await _startingServices;
            if (_networkIdle != null) await _networkIdle.Task;
            if (_integrationIdle != null) await _integrationIdle.Task;
            await Task.WhenAll(_modChecks.Values.Select(checks => checks.DrainAsync()));
            if (_preserveServicesOnExit)
            {
                var workspace = _activeWorkspace ?? _preferencesService.Load().WorkspaceRoot;
                var restart = LauncherRestartState.Capture(_frp, _ownedFrp, _easyTier.GetCurrentStatus().IsRunning, _mcp.IsRunning);
                await _extensions.PrepareForRestartAsync(connections => (restart with { Extensions = connections }).SaveAsync(workspace));
            }
            else
            {
                await Task.WhenAll(_ownedFrp.Select(id => _frp.StopAsync(id)).Append(
                    _startedEasyTier ? _easyTier.StopAsync(NetworkStopTimeout) : Task.CompletedTask));
                await _extensions.ShutdownAsync();
            }
        }
        catch (Exception ex)
        {
            _extensionClosePending = _preserveServicesOnExit = _exitRequested = false;
            RelaunchAfterExit = null;
            IsEnabled = true;
            _updates.CancelPendingUpdate();
            InstallUpdateButton.IsEnabled = true;
            Report(L("关闭启动器失败", "Could not close the launcher"), ex.Message, true);
            return;
        }
        _extensionClosePending = false;
        _extensionCloseComplete = true;
        Dispatcher.UIThread.Post(Close);
    }

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        var preferences = _preferencesService.Load();
        _activeWorkspace = preferences.WorkspaceRoot;
        LauncherRestartState? restart = null;
        try { restart = LauncherRestartState.Take(_activeWorkspace); }
        catch (Exception ex) { Report(L("读取重启状态失败", "Could not read restart state"), ex.Message, true); }
        RefreshVersions();
        RefreshProfiles();
        StartStatusTimer();
        if (preferences.StartHiddenOnLaunch)
        {
            ShowInTaskbar = false;
            Hide();
        }
        LoadSettings();
        _startingServices = RunAction(L("恢复启动器服务", "Restore launcher services"), () => StartLauncherServicesAsync(preferences, restart));
        try
        {
            await _serverProcessService.RefreshStatusesAsync();
            UpdateStatus();
        }
        catch (Exception ex)
        {
            AppendLog(L("恢复服务器状态失败", "Could not restore server status") + " · " + ex.Message);
        }

        await _startingServices;
        if (_networkClosed || _extensionClosePending) return;
        if (preferences.AutoCheckUpdates)
            _ = CheckUpdatesAsync(false);
        if (preferences.AutoStartServerOnLaunch)
            foreach (var profile in _profiles.Where(p => StartupIds(preferences).Contains(p.Id)).ToArray())
                if (!_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
                    await RunAction(L("自动启动", "Automatic startup") + " · " + profile.Name, () => _serverProcessService.StartAsync(profile));
    }

    private async Task StartLauncherServicesAsync(LauncherPreferences preferences, LauncherRestartState? restart)
    {
        await InitializeIntegrationsAsync(preferences, restart);
        if (_networkClosed) return;
        await RunExtensionAction(L("启动扩展", "Start extensions"), () => restart == null
            ? _extensions.InitializeAsync(_networkLifetime.Token) : _extensions.ResumeAfterRestartAsync(restart.Extensions, _networkLifetime.Token));
        if (_networkClosed) return;
        if (ExtensionsPage.IsVisible) ShowExtensions();
        if (_networkIdle != null) await _networkIdle.Task;
        await StartNetworkServicesOnLaunch(preferences, restart);
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _localization.LanguageChanged -= OnLanguageChanged;
        CloseNetworkServices();
        LogsPage.Close();
        StopAdministrationPage();
        CloseAdministrationDrawer();
        LeaveInstancePage();
        _serverProcessService.StatusChanged -= OnServerStatusChanged;
        _statusTimer?.Stop();
        _toastTimer?.Stop();
        if (_statusTimer is not null) _statusTimer.Tick -= OnStatusTimer;
        _serverProcessService.ProfileOutputReceived -= OnServerOutput;
        _selectionLoad?.Cancel();
        _logTailService.ProfileLogLineReceived -= OnProfileLogLineReceived;
        _consoleLogs.Drain();
        _ = _logTailService.StopAsync();
    }

    private void RefreshProfiles(string? selectId = null)
    {
        var profiles = _profileService.GetProfiles();
        _profiles.Clear();
        foreach (var profile in profiles)
            _profiles.Add(profile);
        _ = ReloadScheduledProfilesAsync();
        _selectedProfileIds.RemoveWhere(id => profiles.All(profile => profile.Id != id));
        RenderProfileRows(updateSizes: true);

        var target = profiles.FirstOrDefault(profile => profile.Id == selectId)
            ?? profiles.FirstOrDefault(profile => profile.Id == _selectedProfile?.Id)
            ?? profiles.FirstOrDefault();
        ProfilesListBox.SelectedItem = target;
        if (target is null)
        {
            _selectedProfile = null;
            _selectionLoad?.Cancel();
            _ = _logTailService.StopAsync();
            LeaveInstancePage();
            CloseInstanceDrawers();
            ConfigPathText.Text = string.Empty;
            LogPathText.Text = string.Empty;
            LogViewer.Text = string.Empty;
            UpdateStatus();
        }
    }

    private async void OnProfileSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ProfilesListBox.SelectedItem is not InstanceProfile profile)
            return;

        _selectionLoad?.Cancel();
        using var load = new CancellationTokenSource();
        _selectionLoad = load;
        if (_selectedProfile?.Id != profile.Id) CommandInput.Clear();
        _selectedProfile = profile;
        LogPathText.Text = _logTailService.GetLogDirectory(profile);
        UpdateStatus();
        LogViewer.Text = string.Empty;

        try
        {
            await _logTailService.StopAsync();
            load.Token.ThrowIfCancellationRequested();
            await _logTailService.StartAsync(profile, replayExisting: true, cancellationToken: load.Token);
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested) { }
        catch (Exception ex)
        {
            AppendLog(L("加载实例失败", "Could not load instance") + " · " + ex.Message);
        }
        finally
        {
            if (_selectionLoad == load)
                _selectionLoad = null;
        }
    }

    private async void OnCreateProfileClick(object? sender, RoutedEventArgs e)
    {
        var name = ProfileNameTextBox.Text?.Trim();
        var (engine, version, build) = SelectedCreateVersion();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(version))
        {
            Report(L("创建实例", "Create instance"), L("请输入实例名称并选择已安装的服务端版本。", "Enter an instance name and select an installed server version."));
            return;
        }

        if (!await ConfirmationWindow.Ask(this, L("创建实例", "Create instance"),
            name + Environment.NewLine + L("将在实例 Mods 目录安装 Server Bridge，用于读取状态、玩家事件和性能报告。",
                "Server Bridge will be installed in this instance’s Mods directory for status, player events and performance reports."),
            L("创建并部署", "Create and deploy"))) return;
        await RunAction(L("创建实例", "Create instance") + " · " + name, async () =>
        {
            CreateInstanceButton.IsEnabled = false;
            CreateInstanceSpinner.IsVisible = true;
            try
            {
                var profileDirectory = Path.GetDirectoryName(CreateSavesPathTextBox.Text) ?? _preferencesService.Load().ProfileDirectory;
                var profile = await _profileService.CreateProfileAsync(name, version, profileDirectory, engine, build);
                InstanceCreateOverlay.IsVisible = false;
                ProfileNameTextBox.Text = string.Empty;
                var existing = _profiles.FirstOrDefault(item => item.Id == profile.Id);
                if (existing == null) _profiles.Insert(0, profile);
                ProfilesListBox.SelectedItem = existing ?? profile;
                RenderProfileRows();
                _ = RefreshProfilePorts(profile);
                _ = UpdateProfileSizesAsync([profile]);
                _ = ReloadScheduledProfilesAsync();
            }
            finally
            {
                CreateInstanceSpinner.IsVisible = false;
                CreateInstanceButton.IsEnabled = true;
            }
        });
    }

    private async void OnImportProfileClick(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = L("选择含 serverconfig.json 的实例数据目录", "Select an instance data folder containing serverconfig.json"),
            AllowMultiple = false
        });
        if (folders.Count == 0 || string.IsNullOrWhiteSpace(folders[0].TryGetLocalPath()))
            return;

        await RunAction(L("导入服务端目录", "Import server folder"), async () =>
        {
            var path = folders[0].TryGetLocalPath()!;
            var (engine, version, build) = SelectedCreateVersion();
            if (engine == ServerEngine.Stratum && build.Length == 0)
                throw new InvalidOperationException(L("请先选择已安装的 Stratum 构建。", "Select an installed Stratum build."));
            var profile = await Task.Run(() => _profileService.ImportProfile(path, engine, version, build));
            RefreshProfiles(profile.Id);
            InstanceCreateOverlay.IsVisible = false;
        });
    }

    private async void OnDeleteProfileClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is { } profile) await RemoveInstance(profile);
    }


    private async void OnLaunchClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile || _serverBusy) return;
        _serverBusy = true;
        UpdateStatus();
        var running = _serverProcessService.GetCurrentStatus(profile.Id).IsRunning;
        _serverOperations[profile.Id] = running ? "stopping" : "starting";
        OnStatusTimer(this, EventArgs.Empty);
        try
        {
            if (!running && !await ConfirmBridgeForStart([profile])) return;
            await RunAction((running ? L("停止", "Stop") : L("启动", "Start")) + " · " + profile.Name, () => running
                ? _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(20))
                : _serverProcessService.StartAsync(profile));
        }
        finally
        {
            _serverOperations.Remove(profile.Id);
            _serverBusy = false;
            UpdateStatus();
            OnStatusTimer(this, EventArgs.Empty);
        }
    }

    private void OnServerStatusChanged(object? sender, ServerRuntimeStatus e)
    {
        if (Interlocked.Exchange(ref _statusRefreshQueued, 1) != 0) return;
        Dispatcher.UIThread.Post(() =>
        {
            Interlocked.Exchange(ref _statusRefreshQueued, 0);
            if (_networkClosed) return;
            UpdateStatus();
            OnStatusTimer(this, EventArgs.Empty);
        }, DispatcherPriority.Background);
    }

    private void UpdateStatus()
    {
        var status = _selectedProfile is null
            ? new ServerRuntimeStatus()
            : _serverProcessService.GetCurrentStatus(_selectedProfile.Id);
        UpdateTroubleshootingActions();
        CommandInput.IsEnabled = status.IsRunning && status.CanSendCommands;
    }

    private void OnProfileLogLineReceived(object? sender, ProfileLogLine e)
    {
        if (e.ProfileId != _selectedProfile?.Id || ConsoleLogFilterRuleRules.MatchesAny(_logFilters, e.Line))
            return;
        _consoleLogs.Enqueue(e.ProfileId, e.Line);
    }

    private void FlushConsoleLogs()
    {
        var pending = _consoleLogs.Drain();
        if (_networkClosed) return;
        var lines = pending.Where(line => line.ProfileId == _selectedProfile?.Id &&
            !ConsoleLogFilterRuleRules.MatchesAny(_logFilters, line.Line)).Select(line => line.Line).ToArray();
        LogViewer.AppendLines(lines);
    }

    private void AppendLog(string line) => LogViewer.AppendLine(line);

    private void OnOpenLogFolderClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is null)
            return;
        var path = _logTailService.GetLogDirectory(_selectedProfile);
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
