using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private string? _settingsBaseline;
    private bool _applyingSettings;

    private sealed record SettingsDraft(string Workspace, string Language, ThemeMode Theme, bool WindowsStartup,
        bool StartHidden, bool CloseToTray, bool AutoRestart, bool AutoLaunch, List<string> StartupIds,
        List<string> Commands, List<ConsoleLogFilterRule> Filters, SaveCompressionSettings Compression,
        string Catalog, GitHubProxyKind Proxy, bool CheckUpdates, bool Chunked, int Chunks, int Threads, AppearanceSettings Appearance)
    {
        public void WriteTo(LauncherPreferences prefs)
        {
            prefs.WorkspaceRoot = Workspace;
            prefs.Language = Language;
            prefs.ThemeMode = Theme;
            prefs.Appearance = Appearance.Normalize();
            prefs.StartWithWindows = WindowsStartup;
            prefs.StartHiddenOnLaunch = StartHidden;
            prefs.CloseToTrayOnExit = CloseToTray;
            prefs.AutoRestartServerAfterCrash = AutoRestart;
            prefs.AutoStartServerOnLaunch = AutoLaunch;
            prefs.AutoStartServerProfileIds = StartupIds;
            prefs.AutoStartServerProfileId = StartupIds.FirstOrDefault() ?? "";
            prefs.QuickCommands = Commands.Where(command => command.Length > 0).ToList();
            prefs.ConsoleLogFilters = ConsoleLogFilterRuleRules.NormalizeMany(Filters);
            prefs.SaveCompression = Compression;
            prefs.ServerDownloadCatalogUrl = Catalog;
            prefs.GitHubProxy = Proxy;
            prefs.AutoCheckUpdates = CheckUpdates;
            prefs.EnableChunkedDownloads = Chunked;
            prefs.DownloadChunkCount = Chunks;
            prefs.DownloadThreadCount = Threads;
        }
    }

    private SettingsDraft ReadSettingsDraft() => new(
        Workspace: WorkspacePathText.Text?.Trim() ?? "",
        Language: (LanguageChoice.SelectedItem as ComboBoxItem)?.Tag as string ?? _localization.CurrentCulture.Name,
        Theme: (ThemeMode)Math.Max(0, ThemeComboBox.SelectedIndex),
        WindowsStartup: WindowsStartup.IsChecked == true,
        StartHidden: StartHidden.IsChecked == true,
        CloseToTray: CloseToTrayCheckBox.IsChecked == true,
        AutoRestart: AutoRestart.IsChecked == true,
        AutoLaunch: AutoLaunch.IsChecked == true,
        StartupIds: StartupProfiles.Children.OfType<CheckBox>().Where(box => box.IsChecked == true).Select(box => (string)box.Tag!).ToList(),
        Commands: _commandDrafts, Filters: _filterDrafts,
        Compression: new SaveCompressionSettings
        {
            Enabled = CompressSaves.IsChecked == true, CompressionPath = CompressionPath.Text?.Trim() ?? "",
            CompressionLevel = (int)(CompressionLevel.Value ?? 3), UpdateMode = (SaveCompressionUpdateMode)Math.Max(0, CompressionMode.SelectedIndex),
            DeleteSourceFiles = DeleteCompressedSource.IsChecked == true
        },
        Catalog: CatalogUrl.Text?.Trim() ?? "",
        Proxy: ProxyChoice.SelectedItem is GitHubProxyKind proxy ? proxy : GitHubProxyKind.Direct,
        CheckUpdates: AutoCheck.IsChecked == true,
        Chunked: Chunked.IsChecked == true,
        Chunks: (int)(ChunkCount.Value ?? 4),
        Threads: (int)(ThreadCount.Value ?? 4), Appearance: ReadAppearance());

    private string SettingsSignature() => JsonSerializer.Serialize(ReadSettingsDraft());

    private void UpdateSettingsApply() =>
        SettingsApply.IsEnabled = !_applyingSettings && _settingsBaseline != null && SettingsSignature() != _settingsBaseline;

    private static void ObserveFormEditors(Control form, Action changed)
    {
        form.AddHandler(TextBox.TextChangingEvent, (_, _) => changed());
        form.AddHandler(ToggleButton.IsCheckedChangedEvent, (_, _) => changed());
        form.AddHandler(SelectingItemsControl.SelectionChangedEvent, (_, _) => changed());
        form.AddHandler(NumericUpDown.ValueChangedEvent, (_, _) => changed());
    }

    private async void OnPickDirectory(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TextBox input } button) return;
        string title = AutomationProperties.GetName(button) ?? L("选择目录", "Choose folder");
        await RunAction(title, () => PickDirectory(input, title), button);
    }

    private async Task PickDirectory(TextBox input, string title, string? baseDirectory = null)
    {
        var current = input.Text?.Trim();
        if (baseDirectory != null && !string.IsNullOrEmpty(current) && !Path.IsPathFullyQualified(current))
            current = Path.Combine(baseDirectory, current);
        using var start = Directory.Exists(current) ? await StorageProvider.TryGetFolderFromPathAsync(Path.GetFullPath(current)) : null;
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title, SuggestedStartLocation = start });
        using var selected = folders.FirstOrDefault();
        if (selected?.TryGetLocalPath() is { } directory) input.Text = directory;
    }

    private bool ValidateDirectory(TextBox field, string category, bool optional)
    {
        var path = field.Text?.Trim();
        if (string.IsNullOrEmpty(path) && optional) return true;
        try
        {
            if (!string.IsNullOrEmpty(path) && !File.Exists(Path.GetFullPath(path))) return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) { }
        ShowSettingsCategory(category);
        UpdateMessage.Text = L("请输入有效的目录路径。", "Enter a valid directory path.");
        field.Focus();
        return false;
    }

    private async void OnApplySettings(object? sender, RoutedEventArgs e)
    {
        if (!SettingsApply.IsEnabled || !ValidateDirectory(WorkspacePathText, "instances", false) ||
            !ValidateDirectory(CompressionPath, "backup", true) || !ValidateAppearance()) return;
        var draft = ReadSettingsDraft();
        if (!Uri.TryCreate(draft.Catalog, UriKind.Absolute, out var catalogUrl) || catalogUrl.Scheme is not ("http" or "https"))
        {
            ShowSettingsCategory("downloads");
            UpdateMessage.Text = L("请输入有效的 HTTP 或 HTTPS 目录地址。", "Enter a valid HTTP or HTTPS catalog URL.");
            CatalogUrl.Focus();
            return;
        }
        draft = draft with { Catalog = catalogUrl.AbsoluteUri, Workspace = Path.TrimEndingDirectorySeparator(Path.GetFullPath(draft.Workspace)) };
        try { await ApplyLauncherSettingsAsync(this, draft.Workspace, draft); }
        catch (Exception ex)
        {
            UpdateMessage.Text = L("应用设置失败", "Could not apply settings") + " · " + ex.Message;
            Report(L("设置应用失败", "Settings apply failed"), ex.Message, true);
        }
    }

    private async void OnResetLauncherSettings(object? sender, RoutedEventArgs e)
    {
        if (_activeWorkspace is not { } currentWorkspace || _applyingSettings) return;
        var dialog = new WorkspaceSetupWindow(currentWorkspace, reset: true,
            (owner, workspace) => ApplyLauncherSettingsAsync(owner, workspace, draft: null));
        await dialog.ShowDialog(this);
    }

    private async Task<bool> ApplyLauncherSettingsAsync(Window owner, string workspace, SettingsDraft? draft)
    {
        bool reset = draft is null;
        bool switching = !workspace.Equals(Path.TrimEndingDirectorySeparator(_preferencesService.Load().WorkspaceRoot),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        if ((reset || switching) && (_networkBusy || _integrationBusy))
            throw new InvalidOperationException(L("网络服务操作进行中，请在完成后应用。", "A network service operation is in progress. Apply once it finishes."));
        bool applied = false;
        _applyingSettings = true;
        SettingsLayout.IsEnabled = false;
        UpdateSettingsApply();
        try
        {
            async Task Save()
            {
                if (switching && !await StopNetworkForWorkspaceChangeAsync(owner)) return;
                if (switching) await Task.WhenAll(_modChecks.Values.Select(checks => checks.DrainAsync()));
                var previous = _preferencesService.Load();
                var prefs = reset ? new LauncherPreferences { WorkspaceRoot = workspace } : previous;
                bool oldStartup = previous.StartWithWindows;
                draft?.WriteTo(prefs);
                prefs.IsOnboardingCompleted = true;
                if (switching) await _extensions.ShutdownAsync();
                try
                {
                    if (switching || reset) await _remote.StopAsync();
                    if (reset && _remote.Settings(previous.WorkspaceRoot) is { Enabled: true } agent)
                        await _remote.ConfigureAsync(previous.WorkspaceRoot, agent with { Enabled = false }, _networkLifetime.Token);
                    if (reset && _mcp.IsRunning) await _mcp.StopAsync(_networkLifetime.Token);
                    if (OperatingSystem.IsWindows() && oldStartup != prefs.StartWithWindows) SetWindowsStartup(prefs.StartWithWindows);
                    _preferencesService.Save(prefs);
                }
                catch
                {
                    if (OperatingSystem.IsWindows() && oldStartup != prefs.StartWithWindows) SetWindowsStartup(oldStartup);
                    throw;
                }
                finally
                {
                    if (switching)
                    {
                        _preferencesService.Load();
                        await _extensions.InitializeAsync(_networkLifetime.Token);
                    }
                    if (switching || reset)
                        await RunAction("LauncherGo Agent", () => _remote.ResumeAsync(_preferencesService.Load().WorkspaceRoot, _networkLifetime.Token));
                }
                if (switching)
                {
                    _activeWorkspace = prefs.WorkspaceRoot;
                    SetRemoteHosts(null);
                    _ownedFrp.Clear();
                    _startedEasyTier = false;
                    LeaveInstancePage();
                    if (NetworkPage.IsVisible) ShowNetworkPane();
                    RefreshVersions();
                    _selectedProfile = null;
                    RefreshProfiles();
                    await OpenHooksAsync(prefs.WorkspaceRoot);
                    if (IntegrationsPage.IsVisible) ShowIntegrationPane();
                    if (ExtensionsPage.IsVisible) ShowExtensions();
                    if (LogsPage.IsVisible) LogsPage.Start(_profiles.ToArray());
                    if (AdministrationPage.IsVisible) _ = RefreshAdministrationAsync();
                }
                _localization.SetLanguage(prefs.Language);
                LauncherAppearance.Apply(prefs);
                LoadSettings();
                UpdateMessage.Text = reset ? _localization["WorkspaceResetDone"] : L("设置已应用", "Settings applied");
                applied = true;
            }
            if (switching || reset) await NetworkAction(Save, propagateErrors: true);
            else await Save();
            return applied;
        }
        finally
        {
            _applyingSettings = false;
            SettingsLayout.IsEnabled = true;
            UpdateSettingsApply();
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private void SetWindowsStartup(bool enabled)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")
            ?? throw new InvalidOperationException(L("无法打开 Windows 启动项。", "Could not open Windows startup settings."));
        if (!enabled) { key.DeleteValue("LauncherGo", throwOnMissingValue: false); return; }
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException(L("找不到启动器路径。", "Launcher path not found."));
        var command = $"\"{exe}\"";
        if (Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            command += $" \"{Path.GetFullPath(Environment.GetCommandLineArgs()[0])}\"";
        key.SetValue("LauncherGo", command);
    }

    private static string AvaloniaVersion => typeof(Window).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
        ?.InformationalVersion.Split('+')[0] ?? typeof(Window).Assembly.GetName().Version?.ToString() ?? "—";

    private void LoadAbout()
    {
        AboutSystem.Text = $"{RuntimeInformation.OSDescription} · {RuntimeInformation.OSArchitecture}";
        AboutRuntime.Text = $"{RuntimeInformation.FrameworkDescription} · {RuntimeInformation.ProcessArchitecture}";
        AboutAvalonia.Text = AvaloniaVersion;
        if (AboutDocument.SelectedIndex < 0) AboutDocument.SelectedIndex = 0;
    }

    private void OnAboutDocumentChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (AboutDocument.SelectedItem is not ComboBoxItem { Tag: string file }) return;
        try { AboutDocumentText.Text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { AboutDocumentText.Text = ex.Message; }
    }
}
