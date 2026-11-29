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
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IServerPackageService _packages;
    private readonly IInstanceSaveService _saves;
    private readonly ILauncherUpdateService _updates;
    private readonly ObservableCollection<string> _notifications = [];
    private readonly HashSet<string> _activeTasks = [];
    private readonly ObservableCollection<ConsoleLogFilterRule> _filterDrafts = [];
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
    private readonly double[] _profileColumnMinimums = [32, 32, 32, 32, 32, 32, 32, 202];
    private readonly double[] _profileColumnWidths = [40, 150, 190, 70, 60, 110, 180, 220];
    private int _profileColumnDragIndex = -1;
    private double _profileColumnDragStartWidth;
    private double _profileColumnDragOffset;
    private bool _profileColumnDragMoved;

    private void OnSidebarDividerPointerEntered(object? sender, PointerEventArgs e) => SidebarToggleSurface.IsVisible = true;

    private void OnSidebarDividerPointerExited(object? sender, PointerEventArgs e) => SidebarToggleSurface.IsVisible = false;

    private void OnToggleSidebar(object? sender, RoutedEventArgs e)
    {
        _sidebarCollapsed = !_sidebarCollapsed;
        Sidebar.Width = _sidebarCollapsed ? 60 : 258;
        ((Grid)GlobalServerPanel.Parent!).ColumnDefinitions[0].Width = new GridLength(_sidebarCollapsed ? 60 : 258);
        GlobalServerStatus.IsVisible = !_sidebarCollapsed;
        InstancesLabel.IsVisible = VersionsLabel.IsVisible = LogsLabel.IsVisible = !_sidebarCollapsed;
        SidebarToggleIcon.Kind = _sidebarCollapsed ? Lucide.Avalonia.LucideIconKind.PanelLeftOpen : Lucide.Avalonia.LucideIconKind.PanelLeftClose;
        AutomationProperties.SetName(ToggleSidebar, (string?)Resources[_sidebarCollapsed ? "ShellExpandSidebar" : "ShellCollapseSidebar"]);
    }

    private async void OnNavigate(object? sender, RoutedEventArgs e)
    {
        InstancesPage.IsVisible = sender == InstancesNav;
        InstanceContentPage.IsVisible = false;
        VersionsPage.IsVisible = sender == VersionsNav;
        LogsPage.IsVisible = sender == LogsNav;
        foreach (var button in new[] { InstancesNav, VersionsNav, LogsNav })
            button.Classes.Set("active", sender == button);
        if (VersionsPage.IsVisible) RefreshVersions();
        if (LogsPage.IsVisible) await RefreshAppLogs();
    }

    private void OnShowCreateInstance(object? sender, RoutedEventArgs e)
    {
        RefreshVersions();
        InstanceDirectoryTextBox.Clear();
        UpdateCreatePathPreview();
        InstanceCreateOverlay.IsVisible = true;
    }

    private void OnCloseCreateInstance(object? sender, RoutedEventArgs e) => InstanceCreateOverlay.IsVisible = false;

    private void OnShowInstanceContent(InstanceProfile profile, int tabIndex)
    {
        ProfilesListBox.SelectedItem = profile;
        InstancesPage.IsVisible = false;
        InstanceContentPage.IsVisible = true;
        InstanceTabs.SelectedIndex = tabIndex;
    }

    private void OnCloseInstanceContent(object? sender, RoutedEventArgs e)
    {
        InstanceContentPage.IsVisible = false;
        InstancesPage.IsVisible = true;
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

    private void OnProfilesViewportSizeChanged(object? sender, SizeChangedEventArgs e) =>
        ResizeProfilesTable(ProfilesScrollViewer.Viewport.Width > 0 ? ProfilesScrollViewer.Viewport.Width : e.NewSize.Width);

    private void OnProfileColumnDragStarted(object? sender, VectorEventArgs e)
    {
        if (sender is not Thumb { Tag: string tag } || !int.TryParse(tag, out var columnIndex) || columnIndex < 1 || columnIndex >= _profileColumnWidths.Length)
            return;
        _profileColumnDragIndex = columnIndex;
        _profileColumnDragStartWidth = _profileColumnWidths[columnIndex];
        _profileColumnDragOffset = 0;
        _profileColumnDragMoved = false;
    }

    private void OnProfileColumnDragDelta(object? sender, VectorEventArgs e)
    {
        if (_profileColumnDragIndex < 0)
            return;
        _profileColumnDragOffset += e.Vector.X;
        _profileColumnDragMoved |= Math.Abs(_profileColumnDragOffset) > 1;
        _profileColumnWidths[_profileColumnDragIndex] = Math.Max(
            _profileColumnMinimums[_profileColumnDragIndex],
            _profileColumnDragStartWidth + _profileColumnDragOffset);
        ResizeProfilesTable(ProfilesScrollViewer.Viewport.Width);
    }

    private void OnProfileColumnDragCompleted(object? sender, VectorEventArgs e) => _profileColumnDragIndex = -1;

    private Button? GetProfileSortButton(int columnIndex) => columnIndex switch
    {
        1 => SortNameButton,
        2 => SortIdButton,
        3 => SortVersionButton,
        4 => SortSizeButton,
        5 => SortCreatedButton,
        6 => SortPathButton,
        _ => null
    };

    private void OnProfileColumnSplitterPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Thumb { Tag: string tag } && int.TryParse(tag, out var columnIndex))
            GetProfileSortButton(columnIndex)?.Classes.Set("splitterHovered", true);
    }

    private void OnProfileColumnSplitterPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Thumb { Tag: string tag } && int.TryParse(tag, out var columnIndex))
            GetProfileSortButton(columnIndex)?.Classes.Set("splitterHovered", false);
    }

    private void OnProfileColumnSplitterPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Source is not Thumb { Tag: string tag } || !int.TryParse(tag, out var columnIndex) || _profileColumnDragMoved)
            return;
        var button = GetProfileSortButton(columnIndex);
        if (button is not null)
            OnProfileSortClick(button, new RoutedEventArgs());
    }

    private void ResizeProfilesTable(double viewportWidth)
    {
        if (viewportWidth <= 0 || ProfilesTable.ColumnDefinitions.Count != _profileColumnWidths.Length)
            return;
        var contentWidth = _profileColumnWidths.Sum();
        var fillWidth = Math.Max(0, viewportWidth - contentWidth);
        for (var index = 0; index < _profileColumnWidths.Length; index++)
        {
            var width = _profileColumnWidths[index] + (index == _profileColumnWidths.Length - 1 ? fillWidth : 0);
            ProfilesTable.ColumnDefinitions[index].Width = new GridLength(width);
        }
        ProfilesTable.Width = Math.Max(viewportWidth, contentWidth);
    }

    private void OnProfileTablePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(ProfilesTable).Properties.IsLeftButtonPressed ||
            e.Source is CheckBox || e.Source is Visual visual && visual.GetVisualAncestors().OfType<CheckBox>().Any())
            return;
        var point = e.GetPosition(ProfilesTable);
        const double headerHeight = 32;
        const double rowHeight = 40;
        if (point.Y < headerHeight)
            return;
        var rowIndex = (int)((point.Y - headerHeight) / rowHeight);
        var profile = GetSortedProfiles().Skip(rowIndex).FirstOrDefault();
        if (profile is null)
            return;
        _selectedProfileIds.Clear();
        _selectedProfileIds.Add(profile.Id);
        UpdateProfileRowSelection();
    }

    private void UpdateProfileRowSelection()
    {
        foreach (var cell in ProfilesTable.Children.OfType<Border>().Where(child => child.Classes.Contains("instanceRow")))
            cell.Classes.Set("selected", cell.Tag is string id && _selectedProfileIds.Contains(id));
        foreach (var cell in ProfilesTable.Children.OfType<Border>())
            if (cell.Child is CheckBox checkBox)
                checkBox.IsChecked = checkBox.Tag is InstanceProfile profile && _selectedProfileIds.Contains(profile.Id);
        SelectAllProfiles.IsChecked = _profiles.Count > 0 && _selectedProfileIds.Count == _profiles.Count;
    }

    private void UpdateProfileSortButtons()
    {
        var buttons = new (string Column, Button Button, Lucide.Avalonia.LucideIcon Icon)[]
        {
            ("Name", SortNameButton, SortNameIcon),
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
        _selectedProfileIds.Clear();
        if (SelectAllProfiles.IsChecked == true)
            foreach (var profile in _profiles)
                _selectedProfileIds.Add(profile.Id);
        else
            _selectedProfileIds.Clear();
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

    private void OnDeleteProfileRow(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: InstanceProfile profile })
            return;
        if (_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
        {
            Report("实例", $"运行中的实例“{profile.Name}”不能移除。");
            return;
        }
        _profileService.DeleteProfiles([profile.Id], deleteData: false);
        _selectedProfileIds.Remove(profile.Id);
        RefreshProfiles();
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
            AddProfileCell(new CheckBox
            {
                Tag = profile,
                IsChecked = isSelected,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Classes = { "profileRowControl" }
            }, profile, 0, rowIndex);
            var checkBox = ProfilesTable.Children.OfType<Border>().Last().Child as CheckBox;
            if (checkBox is not null)
                checkBox.Click += OnProfileRowSelectionChanged;
            var nameCell = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 2, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, Tag = "ProfileRow" };
            nameCell.SizeChanged += OnProfileInlineIconCellSizeChanged;
            nameCell.Children.Add(new TextBlock { Text = profile.Name, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var copyName = CreateProfileIconButton(profile, Lucide.Avalonia.LucideIconKind.Copy, "ShellCopyInstanceName");
            copyName.Width = copyName.Height = 32;
            copyName.Click += OnCopyProfileName;
            nameCell.Children.Add(copyName);
            AddProfileCell(nameCell, profile, 1, rowIndex, new Thickness(0));

            AddProfileCell(profile.Id, profile, 2, rowIndex);
            AddProfileCell(profile.Version, profile, 3, rowIndex);
            AddProfileCell(GetProfileSizeText(profile), profile, 4, rowIndex);
            AddProfileCell(profile.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), profile, 5, rowIndex);
            var pathCell = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 2, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, Tag = "ProfileRow" };
            pathCell.SizeChanged += OnProfileInlineIconCellSizeChanged;
            pathCell.Children.Add(new TextBlock { Text = profile.DirectoryPath, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = 0.72 });
            var openPath = CreateProfileIconButton(profile, Lucide.Avalonia.LucideIconKind.FolderOpen, "ShellOpenFolder");
            openPath.Width = openPath.Height = 32;
            openPath.Click += OnOpenProfileDirectory;
            pathCell.Children.Add(openPath);
            AddProfileCell(pathCell, profile, 6, rowIndex, new Thickness(0));
            var actions = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 2, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, Margin = new Thickness(4, 0), Tag = "ProfileRow" };
            AddProfileAction(actions, profile, "Console", Lucide.Avalonia.LucideIconKind.Terminal, "ShellConsole", 0);
            AddProfileAction(actions, profile, "Saves", Lucide.Avalonia.LucideIconKind.FolderOpen, "ShellSaves", 1);
            AddProfileAction(actions, profile, "Mods", Lucide.Avalonia.LucideIconKind.Puzzle, "ShellMods", 2);
            AddProfileAction(actions, profile, "Configuration", Lucide.Avalonia.LucideIconKind.Settings2, "ShellConfiguration", 3);
            AddProfileAction(actions, profile, "ToggleServer", Lucide.Avalonia.LucideIconKind.Power, "ShellToggleServer", -1);
            var delete = CreateProfileIconButton(profile, Lucide.Avalonia.LucideIconKind.Trash, "ShellRemoveInstance");
            delete.Click += OnDeleteProfileRow;
            actions.Children.Add(delete);
            AddProfileCell(actions, profile, 7, rowIndex, new Thickness(0));
        }
        ResizeProfilesTable(ProfilesScrollViewer.Viewport.Width);
        UpdateProfileRowSelection();
        if (updateSizes)
            _ = UpdateProfileSizesAsync(_profiles.ToArray());
    }

    private void AddProfileCell(string value, InstanceProfile profile, int column, int row, double opacity = 1)
    {
        var text = new TextBlock
        {
            Text = value,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Opacity = opacity,
            Margin = new Thickness(8, 0),
            Tag = "ProfileRow"
        };
        AddProfileCell(text, profile, column, row);
    }

    private void AddProfileCell(Control content, InstanceProfile profile, int column, int row, Thickness? padding = null)
    {
        var cell = new Border
        {
            Child = content,
            Background = Brushes.Transparent,
            Tag = profile.Id,
            Classes = { "instanceRow", "profileRowControl" },
            Padding = padding ?? new Thickness(8, 0)
        };
        cell.Classes.Set("selected", _selectedProfileIds.Contains(profile.Id));
        Grid.SetColumn(cell, column);
        Grid.SetRow(cell, row);
        ProfilesTable.Children.Add(cell);
    }

    private void OnProfileInlineIconCellSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is not StackPanel { Children: { Count: >= 2 } children } cell || children[0] is not TextBlock text || children[1] is not Button button)
            return;
        text.MaxWidth = Math.Max(0, e.NewSize.Width - button.Width - cell.Spacing - cell.Margin.Left - cell.Margin.Right);
    }

    private IEnumerable<InstanceProfile> GetSortedProfiles()
    {
        IOrderedEnumerable<InstanceProfile> sorted = _profileSortColumn switch
        {
            "Name" => _profiles.OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase),
            "Id" => _profiles.OrderBy(profile => profile.Id, StringComparer.OrdinalIgnoreCase),
            "Version" => _profiles.OrderBy(profile => profile.Version, StringComparer.OrdinalIgnoreCase),
            "Size" => _profiles.OrderBy(profile => _profileSizes.GetValueOrDefault(profile.Id)),
            "Path" => _profiles.OrderBy(profile => profile.DirectoryPath, StringComparer.OrdinalIgnoreCase),
            "Status" => _profiles.OrderBy(profile => _serverProcessService.GetCurrentStatus(profile.Id).IsRunning),
            _ => _profiles.OrderBy(profile => profile.CreatedAtUtc)
        };
        return _profileSortDescending ? sorted.Reverse() : sorted;
    }

    private async void OnCopyProfileName(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: InstanceProfile profile } || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;
        await clipboard.SetTextAsync(profile.Name);
        Report("实例", $"已复制名称：{profile.Name}");
    }

    private void OnOpenProfileDirectory(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: InstanceProfile profile })
            OpenPath(profile.DirectoryPath);
    }

    private void AddProfileAction(StackPanel panel, InstanceProfile profile, string action, Lucide.Avalonia.LucideIconKind icon, string resource, int tabIndex)
    {
        var button = CreateProfileIconButton(profile, icon, resource);
        button.Tag = (profile, action, tabIndex);
        button.Click += OnInstanceRowAction;
        panel.Children.Add(button);
    }

    private Button CreateProfileIconButton(InstanceProfile profile, Lucide.Avalonia.LucideIconKind icon, string resource)
    {
        var button = new Button
        {
            Theme = (Avalonia.Styling.ControlTheme)Resources["RoundStatusIconButton"]!,
            Width = 30,
            Height = 30,
            Tag = profile,
            [AutomationProperties.NameProperty] = (string?)Resources[resource]
        };
        button.Content = new Lucide.Avalonia.LucideIcon { Kind = icon, Size = 16 };
        return button;
    }

    private string GetProfileSizeText(InstanceProfile profile) =>
        _profileSizes.TryGetValue(profile.Id, out var size) ? FormatBytes(size) : "…";

    private readonly Dictionary<string, long> _profileSizes = new(StringComparer.OrdinalIgnoreCase);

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

    private void OnInstanceRowAction(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ValueTuple<InstanceProfile, string, int> action }) return;
        ProfilesListBox.SelectedItem = action.Item1;
        if (action.Item2 == "ToggleServer") OnLaunchClick(sender, e);
        else OnShowInstanceContent(action.Item1, action.Item3);
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => OpenUtility(true);
    private void OnTroubleshootClick(object? sender, RoutedEventArgs e) => OpenUtility(false);

    private void OpenUtility(bool settings)
    {
        if (settings && !SettingsTabs.IsEffectivelyVisible) LoadSettings();
        Workspace.IsVisible = false;
        NotificationPanel.IsVisible = false;
        UtilityPage.IsVisible = true;
        SettingsTabs.IsVisible = settings;
        TroubleshootPage.IsVisible = !settings;
        UtilityTitle.Text = (string?)Resources[settings ? "ShellSettings" : "ShellTroubleshooting"];
        UpdateStatus();
    }

    private void OnCloseUtility(object? sender, RoutedEventArgs e)
    {
        UtilityPage.IsVisible = false;
        Workspace.IsVisible = true;
    }

    private void OnNotificationsClick(object? sender, RoutedEventArgs e) =>
        NotificationPanel.IsVisible = !NotificationPanel.IsVisible;

    public void Report(string category, string message)
    {
        _notifications.Insert(0, $"{DateTime.Now:HH:mm:ss}  {category}\n{message}");
    }

    private async Task RunAction(string name, Func<Task> action)
    {
        if (!_activeTasks.Add(name)) return;
        Report("任务开始", name);
        try
        {
            await action();
            Report("任务完成", name);
        }
        catch (Exception ex)
        {
            Report("错误", $"{name}：{ex.Message}");
            if (TroubleshootPage.IsEffectivelyVisible) MaintenanceResult.Text = ex.Message;
        }
        finally { _activeTasks.Remove(name); }
    }

    private void OnServerOutput(object? sender, ServerOutputLine output)
    {
        if (output.Line.Contains("[Error]", StringComparison.OrdinalIgnoreCase) ||
            output.Line.Contains("[Fatal]", StringComparison.OrdinalIgnoreCase))
            Dispatcher.UIThread.Post(() => Report(output.ProfileName, output.Line));
    }

    private void RefreshVersions()
    {
        var versions = _profileService.GetInstalledVersions();
        VersionsList.ItemsSource = versions;
        InstalledVersionsComboBox.ItemsSource = versions;
    }

    private async void OnImportPackage(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
            Title = "导入服务端版本包", FileTypeFilter = [new("ZIP") { Patterns = ["*.zip"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not { } file) return;
        await RunAction("导入版本包", async () => {
            await _packages.ImportServerPackageAsync(file, _preferencesService.Load().ServerDirectory);
            RefreshVersions();
        });
    }

    private async void OnLoadCatalog(object? sender, RoutedEventArgs e) =>
        await RunAction("获取服务端版本目录", async () => CatalogList.ItemsSource = await _packages.GetServerDownloadEntriesAsync());

    private async void OnDownloadVersion(object? sender, RoutedEventArgs e)
    {
        if (CatalogList.SelectedItem is not ServerDownloadEntry entry) return;
        await RunAction($"下载 {entry.Version}", async () => {
            var root = _preferencesService.Load().ServerDirectory;
            var name = Path.GetFileName(entry.FileName);
            if (name != entry.FileName || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("目录返回的版本包文件名无效。");
            var partial = Path.Combine(root, Guid.NewGuid().ToString("N") + ".part");
            try
            {
                await _packages.DownloadByCdnAsync(entry.CdnUrl, partial);
                File.Move(partial, Path.Combine(root, name), overwrite: true);
            }
            finally { File.Delete(partial); }
            RefreshVersions();
        });
    }

    private async Task RefreshInstanceFiles(InstanceProfile profile)
    {
        var files = await _saves.GetSavesAsync(profile);
        if (_selectedProfile != profile) return;
        SavesList.ItemsSource = files;
        var path = Path.Combine(profile.DirectoryPath, "Mods");
        ModsList.ItemsSource = Directory.Exists(path)
            ? Directory.EnumerateFileSystemEntries(path).Select(Path.GetFileName).Order().ToArray() : [];
    }

    private async void OnRefreshFiles(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is { } profile)
            await RunAction("刷新实例文件", () => RefreshInstanceFiles(profile));
    }

    private async void OnOpenInstanceFolder(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile) return;
        await RunAction("打开实例目录", () => {
            var path = sender is Button { Tag: "Mods" } ? Path.Combine(profile.DirectoryPath, "Mods") : profile.SaveDirectory;
            Directory.CreateDirectory(path);
            OpenPath(path);
            return Task.CompletedTask;
        });
    }

    private async void OnBackup(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile) return;
        await RunAction($"备份 {profile.Name}", async () => {
            if (_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
            {
                await _serverProcessService.SendCommandAsync(profile.Id, "/genbackup");
                Report("服务器", "已请求在线备份，请在控制台查看结果。");
            }
            else Report("存档", await Task.Run(() => _saves.BackupActiveSaveAsync(profile)));
        });
    }

    private async void OnSendCommand(object? sender, RoutedEventArgs e) => await SendCommand();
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
            if (CommandInput.Text == command) CommandInput.Clear();
        });
    }

    private void LoadSettings()
    {
        var prefs = _preferencesService.Load();
        WindowsStartup.IsVisible = OperatingSystem.IsWindows();
        WindowsStartup.IsChecked = prefs.StartWithWindows;
        StartHidden.IsChecked = prefs.StartHiddenOnLaunch;
        AutoLaunch.IsChecked = prefs.AutoStartServerOnLaunch;
        AutoRestart.IsChecked = prefs.AutoRestartServerAfterCrash;
        StartupProfiles.ItemsSource = _profiles;
        StartupProfiles.SelectedItems!.Clear();
        foreach (var profile in _profiles.Where(p => StartupIds(prefs).Contains(p.Id)))
            StartupProfiles.SelectedItems.Add(profile);
        QuickCommands.Text = string.Join(Environment.NewLine, prefs.QuickCommands);
        CompressSaves.IsChecked = prefs.SaveCompression.Enabled;
        CompressionLevel.Value = prefs.SaveCompression.CompressionLevel;
        CompressionPath.Text = prefs.SaveCompression.CompressionPath;
        CompressionMode.SelectedIndex = (int)prefs.SaveCompression.UpdateMode;
        DeleteCompressedSource.IsChecked = prefs.SaveCompression.DeleteSourceFiles;
        _logFilters = prefs.ConsoleLogFilters;
        _filterDrafts.Clear();
        foreach (var rule in ConsoleLogFilterRuleRules.NormalizeMany(_logFilters))
            _filterDrafts.Add(rule);
        FilterList.ItemsSource = _filterDrafts;
        FilterMode.SelectedIndex = 0;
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

    private void OnSaveServerSettings(object? sender, RoutedEventArgs e)
    {
        var prefs = _preferencesService.Load();
        var startup = WindowsStartup.IsChecked == true;
        if (OperatingSystem.IsWindows() && prefs.StartWithWindows != startup)
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (startup)
            {
                var exe = Environment.ProcessPath ?? throw new InvalidOperationException("找不到启动器路径。");
                var command = $"\"{exe}\"";
                if (Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                    command += $" \"{Path.GetFullPath(Environment.GetCommandLineArgs()[0])}\"";
                key.SetValue("LauncherGo", command);
            }
            else key.DeleteValue("LauncherGo", throwOnMissingValue: false);
            prefs.StartWithWindows = startup;
        }
        prefs.StartHiddenOnLaunch = StartHidden.IsChecked == true;
        prefs.AutoRestartServerAfterCrash = AutoRestart.IsChecked == true;
        prefs.AutoStartServerOnLaunch = AutoLaunch.IsChecked == true;
        prefs.AutoStartServerProfileIds = StartupProfiles.SelectedItems!.OfType<InstanceProfile>().Select(p => p.Id).ToList();
        prefs.AutoStartServerProfileId = prefs.AutoStartServerProfileIds.FirstOrDefault() ?? "";
        prefs.QuickCommands = (QuickCommands.Text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        prefs.SaveCompression.Enabled = CompressSaves.IsChecked == true;
        prefs.SaveCompression.CompressionLevel = (int)(CompressionLevel.Value ?? 3);
        prefs.SaveCompression.CompressionPath = CompressionPath.Text?.Trim() ?? "";
        prefs.SaveCompression.UpdateMode = (SaveCompressionUpdateMode)CompressionMode.SelectedIndex;
        prefs.SaveCompression.DeleteSourceFiles = DeleteCompressedSource.IsChecked == true;
        prefs.ConsoleLogFilters = ConsoleLogFilterRuleRules.NormalizeMany(_filterDrafts);
        _preferencesService.Save(prefs);
        _logFilters = prefs.ConsoleLogFilters;
        QuickCommandList.ItemsSource = prefs.QuickCommands;
        Report("设置", "服务器设置已保存");
    }

    private void OnAddFilter(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FilterPattern.Text)) return;
        _filterDrafts.Add(new() { Mode = (ConsoleLogFilterMode)FilterMode.SelectedIndex, Pattern = FilterPattern.Text.Trim() });
        FilterPattern.Clear();
    }

    private void OnRemoveFilter(object? sender, RoutedEventArgs e)
    {
        if (FilterList.SelectedItem is ConsoleLogFilterRule rule) _filterDrafts.Remove(rule);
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
        var statuses = _serverProcessService.GetCurrentStatuses();
        var running = statuses.Count(status => status.IsRunning);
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
            running > 0 || starting > 0 || restarting > 0 ? "停止所有服务器" : "启动所有服务器");

        var workspace = _preferencesService.Load().WorkspaceRoot;
        var driveRoot = Path.GetPathRoot(Path.GetFullPath(workspace));
        var drive = driveRoot is null ? null : DriveInfo.GetDrives().FirstOrDefault(item =>
            item.IsReady && string.Equals(item.RootDirectory.FullName, driveRoot, StringComparison.OrdinalIgnoreCase));
        var disk = drive is null ? "Disk --" :
            $"Disk: {FormatBytes(drive.TotalSize - drive.AvailableFreeSpace)} used (limit {FormatBytes(drive.TotalSize)})";
        var memory = statuses.Where(status => status.IsRunning).Sum(status => status.MemoryBytes);
        var cpu = statuses.Where(status => status.IsRunning).Sum(status => status.CpuPercent);
        ResourceStatus.Text = $"RAM {FormatBytes(memory)}   CPU {cpu:F2}%   {disk}";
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
        }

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
        await RunAction("压缩已有备份", async () => Report("存档", $"已压缩 {await Task.Run(() => _saves.CompressExistingBackupsAsync())} 个备份"));

    private void OnSaveNetwork(object? sender, RoutedEventArgs e)
    {
        if (!Uri.TryCreate(CatalogUrl.Text?.Trim(), UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            UpdateMessage.Text = "请输入有效的 HTTP 或 HTTPS 目录地址。";
            return;
        }
        var prefs = _preferencesService.Load();
        prefs.ServerDownloadCatalogUrl = url.AbsoluteUri;
        prefs.GitHubProxy = (GitHubProxyKind)ProxyChoice.SelectedItem!;
        prefs.AutoCheckUpdates = AutoCheck.IsChecked == true;
        prefs.EnableChunkedDownloads = Chunked.IsChecked == true;
        prefs.DownloadChunkCount = (int)(ChunkCount.Value ?? 4);
        prefs.DownloadThreadCount = (int)(ThreadCount.Value ?? 4);
        _preferencesService.Save(prefs);
        UpdateMessage.Text = "网络设置已保存";
        Report("设置", UpdateMessage.Text);
    }

    private async void OnCheckUpdates(object? sender, RoutedEventArgs e) => await CheckUpdatesAsync(true);
    private Task CheckUpdatesAsync(bool prerelease) => RunAction("检查软件更新", async () => {
        try
        {
            var result = await _updates.CheckLatestAsync(_preferencesService.Load().GitHubProxy, prerelease);
            _availableUpdate = result;
            UpdateMessage.Text = result.IsUpdateAvailable ? $"可更新至 {result.LatestVersion}" : "当前已是最新版本";
            Report("软件更新", UpdateMessage.Text);
        }
        catch (Exception ex)
        {
            UpdateMessage.Text = ex.Message;
            throw;
        }
    });

    private static void OpenPath(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    private void OnProjectHome(object? sender, RoutedEventArgs e) => OpenPath("https://github.com/vscn-studio/LauncherGo");

    private async void OnRestartServer(object? sender, RoutedEventArgs e)
    {
        if (_selectedProfile is not { } profile || _serverBusy) return;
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

    private async void OnRestartApp(object? sender, RoutedEventArgs e) =>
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

    private async void OnClearCache(object? sender, RoutedEventArgs e) =>
        await RunAction("清理服务端下载缓存", async () => {
            var root = _preferencesService.Load().ServerDirectory;
            var count = await Task.Run(() => _packages.ClearDownloadCacheAsync(root));
            MaintenanceResult.Text = $"已清理 {count} 个缓存版本包";
            RefreshVersions();
        });

    private static string AppLogDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LauncherGo", "logs");
    private async void OnRefreshAppLogs(object? sender, RoutedEventArgs e) => await RefreshAppLogs();
    private async Task RefreshAppLogs()
    {
        try
        {
            var current = AppLogFiles.SelectedItem as string;
            var files = Directory.Exists(AppLogDirectory) ? Directory.GetFiles(AppLogDirectory, "LauncherGo-*.log").Select(Path.GetFileName).OrderDescending().ToArray() : [];
            AppLogFiles.ItemsSource = files;
            AppLogFiles.SelectedItem = files.Contains(current) ? current : files.FirstOrDefault();
            await ReadAppLog();
        }
        catch (Exception ex) { Report("日志", ex.Message); }
    }

    private async void OnAppLogSelected(object? sender, SelectionChangedEventArgs e) => await ReadAppLog();
    private async Task ReadAppLog()
    {
        if (AppLogFiles.SelectedItem is not string name) { AppLogViewer.Text = ""; return; }
        try
        {
            using var stream = new FileStream(Path.Combine(AppLogDirectory, name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            if (stream.Length > 256 * 1024)
            {
                stream.Seek(-256 * 1024, SeekOrigin.End);
                await reader.ReadLineAsync();
            }
            var text = await reader.ReadToEndAsync();
            if (Equals(AppLogFiles.SelectedItem, name)) AppLogViewer.Text = text;
        }
        catch (Exception ex) { Report("日志", ex.Message); }
    }
}
