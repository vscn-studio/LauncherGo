using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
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
            ServiceLocator.GetRequiredService<ILauncherUpdateService>())
    {
    }

    public LauncherMainWindow(
        ILauncherPreferencesService preferencesService,
        IInstanceProfileService profileService,
        IInstanceServerConfigService configService,
        IServerProcessService serverProcessService,
        ILogTailService logTailService, IServerPackageService packages,
        IInstanceSaveService saves, ILauncherUpdateService updates)
    {
        _preferencesService = preferencesService;
        _profileService = profileService;
        _configService = configService;
        _serverProcessService = serverProcessService;
        _logTailService = logTailService;
        _packages = packages;
        _saves = saves;
        _updates = updates;

        InitializeComponent();
        ApplyLanguage();
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
        ProfilesTable.AddHandler(PointerPressedEvent, OnProfileTablePointerPressed, RoutingStrategies.Tunnel);
        ProfilesTable.AddHandler(PointerReleasedEvent, OnProfileColumnSplitterPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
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
        WorkspacePathText.Text = $"工作区：{preferences.WorkspaceRoot}";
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
        Report("软件", "启动器已就绪");
        if (preferences.AutoCheckUpdates)
            _ = CheckUpdatesAsync(false);
        if (preferences.AutoStartServerOnLaunch)
            foreach (var profile in _profiles.Where(p => StartupIds(preferences).Contains(p.Id)).ToArray())
                if (!_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
                    await RunAction("自动启动 " + profile.Name, () => _serverProcessService.StartAsync(profile));
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _serverProcessService.StatusChanged -= OnServerStatusChanged;
        _statusTimer?.Stop();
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
            SavesList.ItemsSource = null;
            ModsList.ItemsSource = null;
            ConfigPathText.Text = string.Empty;
            LogPathText.Text = string.Empty;
            ConfigEditor.Text = string.Empty;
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
        _selectedProfile = profile;
        InstanceContentTitle.Text = profile.Name;
        ConfigPathText.Text = Path.Combine(profile.DirectoryPath, "serverconfig.json");
        LogPathText.Text = Path.Combine(profile.DirectoryPath, "Logs");
        UpdateStatus();
        LogViewer.Text = string.Empty;

        ConfigEditor.Text = string.Empty;
        try
        {
            var json = await _configService.LoadRawJsonAsync(profile, load.Token);
            load.Token.ThrowIfCancellationRequested();
            ConfigEditor.Text = json;
            await RefreshInstanceFiles(profile);
            load.Token.ThrowIfCancellationRequested();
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

    private void OnDeleteProfileClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is null)
            return;

        if (_serverProcessService.GetCurrentStatus(_selectedProfile.Id).IsRunning)
        {
            AppendLog("[系统] 运行中的实例不能移除。");
            return;
        }

        _profileService.DeleteProfiles([_selectedProfile.Id], deleteData: false);
        _selectedProfile = null;
        RefreshProfiles();
    }

    private async void OnSaveConfigClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile || ConfigEditor.Text is not { } json)
            return;
        await RunAction($"保存配置 {profile.Name}", async () =>
        {
            using var document = JsonDocument.Parse(json);
            await _configService.SaveRawJsonAsync(profile, json);
        });
    }

    private async void OnImportConfigClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile)
            return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择服务端 JSON 配置",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }]
        });
        if (files.Count == 0 || string.IsNullOrWhiteSpace(files[0].TryGetLocalPath()))
            return;

        await RunAction($"导入配置 {profile.Name}", async () =>
        {
            await _configService.ImportRawJsonAsync(profile, files[0].TryGetLocalPath()!);
            var json = await _configService.LoadRawJsonAsync(profile);
            if (profile == _selectedProfile) ConfigEditor.Text = json;
        });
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
        ServerStatusText.Text = status.IsRunning
            ? $"运行中 · PID {status.ProcessId} · {status.OnlinePlayers} 位玩家"
            : string.IsNullOrWhiteSpace(status.Message) ? (string?)Resources["ShellStopped"] : status.Message;
        LaunchButton.Content = Resources[status.IsRunning ? "ShellStopServer" : "ShellStartServer"];
        LaunchButton.IsEnabled = _selectedProfile is not null && !_serverBusy;
        InstanceTabs.IsEnabled = _selectedProfile is not null;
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

    private void AppendLog(string line)
    {
        if (line.StartsWith("[系统]", StringComparison.Ordinal))
            Report("启动器", line[4..].Trim());
        var document = LogViewer.Document;
        document.Insert(document.TextLength, line + Environment.NewLine);
        while (document.LineCount > 1200)
        {
            var firstLine = document.GetLineByNumber(1);
            var nextLine = document.GetLineByNumber(2);
            document.Remove(firstLine.Offset, nextLine.Offset - firstLine.Offset);
        }
        LogViewer.CaretOffset = document.TextLength;
        LogViewer.TextArea.Caret.BringCaretToView();
    }

    private void OnClearLogsClick(object? sender, RoutedEventArgs e) => LogViewer.Text = string.Empty;

    private void OnOpenLogFolderClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is null)
            return;
        var path = Path.Combine(_selectedProfile.DirectoryPath, "Logs");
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

    private void OnCloseToTrayChanged(object? sender, RoutedEventArgs e)
    {
        if (_savingPreferences)
            return;
        var preferences = _preferencesService.Load();
        preferences.CloseToTrayOnExit = CloseToTrayCheckBox.IsChecked == true;
        _preferencesService.Save(preferences);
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

        var preferences = _preferencesService.Load();
        preferences.WorkspaceRoot = folders[0].TryGetLocalPath()!;
        _preferencesService.Save(preferences);
        WorkspacePathText.Text = $"工作区：{preferences.WorkspaceRoot}";
        RefreshVersions();
        _selectedProfile = null;
        RefreshProfiles();
        LoadSettings();
    }
}
