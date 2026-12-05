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
    // The actions keep their measured width. Allocate the remaining space to these columns in order.
    private static readonly int[] ProfileColumnPriority = [2, 4, 5, 1, 6, 3, 7];
    private readonly double[] _preferredProfileWidths = new double[9];
    private readonly HashSet<int> _hiddenProfileColumns = [3, 6];
    private readonly double[] _lastVisibleProfileWidths = new double[9];
    private readonly Dictionary<string, int?> _profilePorts = new(StringComparer.OrdinalIgnoreCase);
    private int _portReadNumber;

    private enum ToastSeverity { Information, Error }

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
        if (!_keepSidebarToggleVisible && !SidebarRegion.IsKeyboardFocusWithin)
            SidebarToggleSurface.IsVisible = false;
    }

    private void ReleaseSidebarToggleOnPointerMove(object? sender, PointerEventArgs e)
    {
        if (!_keepSidebarToggleVisible) return;
        _keepSidebarToggleVisible = false;
        SidebarToggleSurface.IsVisible = SidebarRegion.IsPointerOver || SidebarRegion.IsKeyboardFocusWithin;
    }

    private void OnToggleSidebar(object? sender, RoutedEventArgs e)
    {
        _keepSidebarToggleVisible = true;
        _restoreReportSidebar = _restoreScheduleSidebar = _restoreNetworkSidebar = _restoreIntegrationSidebar = _restoreExtensionSidebar = false;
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
            SchedulesLabel.IsVisible = PlayersLabel.IsVisible = NetworkLabel.IsVisible =
            McpLabel.IsVisible = HooksLabel.IsVisible = ExtensionsLabel.IsVisible = !_sidebarCollapsed;
        SidebarToggleIcon.Kind = _sidebarCollapsed ? Lucide.Avalonia.LucideIconKind.PanelLeftOpen : Lucide.Avalonia.LucideIconKind.PanelLeftClose;
        AutomationProperties.SetName(ToggleSidebar, (string?)Resources[_sidebarCollapsed ? "ShellExpandSidebar" : "ShellCollapseSidebar"]);
        foreach (var button in new[] { InstancesNav, VersionsNav, SchedulesNav, PlayersNav, LogsNav, NetworkNav, McpNav, HooksNav, ExtensionsNav })
        {
            button.Classes.Set("sidebarCollapsed", _sidebarCollapsed);
            ButtonToolTips.Refresh(button);
        }
    }

    private void OnNavigate(object? sender, RoutedEventArgs e)
    {
        CloseInstanceDrawers();
        LeaveInstancePage();
        if (sender != ExtensionsNav) NavigateExtensions(false);
        var integration = sender == McpNav ? IntegrationGroup.Mcp : sender == HooksNav ? IntegrationGroup.Hooks : IntegrationGroup.None;
        if (integration == IntegrationGroup.None) NavigateIntegration(integration);
        NavigateNetwork(sender == NetworkNav);
        if (integration != IntegrationGroup.None) NavigateIntegration(integration);
        if (sender == ExtensionsNav) NavigateExtensions(true);
        InstancesPage.IsVisible = sender == InstancesNav;
        InstanceContentPage.IsVisible = false;
        VersionsPage.IsVisible = sender == VersionsNav;
        LogsPage.IsVisible = sender == LogsNav;
        OpenAdministrationPage(sender);
        foreach (var button in new[] { InstancesNav, VersionsNav, SchedulesNav, PlayersNav, LogsNav, NetworkNav, McpNav, HooksNav, ExtensionsNav })
            button.Classes.Set("active", sender == button);
        if (VersionsPage.IsVisible)
        {
            _ = LoadVersionCatalogAsync();
            RefreshVersions();
        }
        if (LogsPage.IsVisible) LogsPage.Start(_profiles.ToArray());
        else LogsPage.Stop();
        if (InstancesPage.IsVisible) _ = RefreshProfilePorts();
    }

    private void OnShowCreateInstance(object? sender, RoutedEventArgs e)
    {
        if (_selectedRemote is { } connection) { OpenRemoteCreate(connection); return; }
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

    private void OnProfileSearch(object? sender, TextChangedEventArgs e)
    {
        if (_selectedRemote != null) RenderRemoteInstances(); else RenderProfileRows();
    }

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
        double MinimumWidth(int index) => index switch
        {
            0 => 40,
            1 => 106,
            _ => MinProfileColumnWidth
        };
        var singleLine = Math.Max(64, _preferredProfileWidths[8]);
        var dataMinimum = visible.Where(i => i != 8).Sum(MinimumWidth);
        var actionWidth = Math.Clamp(viewportWidth - dataMinimum, Math.Min(singleLine, 160), singleLine);
        if (_manualProfileWidths is { } manual)
        {
            foreach (var i in visible) widths[i] = i == 8 ? actionWidth : Math.Max(MinimumWidth(i), manual[i]);
        }
        else
        {
            foreach (var i in visible) widths[i] = i == 8 ? actionWidth : MinimumWidth(i);
            var remaining = Math.Max(0, viewportWidth - widths.Sum());
            foreach (var index in ProfileColumnPriority)
            {
                if (_hiddenProfileColumns.Contains(index)) continue;
                var preferred = index == 1 ? Math.Min(240, _preferredProfileWidths[index]) : _preferredProfileWidths[index];
                var extra = Math.Clamp(preferred - widths[index], 0, remaining);
                widths[index] += extra;
                remaining -= extra;
            }
        }
        if (visible.Length > 0)
            widths[_hiddenProfileColumns.Contains(7) ? 1 : 7] += Math.Max(0, viewportWidth - widths.Sum());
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
            Report(L("实例", "Instance"), string.Format(L("请先停止实例「{0}」再移除。", "Stop {0} before removing it."), profile.Name));
            return;
        }
        if (!await ConfirmationWindow.Ask(this, L("移除实例", "Remove instance"),
            string.Format(L("从实例列表移除「{0}」？磁盘中的文件会保留。", "Remove {0} from the list? Its files will be kept."), profile.Name),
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
        _profileIndicators.Clear();
        foreach (var row in ProfilesTable.Children.OfType<Control>()
                     .Where(control => Equals(control.Tag, "ProfileRow") || control.Classes.Contains("profileRowControl")).ToArray())
            ProfilesTable.Children.Remove(row);
        while (ProfilesTable.RowDefinitions.Count > 1)
            ProfilesTable.RowDefinitions.RemoveAt(ProfilesTable.RowDefinitions.Count - 1);

        foreach (var profile in GetSortedProfiles())
        {
            var rowIndex = ProfilesTable.RowDefinitions.Count;
            ProfilesTable.RowDefinitions.Add(new RowDefinition(GridLength.Auto) { MinHeight = 40 });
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

            var dot = new Avalonia.Controls.Shapes.Ellipse { Width = 8, Height = 8, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            var instanceName = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(dot, Dock.Left);
            dot.Margin = new Thickness(0, 0, 7, 0);
            instanceName.Children.Add(dot);
            instanceName.Children.Add(CopyCell(CreateProfileText(profile.Name), (string)Resources["ShellCopyInstanceName"]!));
            AddProfileCell(instanceName, profile, 1, rowIndex);
            AddProfileCell(_profilePorts.TryGetValue(profile.Id, out var port) ? port?.ToString() ?? "—" : "…", profile, 2, rowIndex);
            AddProfileCell(CopyCell(CreateProfileText(profile.Id), (string)Resources["ShellCopyInstanceId"]!), profile, 3, rowIndex);
            AddProfileCell(EngineLabel(profile), profile, 4, rowIndex);
            AddProfileCell(GetProfileSizeText(profile), profile, 5, rowIndex);
            AddProfileCell(profile.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), profile, 6, rowIndex);
            AddProfileCell(DirectoryCell(profile.DirectoryPath, profile.DirectoryPath, 0.72), profile, 7, rowIndex);
            var actions = new WrapPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                ItemSpacing = 2,
                LineSpacing = 2,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            AddProfileAction(actions, profile, "Console", Lucide.Avalonia.LucideIconKind.Terminal, "ShellConsole");
            AddProfileAction(actions, profile, "Saves", Lucide.Avalonia.LucideIconKind.FolderOpen, "ShellSaves");
            AddProfileAction(actions, profile, "Mods", Lucide.Avalonia.LucideIconKind.Puzzle, "ShellMods");
            var settings = CreateProfileIconButton(profile, LucideIconKind.Settings, "ShellInstanceSettings");
            settings.Click += (_, _) => OpenEngineSettings(profile);
            actions.Children.Add(settings);
            AddProfileAction(actions, profile, "Configuration", Lucide.Avalonia.LucideIconKind.Settings2, "ShellConfiguration");
            if (profile.Engine == ServerEngine.Stratum)
            {
                var monitor = TableIconButton(LucideIconKind.Activity, L("Stratum 运行管理", "Stratum operations"));
                monitor.Click += (_, _) => OpenStratumOperations(profile);
                actions.Children.Add(monitor);
            }
            var report = TableIconButton(LucideIconKind.ChartNoAxesCombined, L("服务器报告", "Server report"));
            report.Click += (_, _) => OpenServerReport(profile);
            actions.Children.Add(report);
            AddProfileAction(actions, profile, "ToggleServer", LucideIconKind.Play, "ShellToggleServer");
            var toggle = (Button)actions.Children[^1];
            _profileIndicators[profile.Id] = (dot, toggle);
            PaintProfileIndicator(profile.Id, _serverProcessService.GetCurrentStatus(profile.Id));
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
        text.Margin = new Thickness(0);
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
        cell.Classes.Set("selectionCell", content is CheckBox);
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
            "Version" => profiles.OrderBy(EngineLabel, StringComparer.OrdinalIgnoreCase),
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
            || p.Id.Contains(query, StringComparison.OrdinalIgnoreCase) || EngineLabel(p).Contains(query, StringComparison.OrdinalIgnoreCase)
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

    private void AddProfileAction(Panel panel, InstanceProfile profile, string action, Lucide.Avalonia.LucideIconKind icon, string resource)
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

    private async Task RefreshProfilePorts(InstanceProfile? added = null)
    {
        int request = added == null ? ++_portReadNumber : _portReadNumber;
        InstanceProfile[] profiles = added == null ? _profiles.ToArray() : [added];
        var ports = new Dictionary<string, int?>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in profiles)
        {
            if (request != _portReadNumber) return;
            try { ports[profile.Id] = await _configService.LoadPortAsync(profile); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException or ArgumentException)
            { ports[profile.Id] = null; }
        }
        if (request != _portReadNumber) return;
        foreach (var pair in ports) _profilePorts[pair.Key] = pair.Value;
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

    private string SanitizeProfileDirectoryName(string? name)
    {
        var value = string.IsNullOrWhiteSpace(name) ? L("实例名称", "Instance name") : name.Trim();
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
            var content = SettingsContentGrid.Children.OfType<ScrollViewer>().FirstOrDefault(p => Equals(p.Tag, terms[0]));
            category.IsVisible = query.Length == 0 || terms.Any(term => term.Contains(query, StringComparison.OrdinalIgnoreCase))
                || content?.GetVisualDescendants().OfType<TextBlock>().Any(label => label.Text?.Contains(query, StringComparison.CurrentCultureIgnoreCase) == true) == true;
        }

        var selected = categories.FirstOrDefault(category => category.IsVisible && category.Classes.Contains("active"))
            ?? categories.FirstOrDefault(category => category.IsVisible);
        SettingsNavigationEmpty.IsVisible = selected == null;
        if (selected == null)
        {
            foreach (var page in SettingsContentGrid.Children.OfType<ScrollViewer>()) page.IsVisible = false;
            SettingsContentEmpty.IsVisible = true;
            return;
        }

        SelectSettingsCategory(selected);
    }

    private void SelectSettingsCategory(Button selected)
    {
        var category = (selected.Tag as string)?.Split('|').FirstOrDefault();
        foreach (var page in SettingsContentGrid.Children.OfType<ScrollViewer>()) page.IsVisible = Equals(page.Tag, category);
        if (category == "about") LoadAbout();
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

    private void OpenUtility(bool settings)
    {
        CloseInstanceDrawers();
        if (settings && !SettingsLayout.IsEffectivelyVisible) LoadSettings();
        if (!settings && !TroubleshootPage.IsEffectivelyVisible)
        {
            TroubleTarget.SelectedItem = _selectedProfile ?? _profiles.FirstOrDefault();
            ResetInstanceDiagnostic();
        }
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
        AutomationProperties.SetHelpText(NotificationsButton, count > 0 ? string.Format(L("{0} 条未读通知", "{0} unread notifications"), count) : null);
    }

    public void Report(string category, string message, bool isError = false, bool showToast = true)
    {
        isError |= IsErrorCategory(category);
        var now = DateTime.Now;
        for (var index = 0; index < _notifications.Count; index++)
        {
            var existing = _notifications[index];
            if (now - existing.Timestamp > TimeSpan.FromMinutes(30) || existing.IsError != isError ||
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

    private async Task RunAction(string name, Func<Task> action, object? key = null)
    {
        key ??= name;
        if (!_activeTasks.Add(key)) return;
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            Report(name, L("操作已取消。", "Operation cancelled."));
        }
        catch (Exception ex)
        {
            Report(L("错误", "Error"), $"{name} · {ex.Message}", isError: true);
            if (TroubleshootPage.IsEffectivelyVisible) SetMaintenanceResult(ex.Message);
        }
        finally { _activeTasks.Remove(key); }
    }

    private void OnServerOutput(object? sender, ServerOutputLine output)
    {
        if (output.Line.Contains("[Fatal]", StringComparison.OrdinalIgnoreCase))
            Dispatcher.UIThread.Post(() => Report(
                output.ProfileName,
                L("服务端发生严重错误，请查看终端。", "The server reported a fatal error. Check the terminal."),
                isError: true,
                showToast: false));
    }

    private void RefreshVersions()
    {
        _stratumBuilds = Stratum.GetBuilds();
        if (CreateEngine.SelectedIndex < 0) CreateEngine.SelectedIndex = 0;
        RefreshCreateVersions();
        _ = RefreshServerPackageTableAsync();
    }

    private async void OnImportPackage(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
            Title = L("导入服务端版本包", "Import server package"), FileTypeFilter = [new(L("服务端压缩包", "Server archives")) { Patterns = ["*.zip", "*.tar.gz"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not { } file) return;
        if (Path.GetFileName(file).StartsWith("stratum-", StringComparison.OrdinalIgnoreCase))
        {
            await InstallStratum(file);
            return;
        }
        await RunAction(L("导入服务端包", "Import server package"), async () => {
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
        await RunAction(L("发送服务器命令", "Send server command"), async () => {
            await _serverProcessService.SendCommandAsync(profile.Id, command);
            if (profile.Id == _selectedProfile?.Id && CommandInput.Text?.Trim() == command) CommandInput.Clear();
        }, (profile.Id, command));
    }

    private void LoadSettings()
    {
        _settingsBaseline = null;
        var prefs = _preferencesService.Load();
        LanguageChoice.SelectedItem = LanguageChoice.Items.OfType<ComboBoxItem>().FirstOrDefault(item =>
            Equals(item.Tag, _localization.CurrentCulture.Name));
        ThemeComboBox.SelectedIndex = (int)prefs.ThemeMode;
        LoadAppearance(prefs.Appearance);
        WindowsStartup.IsVisible = OperatingSystem.IsWindows();
        CloseToTrayCheckBox.IsChecked = prefs.CloseToTrayOnExit;
        WindowsStartup.IsChecked = prefs.StartWithWindows;
        StartHidden.IsChecked = prefs.StartHiddenOnLaunch;
        AutoLaunch.IsChecked = prefs.AutoStartServerOnLaunch;
        AutoRestart.IsChecked = prefs.AutoRestartServerAfterCrash;
        WorkspacePathText.Text = prefs.WorkspaceRoot;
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
        _settingsBaseline = SettingsSignature();
        UpdateSettingsApply();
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
        UpdateSettingsApply();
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
        UpdateSettingsApply();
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
        if (IntegrationsPage.IsEffectivelyVisible) _refreshIntegration?.Invoke();
        if (TroubleshootPage.IsEffectivelyVisible) UpdateTroubleshootingActions();
        if (NetworkPage.IsEffectivelyVisible && _networkTab == NetworkTab.Frp) _paintNetworkStatus?.Invoke();
        if (RemoteInstancesPanel.IsEffectivelyVisible && !AdministrationDrawer.IsVisible && _remoteLoad == null &&
            !_remoteWriting && DateTime.UtcNow >= _nextRemoteRead && _selectedRemote is { } remote)
            _ = RefreshRemoteAsync(remote);
        var runningServers = _serverProcessService.GetCurrentStatuses().Where(status => status.IsRunning).ToArray();
        var running = runningServers.Length;
        var runningById = runningServers.Where(s => s.ProfileId != null).ToDictionary(s => s.ProfileId!, StringComparer.OrdinalIgnoreCase);
        foreach (var id in _profileIndicators.Keys) PaintProfileIndicator(id, runningById.GetValueOrDefault(id));
        PaintInstanceOverview(runningServers);
        var starting = _serverOperations.Count(pair => pair.Value == "starting");
        var restarting = _serverOperations.Count(pair => pair.Value == "restarting");
        var stopping = _serverOperations.Count(pair => pair.Value == "stopping");

        string message;
        IBrush color;
        if (restarting > 0)
        {
            message = L("服务器重启中", "Server restarting");
            color = Brushes.DarkOrange;
        }
        else if (starting > 0)
        {
            message = L("服务器启动中", "Server starting");
            color = Brushes.DodgerBlue;
        }
        else if (stopping > 0)
        {
            message = L("服务器停止中", "Server stopping");
            color = Brushes.DarkOrange;
        }
        else if (running > 0)
        {
            message = L("服务器运行中", "Server running");
            color = Brushes.ForestGreen;
        }
        else
        {
            message = L("服务器已停止", "Server stopped");
            color = Brushes.Gray;
        }

        GlobalServerStatus.Text = message;
        GlobalServerStatus.Foreground = LauncherAppearance.Current.HighContrast ? (IBrush?)this.FindResource("NavText") : color;
        GlobalServerToggle.IsEnabled = !_globalServerBusy && !_serverBusy && _profiles.Count > 0;
        GlobalServerToggle.Classes.Set("stop", running > 0 || starting > 0 || restarting > 0);
        GlobalServerIcon.Kind = running > 0 || starting > 0 || restarting > 0
            ? Lucide.Avalonia.LucideIconKind.Square
            : Lucide.Avalonia.LucideIconKind.Play;
        AutomationProperties.SetName(GlobalServerToggle,
            running > 0 || starting > 0 || restarting > 0 ? L("停止所有服务器", "Stop all servers") : L("启动所有服务器", "Start all servers"));

        UpdateProcessResourceStatus(runningServers);
        if (_activeWorkspace != null) UpdateDiskStatus(_activeWorkspace);
        UpdateVersionTooltip();
    }

    private void UpdateProcessResourceStatus(IReadOnlyList<ServerRuntimeStatus> runningServers)
    {
        var memory = runningServers.Sum(status => status.MemoryBytes);
        var cpu = runningServers.Sum(status => status.CpuPercent);
        var processors = Environment.ProcessorCount;
        RamStatus.Text = $"RAM {FormatBytes(memory)}";
        CpuStatus.Text = $"CPU {cpu:F2}%";

        var instances = string.Format(L("运行中的实例：{0}", "Running instances: {0}"), runningServers.Count);
        var memoryDetails = new List<string>
        {
            L("服务器内存（工作集）", "Server RAM (working set)"),
            string.Format(L("合计：{0}（{1:N0} 字节）", "Total: {0} ({1:N0} bytes)"), FileSizeLabel(memory), memory),
            instances
        };
        var cpuDetails = new List<string>
        {
            string.Format(L("服务器 CPU 总使用率：{0:F2}%", "Total server CPU usage: {0:F2}%"), cpu),
            string.Format(L("可用逻辑处理器：{0}", "Available logical processors: {0}"), processors),
            string.Format(L("折合占用：{0:F2} 个逻辑处理器", "Equivalent processors in use: {0:F2}"), cpu * processors / 100),
            instances
        };
        foreach (var status in runningServers)
        {
            var profileName = _profiles.FirstOrDefault(profile =>
                string.Equals(profile.Id, status.ProfileId, StringComparison.OrdinalIgnoreCase))?.Name
                ?? status.ProfileId ?? L("未知实例", "Unknown instance");
            var process = status.ProcessId is { } pid ? $"{profileName} (PID {pid})" : profileName;
            memoryDetails.Add($"{process} · {FileSizeLabel(status.MemoryBytes)}");
            var players = string.Format(L("在线玩家 {0}", "Players online: {0}"), status.OnlinePlayers);
            cpuDetails.Add($"{process} · {status.CpuPercent:F2}% · {players}");
        }
        ButtonToolTips.SetCustomTip(RamStatus, string.Join(Environment.NewLine, memoryDetails));
        ButtonToolTips.SetCustomTip(CpuStatus, string.Join(Environment.NewLine, cpuDetails));
    }

    private string? _activeWorkspace;

    private void UpdateDiskStatus(string workspace)
    {
        var location = string.Format(L("工作区：{0}", "Workspace: {0}"), workspace);
        try
        {
            var drive = WorkspaceDrive(workspace);
            var capacity = drive.TotalSize;
            var free = drive.TotalFreeSpace;
            var available = drive.AvailableFreeSpace;
            var used = capacity - free;
            var usedPercent = capacity > 0 ? $" ({(double)used / capacity:P1})" : string.Empty;
            var details = new List<string>
            {
                location,
                string.Format(L("所在卷：{0} ({1})", "Volume: {0} ({1})"), drive.Name, drive.DriveFormat),
                string.Format(L("总容量：{0}", "Capacity: {0}"), FormatBytes(capacity)),
                string.Format(L("已用：{0}{1}", "Used: {0}{1}"), FormatBytes(used), usedPercent),
                string.Format(L("当前用户可用：{0}", "Available to this user: {0}"), FormatBytes(available))
            };
            if (available != free)
                details.Add(string.Format(L("卷上剩余：{0}", "Free on volume: {0}"), FormatBytes(free)));
            DiskStatus.Text = string.Format(L("磁盘：已用 {0}，共 {1}", "Disk: {0} used of {1}"), FormatBytes(used), FormatBytes(capacity));
            ButtonToolTips.SetCustomTip(DiskStatus, string.Join(Environment.NewLine, details));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            DiskStatus.Text = (string?)Resources["ShellDiskPending"];
            ButtonToolTips.SetCustomTip(DiskStatus, location + Environment.NewLine +
                L("无法读取磁盘信息", "Disk information is unavailable"));
        }
    }

    private static DriveInfo WorkspaceDrive(string workspace)
    {
        var path = Path.GetFullPath(workspace);
        var drive = new DriveInfo(path);
        if (OperatingSystem.IsWindows()) return drive;
        var directory = path.TrimEnd('/') + "/";
        return DriveInfo.GetDrives().Where(mount => directory.StartsWith(mount.Name.TrimEnd('/') + "/", StringComparison.Ordinal))
            .MaxBy(mount => mount.Name.Length) ?? drive;
    }

    private void UpdateVersionTooltip()
    {
        var current = _updates.CurrentVersion;
        var latest = _availableUpdate?.LatestVersion;
        var tip = latest is { Length: > 0 } && _availableUpdate is { IsUpdateAvailable: true }
            ? string.Format(_localization.Resolve("当前版本：{0}\n可更新至：{1}", "Current version: {0}\nAvailable update: {1}"), current, latest)
            : latest is { Length: > 0 }
                ? string.Format(_localization.Resolve("当前版本：{0}\n最新版本：{1}", "Current version: {0}\nLatest version: {1}"), current, latest)
                : string.Format(_localization.Resolve("当前版本：{0}\n点击检查更新", "Current version: {0}\nClick to check for updates"), current);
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
                    await RunAction(L("停止", "Stop") + " · " + profile.Name, () =>
                        _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(20)));
                    _serverOperations.Remove(profile.Id);
                }
            }
            else
            {
                if (!await ConfirmBridgeForStart(profiles)) return;
                foreach (var profile in profiles)
                {
                    _serverOperations[profile.Id] = "starting";
                    OnStatusTimer(this, EventArgs.Empty);
                    await RunAction(L("启动", "Start") + " · " + profile.Name, () => _serverProcessService.StartAsync(profile));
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
                Report(L("检查更新失败", "Update check failed"), ex.Message);
                update = new LauncherUpdateCheckResult
                {
                    CurrentVersion = _updates.CurrentVersion,
                    LatestVersion = _updates.CurrentVersion,
                    PackageKind = _updates.PackageKind,
                    IsUpdateAvailable = false,
                    Release = new LauncherUpdateRelease
                    {
                        Name = L("更新信息暂不可用", "Update information unavailable"),
                        Body = L("无法获取最新版本信息。", "Could not retrieve the latest release.") + Environment.NewLine + ex.Message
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
        UpdateVersionText.Text = string.Format(L("当前版本 {0}  →  最新版本 {1}", "Current version {0}  →  Latest version {1}"), update.CurrentVersion, update.LatestVersion) +
            (update.Release.PublishedAtUtc is { } date ? $"  ·  {date.LocalDateTime:yyyy-MM-dd}" : "");
        UpdatePackageText.Text = update.SelectedAsset is { } asset
            ? $"{update.PackageKind}  ·  {asset.Name}  ·  {FormatBytes(asset.Size)}"
            : L("没有找到与当前安装方式匹配的更新包。", "No update package matches this installation.");
        RenderMarkdown(UpdateNotes, string.IsNullOrWhiteSpace(update.Release.Body)
            ? L("此版本没有提供更新日志。", "No release notes are available.")
            : update.Release.Body);
        if (!_downloads.Any(t => t.Key == LauncherDownloadKey))
        {
            InstallUpdateButton.Content = update.PackageKind is LauncherPackageKind.LinuxDebian or LauncherPackageKind.LinuxPortable
                ? L("下载更新包", "Download package") : L("安装并重启", "Install and restart");
            InstallUpdateButton.IsEnabled = update.IsUpdateAvailable && update.SelectedAsset is not null;
            UpdateProgress.IsVisible = UpdateProgressText.IsVisible = false;
        }
        CloseInstanceDrawers();
        UpdateOverlay.IsVisible = true;
    }

    private static void RenderMarkdown(Panel output, string markdown)
    {
        output.Children.Clear();
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var paragraphLines = new List<string>();
        var codeLines = new List<string>();
        var inCodeBlock = false;

        void FlushParagraph()
        {
            if (paragraphLines.Count == 0)
                return;

            output.Children.Add(CreateMarkdownText(string.Join(" ", paragraphLines), 14));
            paragraphLines.Clear();
        }

        void FlushCodeBlock()
        {
            if (codeLines.Count == 0)
                return;

            output.Children.Add(new SelectableTextBlock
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
                output.Children.Add(CreateMarkdownText(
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
                var itemText = CreateMarkdownText(content, 14);
                Grid.SetColumn(itemText, 1);
                item.Children.Add(itemText);
                output.Children.Add(item);
                continue;
            }

            if (System.Text.RegularExpressions.Regex.IsMatch(line.Trim(), "^(---+|\\*\\*\\*+|___+)$"))
            {
                FlushParagraph();
                output.Children.Add(new Border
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

    private static readonly System.Text.RegularExpressions.Regex InlineMarkdown = new(
        @"(?:(?<boldMarker>\*\*|__)(?<boldText>.+?)\k<boldMarker>)|(?<code>`(?<codeText>.+?)`)|(?<link>\[(?<linkText>.+?)\]\((?<linkUrl>[^)]+)\))|(?:(?<italicMarker>\*|_)(?<italicText>.+?)\k<italicMarker>)",
        System.Text.RegularExpressions.RegexOptions.Compiled);

    private static TextBlock CreateMarkdownText(string markdown, double fontSize, FontWeight? fontWeight = null)
    {
        var textBlock = new SelectableTextBlock
        {
            FontSize = fontSize,
            FontWeight = fontWeight ?? FontWeight.Regular,
            TextWrapping = TextWrapping.WrapWithOverflow,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };
        var position = 0;
        foreach (System.Text.RegularExpressions.Match match in InlineMarkdown.Matches(markdown))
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
        bool success = await RunDownloadAsync(LauncherDownloadKey, "LauncherGo · " + update.LatestVersion, progress =>
            _updates.PrepareAndLaunchUpdateAsync(update, _preferencesService.Load().GitHubProxy, null, _networkLifetime.Token, progress),
            expectedSize: update.SelectedAsset.Size);
        UpdateProgress.IsVisible = false;
        UpdateProgressText.IsVisible = true;
        if (!success) { UpdateProgressText.Text = L("下载失败，详情见通知。", "Download failed. See Notifications for details."); return; }
        InstallUpdateButton.IsEnabled = false;
        _preserveServicesOnExit = true;
        if (update.PackageKind is LauncherPackageKind.LinuxDebian or LauncherPackageKind.LinuxPortable)
        {
            UpdateProgressText.Text = update.PackageKind == LauncherPackageKind.LinuxDebian
                ? L("已打开下载目录，使用系统软件安装器打开 .deb 包。", "The download folder is open. Open the .deb with your package installer.")
                : L("已打开下载目录，将便携包解压到新目录后启动。", "The download folder is open. Extract the archive to a new directory and launch it.");
            return;
        }
        UpdateProgressText.Text = L("更新程序已启动，正在重启 LauncherGo。", "The updater is restarting LauncherGo.");
        RelaunchAfterExit = null;
        RequestExit();
    }

    private async void OnCompressBackups(object? sender, RoutedEventArgs e) =>
        await RunAction(L("压缩已有备份", "Compress existing backups"), async () => UpdateMessage.Text = string.Format(L("已压缩 {0} 个备份", "Compressed {0} backups"), await Task.Run(() => _saves.CompressExistingBackupsAsync())));

    private async void OnCheckUpdates(object? sender, RoutedEventArgs e) => await CheckUpdatesAsync(true);
    private Task CheckUpdatesAsync(bool prerelease) => RunAction(L("检查软件更新", "Check for updates"), async () => {
        SoftwareCheckButton.IsEnabled = false;
        SoftwareCheckIcon.IsVisible = true;
        SoftwareCheckIcon.Classes.Add("spinning");
        try
        {
            var result = await _updates.CheckLatestAsync(_preferencesService.Load().GitHubProxy, prerelease);
            _availableUpdate = result;
            UpdateMessage.Text = result.IsUpdateAvailable ? string.Format(L("可更新至 {0}", "Update available: {0}"), result.LatestVersion) : L("当前已是最新版本", "You have the latest version");
            UpdateVersionTooltip();
            if (result.IsUpdateAvailable) Report(L("软件更新", "Software updates"), UpdateMessage.Text);
        }
        catch (Exception ex)
        {
            UpdateMessage.Text = ex.Message;
            if (prerelease) throw;
        }
        finally
        {
            SoftwareCheckButton.IsEnabled = true;
            SoftwareCheckIcon.IsVisible = false;
            SoftwareCheckIcon.Classes.Remove("spinning");
        }
    });

    private static void OpenPath(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    private async void OnRestartServer(object? sender, RoutedEventArgs e)
    {
        if (TroubleTarget.SelectedItem is not InstanceProfile profile || !CanRestartInstance(profile)) return;
        if (!await ConfirmBridgeForStart([profile], restart: true) ||
            !CanRestartInstance(profile)) return;
        _serverBusy = true;
        UpdateStatus();
        try
        {
            _serverOperations[profile.Id] = "restarting";
            OnStatusTimer(this, EventArgs.Empty);
            await RunAction(L("重启", "Restart") + " · " + profile.Name, async () => {
                await _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(20));
                await _serverProcessService.StartAsync(profile);
                if (TroubleTarget.SelectedItem == profile) SetMaintenanceResult(string.Format(L("{0} 已重启", "{0} restarted"), profile.Name));
            });
        }
        finally { _serverOperations.Remove(profile.Id); _serverBusy = false; UpdateStatus(); OnStatusTimer(this, EventArgs.Empty); }
    }

    private async void OnRestartApp(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmationWindow.Ask(this, L("重启启动器", "Restart launcher"),
                L("关闭并重新打开 LauncherGo？", "Close and reopen LauncherGo?"), L("重启", "Restart"))) return;
        await RunAction(L("重启启动器", "Restart launcher"), () => {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException(L("找不到启动器。", "Launcher path not found."));
            var start = new ProcessStartInfo(executable) { WorkingDirectory = Environment.CurrentDirectory };
            var args = Environment.GetCommandLineArgs();
            foreach (var arg in args.Skip(Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase) ? 0 : 1))
                start.ArgumentList.Add(arg);
            RelaunchAfterExit = start;
            _preserveServicesOnExit = true;
            RequestExit();
            return Task.CompletedTask;
        });
    }

    private async void OnClearCache(object? sender, RoutedEventArgs e)
    {
        var root = _preferencesService.Load().ServerDirectory;
        if (!await ConfirmationWindow.Ask(this, L("清理服务端下载缓存", "Clear server download cache"), root, L("清理", "Clear"), true)) return;
        await RunAction(L("清理服务端下载缓存", "Clear server download cache"), async () => {
            var count = await Task.Run(() => _packages.ClearDownloadCacheAsync(root));
            SetMaintenanceResult(string.Format(L("已清理 {0} 个服务端安装包", "Removed {0} server archives"), count));
            RefreshVersions();
        });
    }

}
