using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private string L(string chinese, string english) => _localization.Resolve(chinese, english);
    private static string DateLabel(DateTimeOffset? time) => time?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "—";
    private static string FileSizeLabel(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024d:0.##} KB",
        < 1024 * 1024 * 1024 => $"{bytes / (1024d * 1024):0.##} MB",
        _ => FormatBytes(bytes)
    };

    internal sealed class DetailLayout
    {
        public double[]? ManualWidths { get; set; }
        public HashSet<int> Hidden { get; } = [];
        public int SortColumn { get; set; } = -1;
        public bool Descending { get; set; }
    }

    internal sealed class DetailGrid(DetailLayout layout) : TableGrid
    {
        public List<Border[]> Rows { get; } = [];
        public Func<Border[], bool>? PrioritizeRow { get; set; }
        public bool ColumnVisible(int index) => !layout.Hidden.Contains(index);
        public Func<IEnumerable<TableColumnOption>> ColumnOptions { get; set; } = null!;
        public Action<IReadOnlyList<int>, bool> SetColumns { get; set; } = null!;

        public void SortRows()
        {
            IEnumerable<Border[]> sorted = Rows;
            if (layout.SortColumn >= 0)
            {
                object? Key(Border[] row) => row[layout.SortColumn].Tag;
                sorted = layout.Descending ? Rows.OrderByDescending(Key) : Rows.OrderBy(Key);
            }
            else if (PrioritizeRow != null) sorted = Rows.OrderByDescending(PrioritizeRow);
            int rowNumber = 1;
            foreach (var row in sorted)
            {
                foreach (var cell in row) SetRow(cell, rowNumber);
                rowNumber++;
            }
        }
    }

    private Grid CreateDetailTable(params (object Header, double Width)[] columns) => CreateDetailTable(null, columns);

    private Grid CreateDetailTable(DetailLayout? layout, params (object Header, double Width)[] columns) =>
        CreateDetailTable(layout, -1, columns);

    private Grid CreateDetailTable(DetailLayout? layout, int fullWidthColumn, params (object Header, double Width)[] columns) =>
        CreateDetailTable(layout, fullWidthColumn, columns, L("排序", "Sort"), hasActions: true);

    internal static DetailGrid CreateMetricTable(string sortLabel, params (object Header, double Width)[] columns) =>
        (DetailGrid)CreateDetailTable(new DetailLayout(), -1, columns, sortLabel, hasActions: false);

    private static Grid CreateDetailTable(DetailLayout? layout, int fullWidthColumn, (object Header, double Width)[] columns,
        string sortLabel, bool hasActions)
    {
        var table = layout == null ? new TableGrid() : new DetailGrid(layout);
        table.VerticalAlignment = VerticalAlignment.Top;
        table.Classes.Add("profileHeader");
        var arrows = new List<(int Index, Button Button, LucideIcon Icon)>();
        ScrollViewer? viewer = null;
        void Fit()
        {
            if (layout == null || viewer is not { Viewport.Width: > 0 }) return;
            var viewport = viewer.Viewport.Width;
            var visible = Enumerable.Range(0, columns.Length).Where(i => !layout.Hidden.Contains(i)).ToArray();
            var widths = new double[columns.Length];
            foreach (int i in visible)
            {
                var minimum = i == visible[^1] || i == fullWidthColumn ? columns[i].Width : columns[i].Header is CheckBox
                    ? 40d : Math.Max(MinProfileColumnWidth, Math.Min(92, columns[i].Width));
                widths[i] = Math.Max(minimum, layout.ManualWidths?[i] ?? minimum);
            }
            var free = Math.Max(0, viewport - widths.Sum());
            if (layout.ManualWidths == null)
            {
                // Reserve the actions and name first, then distribute the rest among the data columns.
                foreach (var i in visible.Prepend(visible[^1]).Distinct())
                {
                    var add = Math.Clamp(columns[i].Width - widths[i], 0, free);
                    widths[i] += add;
                    free -= add;
                }
            }
            int fill = columns[0].Header is CheckBox ? 1 : 0;
            widths[fill] += free;
            for (int i = 0; i < widths.Length; i++) table.ColumnDefinitions[i].Width = new GridLength(widths[i]);
            table.Width = widths.Sum();
        }
        void OnViewport(object? sender, ScrollChangedEventArgs e) { if (e.ViewportDelta.X != 0) Fit(); }
        void UpdateArrows()
        {
            foreach (var (index, button, icon) in arrows)
            {
                button.Classes.Set("active", layout!.SortColumn == index);
                icon.Kind = layout.SortColumn == index && layout.Descending ? LucideIconKind.ArrowDown : LucideIconKind.ArrowUp;
            }
        }
        table.RowDefinitions.Add(new RowDefinition(32, GridUnitType.Pixel));
        for (var i = 0; i < columns.Length; i++)
        {
            var (title, width) = columns[i];
            var index = i;
            var column = new ColumnDefinition(width, GridUnitType.Pixel);
            table.ColumnDefinitions.Add(column);
            var header = new ContentControl
            {
                Content = title is string text ? new TextBlock { Text = text, FontWeight = FontWeight.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } : title
            };
            header.Bind(ThemeProperty, new DynamicResourceExtension("ProfileHeaderCell"));
            header.Classes.Set("first", i == 0);
            if (i == 0 && title is string)
            {
                header.HorizontalContentAlignment = HorizontalAlignment.Left;
                header.Padding = new Thickness(8, 0);
            }
            if (layout != null && (!hasActions || i < columns.Length - 1) && title is string label && header.Content is TextBlock textLabel)
            {
                var icon = new LucideIcon { Size = 16 };
                var sort = new Button { Classes = { "sort" }, Content = icon };
                sort.Bind(ThemeProperty, new DynamicResourceExtension("RoundStatusIconButton"));
                AutomationProperties.SetName(sort, sortLabel + " · " + label);
                sort.Click += (_, _) =>
                {
                    layout.Descending = layout.SortColumn == index && !layout.Descending;
                    layout.SortColumn = index;
                    UpdateArrows();
                    ((DetailGrid)table).SortRows();
                };
                arrows.Add((index, sort, icon));
                var panel = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
                DockPanel.SetDock(sort, Dock.Right);
                header.Content = null;
                panel.Children.Add(sort);
                panel.Children.Add(textLabel);
                header.Content = panel;
            }
            Grid.SetColumn(header, i);
            table.Children.Add(header);
            if (title is not string || i == columns.Length - 1) continue;
            var handle = new Thumb();
            handle.Bind(ThemeProperty, new DynamicResourceExtension("ProfileColumnSplitter"));
            handle.DragDelta += (_, e) =>
            {
                var target = Math.Max(MinProfileColumnWidth, column.ActualWidth + e.Vector.X);
                if (layout == null)
                {
                    if (column.Width.IsStar && double.IsFinite(column.MaxWidth))
                    {
                        var remaining = table.Bounds.Width - target;
                        var next = table.ColumnDefinitions[index + 1];
                        if (remaining > MinProfileColumnWidth && next.Width.IsStar)
                        {
                            column.Width = new GridLength(next.Width.Value * target / remaining, GridUnitType.Star);
                            column.MaxWidth = target;
                        }
                    }
                    else column.Width = new GridLength(target);
                    return;
                }
                layout.ManualWidths ??= table.ColumnDefinitions.Select((c, i) => layout.Hidden.Contains(i) ? columns[i].Width : c.ActualWidth).ToArray();
                layout.ManualWidths[index] = target;
                Fit();
            };
            Grid.SetColumn(handle, i);
            table.Children.Add(handle);
        }
        if (table is DetailGrid dataTable)
        {
            int name = columns[0].Header is CheckBox ? 1 : 0;
            dataTable.ColumnOptions = () => Enumerable.Range(name + 1, columns.Length - name - 2)
                .Select(i => new TableColumnOption(i, (string)columns[i].Header, !layout!.Hidden.Contains(i)));
            void ShowCells()
            {
                foreach (var child in table.Children)
                    if (Grid.GetColumnSpan(child) == 1) child.IsVisible = !layout!.Hidden.Contains(Grid.GetColumn(child));
                Fit();
            }
            dataTable.SetColumns = (indices, show) =>
            {
                if (show) layout!.Hidden.ExceptWith(indices);
                else layout!.Hidden.UnionWith(indices);
                ShowCells();
            };
            UpdateArrows();
            dataTable.Loaded += (_, _) =>
            {
                viewer = dataTable.FindAncestorOfType<ScrollViewer>();
                if (viewer != null) viewer.ScrollChanged += OnViewport;
                ShowCells();
                dataTable.SortRows();
            };
            dataTable.Unloaded += (_, _) => { if (viewer != null) viewer.ScrollChanged -= OnViewport; viewer = null; };
        }
        return table;
    }

    private void InitializeColumnMenus()
    {
        string[] labels = ["ShellMultiSelect", "ShellInstanceName", "ShellPort", "ShellInstanceId", "ShellVersion",
            "ShellSize", "ShellCreatedAt", "ShellDirectory", "ShellActions"];
        TableColumnMenu.Attach(ProfileColumnsButton, _localization,
            () => Enumerable.Range(2, labels.Length - 3).Select(i => new TableColumnOption(i,
                (string)Resources[labels[i]]!, !_hiddenProfileColumns.Contains(i))),
            (indices, show) =>
            {
                if (show) _hiddenProfileColumns.ExceptWith(indices);
                else _hiddenProfileColumns.UnionWith(indices);
                RenderProfileRows();
            });
        void Attach(Button button, ContentControl host) => TableColumnMenu.Attach(button, _localization,
            () => (host.Content as DetailGrid)?.ColumnOptions() ?? [],
            (indices, show) => (host.Content as DetailGrid)?.SetColumns(indices, show));
        Attach(VersionColumnsButton, ServerPackagesTableHost);
        Attach(InstanceFilesColumnsButton, InstanceFilesTableHost);
        Attach(ModConfigColumnsButton, ModConfigTableHost);
        Attach(ModReleaseColumnsButton, ReleaseTableHost);
        Attach(AdministrationColumns, AdministrationTable);
        TableColumnMenu.Attach(ConfigColumnsButton, _localization,
            () => _configForm?.FileTable?.ColumnOptions() ?? [new(1, L("值", "Value"), _instancePage?.ShowConfigValues == true)],
            (indices, show) =>
            {
                if (_configForm?.FileTable is { } files) { files.SetColumns(indices, show); return; }
                if (_instancePage is not { } page) return;
                page.ShowConfigValues = show;
                _configForm?.Filter(ConfigSearch.Text?.Trim() ?? "");
            });
    }

    internal static Border[] AddDetailRow(Grid table, params object?[] values)
    {
        var row = table.RowDefinitions.Count;
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto) { MinHeight = 40 });
        var cells = new Border[values.Length];
        for (var column = 0; column < values.Length; column++)
        {
            var value = values[column];
            var content = value as Control ?? CreateProfileText(value switch {
                DateTimeOffset date => DateLabel(date), long size => FileSizeLabel(size), _ => value?.ToString() ?? "—"
            });
            var cell = cells[column] = new Border { Child = content, Tag = value is Control c ? c.Tag : value as IComparable, Classes = { "instanceRow" } };
            if (table is DetailGrid detail) cell.IsVisible = detail.ColumnVisible(column);
            cell.Classes.Set("first", column == 0);
            cell.Classes.Set("selectionCell", content is CheckBox);
            bool editor = content is TextBox or ComboBox or NumericUpDown or CalendarDatePicker || content.Classes.Contains("tableEditor");
            if (editor) content.VerticalAlignment = VerticalAlignment.Center;
            cell.Classes.Set("editorCell", editor);
            cell.Classes.Set("inlineAction", !editor && content is DockPanel);
            Grid.SetColumn(cell, column);
            Grid.SetRow(cell, row);
            table.Children.Add(cell);
        }
        if (table is not DetailGrid dataTable) return cells;
        dataTable.Rows.Add(cells);
        if (values[0] is CheckBox check)
        {
            void Paint() { foreach (var cell in cells) cell.Classes.Set("selected", check.IsChecked == true); }
            check.IsCheckedChanged += (_, _) => Paint();
            Paint();
        }
        return cells;
    }

    private Button TableIconButton(LucideIconKind icon, string label)
    {
        var button = new Button { Theme = (ControlTheme)this.FindResource("RoundStatusIconButton")!,
            Content = new LucideIcon { Kind = icon, Size = 16 } };
        button.Classes.Set("danger", icon == LucideIconKind.Trash);
        AutomationProperties.SetName(button, label);
        return button;
    }

    private Button DetailButton(LucideIconKind icon, string label, Func<Task>? action)
    {
        var button = TableIconButton(icon, label);
        button.IsEnabled = action != null;
        if (action != null) button.Click += async (_, _) => await RunAction(label, action, button);
        return button;
    }

    private Button ConfirmedButton(LucideIconKind icon, string title, string message, string accept, Func<Task> action, bool destructive = false)
    {
        var button = TableIconButton(icon, title);
        button.Click += async (_, _) =>
        {
            if (await ConfirmationWindow.Ask(this, title, message, accept, destructive))
                await RunAction(title, action, button);
        };
        return button;
    }

    private Button DeleteButton(string title, string target, Func<Task> action) =>
        ConfirmedButton(LucideIconKind.Trash, title, target, L("删除", "Delete"), action, destructive: true);

    private DockPanel CopyCell(TextBlock text, string label)
    {
        var copy = TableIconButton(LucideIconKind.Copy, label);
        copy.Tag = text.Text;
        copy.Click += OnCopyValue;
        return CreateTextWithButton(text, copy);
    }

    private DockPanel DirectoryCell(string path, string? directory, double opacity = 1)
    {
        var open = TableIconButton(LucideIconKind.FolderOpen, L("打开目录", "Open folder"));
        open.Classes.Add("noTooltip");
        open.Tag = directory;
        open.Click += OnOpenDirectory;
        return CreateTextWithButton(CreateProfileText(path, opacity), open);
    }

    private sealed class TableSelection
    {
        private readonly HashSet<string> _selected;
        private readonly List<(string Key, CheckBox Box)> _rows = [];
        public CheckBox Header { get; } = NewCheckBox();

        public TableSelection(HashSet<string> selected, string label)
        {
            _selected = selected;
            AutomationProperties.SetName(Header, label);
            Header.Click += (_, _) =>
            {
                bool select = _rows.Any(row => !_selected.Contains(row.Key));
                foreach (var (key, box) in _rows)
                {
                    if (select) _selected.Add(key); else _selected.Remove(key);
                    box.IsChecked = select;
                }
                UpdateHeader();
            };
        }

        private static CheckBox NewCheckBox() => new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

        public CheckBox Add(string key, string label)
        {
            var box = NewCheckBox();
            box.IsChecked = _selected.Contains(key);
            AutomationProperties.SetName(box, label);
            _rows.Add((key, box));
            box.Click += (_, _) =>
            {
                if (box.IsChecked == true) _selected.Add(key); else _selected.Remove(key);
                UpdateHeader();
            };
            return box;
        }

        public void UpdateHeader()
        {
            int selected = _rows.Count(row => _selected.Contains(row.Key));
            Header.IsEnabled = _rows.Count != 0;
            Header.IsChecked = selected == 0 ? false : selected == _rows.Count ? true : null;
        }
    }

    private static ToggleSwitch DetailSwitch(bool value, string label)
    {
        var toggle = new ToggleSwitch { IsChecked = value, OnContent = null, OffContent = null,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(toggle, label);
        return toggle;
    }

    private static void AddTableMessage(Grid table, string message)
    {
        var text = CreateProfileText(message, 0.72);
        text.Margin = new Thickness(8, 0);
        Grid.SetRow(text, table.RowDefinitions.Count);
        Grid.SetColumnSpan(text, table.ColumnDefinitions.Count);
        table.RowDefinitions.Add(new RowDefinition(40, GridUnitType.Pixel));
        table.Children.Add(text);
    }

    private static StackPanel Actions(params Control[] buttons)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        foreach (var button in buttons) panel.Children.Add(button);
        return panel;
    }

    private static bool IsActiveSave(InstanceProfile profile, string path)
    {
        var active = string.IsNullOrWhiteSpace(profile.ActiveSaveFile)
            ? Path.Combine(profile.SaveDirectory, "default.vcdbs") : profile.ActiveSaveFile;
        return string.Equals(active, path, StringComparison.OrdinalIgnoreCase);
    }

    private async void OnImportSave(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { Section: InstanceSection.Saves } page) return;
        var label = L("导入存档", "Import save");
        await RunAction(label, async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = label, FileTypeFilter = [new("Vintage Story") { Patterns = ["*.vcdbs", "*.vcdbs.zst"] }]
            });
            if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path) return;
            await ChangeInstancePage(page, async () =>
            {
                var name = Path.GetFileName(path);
                if (name.EndsWith(".zst", StringComparison.OrdinalIgnoreCase)) name = Path.GetFileNameWithoutExtension(name);
                if (IsActiveSave(page.Profile, Path.Combine(page.Profile.SaveDirectory, name)) && _serverProcessService.GetCurrentStatus(page.Profile.Id).IsRunning)
                    throw new InvalidOperationException(L("请先停止正在使用此存档的服务器。", "Stop the server using this save first."));
                await Task.Run(() => _saves.ImportSaveAsync(page.Profile, path));
            });
        });
    }

    private void RenderSaves(InstancePage page)
    {
        var profile = page.Profile;
        var query = InstanceFileSearch.Text?.Trim() ?? "";
        var selection = new TableSelection(page.SelectedFiles, L("选择全部存档", "Select all saves"));
        var table = CreateDetailTable(page.TableLayout, (selection.Header, 40), (L("名称","Name"), 154), (L("大小","Size"), 78),
            (L("创建于","Created"), 136), (L("更新于","Updated"), 136), (L("目录","Directory"), 208), (L("操作","Actions"), 145));
        foreach (var entry in page.Saves.Where(e => e.FullPath.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            var check = selection.Add(entry.FullPath, entry.FileName);
            var active = IsActiveSave(profile, entry.FullPath);
            var activate = DetailSwitch(active, L("启用存档", "Activate save"));
            activate.IsEnabled = !active;
            activate.Click += async (_, _) =>
            {
                activate.IsEnabled = false;
                await RunAction(L("启用存档", "Activate save") + " · " + profile.Name,
                    () => ChangeInstancePage(page, () => _saves.SetActiveSaveAsync(profile, entry.FullPath)), activate);
            };
            var delete = DeleteButton(L("删除存档", "Delete save"), entry.FullPath, () => ChangeInstancePage(page, async () =>
            {
                bool deletingActive = IsActiveSave(profile, entry.FullPath);
                if (deletingActive && _serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
                    throw new InvalidOperationException(L("请先停止正在使用此存档的服务器。", "Stop the server using this save first."));
                if (deletingActive)
                {
                    var remaining = await _saves.GetSavesAsync(profile);
                    var next = remaining.FirstOrDefault(s => s.Exists && !s.FullPath.Equals(entry.FullPath, StringComparison.OrdinalIgnoreCase));
                    await _saves.SetActiveSaveAsync(profile, next?.FullPath ?? Path.Combine(profile.SaveDirectory, "default.vcdbs"));
                }
                await _saves.DeleteSavesAsync(profile, [entry.FullPath]);
            }));
            var edit = DetailButton(LucideIconKind.Pencil, _localization["SaveIdeEdit"], () => OpenSaveEditor(page, entry));
            var directory = Path.GetDirectoryName(entry.FullPath) ?? profile.SaveDirectory;
            AddDetailRow(table, check, entry.FileName, entry.SizeBytes, entry.CreatedAtUtc,
                entry.LastWriteTimeUtc, DirectoryCell(directory, directory), Actions(delete, edit, activate));
        }
        if (table.RowDefinitions.Count == 1)
            AddTableMessage(table, query.Length == 0 ? L("暂无存档", "No saves") : L("没有匹配的存档", "No matching saves"));
        selection.UpdateHeader();
        InstanceFilesTableHost.Content = table;
    }

    private void OnCloseTerminal(object? sender, RoutedEventArgs e) => TerminalOverlay.IsVisible = false;
    private void CloseInstanceDrawers()
    {
        CloseAdministrationDrawer();
        TerminalOverlay.IsVisible = false;
        CloseModDetails();
        UpdateOverlay.IsVisible = false;
        InstanceCreateOverlay.IsVisible = false;
    }
}
