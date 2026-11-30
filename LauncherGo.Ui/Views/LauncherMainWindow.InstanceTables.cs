using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LauncherGo.Domains.Models;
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

    private sealed class DetailLayout
    {
        public double[]? ManualWidths { get; set; }
        public int SortColumn { get; set; } = -1;
        public bool Descending { get; set; }
    }

    private sealed class DetailGrid(DetailLayout layout) : Grid
    {
        public List<Border[]> Rows { get; } = [];

        public void SortRows()
        {
            IEnumerable<Border[]> sorted = Rows;
            if (layout.SortColumn >= 0)
            {
                object? Key(Border[] row) => row[layout.SortColumn].Tag;
                sorted = layout.Descending ? Rows.OrderByDescending(Key) : Rows.OrderBy(Key);
            }
            int rowNumber = 1;
            foreach (var row in sorted)
            {
                foreach (var cell in row) SetRow(cell, rowNumber);
                rowNumber++;
            }
        }
    }

    private Grid CreateDetailTable(params (object Header, double Width)[] columns) => CreateDetailTable(null, columns);

    private Grid CreateDetailTable(DetailLayout? layout, params (object Header, double Width)[] columns)
    {
        var table = layout == null ? new Grid() : new DetailGrid(layout);
        table.VerticalAlignment = VerticalAlignment.Top;
        table.Classes.Add("profileHeader");
        var arrows = new List<(int Index, Button Button, LucideIcon Icon)>();
        ScrollViewer? viewer = null;
        void Fit()
        {
            if (layout == null || viewer is not { Viewport.Width: > 0 }) return;
            var viewport = viewer.Viewport.Width;
            var widths = layout.ManualWidths?.ToArray() ?? columns.Select(c => c.Header is CheckBox ? 40d : MinProfileColumnWidth).ToArray();
            var free = Math.Max(0, viewport - widths.Sum());
            if (layout.ManualWidths == null)
            {
                // Reserve the actions and name first, then distribute the rest among the data columns.
                foreach (var i in Enumerable.Range(0, widths.Length).Prepend(widths.Length - 1).Distinct())
                {
                    var add = Math.Clamp(columns[i].Width - widths[i], 0, free);
                    widths[i] += add;
                    free -= add;
                }
            }
            int fill = layout.ManualWidths != null ? widths.Length - 1 : (columns[0].Header is CheckBox ? 1 : 0);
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
                Theme = (ControlTheme)Resources["ProfileHeaderCell"]!,
                Content = title is string text ? new TextBlock { Text = text, FontWeight = FontWeight.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } : title
            };
            header.Classes.Set("first", i == 0);
            if (i == 0 && title is string)
            {
                header.HorizontalContentAlignment = HorizontalAlignment.Left;
                header.Padding = new Thickness(8, 0);
            }
            if (layout != null && i < columns.Length - 1 && title is string label && header.Content is TextBlock textLabel)
            {
                var icon = new LucideIcon { Size = 16 };
                var sort = new Button { Theme = (ControlTheme)Resources["RoundStatusIconButton"]!, Classes = { "sort" }, Content = icon };
                AutomationProperties.SetName(sort, L("排序", "Sort") + " · " + label);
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
            var handle = new Thumb { Theme = (ControlTheme)Resources["ProfileColumnSplitter"]! };
            handle.DragDelta += (_, e) =>
            {
                var target = Math.Max(MinProfileColumnWidth, column.ActualWidth + e.Vector.X);
                if (layout == null) { column.Width = new GridLength(target); return; }
                layout.ManualWidths ??= table.ColumnDefinitions.Select(c => c.ActualWidth).ToArray();
                layout.ManualWidths[index] = target;
                Fit();
            };
            Grid.SetColumn(handle, i);
            table.Children.Add(handle);
        }
        if (table is DetailGrid dataTable)
        {
            UpdateArrows();
            dataTable.Loaded += (_, _) =>
            {
                viewer = dataTable.FindAncestorOfType<ScrollViewer>();
                if (viewer != null) viewer.ScrollChanged += OnViewport;
                Fit();
                dataTable.SortRows();
            };
            dataTable.Unloaded += (_, _) => { if (viewer != null) viewer.ScrollChanged -= OnViewport; viewer = null; };
        }
        return table;
    }

    private static Border[] AddDetailRow(Grid table, params object?[] values)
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
            cell.Classes.Set("first", column == 0);
            cell.Classes.Set("inlineAction", content is DockPanel);
            if (column == 0 && content is not (CheckBox or DockPanel)) cell.Padding = new Thickness(8, 0);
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
        var button = new Button { Theme = (ControlTheme)Resources["RoundStatusIconButton"]!,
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

    private sealed class SaveExpansion
    {
        public IReadOnlyList<SaveFileEntry> Entries { get; set; } = [];
        public HashSet<string> Selected { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? Message { get; set; }
        public int ReadNumber { get; set; }
        public DetailLayout Layout { get; } = new();
    }
    private readonly Dictionary<string, SaveExpansion> _expandedSaves = new(StringComparer.OrdinalIgnoreCase);

    private async Task ToggleSaveExpansion(InstanceProfile profile)
    {
        if (_expandedSaves.Remove(profile.Id)) { RenderProfileRows(); return; }
        var expansion = new SaveExpansion { Message = L("加载中…", "Loading…") };
        _expandedSaves[profile.Id] = expansion;
        RenderProfileRows();
        await RunAction(L("读取存档", "Load saves") + " · " + profile.Name, () => RefreshSaveExpansion(profile, expansion), expansion);
    }

    private async Task RefreshSaveExpansion(InstanceProfile profile, SaveExpansion expansion)
    {
        int request = ++expansion.ReadNumber;
        try
        {
            var entries = await Task.Run(() => _saves.GetSavesAsync(profile));
            if (_expandedSaves.GetValueOrDefault(profile.Id) != expansion || request != expansion.ReadNumber) return;
            expansion.Entries = entries.Where(e => e.Exists).ToArray();
            expansion.Message = expansion.Entries.Count == 0 ? L("暂无存档", "No saves") : null;
            expansion.Selected.IntersectWith(expansion.Entries.Select(e => e.FullPath));
        }
        catch (Exception ex)
        {
            if (_expandedSaves.GetValueOrDefault(profile.Id) != expansion || request != expansion.ReadNumber) return;
            expansion.Message = ex.Message;
            throw;
        }
        finally
        {
            if (_expandedSaves.GetValueOrDefault(profile.Id) == expansion && request == expansion.ReadNumber) RenderProfileRows();
        }
    }

    private async Task ChangeSave(InstanceProfile profile, Func<Task> change)
    {
        var gate = InstanceGate(profile);
        await gate.WaitAsync();
        try { await change(); }
        finally
        {
            gate.Release();
            if (_expandedSaves.TryGetValue(profile.Id, out var expanded)) await RefreshSaveExpansion(profile, expanded);
        }
    }

    private void AddSaveExpansion(InstanceProfile profile, SaveExpansion expansion)
    {
        var selection = new TableSelection(expansion.Selected, L("选择全部存档", "Select all saves"));
        var table = CreateDetailTable(expansion.Layout, (selection.Header, 40), (L("名称","Name"), 154), (L("大小","Size"), 78),
            (L("创建于","Created"), 136), (L("更新于","Updated"), 136), (L("目录","Directory"), 208), (L("操作","Actions"), 145));
        foreach (var entry in expansion.Entries)
        {
            var check = selection.Add(entry.FullPath, entry.FileName);
            var active = string.Equals(string.IsNullOrWhiteSpace(profile.ActiveSaveFile)
                ? Path.Combine(profile.SaveDirectory, "default.vcdbs") : profile.ActiveSaveFile, entry.FullPath, StringComparison.OrdinalIgnoreCase);
            var activate = DetailSwitch(active, L("启用存档", "Activate save"));
            activate.IsEnabled = !active;
            activate.Click += async (_, _) =>
            {
                activate.IsEnabled = false;
                await RunAction(L("启用存档", "Activate save") + " · " + profile.Name,
                    () => ChangeSave(profile, () => _saves.SetActiveSaveAsync(profile, entry.FullPath)), activate);
            };
            var delete = DetailButton(LucideIconKind.Trash, L("删除存档", "Delete save"), () => ChangeSave(profile, async () =>
            {
                var activePath = string.IsNullOrWhiteSpace(profile.ActiveSaveFile)
                    ? Path.Combine(profile.SaveDirectory, "default.vcdbs") : profile.ActiveSaveFile;
                bool deletingActive = string.Equals(activePath, entry.FullPath, StringComparison.OrdinalIgnoreCase);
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
            var sql = DetailButton(LucideIconKind.Terminal, L("存档 SQL 工具", "Save SQL tool"), null);
            var directory = Path.GetDirectoryName(entry.FullPath) ?? profile.SaveDirectory;
            AddDetailRow(table, check, entry.FileName, entry.SizeBytes, entry.CreatedAtUtc,
                entry.LastWriteTimeUtc, DirectoryCell(directory, directory), Actions(delete, sql, activate));
        }
        if (expansion.Message != null) AddTableMessage(table, expansion.Message);
        selection.UpdateHeader();
        var viewer = new ScrollViewer { Content = table, Margin = new Thickness(16, 4, 0, 8), MaxHeight = 300,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Classes = { "profileRowControl" } };
        Grid.SetRow(viewer, ProfilesTable.RowDefinitions.Count);
        Grid.SetColumnSpan(viewer, ProfilesTable.ColumnDefinitions.Count);
        ProfilesTable.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        ProfilesTable.Children.Add(viewer);
    }

    private void OnCloseTerminal(object? sender, RoutedEventArgs e) => TerminalOverlay.IsVisible = false;
    private void CloseInstanceDrawers()
    {
        TerminalOverlay.IsVisible = false;
        CloseModDetails();
        UpdateOverlay.IsVisible = false;
        InstanceCreateOverlay.IsVisible = false;
    }
}
