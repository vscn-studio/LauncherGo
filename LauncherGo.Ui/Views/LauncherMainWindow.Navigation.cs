using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lucide.Avalonia;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IServerPackageService _packages;
    private readonly IInstanceSaveService _saves;
    private readonly ILauncherUpdateService _updates;
    private readonly ObservableCollection<NotificationEntry> _notifications = [];
    private int _unreadNotifications;
    private DispatcherTimer? _toastTimer;
    private readonly HashSet<object> _activeTasks = [];
    private List<ConsoleLogFilterRule> _filterDrafts = [];
    private List<string> _commandDrafts = [];
    private readonly Dictionary<string, string> _serverOperations = new(StringComparer.OrdinalIgnoreCase);
    private List<ConsoleLogFilterRule> _logFilters = [];
    private LauncherUpdateCheckResult? _availableUpdate;
    private DispatcherTimer? _statusTimer;
    private bool _globalServerBusy;
    private bool _serverBusy;
    private bool _sidebarCollapsed;
    private readonly HashSet<string> _selectedProfileIds = new(StringComparer.OrdinalIgnoreCase);
    private string _profileSortColumn = "CreatedAt";
    private bool _profileSortDescending = true;
    private const double MinProfileColumnWidth = 48;
    // Name, actions, port, version, size, creation time, ID, directory.
    private static readonly int[] ProfileColumnPriority = [1, 8, 2, 4, 5, 6, 3, 7];
    private readonly double[] _preferredProfileWidths = new double[9];
    private readonly HashSet<int> _hiddenProfileColumns = [];
    private readonly double[] _lastVisibleProfileWidths = new double[9];
    private readonly Dictionary<string, int?> _profilePorts = new(StringComparer.OrdinalIgnoreCase);
    private int _portReadNumber;

    private enum ToastSeverity { Information, Success, Error }

    private sealed record NotificationEntry(string Category, string Message, DateTime Timestamp, int RepeatCount, bool IsError)
    {
        public string TimeText => Timestamp.ToString("HH:mm");
        public string RepeatText => RepeatCount > 1 ? $"×{RepeatCount}" : string.Empty;
        public bool IsInformation => !IsError;
    }
    private double[]? _manualProfileWidths;
    private bool _keepSidebarToggleVisible;

    private void OnSidebarPointerEntered(object? sender, PointerEventArgs e) => SidebarToggleSurface.IsVisible = true;

    private void OnSidebarPointerExited(object? sender, PointerEventArgs e)
    {
        if (!_keepSidebarToggleVisible)
            SidebarToggleSurface.IsVisible = false;
    }

    private void ReleaseSidebarToggleOnPointerMove(object? sender, PointerEventArgs e)
    {
        if (!_keepSidebarToggleVisible) return;
        _keepSidebarToggleVisible = false;
        SidebarToggleSurface.IsVisible = SidebarRegion.IsPointerOver;
    }

    private void OnToggleSidebar(object? sender, RoutedEventArgs e)
    {
        _keepSidebarToggleVisible = true;
        _restoreScheduleSidebar = _restoreNetworkSidebar = false;
        if (_instancePage is { } page) page.RestoreSidebarOnLeave = false;
        SetSidebarCollapsed(!_sidebarCollapsed);
    }

    private void SetSidebarCollapsed(bool collapsed)
    {
        _sidebarCollapsed = collapsed;
        Sidebar.Width = _sidebarCollapsed ? 60 : 258;
        ((Grid)GlobalServerPanel.Parent!).ColumnDefinitions[0].Width = new GridLength(_sidebarCollapsed ? 60 : 258);
        GlobalServerStatus.IsVisible = !_sidebarCollapsed;
        InstancesLabel.IsVisible = VersionsLabel.IsVisible = LogsLabel.IsVisible =
            SchedulesLabel.IsVisible = PlayersLabel.IsVisible = NetworkLabel.IsVisible = !_sidebarCollapsed;
        SidebarToggleIcon.Kind = _sidebarCollapsed ? Lucide.Avalonia.LucideIconKind.PanelLeftOpen : Lucide.Avalonia.LucideIconKind.PanelLeftClose;
        AutomationProperties.SetName(ToggleSidebar, (string?)Resources[_sidebarCollapsed ? "ShellExpandSidebar" : "ShellCollapseSidebar"]);
        foreach (var button in new[] { InstancesNav, VersionsNav, SchedulesNav, PlayersNav, LogsNav, NetworkNav })
        {
            button.Classes.Set("sidebarCollapsed", _sidebarCollapsed);
            ButtonToolTips.Refresh(button);
        }
    }

    private void OnNavigate(object? sender, RoutedEventArgs e)
    {
        CloseInstanceDrawers();
        LeaveInstancePage();
        NavigateNetwork(sender == NetworkNav);
        InstancesPage.IsVisible = sender == InstancesNav;
        InstanceContentPage.IsVisible = false;
        VersionsPage.IsVisible = sender == VersionsNav;
        LogsPage.IsVisible = sender == LogsNav;
        OpenAdministrationPage(sender);
        foreach (var button in new[] { InstancesNav, VersionsNav, SchedulesNav, PlayersNav, LogsNav, NetworkNav })
            button.Classes.Set("active", sender == button);
        if (VersionsPage.IsVisible)
        {
            _ = LoadServerPackageCatalogAsync();
            RefreshVersions();
        }
        if (LogsPage.IsVisible) LogsPage.Start(_profiles.ToArray());
        else LogsPage.Stop();
        if (InstancesPage.IsVisible) _ = RefreshProfilePorts();
    }

    private void OnShowCreateInstance(object? sender, RoutedEventArgs e)
    {
        CloseInstanceDrawers();
        RefreshVersions();
        InstanceDirectoryTextBox.Clear();
        UpdateCreatePathPreview();
        NotificationPanel.IsVisible = false;
        InstanceCreateOverlay.IsVisible = true;
    }

    private void OnCloseCreateInstance(object? sender, RoutedEventArgs e) => InstanceCreateOverlay.IsVisible = false;

    private void OnCloseInstanceContent(object? sender, RoutedEventArgs e)
    {
        LeaveInstancePage();
        InstanceContentPage.IsVisible = false;
        InstancesPage.IsVisible = true;
        _ = RefreshProfilePorts();
    }

    private void OnProfileSortClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string column })
            return;
        if (string.Equals(column, _profileSortColumn, StringComparison.Ordinal))
            _profileSortDescending = !_profileSortDescending;
        else
        {
            _profileSortColumn = column;
            _profileSortDescending = column == "CreatedAt";
        }
        UpdateProfileSortButtons();
        RenderProfileRows();
    }

    private void OnProfilesScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportDelta.X != 0)
            ResizeProfilesTable(ProfilesScrollViewer.Viewport.Width);
    }

    private void OnProfileSearch(object? sender, TextChangedEventArgs e) => RenderProfileRows();

    private void OnProfileColumnDragDelta(object? sender, VectorEventArgs e)
    {
        if (sender is not Thumb handle)
            return;
        var index = Grid.GetColumn(handle);
        var column = ProfilesTable.ColumnDefinitions[index];
        _manualProfileWidths ??= (double[])_lastVisibleProfileWidths.Clone();
        _manualProfileWidths[index] = Math.Max(MinProfileColumnWidth, column.ActualWidth + e.Vector.X);
        ResizeProfilesTable(ProfilesScrollViewer.Viewport.Width);
    }

    private void MeasureProfileColumns()
    {
        if (_manualProfileWidths != null) return;
        Array.Clear(_preferredProfileWidths);
        foreach (var cell in ProfilesTable.Children)
        {
            if (!cell.IsVisible || cell is Thumb or ScrollViewer) continue;
            cell.Measure(Size.Infinity);
            var column = Grid.GetColumn(cell);
            _preferredProfileWidths[column] = Math.Max(_preferredProfileWidths[column], Math.Ceiling(cell.DesiredSize.Width));
        }
    }

    private void ResizeProfilesTable(double viewportWidth)
    {
        if (viewportWidth <= 0) return;
        var visible = Enumerable.Range(0, ProfilesTable.ColumnDefinitions.Count)
            .Where(i => !_hiddenProfileColumns.Contains(i)).ToArray();
        var widths = new double[_preferredProfileWidths.Length];
        if (_manualProfileWidths is { } manual)
        {
            foreach (var i in visible) widths[i] = Math.Max(i == 0 ? 40 : MinProfileColumnWidth, manual[i]);
            if (visible.Length > 0) widths[visible[^1]] += Math.Max(0, viewportWidth - widths.Sum());
        }
        else
        {
            foreach (var i in visible) widths[i] = i == 0 ? 40 : MinProfileColumnWidth;
            var remaining = Math.Max(0, viewportWidth - widths.Sum());
            foreach (var index in ProfileColumnPriority)
            {
                if (_hiddenProfileColumns.Contains(index)) continue;
                var extra = Math.Clamp(_preferredProfileWidths[index] - widths[index], 0, remaining);
                widths[index] += extra;
                remaining -= extra;
            }
            if (visible.Length > 0) widths[_hiddenProfileColumns.Contains(7) ? visible[^1] : 7] += remaining;
        }
        for (var index = 0; index < widths.Length; index++)
        {
            ProfilesTable.ColumnDefinitions[index].Width = new GridLength(widths[index]);
            if (widths[index] > 0) _lastVisibleProfileWidths[index] = widths[index];
        }
        ProfilesTable.Width = widths.Sum();
    }

    private void OnProfileTablePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(ProfilesTable).Properties.IsLeftButtonPressed || e.Source is not Visual source)
            return;
        for (Visual? target = source; target != null && target != ProfilesTable; target = target.GetVisualParent())
        {
            if (target is CheckBox) return;
            if (target is Border { Tag: string id } cell && cell.Classes.Contains("profileRowControl"))
            {
                _selectedProfileIds.Clear();
                _selectedProfileIds.Add(id);
                UpdateProfileRowSelection();
                return;
            }
        }
    }

    private void UpdateProfileRowSelection()
    {
        foreach (var cell in ProfilesTable.Children.OfType<Border>().Where(child => child.Classes.Contains("instanceRow")))
            cell.Classes.Set("selected", cell.Tag is string id && _selectedProfileIds.Contains(id));
        foreach (var cell in ProfilesTable.Children.OfType<Border>())
            if (cell.Child is CheckBox checkBox)
                checkBox.IsChecked = checkBox.Tag is InstanceProfile profile && _selectedProfileIds.Contains(profile.Id);
        var visible = FilteredProfiles().ToArray();
        SelectAllProfiles.IsEnabled = visible.Length > 0;
        SelectAllProfiles.IsChecked = visible.Length > 0 && visible.All(p => _selectedProfileIds.Contains(p.Id));
    }

    private void UpdateProfileSortButtons()
    {
        var buttons = new (string Column, Button Button, Lucide.Avalonia.LucideIcon Icon)[]
        {
            ("Name", SortNameButton, SortNameIcon),
            ("Port", SortPortButton, SortPortIcon),
            ("Id", SortIdButton, SortIdIcon),
            ("Version", SortVersionButton, SortVersionIcon),
            ("Size", SortSizeButton, SortSizeIcon),
            ("CreatedAt", SortCreatedButton, SortCreatedIcon),
            ("Path", SortPathButton, SortPathIcon),
            ("Status", SortStatusButton, SortStatusIcon)
        };

        foreach (var (column, button, icon) in buttons)
        {
            icon.Kind = _profileSortDescending
                ? Lucide.Avalonia.LucideIconKind.ArrowDown
                : Lucide.Avalonia.LucideIconKind.ArrowUp;
            var isActiveNonDefault = column == _profileSortColumn &&
                (column != "CreatedAt" || !_profileSortDescending);
            button.Classes.Set("active", isActiveNonDefault);
        }
    }

    private void OnToggleAllProfiles(object? sender, RoutedEventArgs e)
    {
        var ids = FilteredProfiles().Select(p => p.Id);
        if (SelectAllProfiles.IsChecked == true)
            _selectedProfileIds.UnionWith(ids);
        else
            _selectedProfileIds.ExceptWith(ids);
        UpdateProfileRowSelection();
    }

    private void OnProfileRowSelectionChanged(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: InstanceProfile profile, IsChecked: true })
            _selectedProfileIds.Add(profile.Id);
        else if (sender is CheckBox { Tag: InstanceProfile uncheckedProfile })
            _selectedProfileIds.Remove(uncheckedProfile.Id);
        UpdateProfileRowSelection();
    }

    private async void OnDeleteProfileRow(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: InstanceProfile profile }) await RemoveInstance(profile);
    }

    private async Task RemoveInstance(InstanceProfile profile)
    {
        if (_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
        {
            Report("实例", $"运行中的实例“{profile.Name}”不能移除。");
            return;
        }
        if (!await ConfirmationWindow.Ask(this, L("移除实例", "Remove instance"),
            L($"从实例列表移除「{profile.Name}」？磁盘中的文件会保留。", $"Remove {profile.Name} from the list? Its files will be kept."),
            L("移除", "Remove"), destructive: true)) return;
        await RunAction(L("移除实例", "Remove instance"), () =>
        {
            if (_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
                throw new InvalidOperationException(L("请先停止实例。", "Stop the instance first."));
            _profileService.DeleteProfiles([profile.Id], deleteData: false);
            _selectedProfileIds.Remove(profile.Id);
            RefreshProfiles();
            return Task.CompletedTask;
        });
    }

    private void RenderProfileRows(bool updateSizes = false)
    {
        foreach (var row in ProfilesTable.Children.OfType<Control>()
                     .Where(control => Equals(control.Tag, "ProfileRow") || control.Classes.Contains("profileRowControl")).ToArray())
            ProfilesTable.Children.Remove(row);
        while (ProfilesTable.RowDefinitions.Count > 1)
            ProfilesTable.RowDefinitions.RemoveAt(ProfilesTable.RowDefinitions.Count - 1);

        foreach (var profile in GetSortedProfiles())
        {
            var rowIndex = ProfilesTable.RowDefinitions.Count;
            ProfilesTable.RowDefinitions.Add(new RowDefinition(new GridLength(40)));
            var isSelected = _selectedProfileIds.Contains(profile.Id);
            var select = new CheckBox
            {
                Tag = profile,
                IsChecked = isSelected,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            select.Click += OnProfileRowSelectionChanged;
            AddProfileCell(select, profile, 0, rowIndex);

            AddProfileCell(CopyCell(CreateProfileText(profile.Name), (string)Resources["ShellCopyInstanceName"]!), profile, 1, rowIndex);
            AddProfileCell(_profilePorts.TryGetValue(profile.Id, out var port) ? port?.ToString() ?? "—" : "…", profile, 2, rowIndex);
            AddProfileCell(CopyCell(CreateProfileText(profile.Id), (string)Resources["ShellCopyInstanceId"]!), profile, 3, rowIndex);
            AddProfileCell(profile.Version, profile, 4, rowIndex);
            AddProfileCell(GetProfileSizeText(profile), profile, 5, rowIndex);
            AddProfileCell(profile.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), profile, 6, rowIndex);
            AddProfileCell(DirectoryCell(profile.DirectoryPath, profile.DirectoryPath, 0.72), profile, 7, rowIndex);
            var actions = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 2,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            AddProfileAction(actions, profile, "Console", Lucide.Avalonia.LucideIconKind.Terminal, "ShellConsole");
            AddProfileAction(actions, profile, "Saves", Lucide.Avalonia.LucideIconKind.FolderOpen, "ShellSaves");
            AddProfileAction(actions, profile, "Mods", Lucide.Avalonia.LucideIconKind.Puzzle, "ShellMods");
            AddProfileAction(actions, profile, "Configuration", Lucide.Avalonia.LucideIconKind.Settings2, "ShellConfiguration");
            AddProfileAction(actions, profile, "ToggleServer", Lucide.Avalonia.LucideIconKind.Power, "ShellToggleServer");
            var delete = CreateProfileIconButton(profile, Lucide.Avalonia.LucideIconKind.Trash, "ShellRemoveInstance");
            delete.Click += OnDeleteProfileRow;
            actions.Children.Add(delete);
            AddProfileCell(actions, profile, 8, rowIndex);
        }
        int first = Enumerable.Range(0, ProfilesTable.ColumnDefinitions.Count).FirstOrDefault(i => !_hiddenProfileColumns.Contains(i), -1);
        foreach (var child in ProfilesTable.Children)
        {
            int column = Grid.GetColumn(child);
            child.IsVisible = !_hiddenProfileColumns.Contains(column);
            child.Classes.Set("leading", column == first);
        }
        ProfilesTable.IsVisible = first >= 0;
        ProfileListMessage.Text = first < 0 ? L("未选择显示列", "No columns selected") : L("没有匹配的实例", "No matching instances");
        ProfileListMessage.IsVisible = first < 0 || (ProfilesTable.RowDefinitions.Count == 1 && !string.IsNullOrWhiteSpace(ProfileSearch.Text));
        MeasureProfileColumns();
        ResizeProfilesTable(ProfilesScrollViewer.Viewport.Width);
        UpdateProfileRowSelection();
        if (updateSizes)
        {
            _ = RefreshProfilePorts();
            _ = UpdateProfileSizesAsync(_profiles.ToArray());
        }
    }

    private static TextBlock CreateProfileText(string value, double opacity = 1) => new()
    {
        Text = value,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
        Opacity = opacity
    };

    private static DockPanel CreateTextWithButton(TextBlock text, Button button)
    {
        var panel = new DockPanel { Tag = text.Text, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        text.Margin = new Thickness(8, 0, 0, 0);
        button.ClearValue(WidthProperty);
        button.ClearValue(HeightProperty);
        button.Classes.Add("cellAction");
        DockPanel.SetDock(button, Dock.Right);
        panel.Children.Add(button);
        panel.Children.Add(text);
        return panel;
    }

    private void AddProfileCell(string value, InstanceProfile profile, int column, int row) =>
        AddProfileCell(CreateProfileText(value), profile, column, row);

    private void AddProfileCell(Control content, InstanceProfile profile, int column, int row)
    {
        var cell = new Border
        {
            Child = content,
            Tag = profile.Id,
            Classes = { "instanceRow", "profileRowControl" }
        };
        cell.Classes.Set("first", column == 0);
        cell.Classes.Set("inlineAction", content is DockPanel);
        cell.Classes.Set("selected", _selectedProfileIds.Contains(profile.Id));
        Grid.SetColumn(cell, column);
        Grid.SetRow(cell, row);
        ProfilesTable.Children.Add(cell);
    }

    private IEnumerable<InstanceProfile> GetSortedProfiles()
    {
        var profiles = FilteredProfiles();
        IOrderedEnumerable<InstanceProfile> sorted = _profileSortColumn switch
        {
            "Name" => profiles.OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase),
            "Port" => profiles.OrderBy(profile => _profilePorts.GetValueOrDefault(profile.Id)),
            "Id" => profiles.OrderBy(profile => profile.Id, StringComparer.OrdinalIgnoreCase),
            "Version" => profiles.OrderBy(profile => profile.Version, StringComparer.OrdinalIgnoreCase),
            "Size" => profiles.OrderBy(profile => _profileSizes.GetValueOrDefault(profile.Id)),
            "Path" => profiles.OrderBy(profile => profile.DirectoryPath, StringComparer.OrdinalIgnoreCase),
            "Status" => profiles.OrderBy(profile => _serverProcessService.GetCurrentStatus(profile.Id).IsRunning),
            _ => profiles.OrderBy(profile => profile.CreatedAtUtc)
        };
        return _profileSortDescending ? sorted.Reverse() : sorted;
    }

    private IEnumerable<InstanceProfile> FilteredProfiles()
    {
        var query = ProfileSearch.Text?.Trim();
        if (string.IsNullOrEmpty(query)) return _profiles;
        return _profiles.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || _profilePorts.GetValueOrDefault(p.Id)?.ToString().Contains(query, StringComparison.Ordinal) == true
            || p.Id.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Version.Contains(query, StringComparison.OrdinalIgnoreCase)
            || p.DirectoryPath.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private async void OnCopyValue(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string value } || Clipboard is not { } clipboard)
            return;
        try { await clipboard.SetTextAsync(value); }
        catch (Exception ex) { Report(L("复制失败", "Copy failed"), ex.Message); }
    }

    private async void OnOpenDirectory(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string path } || string.IsNullOrWhiteSpace(path)) return;
        try
        {
            if (!await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path)))
                Report(L("无法打开目录", "Could not open folder"), path);
        }
        catch (Exception ex) { Report(L("无法打开目录", "Could not open folder"), ex.Message); }
    }

    private void AddProfileAction(StackPanel panel, InstanceProfile profile, string action, Lucide.Avalonia.LucideIconKind icon, string resource)
    {
        var button = CreateProfileIconButton(profile, icon, resource);
        button.Tag = (profile, action);
        button.Click += OnInstanceRowAction;
        panel.Children.Add(button);
    }

    private Button CreateProfileIconButton(InstanceProfile profile, Lucide.Avalonia.LucideIconKind icon, string resource)
    {
        var button = new Button
        {
            Theme = (Avalonia.Styling.ControlTheme)this.FindResource("RoundStatusIconButton")!,
            Width = 30,
            Height = 30,
            Tag = profile,
            [AutomationProperties.NameProperty] = (string?)Resources[resource]
        };
        button.Classes.Set("danger", icon == Lucide.Avalonia.LucideIconKind.Trash);
        button.Content = new Lucide.Avalonia.LucideIcon { Kind = icon, Size = 16 };
        return button;
    }

    private string GetProfileSizeText(InstanceProfile profile) =>
        _profileSizes.TryGetValue(profile.Id, out var size) ? FormatBytes(size) : "…";

    private readonly Dictionary<string, long> _profileSizes = new(StringComparer.OrdinalIgnoreCase);

    private async Task RefreshProfilePorts()
    {
        int request = ++_portReadNumber;
        var profiles = _profiles.ToArray();
        var ports = new Dictionary<string, int?>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in profiles)
        {
            if (request != _portReadNumber) return;
            try { ports[profile.Id] = await _configService.LoadPortAsync(profile); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException or ArgumentException)
            { ports[profile.Id] = null; }
        }
        if (request != _portReadNumber) return;
        _profilePorts.Clear();
        foreach (var pair in ports) _profilePorts.Add(pair.Key, pair.Value);
        RenderProfileRows();
    }

    private async Task UpdateProfileSizesAsync(IReadOnlyCollection<InstanceProfile> profiles)
    {
        var sizes = await Task.Run(() => profiles.ToDictionary(profile => profile.Id, profile => GetDirectorySize(profile.DirectoryPath)));
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var pair in sizes)
                _profileSizes[pair.Key] = pair.Value;
            RenderProfileRows();
        });
    }

    private static long GetDirectorySize(string directory)
    {
        try
        {
            return Directory.Exists(directory)
                ? Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length)
                : 0;
        }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }
    }

    private void OnBrowseInstanceDirectory(object? sender, RoutedEventArgs e)
    {
        _ = BrowseInstanceDirectoryAsync();
    }

    private async Task BrowseInstanceDirectoryAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = (string?)Resources["ShellInstanceDirectory"], AllowMultiple = false });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is { } directory)
            InstanceDirectoryTextBox.Text = directory;
    }

    private void OnInstanceNameChanged(object? sender, Avalonia.Controls.TextChangedEventArgs e) => UpdateCreatePathPreview();
    private void OnInstanceDirectoryChanged(object? sender, Avalonia.Controls.TextChangedEventArgs e) => UpdateCreatePathPreview();

    private void UpdateCreatePathPreview()
    {
        var root = string.IsNullOrWhiteSpace(InstanceDirectoryTextBox.Text)
            ? Path.Combine(_preferencesService.Load().ProfileDirectory, SanitizeProfileDirectoryName(ProfileNameTextBox.Text))
            : InstanceDirectoryTextBox.Text.Trim();
        CreateSavesPathTextBox.Text = Path.Combine(root, "Saves");
        CreateModsPathTextBox.Text = Path.Combine(root, "Mods");
        CreateConfigPathTextBox.Text = Path.Combine(root, "serverconfig.json");
    }

    private static string SanitizeProfileDirectoryName(string? name)
    {
        var value = string.IsNullOrWhiteSpace(name) ? "<实例名称>" : name.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '_');
        return value;
    }

    private async void OnInstanceRowAction(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ValueTuple<InstanceProfile, string> action }) return;
        var (profile, command) = action;
        CloseInstanceDrawers();
        ProfilesListBox.SelectedItem = profile;
        switch (command)
        {
            case "Console":
                NotificationPanel.IsVisible = false;
                TerminalOverlay.IsVisible = true;
                LogViewer.TextArea.Focus();
                break;
            case "ToggleServer": OnLaunchClick(sender, e); break;
            case "Mods": await OpenInstancePage(profile, InstanceSection.Mods); break;
            case "Saves": await OpenInstancePage(profile, InstanceSection.Saves); break;
            case "Configuration": await OpenInstancePage(profile, InstanceSection.Configuration); break;
        }
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => OpenUtility(true);
    private void OnTroubleshootClick(object? sender, RoutedEventArgs e) => OpenUtility(false);

    private void OnSettingsCategoryClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.IsVisible)
            SelectSettingsCategory(button);
    }

    private void OnSettingsSearch(object? sender, TextChangedEventArgs e) => FilterSettingsCategories();

    private void FilterSettingsCategories()
    {
        var query = SettingsSearch.Text?.Trim() ?? string.Empty;
        var categories = SettingsCategoryItems.Children.OfType<Button>().ToArray();
        foreach (var category in categories)
        {
            var terms = (category.Tag as string)?.Split('|') ?? [];
            category.IsVisible = query.Length == 0 || terms.Any(term => term.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var selected = categories.FirstOrDefault(category => category.IsVisible && category.Classes.Contains("active"))
            ?? categories.FirstOrDefault(category => category.IsVisible);
        SettingsNavigationEmpty.IsVisible = selected == null;
        if (selected == null)
        {
            ServerSettingsContent.IsVisible = false;
            AppearanceSettingsContent.IsVisible = false;
            NetworkSettingsContent.IsVisible = false;
            AboutSettingsContent.IsVisible = false;
            SettingsContentEmpty.IsVisible = true;
            return;
        }

        SelectSettingsCategory(selected);
    }

    private void SelectSettingsCategory(Button selected)
    {
        var category = (selected.Tag as string)?.Split('|').FirstOrDefault();
        ServerSettingsContent.IsVisible = category == "server";
        AppearanceSettingsContent.IsVisible = category == "appearance";
        NetworkSettingsContent.IsVisible = category == "network";
        AboutSettingsContent.IsVisible = category == "about";
        SettingsContentEmpty.IsVisible = false;
        foreach (var button in SettingsCategoryItems.Children.OfType<Button>())
            button.Classes.Set("active", ReferenceEquals(button, selected));
    }

    private void RefreshSettingsSearchText()
    {
        SettingsSearch.PlaceholderText = L("搜索设置", "Search settings");
        SettingsNavigationEmpty.Text = L("没有匹配的分类", "No matching categories");
        SettingsContentEmpty.Text = L("没有匹配的设置", "No matching settings");
    }

    private void ShowSettingsCategory(string categoryId)
    {
        SettingsSearch.Clear();
        var button = SettingsCategoryItems.Children.OfType<Button>()
            .FirstOrDefault(item => string.Equals((item.Tag as string)?.Split('|').FirstOrDefault(), categoryId, StringComparison.Ordinal));
        if (button != null)
            SelectSettingsCategory(button);
    }

    private void OnCancelSettings(object? sender, RoutedEventArgs e)
    {
        LoadSettings();
        UpdateMessage.Text = string.Empty;
        OnCloseUtility(sender, e);
    }

    private void OnApplySettings(object? sender, RoutedEventArgs e)
    {
        if (!Uri.TryCreate(CatalogUrl.Text?.Trim(), UriKind.Absolute, out var catalogUrl) ||
            catalogUrl.Scheme is not ("http" or "https"))
        {
            ShowSettingsCategory("network");
            UpdateMessage.Text = L("请输入有效的 HTTP 或 HTTPS 目录地址。", "Enter a valid HTTP or HTTPS catalog URL.");
            CatalogUrl.Focus();
            return;
        }

        try
        {
            var prefs = _preferencesService.Load();
            if (OperatingSystem.IsWindows())
            {
                var startup = WindowsStartup.IsChecked == true;
                if (prefs.StartWithWindows != startup)
                {
                    using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")
                        ?? throw new InvalidOperationException(L("无法打开 Windows 启动项。", "Could not open Windows startup settings."));
                    if (startup)
                    {
                        var exe = Environment.ProcessPath ?? throw new InvalidOperationException(L("找不到启动器路径。", "Launcher path not found."));
                        var command = $"\"{exe}\"";
                        if (Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                            command += $" \"{Path.GetFullPath(Environment.GetCommandLineArgs()[0])}\"";
                        key.SetValue("LauncherGo", command);
                    }
                    else
                    {
                        key.DeleteValue("LauncherGo", throwOnMissingValue: false);
                    }
                    prefs.StartWithWindows = startup;
                }
            }

            prefs.CloseToTrayOnExit = CloseToTrayCheckBox.IsChecked == true;
            prefs.StartHiddenOnLaunch = StartHidden.IsChecked == true;
            prefs.AutoRestartServerAfterCrash = AutoRestart.IsChecked == true;
            prefs.AutoStartServerOnLaunch = AutoLaunch.IsChecked == true;
            prefs.AutoStartServerProfileIds = StartupProfiles.Children.OfType<CheckBox>()
                .Where(box => box.IsChecked == true).Select(box => (string)box.Tag!).ToList();
            prefs.AutoStartServerProfileId = prefs.AutoStartServerProfileIds.FirstOrDefault() ?? string.Empty;
            prefs.QuickCommands = _commandDrafts.Where(command => command.Length > 0).ToList();
            prefs.SaveCompression.Enabled = CompressSaves.IsChecked == true;
            prefs.SaveCompression.CompressionLevel = (int)(CompressionLevel.Value ?? 3);
            prefs.SaveCompression.CompressionPath = CompressionPath.Text?.Trim() ?? string.Empty;
            prefs.SaveCompression.UpdateMode = (SaveCompressionUpdateMode)Math.Max(0, CompressionMode.SelectedIndex);
            prefs.SaveCompression.DeleteSourceFiles = DeleteCompressedSource.IsChecked == true;
            prefs.ConsoleLogFilters = ConsoleLogFilterRuleRules.NormalizeMany(_filterDrafts);
            prefs.ServerDownloadCatalogUrl = catalogUrl.AbsoluteUri;
            if (ProxyChoice.SelectedItem is GitHubProxyKind proxy)
                prefs.GitHubProxy = proxy;
            prefs.AutoCheckUpdates = AutoCheck.IsChecked == true;
            prefs.EnableChunkedDownloads = Chunked.IsChecked == true;
            prefs.DownloadChunkCount = (int)(ChunkCount.Value ?? 4);
            prefs.DownloadThreadCount = (int)(ThreadCount.Value ?? 4);

            _preferencesService.Save(prefs);
            _logFilters = prefs.ConsoleLogFilters;
            QuickCommandList.ItemsSource = prefs.QuickCommands;
            UpdateMessage.Text = L("设置已应用", "Settings applied");
            Report(L("设置", "Settings"), UpdateMessage.Text);
        }
        catch (Exception ex)
        {
            UpdateMessage.Text = L("应用设置失败", "Could not apply settings") + Environment.NewLine + ex.Message;
            Report(L("设置应用失败", "Settings apply failed"), ex.Message);
        }
    }

    private void OpenUtility(bool settings)
    {
        CloseInstanceDrawers();
        if (settings && !SettingsLayout.IsEffectivelyVisible) LoadSettings();
        Workspace.IsVisible = false;
        NotificationPanel.IsVisible = false;
        UtilityPage.IsVisible = true;
        SettingsLayout.IsVisible = settings;
        TroubleshootPage.IsVisible = !settings;
        if (settings)
        {
            RefreshSettingsSearchText();
            FilterSettingsCategories();
        }
        UtilityTitle.Text = (string?)Resources[settings ? "ShellSettings" : "ShellTroubleshooting"];
        UpdateStatus();
    }

    private void OnCloseUtility(object? sender, RoutedEventArgs e)
    {
        UtilityPage.IsVisible = false;
        Workspace.IsVisible = true;
    }

    private void OnNotificationsClick(object? sender, RoutedEventArgs e)
    {
        bool opening = !NotificationPanel.IsVisible;
        if (opening)
        {
            CloseInstanceDrawers();
            SetUnreadNotifications(0);
            ToastCard.IsVisible = false;
            _toastTimer?.Stop();
        }
        NotificationPanel.IsVisible = opening;
    }

    private void OnClearNotifications(object? sender, RoutedEventArgs e)
    {
        _notifications.Clear();
        SetUnreadNotifications(0);
    }

    private void OnDismissToast(object? sender, RoutedEventArgs e)
    {
        ToastCard.IsVisible = false;
        _toastTimer?.Stop();
    }

    private void OnToastTimerTick(object? sender, EventArgs e)
    {
        ToastCard.IsVisible = false;
        _toastTimer?.Stop();
    }

    private void SetUnreadNotifications(int count)
    {
        _unreadNotifications = count;
        UnreadBadge.IsVisible = count > 0;
        UnreadCountText.Text = count.ToString(_localization.CurrentCulture);
        AutomationProperties.SetHelpText(NotificationsButton, count > 0 ? L($"{count} 条未读通知", $"{count} unread notifications") : null);
    }

    public void Report(string category, string message, bool isError = false, bool showToast = true)
    {
        isError |= IsErrorCategory(category);
        var now = DateTime.Now;
        for (var index = 0; index < _notifications.Count; index++)
        {
            var existing = _notifications[index];
            if (now - existing.Timestamp > TimeSpan.FromMinutes(1) || existing.IsError != isError ||
                !string.Equals(existing.Category, category, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(existing.Message, message, StringComparison.OrdinalIgnoreCase))
                continue;

            _notifications.RemoveAt(index);
            _notifications.Insert(0, existing with { Timestamp = now, RepeatCount = existing.RepeatCount + 1 });
            return;
        }

        _notifications.Insert(0, new NotificationEntry(category, message, now, 1, isError));
        while (_notifications.Count > 50)
            _notifications.RemoveAt(_notifications.Count - 1);

        if (!NotificationPanel.IsVisible)
        {
            SetUnreadNotifications(_unreadNotifications + 1);
            if (showToast)
                ShowToast(category, message, isError ? ToastSeverity.Error : ToastSeverity.Information);
        }
    }

    private static bool IsErrorCategory(string category) =>
        category.Contains("错误", StringComparison.OrdinalIgnoreCase) ||
        category.Contains("失败", StringComparison.OrdinalIgnoreCase) ||
        category.Contains("无法", StringComparison.OrdinalIgnoreCase) ||
        category.Contains("error", StringComparison.OrdinalIgnoreCase) ||
        category.Contains("failed", StringComparison.OrdinalIgnoreCase);

    private void ShowToast(string category, string message, ToastSeverity severity)
    {
        if (NotificationPanel.IsVisible)
            return;

        ToastTitle.Text = category;
        ToastMessage.Text = message;
        ToastIcon.Kind = severity switch
        {
            ToastSeverity.Success => LucideIconKind.CircleCheck,
            ToastSeverity.Error => LucideIconKind.CircleX,
            _ => LucideIconKind.Info
        };
        ToastCard.IsVisible = true;
        _toastTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        _toastTimer.Tick -= OnToastTimerTick;
        _toastTimer.Tick += OnToastTimerTick;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private async Task RunAction(string name, Func<Task> action, object? key = null, bool showSuccessToast = true)
    {
        key ??= name;
        if (!_activeTasks.Add(key)) return;
        try
        {
            await action();
            if (showSuccessToast)
                Report(L("操作已完成", "Completed"), name);
        }
        catch (Exception ex)
        {
            Report("错误", $"{name}：{ex.Message}", isError: true);
            if (TroubleshootPage.IsEffectivelyVisible) MaintenanceResult.Text = ex.Message;
        }
        finally { _activeTasks.Remove(key); }
    }

    private void OnServerOutput(object? sender, ServerOutputLine output)
    {
        if (output.Line.Contains("[Error]", StringComparison.OrdinalIgnoreCase) ||
            output.Line.Contains("[Fatal]", StringComparison.OrdinalIgnoreCase))
            Dispatcher.UIThread.Post(() => Report(
                output.ProfileName,
                L("服务端日志检测到错误，请查看终端。", "Server log reported an error. Check the terminal."),
                isError: true,
                showToast: false));
    }

    private void RefreshVersions()
    {
        var versions = _profileService.GetInstalledVersions();
        InstalledVersionsComboBox.ItemsSource = versions;
        _ = RefreshServerPackageTableAsync();
    }

    private async void OnImportPackage(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
            Title = "导入服务端版本包", FileTypeFilter = [new("服务端压缩包") { Patterns = ["*.zip", "*.tar.gz"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not { } file) return;
            await RunAction("导入服务端包", async () => {
            await _packages.ImportServerPackageAsync(file, _preferencesService.Load().ServerDirectory);
            RefreshVersions();
        });
    }

    private void OnTerminalKeyDown(object? sender, KeyEventArgs e)
    {
        var find = AvaloniaEdit.ApplicationCommands.Find;
        if (!find.Gesture.Matches(e)) return;
        find.Execute(null, LogViewer.TextArea);
        e.Handled = true;
    }

    private async void OnCommandKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        await SendCommand();
    }

    private async Task SendCommand()
    {
        if (!CommandInput.IsEnabled || _selectedProfile is not { } profile || string.IsNullOrWhiteSpace(CommandInput.Text)) return;
        var command = CommandInput.Text.Trim();
        await RunAction("发送服务器命令", async () => {
            await _serverProcessService.SendCommandAsync(profile.Id, command);
            if (profile.Id == _selectedProfile?.Id && CommandInput.Text?.Trim() == command) CommandInput.Clear();
        }, (profile.Id, command));
    }

    private void LoadSettings()
    {
        var prefs = _preferencesService.Load();
        WindowsStartup.IsVisible = OperatingSystem.IsWindows();
        CloseToTrayCheckBox.IsChecked = prefs.CloseToTrayOnExit;
        WindowsStartup.IsChecked = prefs.StartWithWindows;
        StartHidden.IsChecked = prefs.StartHiddenOnLaunch;
        AutoLaunch.IsChecked = prefs.AutoStartServerOnLaunch;
        AutoRestart.IsChecked = prefs.AutoRestartServerAfterCrash;
        WorkspacePathText.Text = prefs.WorkspaceRoot;
        WorkspaceFolderButton.Tag = prefs.WorkspaceRoot;
        StartupProfiles.Children.Clear();
        var selected = StartupIds(prefs).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in _profiles)
            StartupProfiles.Children.Add(new CheckBox { Content = profile.Name, Tag = profile.Id, IsChecked = selected.Contains(profile.Id) });
        if (_profiles.Count == 0) StartupProfiles.Children.Add(LabeledText(L("暂无实例", "No instances")));
        _commandDrafts = [..prefs.QuickCommands];
        CompressSaves.IsChecked = prefs.SaveCompression.Enabled;
        CompressionLevel.Value = prefs.SaveCompression.CompressionLevel;
        CompressionPath.Text = prefs.SaveCompression.CompressionPath;
        CompressionMode.SelectedIndex = (int)prefs.SaveCompression.UpdateMode;
        DeleteCompressedSource.IsChecked = prefs.SaveCompression.DeleteSourceFiles;
        _logFilters = prefs.ConsoleLogFilters;
        _filterDrafts = ConsoleLogFilterRuleRules.NormalizeMany(_logFilters);
        RenderSettingsCommands();
        RenderSettingsFilters();
        CatalogUrl.Text = prefs.ServerDownloadCatalogUrl;
        ProxyChoice.ItemsSource = Enum.GetValues<GitHubProxyKind>();
        ProxyChoice.SelectedItem = prefs.GitHubProxy;
        AutoCheck.IsChecked = prefs.AutoCheckUpdates;
        Chunked.IsChecked = prefs.EnableChunkedDownloads;
        ChunkCount.Value = prefs.DownloadChunkCount;
        ThreadCount.Value = prefs.DownloadThreadCount;
        QuickCommandList.ItemsSource = prefs.QuickCommands;
    }

    private static IReadOnlyList<string> StartupIds(LauncherPreferences prefs) =>
        prefs.AutoStartServerProfileIds.Count > 0 ? prefs.AutoStartServerProfileIds : [prefs.AutoStartServerProfileId];

    private void OnQuickCommand(object? sender, SelectionChangedEventArgs e)
    {
        if (QuickCommandList.SelectedItem is not string command) return;
        CommandInput.Text = command;
        QuickCommandList.SelectedIndex = -1;
        CommandInput.Focus();
    }

    private void RenderSettingsCommands(bool focusLast = false)
    {
        SettingsCommandList.Children.Clear();
        SettingsCommandList.Children.Add(ListHeading(L("控制台快捷命令", "Console quick commands"),
            AddListButton(L("添加命令", "Add command"), () => { _commandDrafts.Add(""); RenderSettingsCommands(true); })));
        var table = CreateDetailTable((L("命令", "Command"), 168), (L("操作", "Actions"), 60));
        TextBox? input = null;
        for (int i = 0; i < _commandDrafts.Count; i++)
        {
            int index = i;
            input = ScheduleText(L("命令", "Command"), _commandDrafts[index], value => _commandDrafts[index] = value);
            var remove = RemoveDraftButton(L("删除命令", "Delete command"), () => _commandDrafts[index],
                () => { _commandDrafts.RemoveAt(index); RenderSettingsCommands(); });
            AddDetailRow(table, input, remove);
        }
        if (input == null) AddTableMessage(table, L("暂无快捷命令", "No quick commands"));
        SettingsCommandList.Children.Add(EditTable(table, 0));
        if (focusLast) input?.Focus();
    }

    private void RenderSettingsFilters(bool focusLast = false)
    {
        SettingsFilterList.Children.Clear();
        SettingsFilterList.Children.Add(ListHeading(L("控制台日志过滤", "Console log filters"),
            AddListButton(L("添加规则", "Add rule"), () => { _filterDrafts.Add(new()); RenderSettingsFilters(true); })));
        var table = CreateDetailTable((L("启用", "Enabled"), 68), (L("匹配方式", "Match mode"), 148),
            (L("匹配内容", "Pattern"), 152), (L("操作", "Actions"), 60));
        TextBox? input = null;
        foreach (var rule in _filterDrafts)
        {
            input = ScheduleText(L("匹配内容", "Pattern"), rule.Pattern, value => rule.Pattern = value);
            var mode = ScheduleChoice(L("匹配方式", "Match mode"), (int)rule.Mode,
                [L("包含", "Contains"), L("完全匹配", "Exact match"), L("正则表达式", "Regular expression")],
                index => rule.Mode = (ConsoleLogFilterMode)index);
            var remove = RemoveDraftButton(L("删除规则", "Delete rule"), () => rule.Pattern,
                () => { _filterDrafts.Remove(rule); RenderSettingsFilters(); });
            AddDetailRow(table, ScheduleToggle(L("启用规则", "Enable rule"), rule.Enabled, value => rule.Enabled = value),
                mode, input, remove);
        }
        if (input == null) AddTableMessage(table, L("暂无过滤规则", "No filter rules"));
        SettingsFilterList.Children.Add(EditTable(table, 2));
        if (focusLast) input?.Focus();
    }

    private void StartStatusTimer()
    {
        _statusTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _statusTimer.Tick -= OnStatusTimer;
        _statusTimer.Tick += OnStatusTimer;
        _statusTimer.Start();
        OnStatusTimer(this, EventArgs.Empty);
    }

    private void OnStatusTimer(object? sender, EventArgs e)
    {
        if (NetworkPage.IsEffectivelyVisible && !_easySelected) _paintNetworkStatus?.Invoke();
        var runningServers = _serverProcessService.GetCurrentStatuses().Where(status => status.IsRunning).ToArray();
        var running = runningServers.Length;
        var starting = _serverOperations.Count(pair => pair.Value == "starting");
        var restarting = _serverOperations.Count(pair => pair.Value == "restarting");
        var stopping = _serverOperations.Count(pair => pair.Value == "stopping");

        string message;
        IBrush color;
        if (restarting > 0)
        {
            message = "服务器重启中";
            color = Brushes.DarkOrange;
        }
        else if (starting > 0)
        {
            message = "服务器启动中";
            color = Brushes.DodgerBlue;
        }
        else if (stopping > 0)
        {
            message = "服务器停止中";
            color = Brushes.DarkOrange;
        }
        else if (running > 0)
        {
            message = "服务器运行中";
            color = Brushes.ForestGreen;
        }
        else
        {
            message = "服务器已停止";
            color = Brushes.Gray;
        }

        GlobalServerStatus.Text = message;
        GlobalServerStatus.Foreground = color;
        GlobalServerToggle.IsEnabled = !_globalServerBusy && !_serverBusy && _profiles.Count > 0;
        GlobalServerToggle.Classes.Set("stop", running > 0 || starting > 0 || restarting > 0);
        GlobalServerIcon.Kind = running > 0 || starting > 0 || restarting > 0
            ? Lucide.Avalonia.LucideIconKind.Square
            : Lucide.Avalonia.LucideIconKind.Play;
        AutomationProperties.SetName(GlobalServerToggle,
            _localization.Resolve(
                running > 0 || starting > 0 || restarting > 0 ? "停止所有服务器" : "启动所有服务器",
                running > 0 || starting > 0 || restarting > 0 ? "Stop all servers" : "Start all servers"));

        UpdateProcessResourceStatus(runningServers);
        UpdateDiskStatus(_preferencesService.Load().WorkspaceRoot);
        UpdateVersionTooltip();
    }

    private void UpdateProcessResourceStatus(IReadOnlyList<ServerRuntimeStatus> runningServers)
    {
        var memory = runningServers.Sum(status => status.MemoryBytes);
        var cpu = runningServers.Sum(status => status.CpuPercent);
        var processors = Environment.ProcessorCount;
        RamStatus.Text = $"RAM {FormatBytes(memory)}";
        CpuStatus.Text = $"CPU {cpu:F2}%";

        var instances = L($"运行中的实例：{runningServers.Count}", $"Running instances: {runningServers.Count}");
        var memoryDetails = new List<string>
        {
            L("服务器内存（工作集）", "Server RAM (working set)"),
            L($"合计：{FileSizeLabel(memory)}（{memory:N0} 字节）", $"Total: {FileSizeLabel(memory)} ({memory:N0} bytes)"),
            instances
        };
        var cpuDetails = new List<string>
        {
            L($"服务器 CPU 总使用率：{cpu:F2}%", $"Total server CPU usage: {cpu:F2}%"),
            L($"可用逻辑处理器：{processors}", $"Available logical processors: {processors}"),
            L($"折合占用：{cpu * processors / 100:F2} 个逻辑处理器", $"Equivalent processors in use: {cpu * processors / 100:F2}"),
            instances
        };
        foreach (var status in runningServers)
        {
            var profileName = _profiles.FirstOrDefault(profile =>
                string.Equals(profile.Id, status.ProfileId, StringComparison.OrdinalIgnoreCase))?.Name
                ?? status.ProfileId ?? L("未知实例", "Unknown instance");
            var process = status.ProcessId is { } pid ? $"{profileName} (PID {pid})" : profileName;
            memoryDetails.Add($"{process} · {FileSizeLabel(status.MemoryBytes)}");
            var players = L($"在线玩家 {status.OnlinePlayers}", $"Players online: {status.OnlinePlayers}");
            cpuDetails.Add($"{process} · {status.CpuPercent:F2}% · {players}");
        }
        ButtonToolTips.SetCustomTip(RamStatus, string.Join(Environment.NewLine, memoryDetails));
        ButtonToolTips.SetCustomTip(CpuStatus, string.Join(Environment.NewLine, cpuDetails));
    }

    private void UpdateDiskStatus(string workspace)
    {
        var location = L($"工作区：{workspace}", $"Workspace: {workspace}");
        try
        {
            var path = Path.GetFullPath(workspace);
            var drive = new DriveInfo(path);
            if (!OperatingSystem.IsWindows())
            {
                var directory = path.TrimEnd('/') + "/";
                drive = DriveInfo.GetDrives()
                    .Where(mount => directory.StartsWith(mount.Name.TrimEnd('/') + "/", StringComparison.Ordinal))
                    .MaxBy(mount => mount.Name.Length) ?? drive;
            }
            var capacity = drive.TotalSize;
            var free = drive.TotalFreeSpace;
            var available = drive.AvailableFreeSpace;
            var used = capacity - free;
            var usedPercent = capacity > 0 ? $" ({(double)used / capacity:P1})" : string.Empty;
            var details = new List<string>
            {
                location,
                L($"所在卷：{drive.Name} ({drive.DriveFormat})", $"Volume: {drive.Name} ({drive.DriveFormat})"),
                L($"总容量：{FormatBytes(capacity)}", $"Capacity: {FormatBytes(capacity)}"),
                L($"已用：{FormatBytes(used)}{usedPercent}", $"Used: {FormatBytes(used)}{usedPercent}"),
                L($"当前用户可用：{FormatBytes(available)}", $"Available to this user: {FormatBytes(available)}")
            };
            if (available != free)
                details.Add(L($"卷上剩余：{FormatBytes(free)}", $"Free on volume: {FormatBytes(free)}"));
            DiskStatus.Text = $"Disk: {FormatBytes(used)} used (limit {FormatBytes(capacity)})";
            ButtonToolTips.SetCustomTip(DiskStatus, string.Join(Environment.NewLine, details));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            DiskStatus.Text = "Disk --";
            ButtonToolTips.SetCustomTip(DiskStatus, location + Environment.NewLine +
                L("无法读取磁盘信息", "Disk information is unavailable"));
        }
    }

    private void UpdateVersionTooltip()
    {
        var current = _updates.CurrentVersion;
        var latest = _availableUpdate?.LatestVersion;
        var tip = latest is { Length: > 0 } && _availableUpdate is { IsUpdateAvailable: true }
            ? _localization.Resolve($"当前版本：{current}\n可更新至：{latest}",
                $"Current version: {current}\nAvailable update: {latest}")
            : latest is { Length: > 0 }
                ? _localization.Resolve($"当前版本：{current}\n最新版本：{latest}",
                    $"Current version: {current}\nLatest version: {latest}")
                : _localization.Resolve($"当前版本：{current}\n点击检查更新",
                    $"Current version: {current}\nClick to check for updates");
        ButtonToolTips.SetCustomTip(UpdateVersionButton, tip);
    }

    private static string FormatBytes(long bytes)
    {
        const double gib = 1024d * 1024 * 1024;
        return $"{bytes / gib:F2} GB";
    }

    private async void OnGlobalServerToggle(object? sender, RoutedEventArgs e)
    {
        if (_globalServerBusy || _serverBusy) return;
        _globalServerBusy = true;
        OnStatusTimer(this, EventArgs.Empty);
        try
        {
            var profiles = _profiles.ToArray();
            var running = profiles.Where(profile => _serverProcessService.GetCurrentStatus(profile.Id).IsRunning).ToArray();
            if (running.Length > 0)
            {
                foreach (var profile in running)
                {
                    _serverOperations[profile.Id] = "stopping";
                    OnStatusTimer(this, EventArgs.Empty);
                    await RunAction($"停止 {profile.Name}", () =>
                        _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(20)));
                    _serverOperations.Remove(profile.Id);
                }
            }
            else
            {
                foreach (var profile in profiles)
                {
                    _serverOperations[profile.Id] = "starting";
                    OnStatusTimer(this, EventArgs.Empty);
                    await RunAction($"启动 {profile.Name}", () => _serverProcessService.StartAsync(profile));
                    _serverOperations.Remove(profile.Id);
                }
            }
        }
        finally
        {
            _globalServerBusy = false;
            OnStatusTimer(this, EventArgs.Empty);
        }
    }

    private async void OnShowUpdate(object? sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not { } update)
        {
            if (!UpdateVersionButton.IsEnabled) return;
            UpdateVersionButton.IsEnabled = false;
            UpdateVersionIcon.Kind = LucideIconKind.LoaderCircle;
            UpdateVersionIcon.Classes.Add("spinning");
            try
            {
                update = await _updates.CheckLatestAsync(_preferencesService.Load().GitHubProxy);
                _availableUpdate = update;
            }
            catch (Exception ex)
            {
                Report("检查更新失败", ex.Message);
                update = new LauncherUpdateCheckResult
                {
                    CurrentVersion = _updates.CurrentVersion,
                    LatestVersion = _updates.CurrentVersion,
                    PackageKind = _updates.PackageKind,
                    IsUpdateAvailable = false,
                    Release = new LauncherUpdateRelease
                    {
                        Name = "更新信息暂不可用",
                        Body = $"无法获取最新版本信息。\n{ex.Message}"
                    }
                };
            }
            finally
            {
                UpdateVersionButton.IsEnabled = true;
                UpdateVersionIcon.Classes.Remove("spinning");
                UpdateVersionIcon.Kind = LucideIconKind.Info;
            }
        }

        UpdateVersionTooltip();
        ShowUpdateDetails(update);
    }

    private void ShowUpdateDetails(LauncherUpdateCheckResult update)
    {
        NotificationPanel.IsVisible = false;
        UtilityPage.IsVisible = false;
        Workspace.IsVisible = true;
        UpdateTitle.Text = update.Release.Name;
        UpdateVersionText.Text = $"当前版本 {update.CurrentVersion}  →  最新版本 {update.LatestVersion}" +
            (update.Release.PublishedAtUtc is { } date ? $"  ·  {date.LocalDateTime:yyyy-MM-dd}" : "");
        UpdatePackageText.Text = update.SelectedAsset is { } asset
            ? $"{update.PackageKind}  ·  {asset.Name}  ·  {FormatBytes(asset.Size)}"
            : "没有找到与当前安装方式匹配的更新包。";
        RenderUpdateNotes(string.IsNullOrWhiteSpace(update.Release.Body)
            ? "此版本没有提供更新日志。"
            : update.Release.Body);
        InstallUpdateButton.IsEnabled = update.IsUpdateAvailable && update.SelectedAsset is not null;
        UpdateProgress.IsVisible = UpdateProgressText.IsVisible = false;
        CloseInstanceDrawers();
        UpdateOverlay.IsVisible = true;
    }

    private void RenderUpdateNotes(string markdown)
    {
        UpdateNotes.Children.Clear();
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var paragraphLines = new List<string>();
        var codeLines = new List<string>();
        var inCodeBlock = false;

        void FlushParagraph()
        {
            if (paragraphLines.Count == 0)
                return;

            UpdateNotes.Children.Add(CreateUpdateMarkdownText(string.Join(" ", paragraphLines), 14));
            paragraphLines.Clear();
        }

        void FlushCodeBlock()
        {
            if (codeLines.Count == 0)
                return;

            UpdateNotes.Children.Add(new TextBlock
            {
                Text = string.Join(Environment.NewLine, codeLines),
                FontFamily = new FontFamily("JetBrains Mono"),
                FontSize = 12,
                Padding = new Thickness(10),
                Background = new SolidColorBrush(Color.FromArgb(28, 128, 128, 128)),
                TextWrapping = TextWrapping.WrapWithOverflow
            });
            codeLines.Clear();
        }

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd();
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                FlushParagraph();
                if (inCodeBlock)
                    FlushCodeBlock();
                inCodeBlock = !inCodeBlock;
                continue;
            }

            if (inCodeBlock)
            {
                codeLines.Add(rawLine);
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                FlushParagraph();
                continue;
            }

            var heading = System.Text.RegularExpressions.Regex.Match(line, "^(#{1,6})\\s+(.+)$");
            if (heading.Success)
            {
                FlushParagraph();
                var level = heading.Groups[1].Value.Length;
                UpdateNotes.Children.Add(CreateUpdateMarkdownText(
                    heading.Groups[2].Value.Trim(), Math.Max(15, 22 - level * 2), FontWeight.SemiBold));
                continue;
            }

            var bullet = System.Text.RegularExpressions.Regex.Match(line, "^\\s*[-*+]\\s+(.+)$");
            var numbered = System.Text.RegularExpressions.Regex.Match(line, "^\\s*(\\d+)[.)]\\s+(.+)$");
            if (bullet.Success || numbered.Success)
            {
                FlushParagraph();
                var marker = bullet.Success ? "•" : $"{numbered.Groups[1].Value}.";
                var content = bullet.Success ? bullet.Groups[1].Value : numbered.Groups[2].Value;
                var item = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                    ColumnSpacing = 8
                };
                item.Children.Add(new TextBlock { Text = marker, FontSize = 14 });
                var itemText = CreateUpdateMarkdownText(content, 14);
                Grid.SetColumn(itemText, 1);
                item.Children.Add(itemText);
                UpdateNotes.Children.Add(item);
                continue;
            }

            if (System.Text.RegularExpressions.Regex.IsMatch(line.Trim(), "^(---+|\\*\\*\\*+|___+)$"))
            {
                FlushParagraph();
                UpdateNotes.Children.Add(new Border
                {
                    Height = 1,
                    Margin = new Thickness(0, 6),
                    Background = new SolidColorBrush(Color.FromArgb(70, 128, 128, 128))
                });
                continue;
            }

            paragraphLines.Add(line.Trim());
        }

        if (inCodeBlock)
            FlushCodeBlock();
        FlushParagraph();
    }

    private static TextBlock CreateUpdateMarkdownText(string markdown, double fontSize, FontWeight? fontWeight = null)
    {
        var textBlock = new TextBlock
        {
            FontSize = fontSize,
            FontWeight = fontWeight ?? FontWeight.Regular,
            TextWrapping = TextWrapping.WrapWithOverflow,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };
        var pattern = new System.Text.RegularExpressions.Regex(
            @"(?:(?<boldMarker>\*\*|__)(?<boldText>.+?)\k<boldMarker>)|(?<code>`(?<codeText>.+?)`)|(?<link>\[(?<linkText>.+?)\]\((?<linkUrl>[^)]+)\))|(?:(?<italicMarker>\*|_)(?<italicText>.+?)\k<italicMarker>)",
            System.Text.RegularExpressions.RegexOptions.Compiled);
        var position = 0;
        foreach (System.Text.RegularExpressions.Match match in pattern.Matches(markdown))
        {
            if (match.Index > position)
                textBlock.Inlines!.Add(new Run(markdown[position..match.Index]));

            if (match.Groups["boldText"].Success)
                textBlock.Inlines!.Add(new Run(match.Groups["boldText"].Value) { FontWeight = FontWeight.SemiBold });
            else if (match.Groups["codeText"].Success)
                textBlock.Inlines!.Add(new Run(match.Groups["codeText"].Value) { FontFamily = new FontFamily("JetBrains Mono") });
            else if (match.Groups["linkText"].Success)
                textBlock.Inlines!.Add(new Run(match.Groups["linkText"].Value) { TextDecorations = TextDecorations.Underline });
            else
                textBlock.Inlines!.Add(new Run(match.Groups["italicText"].Value) { FontStyle = FontStyle.Italic });

            position = match.Index + match.Length;
        }

        if (position < markdown.Length)
            textBlock.Inlines!.Add(new Run(markdown[position..]));
        return textBlock;
    }

    private void OnCloseUpdate(object? sender, RoutedEventArgs e) => UpdateOverlay.IsVisible = false;

    private void OnOpenUpdateRelease(object? sender, RoutedEventArgs e)
    {
        if (_availableUpdate?.Release.HtmlUrl is { Length: > 0 } url)
            OpenPath(url);
    }

    private async void OnInstallUpdate(object? sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not { SelectedAsset: not null } update) return;
        InstallUpdateButton.IsEnabled = false;
        UpdateProgress.IsVisible = UpdateProgressText.IsVisible = true;
        var progress = new Progress<double>(value =>
        {
            UpdateProgress.Value = Math.Clamp(value * 100, 0, 100);
            UpdateProgressText.Text = $"正在下载更新 {value:P0}";
        });
        try
        {
            await _updates.PrepareAndLaunchUpdateAsync(update, _preferencesService.Load().GitHubProxy, progress);
            UpdateProgressText.Text = "更新程序已启动，正在重启 LauncherGo。";
            await Task.Delay(300);
            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
                desktop.Shutdown();
        }
        catch (Exception ex)
        {
            UpdateProgressText.Text = $"更新失败：{ex.Message}";
            InstallUpdateButton.IsEnabled = true;
            Report("更新失败", ex.Message);
        }
    }

    private async void OnCompressBackups(object? sender, RoutedEventArgs e) =>
        await RunAction("压缩已有备份", async () => Report("存档", $"已压缩 {await Task.Run(() => _saves.CompressExistingBackupsAsync())} 个备份"), showSuccessToast: false);

    private async void OnCheckUpdates(object? sender, RoutedEventArgs e) => await CheckUpdatesAsync(true);
    private Task CheckUpdatesAsync(bool prerelease) => RunAction("检查软件更新", async () => {
        SoftwareCheckButton.IsEnabled = false;
        SoftwareCheckIcon.IsVisible = true;
        SoftwareCheckIcon.Classes.Add("spinning");
        try
        {
            var result = await _updates.CheckLatestAsync(_preferencesService.Load().GitHubProxy, prerelease);
            _availableUpdate = result;
            UpdateMessage.Text = result.IsUpdateAvailable ? $"可更新至 {result.LatestVersion}" : "当前已是最新版本";
            UpdateVersionTooltip();
            Report("软件更新", UpdateMessage.Text);
        }
        catch (Exception ex)
        {
            UpdateMessage.Text = ex.Message;
            throw;
        }
        finally
        {
            SoftwareCheckButton.IsEnabled = true;
            SoftwareCheckIcon.IsVisible = false;
            SoftwareCheckIcon.Classes.Remove("spinning");
        }
    }, showSuccessToast: false);

    private static void OpenPath(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    private void OnProjectHome(object? sender, RoutedEventArgs e) => OpenPath("https://github.com/vscn-studio/LauncherGo");

    private async void OnRestartServer(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile || _serverBusy) return;
        if (!await ConfirmationWindow.Ask(this, L("重启服务器", "Restart server"), profile.Name, L("重启", "Restart"))) return;
        _serverBusy = true;
        UpdateStatus();
        try
        {
            _serverOperations[profile.Id] = "restarting";
            OnStatusTimer(this, EventArgs.Empty);
            await RunAction($"重启 {profile.Name}", async () => {
                await _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(20));
                await _serverProcessService.StartAsync(profile);
                MaintenanceResult.Text = $"{profile.Name} 已重启";
            });
        }
        finally { _serverOperations.Remove(profile.Id); _serverBusy = false; UpdateStatus(); OnStatusTimer(this, EventArgs.Empty); }
    }

    private async void OnRestartApp(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmationWindow.Ask(this, L("重启启动器", "Restart launcher"),
                L("关闭并重新打开 LauncherGo？", "Close and reopen LauncherGo?"), L("重启", "Restart"))) return;
        await RunAction("重启启动器", () => {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException("找不到启动器。");
            var start = new ProcessStartInfo(executable) { WorkingDirectory = Environment.CurrentDirectory };
            var args = Environment.GetCommandLineArgs();
            foreach (var arg in args.Skip(Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase) ? 0 : 1))
                start.ArgumentList.Add(arg);
            Process.Start(start);
            RequestExit();
            return Task.CompletedTask;
        });
    }

    private async void OnClearCache(object? sender, RoutedEventArgs e)
    {
        var root = _preferencesService.Load().ServerDirectory;
        if (!await ConfirmationWindow.Ask(this, L("清理服务端下载缓存", "Clear server download cache"), root, L("清理", "Clear"), true)) return;
        await RunAction("清理服务端下载缓存", async () => {
            var count = await Task.Run(() => _packages.ClearDownloadCacheAsync(root));
            MaintenanceResult.Text = $"已清理 {count} 个缓存版本包";
            RefreshVersions();
        });
    }

}
