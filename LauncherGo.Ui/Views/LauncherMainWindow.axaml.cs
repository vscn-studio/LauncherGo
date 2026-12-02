using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using LauncherGo.Ui;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow : Window
{
    private readonly ILauncherPreferencesService _preferencesService;
    private readonly IInstanceProfileService _profileService;
    private readonly IInstanceServerConfigService _configService;
    private readonly IServerProcessService _serverProcessService;
    private readonly ILogTailService _logTailService;
    private readonly ObservableCollection<InstanceProfile> _profiles = [];
    private InstanceProfile? _selectedProfile;
    private CancellationTokenSource? _selectionLoad;
    private bool _savingPreferences;
    private bool _exitRequested;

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
            ServiceLocator.GetRequiredService<IModUpdateService>(),
            ServiceLocator.GetRequiredService<IAutomationSettingsService>(),
            ServiceLocator.GetRequiredService<IAutomationService>(),
            ServiceLocator.GetRequiredService<IAutomationHistory>(),
            ServiceLocator.GetRequiredService<IPlayerReviewService>(),
            ServiceLocator.GetRequiredService<IFrpService>(), ServiceLocator.GetRequiredService<IThirdPartyFrpcService>(),
            ServiceLocator.GetRequiredService<IEasyTierService>())
    {
    }

    public LauncherMainWindow(
        ILauncherPreferencesService preferencesService,
        IInstanceProfileService profileService,
        IInstanceServerConfigService configService,
        IServerProcessService serverProcessService,
        ILogTailService logTailService, IServerPackageService packages,
        IInstanceSaveService saves, ILauncherUpdateService updates,
        IInstanceModService mods, IModUpdateService modUpdates,
        IAutomationSettingsService automationSettings, IAutomationService automation,
        IAutomationHistory automationHistory, IPlayerReviewService playerReview,
        IFrpService frp, IThirdPartyFrpcService thirdPartyFrpc, IEasyTierService easyTier)
    {
        _preferencesService = preferencesService;
        _profileService = profileService;
        _configService = configService;
        _serverProcessService = serverProcessService;
        _logTailService = logTailService;
        _packages = packages;
        _saves = saves;
        _updates = updates;
        _mods = mods;
        _modUpdates = modUpdates;
        _automationSettings = automationSettings;
        _automation = automation;
        _automationHistory = automationHistory;
        _playerReview = playerReview;
        _frp = frp;
        _vendor = thirdPartyFrpc;
        _easyTier = easyTier;

        InitializeComponent();
        InitializeColumnMenus();
        _frp.StatusChanged += OnFrpStatus;
        _vendor.StatusChanged += OnFrpStatus;
        _easyTier.StatusChanged += OnEasyTierStatus;
        ApplyLanguage();
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, ReleaseSidebarToggleOnPointerMove, RoutingStrategies.Tunnel);
        ProfilesTable.AddHandler(PointerPressedEvent, OnProfileTablePointerPressed, RoutingStrategies.Tunnel);
        ProfilesListBox.ItemsSource = _profiles;
        NotificationItems.ItemsSource = _notifications;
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

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_exitRequested || e.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown)
            return;
        if (!_preferencesService.Load().CloseToTrayOnExit)
            return;
        e.Cancel = true;
        ShowInTaskbar = false;
        Hide();
    }

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        var preferences = _preferencesService.Load();
        _savingPreferences = true;
        LanguageChoice.SelectedItem = LanguageChoice.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag as string, _localization.CurrentCulture.Name, StringComparison.OrdinalIgnoreCase));
        ThemeComboBox.SelectedIndex = (int)preferences.ThemeMode;
        CloseToTrayCheckBox.IsChecked = preferences.CloseToTrayOnExit;
        _savingPreferences = false;

        RefreshVersions();
        RefreshProfiles();
        StartStatusTimer();
        try
        {
            await _serverProcessService.RefreshStatusesAsync();
            UpdateStatus();
        }
        catch (Exception ex)
        {
            AppendLog($"[系统] 恢复服务器状态失败：{ex.Message}");
        }

        if (preferences.StartHiddenOnLaunch)
        {
            ShowInTaskbar = false;
            Hide();
        }
        LoadSettings();
        StartNetworkServicesOnLaunch(preferences);
        if (preferences.AutoCheckUpdates)
            _ = CheckUpdatesAsync(false);
        if (preferences.AutoStartServerOnLaunch)
            foreach (var profile in _profiles.Where(p => StartupIds(preferences).Contains(p.Id)).ToArray())
                if (!_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
                    await RunAction("自动启动 " + profile.Name, () => _serverProcessService.StartAsync(profile));
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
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
            AppendLog($"[系统] 加载实例失败：{ex.Message}");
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
        var version = InstalledVersionsComboBox.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(version))
        {
            AppendLog("[系统] 请输入实例名称并选择已安装的服务端版本。");
            return;
        }

        await RunAction($"创建实例 {name}", async () =>
        {
            var profileDirectory = Path.GetDirectoryName(CreateSavesPathTextBox.Text) ?? _preferencesService.Load().ProfileDirectory;
            var profile = await Task.Run(() => _profileService.CreateProfile(name, version, profileDirectory));
            ProfileNameTextBox.Text = string.Empty;
            RefreshProfiles(profile.Id);
            InstanceCreateOverlay.IsVisible = false;
        });
    }

    private async void OnImportProfileClick(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "选择现有 Vintage Story 服务端目录",
            AllowMultiple = false
        });
        if (folders.Count == 0 || string.IsNullOrWhiteSpace(folders[0].TryGetLocalPath()))
            return;

        await RunAction("导入服务端目录", async () =>
        {
            var path = folders[0].TryGetLocalPath()!;
            var profile = await Task.Run(() => _profileService.ImportProfile(path));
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
            await RunAction($"{(running ? "停止" : "启动")} {profile.Name}", () => running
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

    private void OnServerStatusChanged(object? sender, ServerRuntimeStatus e) =>
        Dispatcher.UIThread.Post(() => { UpdateStatus(); OnStatusTimer(this, EventArgs.Empty); });

    private void UpdateStatus()
    {
        var status = _selectedProfile is null
            ? new ServerRuntimeStatus()
            : _serverProcessService.GetCurrentStatus(_selectedProfile.Id);
        RestartServer.IsEnabled = status.IsRunning && !_serverBusy;
        TroubleTarget.Text = _selectedProfile?.Name ?? (string?)Resources["ShellNoInstanceSelected"];
        CommandInput.IsEnabled = status.IsRunning && status.CanSendCommands;
    }

    private void OnProfileLogLineReceived(object? sender, ProfileLogLine e)
    {
        if (e.ProfileId != _selectedProfile?.Id)
            return;
        Dispatcher.UIThread.Post(() => {
            if (e.ProfileId == _selectedProfile?.Id && !ConsoleLogFilterRuleRules.MatchesAny(_logFilters, e.Line))
                AppendLog(e.Line);
        });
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

    private void OnThemeSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_savingPreferences || ThemeComboBox.SelectedIndex < 0)
            return;
        var preferences = _preferencesService.Load();
        preferences.ThemeMode = (ThemeMode)ThemeComboBox.SelectedIndex;
        _preferencesService.Save(preferences);
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = preferences.ThemeMode switch
            {
                ThemeMode.Dark => ThemeVariant.Dark,
                ThemeMode.Light => ThemeVariant.Light,
                _ => ThemeVariant.Default
            };
        }
    }

    private async void OnWorkspaceBrowseClick(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "选择工作区目录",
            AllowMultiple = false
        });
        if (folders.Count == 0 || string.IsNullOrWhiteSpace(folders[0].TryGetLocalPath()))
            return;

        var path = folders[0].TryGetLocalPath()!;
        if (Path.GetFullPath(path).Equals(_preferencesService.Load().WorkspaceRoot,
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) return;
        await NetworkAction(async () =>
        {
            if (!await StopNetworkForWorkspaceChangeAsync()) return;
            var preferences = _preferencesService.Load();
            preferences.WorkspaceRoot = path;
            _preferencesService.Save(preferences);
            _networkInUse.Clear();
            ResetNetworkDrafts();
            RefreshVersions();
            _selectedProfile = null;
            RefreshProfiles();
            LoadSettings();
        }, L("切换工作区", "Switch workspace"));
    }
}
