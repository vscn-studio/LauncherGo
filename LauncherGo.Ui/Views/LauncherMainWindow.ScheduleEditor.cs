using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private GridLength _scheduleEditorWidth = new(960);
    private GridLength? _previousAdministrationWidth;
    private bool _restoreScheduleSidebar;

    private sealed class ScheduleSection(string title, Button navigation)
    {
        public string Title { get; } = title;
        public Button Navigation { get; } = navigation;
        public ToggleSwitch? Enabled { get; set; }
        public WrapPanel Options { get; } = new() { ItemSpacing = 16, LineSpacing = 6 };
        public ScrollViewer? Rules { get; set; }
        public string[] Headers { get; set; } = [];
        public List<Border[]> Rows { get; } = [];
        public Action? Add { get; set; }

        public bool Filter(string query)
        {
            bool Matches(string? text) => text?.Contains(query, StringComparison.OrdinalIgnoreCase) == true;
            bool showAll = query.Length == 0 || Matches(Title) || Headers.Any(Matches) ||
                (Enabled != null && Matches(AutomationProperties.GetName(Enabled))) ||
                Options.Children.Any(option => Matches(AutomationProperties.GetName(option)));
            bool any = showAll;
            if (Rules?.Content is Grid table)
            {
                foreach (var cells in Rows)
                {
                    bool show = showAll || cells.SelectMany(cell => cell.GetLogicalDescendants()).OfType<Control>()
                        .Any(c => Matches(AutomationProperties.GetName(c)) || Matches(c switch
                        {
                            TextBox t => t.Text, ComboBox b => b.SelectedItem?.ToString(),
                            NumericUpDown n => n.Value?.ToString(), CalendarDatePicker d => d.SelectedDate?.ToString("yyyy-MM-dd"),
                            TextBlock t => t.Text, _ => null
                        }));
                    foreach (var cell in cells) cell.IsVisible = show;
                    table.RowDefinitions[Grid.GetRow(cells[0])].MinHeight = show ? 40 : 0;
                    any |= show;
                }
            }
            Navigation.IsVisible = any;
            return any;
        }
    }

    private async Task OpenScheduleEditorAsync(InstanceProfile profile, RemoteConnection? connection = null)
    {
        var host = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto,*"), ColumnSpacing = 14, RowSpacing = 8 };
        var apply = new Button { Content = L("应用", "Apply"), IsEnabled = false };
        OpenAdministrationDrawer((connection == null ? "" : connection.Name + " / ") + L("配置计划任务", "Edit scheduled tasks") + " · " + profile.Name, host, apply);
        _restoreScheduleSidebar = !_sidebarCollapsed;
        SetSidebarCollapsed(true);
        _previousAdministrationWidth = AdministrationDrawer.DrawerWidth;
        AdministrationDrawer.DrawerWidth = _scheduleEditorWidth;
        var generation = _drawerGeneration;
        try
        {
            var remote = connection == null ? null : _remote.Hosting(connection);
            var snapshot = remote == null ? null : await remote.ScheduleAsync(profile.Id, _networkLifetime.Token);
            var draft = snapshot?.Value ?? await _automationSettings.LoadAsync(profile);
            if (generation != _drawerGeneration) return;
            var search = new SearchTextBox { Name = "ScheduleSearch", PlaceholderText = L("搜索配置项", "Search settings") };
            var navigationColumn = host.ColumnDefinitions[0];
            navigationColumn.Width = new GridLength(134);
            host.SizeChanged += (_, e) => navigationColumn.Width = new GridLength(Math.Clamp(e.NewSize.Width * 0.16, 100, 148));
            host.Children.Add(search);
            var navigation = new StackPanel();
            var side = new ScrollViewer { Content = navigation, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(side, 1);
            Grid.SetRowSpan(side, 2);
            host.Children.Add(side);

            var title = new TextBlock { Classes = { "settingsSectionTitle" }, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis };
            var add = TableIconButton(LucideIconKind.Plus, L("添加规则", "Add rule"));
            var heading = new DockPanel();
            DockPanel.SetDock(add, Dock.Right);
            heading.Children.Add(add);
            var titleGroup = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
            var enabled = new ContentControl { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(enabled, Dock.Right);
            titleGroup.Children.Add(enabled);
            titleGroup.Children.Add(title);
            heading.Children.Add(titleGroup);
            Grid.SetColumn(heading, 1);
            host.Children.Add(heading);
            var options = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
            Grid.SetRow(options, 1);
            Grid.SetColumn(options, 1);
            host.Children.Add(options);
            var rules = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
            Grid.SetRow(rules, 2);
            Grid.SetColumn(rules, 1);
            host.Children.Add(rules);

            var sections = new List<ScheduleSection>();
            ScheduleSection? selected = null, active = null;
            string? baseline = null;
            bool saving = false;
            void UpdateApply() => apply.IsEnabled = !saving && baseline != null && JsonSerializer.Serialize(draft) != baseline;
            void Filter()
            {
                var query = search.Text?.Trim() ?? "";
                foreach (var section in sections) section.Filter(query);
                active = selected?.Navigation.IsVisible == true ? selected : sections.FirstOrDefault(s => s.Navigation.IsVisible);
                foreach (var section in sections) section.Navigation.Classes.Set("active", section == active);
                title.Text = active?.Title ?? L("没有匹配的配置项", "No matching settings");
                enabled.Content = active?.Enabled;
                enabled.IsVisible = active?.Enabled != null;
                options.Content = active?.Options;
                options.IsVisible = active?.Options.Children.Count > 0;
                rules.Content = active?.Rules;
                add.IsVisible = active?.Add != null;
            }
            void RulesChanged(ScheduleSection section, bool added)
            {
                selected = section;
                Filter();
                UpdateApply();
                if (!added) return;
                var cell = section.Rows[^1][0];
                if (!cell.IsVisible) search.Text = "";
                Dispatcher.UIThread.Post(() => cell.BringIntoView(), DispatcherPriority.Loaded);
            }
            ScheduleSection Section(string label, LucideIconKind icon)
            {
                var button = CategoryButton(label, icon);
                button.Padding = new Thickness(6, 0);
                if (button.Content is DockPanel caption && caption.Children.LastOrDefault() is TextBlock text)
                    text.TextWrapping = TextWrapping.Wrap;
                var section = new ScheduleSection(label, button);
                sections.Add(section);
                navigation.Children.Add(button);
                button.Click += (_, _) => { selected = section; Filter(); };
                return section;
            }
            BuildScheduleSections(draft, Section, RulesChanged, UpdateApply, remote == null);
            baseline = JsonSerializer.Serialize(draft);
            ObserveFormEditors(host, UpdateApply);
            selected = sections[0];
            add.Click += (_, _) => active?.Add?.Invoke();
            search.TextChanged += (_, _) => Filter();
            Filter();

            apply.Click += async (_, _) =>
            {
                if (!apply.IsEnabled) return;
                saving = true;
                host.IsEnabled = false;
                AdministrationDrawerCancel.IsEnabled = false;
                UpdateApply();
                await RunAction(L("保存计划任务", "Save scheduled tasks") + " · " + profile.Name, async () =>
                {
                    ValidateSchedules(draft);
                    // Keep the editable draft intact if writing the settings fails.
                    var edited = JsonSerializer.Serialize(draft);
                    var settings = JsonSerializer.Deserialize<AutomationSettings>(edited)!;
                    settings.TimeWindows.Clear();
                    if (remote != null)
                    {
                        if (_selectedRemote != connection || generation != _drawerGeneration) return;
                        await remote.SaveScheduleAsync(profile.Id, snapshot! with { Value = settings }, _networkLifetime.Token);
                    }
                    else
                    {
                        await _automationSettings.SaveAsync(profile, settings);
                        await _automation.ReloadAsync();
                    }
                    baseline = edited;
                    if (generation == _drawerGeneration) CloseAdministrationDrawer();
                    if (remote == null) await RefreshAdministrationAsync();
                });
                saving = false;
                if (generation == _drawerGeneration) AdministrationDrawerCancel.IsEnabled = true;
                host.IsEnabled = true;
                UpdateApply();
            };
        }
        catch (Exception ex)
        {
            if (generation != _drawerGeneration) return;
            host.Children.Clear();
            var error = new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumnSpan(error, 2);
            host.Children.Add(error);
        }
    }

    private void ScheduleRules<T>(ScheduleSection section, List<T> rules, Func<T> create,
        (object Header, double Width)[] columns, int fillColumn, Func<T, int, Action, Control[]> inputs,
        Action<ScheduleSection, bool> changed, Func<T, Button>? preview = null)
    {
        var table = CreateDetailTable(columns);
        var viewer = new ScrollViewer { Content = table, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        section.Rules = viewer;
        section.Headers = columns.Select(c => (string)c.Header).ToArray();
        table.ColumnDefinitions[fillColumn].Width = GridLength.Star;
        void Fit()
        {
            var minimum = table.ColumnDefinitions.Sum(c => c.Width.IsAbsolute ? Math.Max(c.Width.Value, c.MinWidth) : c.MinWidth);
            table.Width = Math.Max(minimum, viewer.Viewport.Width);
        }
        void SizeColumns()
        {
            for (var i = 0; i < columns.Length; i++)
            {
                var inputWidth = section.Rows.Select(row => (row[i].Child?.MinWidth ?? 0) + 14).DefaultIfEmpty().Max();
                table.ColumnDefinitions[i].MinWidth = Math.Max(columns[i].Width, inputWidth);
            }
            Fit();
        }
        foreach (var column in table.ColumnDefinitions)
            column.PropertyChanged += (_, e) =>
            {
                if (e.Property != ColumnDefinition.WidthProperty) return;
                if (column == table.ColumnDefinitions[fillColumn] && column.Width.IsAbsolute)
                    table.ColumnDefinitions[^1].Width = GridLength.Star;
                Fit();
            };
        viewer.ScrollChanged += (_, e) => { if (e.ViewportDelta.X != 0) Fit(); };

        void BuildRows()
        {
            foreach (var cell in table.Children.Where(c => Grid.GetRow(c) > 0).ToArray()) table.Children.Remove(cell);
            while (table.RowDefinitions.Count > 1) table.RowDefinitions.RemoveAt(table.RowDefinitions.Count - 1);
            section.Rows.Clear();
            for (int i = 0; i < rules.Count; i++)
            {
                int index = i;
                var rule = rules[i];
                var remove = TableIconButton(LucideIconKind.Trash, L("删除规则", "Delete rule"));
                remove.Click += async (_, _) =>
                {
                    var description = section.Title + " · " + L("规则 ", "Rule ") + (index + 1);
                    if (!await ConfirmationWindow.Ask(this, L("删除规则", "Delete rule"), description, L("删除", "Delete"), true)) return;
                    rules.RemoveAt(index);
                    BuildRows();
                    changed(section, false);
                };
                var fields = inputs(rule, index, SizeColumns);
                var actions = preview == null ? Actions(remove) : Actions(preview(rule), remove);
                var cells = AddDetailRow(table, [.. fields, actions]);
                foreach (var cell in cells.Where(cell => !cell.Classes.Contains("editorCell"))) cell.Padding = new Thickness(5, 3);
                section.Rows.Add(cells);
            }
            if (rules.Count == 0) AddTableMessage(table, L("暂无规则", "No rules"));
            SizeColumns();
        }
        section.Add = () => { rules.Add(create()); BuildRows(); changed(section, true); };
        BuildRows();
    }

    private void ValidateSchedules(AutomationSettings s)
    {
        var periods = s.BackupSchedules.Concat(s.ScheduledCommands.Select(c => c.Schedule).OfType<BackupSchedule>()).ToList();
        var times = s.ActionWindows.SelectMany(w => new[] { w.StartTime, w.EndTime }).Concat(s.BroadcastMessages.Select(b => b.Time))
            .Concat(s.ExportTimes).Concat(periods.Where(p => p.Type != BackupScheduleType.Hourly).Select(p => p.Time));
        if (times.Any(t => !BackupScheduleCalculator.TryParseTime(t, out _)))
            throw new InvalidDataException(L("请输入有效的时间（HH:mm）。","Enter a valid time (HH:mm)."));
        if (s.ActionWindows.Where(w => w.ScheduleMode == AutomationScheduleMode.DateRange)
            .Any(w => !DateOnly.TryParse(w.StartDate, out var from) || !DateOnly.TryParse(w.EndDate, out var to) || to < from) ||
            periods.Any(p => p.Type is BackupScheduleType.EveryNDays or BackupScheduleType.EveryNHours or BackupScheduleType.EveryNMinutes && !DateOnly.TryParse(p.AnchorDate, out _)))
            throw new InvalidDataException(L("请检查计划的起止日期。","Check schedule dates."));
        if (s.BroadcastMessages.Any(b => b.Message.Length == 0) || s.ScheduledCommands.Any(c => c.Command.Length == 0) ||
            s.AutomationScripts.Any(a => !new[] { ".bat", ".cmd", ".sh" }.Contains(Path.GetExtension(a.ScriptPath), StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException(L("请填写广播内容、命令或有效的脚本路径。","Enter a broadcast message, command or valid script path."));
    }
}
