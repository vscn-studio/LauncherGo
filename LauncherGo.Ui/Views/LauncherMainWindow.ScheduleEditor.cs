using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private async Task OpenScheduleEditorAsync(InstanceProfile profile)
    {
        var host = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            ColumnSpacing = 12, RowSpacing = 10 };
        OpenAdministrationDrawer(L("配置计划任务", "Edit scheduled tasks") + " · " + profile.Name, host);
        var generation = _drawerGeneration;
        try
        {
            var draft = await _automationSettings.LoadAsync(profile);
            if (generation != _drawerGeneration) return;
            var search = new SearchTextBox { Name = "ScheduleSearch", PlaceholderText = L("搜索配置项","Search settings"), Width = 152 };
            host.SizeChanged += (_, e) => search.Width = Math.Clamp(e.NewSize.Width * 0.26, 100, 176);
            host.Children.Add(search);
            var navigation = new StackPanel();
            var side = new ScrollViewer { Content = navigation, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(side, 1);
            host.Children.Add(side);
            var title = new TextBlock { Classes = { "settingsSectionTitle" }, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(title, 1);
            host.Children.Add(title);
            var scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRow(scroll, 1);
            Grid.SetColumn(scroll, 1);
            host.Children.Add(scroll);
            (string Label, LucideIconKind Icon)[] categories = [
                (L("定时开关服","Server power"), LucideIconKind.Power), (L("备份","Backups"), LucideIconKind.Archive),
                (L("广播","Broadcasts"), LucideIconKind.Megaphone), (L("命令","Commands"), LucideIconKind.Terminal),
                (L("日志导出","Log exports"), LucideIconKind.ScrollText), (L("启动缓存","Startup cache"), LucideIconKind.Database),
                (L("生命周期脚本","Lifecycle scripts"), LucideIconKind.FileCode)];
            var sections = new List<ConfigSection>();
            var selected = 0;
            void Filter()
            {
                var query = search.Text?.Trim() ?? "";
                foreach (var section in sections) section.Filter(query, query, true);
                var active = sections[selected].Navigation.IsVisible ? sections[selected] : sections.FirstOrDefault(s => s.Navigation.IsVisible);
                foreach (var section in sections) section.Navigation.Classes.Set("active", section == active);
                if (!ReferenceEquals(scroll.Content, active?.Table)) scroll.Offset = default;
                scroll.Content = active?.Table;
                title.Text = active?.Title ?? L("没有匹配的配置项","No matching settings");
            }
            void Build()
            {
                scroll.Content = null;
                navigation.Children.Clear();
                sections.Clear();
                for (int i = 0; i < categories.Length; i++)
                {
                    int index = i;
                    var (label, icon) = categories[i];
                    var button = CategoryButton(label, icon);
                    button.Click += (_, _) => { selected = index; Filter(); };
                    navigation.Children.Add(button);
                    var section = new ConfigSection(index.ToString(), [label], SettingTable(142), button);
                    sections.Add(section);
                    BuildScheduleFields(section, draft, i, Build);
                }
                Filter();
            }
            search.TextChanged += (_, _) => Filter();
            Build();
            var apply = new Button { Content = L("应用", "Apply") };
            var cancel = new Button { Content = L("取消", "Cancel") };
            cancel.Click += OnCloseAdministrationDrawer;
            apply.Click += async (_, _) =>
            {
                apply.IsEnabled = false;
                await RunAction(L("保存计划任务","Save scheduled tasks") + " · " + profile.Name, async () =>
                {
                    ValidateSchedules(draft);
                    // This editor owns ActionWindows. Empty means the last rule was removed.
                    draft.TimeWindows.Clear();
                    await _automationSettings.SaveAsync(profile, draft);
                    await _automation.ReloadAsync();
                    if (generation == _drawerGeneration) CloseAdministrationDrawer();
                    await RefreshAdministrationAsync();
                });
                apply.IsEnabled = true;
            };
            var footer = Actions(cancel, apply);
            footer.Spacing = 8;
            footer.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetRow(footer, 2);
            Grid.SetColumnSpan(footer, 2);
            host.Children.Add(footer);
        }
        catch (Exception ex) { if (generation == _drawerGeneration) host.Children.Add(new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap }); }
    }

    private static void ScheduleField(ConfigSection section, string label, Control input)
    {
        AutomationProperties.SetName(input, label);
        input.Margin = new Thickness(0, 3);
        input.VerticalAlignment = VerticalAlignment.Center;
        var cells = AddDetailRow(section.Table, label, input);
        section.Fields.Add((label, cells));
    }

    private static void ScheduleText(ConfigSection parent, string label, string value, Action<string> change)
    {
        var input = new TextBox { Text = value };
        input.TextChanged += (_, _) => change(input.Text?.Trim() ?? "");
        ScheduleField(parent, label, input);
    }

    private static void ScheduleNumber(ConfigSection parent, string label, int value, int min, int max, Action<int> change)
    {
        var input = new NumericUpDown { Minimum = min, Maximum = max, Increment = 1, FormatString = "0", Value = value };
        input.ValueChanged += (_, _) => { if (input.Value is { } n) change((int)n); };
        ScheduleField(parent, label, input);
    }

    private static void ScheduleToggle(ConfigSection parent, string label, bool value, Action<bool> change)
    {
        var toggle = DetailSwitch(value, label);
        toggle.IsCheckedChanged += (_, _) => change(toggle.IsChecked == true);
        ScheduleField(parent, label, toggle);
    }

    private static void ScheduleChoice<T>(ConfigSection parent, string label, T value, string[] labels, Action<T> change)
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        var combo = new ComboBox { ItemsSource = labels, SelectedIndex = Array.IndexOf(values, value), HorizontalAlignment = HorizontalAlignment.Stretch };
        combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex >= 0) change(values[combo.SelectedIndex]); };
        ScheduleField(parent, label, combo);
    }

    private void ScheduleRules<T>(ConfigSection panel, List<T> rules, Func<T> create, Action<ConfigSection,T> edit, Action rebuild)
    {
        for (int i = 0; i < rules.Count; i++)
        {
            int index = i;
            var label = L("规则 ", "Rule ") + (i + 1);
            var remove = TableIconButton(LucideIconKind.Trash, L("删除规则", "Delete rule"));
            remove.Click += async (_, _) =>
            {
                if (!await ConfirmationWindow.Ask(this, L("删除规则", "Delete rule"), panel.Title + " · " + label, L("删除", "Delete"), true)) return;
                rules.RemoveAt(index);
                rebuild();
            };
            var cells = AddDetailRow(panel.Table, label, Actions(remove));
            panel.Fields.Add((label, cells));
            edit(panel, rules[i]);
        }
        var add = TableIconButton(LucideIconKind.Plus, L("添加规则", "Add rule"));
        add.Click += (_, _) => { rules.Add(create()); rebuild(); };
        ScheduleField(panel, L("添加规则", "Add rule"), Actions(add));
    }

    private void BuildScheduleFields(ConfigSection panel, AutomationSettings s, int category, Action rebuild)
    {
        var enabled = L("启用", "Enabled");
        switch (category)
        {
            case 0:
                ScheduleToggle(panel, L("定时开关服","Scheduled power"), s.RestartSchedulerEnabled, v => s.RestartSchedulerEnabled = v);
                ScheduleRules(panel, s.ActionWindows, () => new(), (fields, w) =>
                {
                    ScheduleToggle(fields, enabled, w.Enabled, v => w.Enabled = v);
                    ScheduleChoice(fields, L("操作","Action"), w.Action, [L("开服","Start"),L("关服","Stop")], v => w.Action = v);
                    ScheduleChoice(fields, L("周期","Period"), w.ScheduleMode, [L("每周","Weekly"),L("日期范围","Date range")],
                        v => { w.ScheduleMode = v; rebuild(); });
                    if (w.ScheduleMode == AutomationScheduleMode.Weekly)
                    {
                        ScheduleNumber(fields, L("开始星期 (1–7)","First weekday (1–7)"), w.StartDayOfWeek, 1, 7, v => w.StartDayOfWeek = v);
                        ScheduleNumber(fields, L("结束星期 (1–7)","Last weekday (1–7)"), w.EndDayOfWeek, 1, 7, v => w.EndDayOfWeek = v);
                    }
                    else
                    {
                        ScheduleText(fields, L("开始日期","Start date"), w.StartDate, v => w.StartDate = v);
                        ScheduleText(fields, L("结束日期","End date"), w.EndDate, v => w.EndDate = v);
                    }
                    ScheduleText(fields, L("开始时间","Start time"), w.StartTime, v => w.StartTime = v);
                    ScheduleText(fields, L("结束时间","End time"), w.EndTime, v => w.EndTime = v);
                }, rebuild);
                break;
            case 1:
                ScheduleToggle(panel, L("定时备份","Scheduled backups"), s.BackupEnabled, v => s.BackupEnabled = v);
                ScheduleToggle(panel, L("计划关服前备份","Before scheduled stop"), s.BackupBeforeShutdown, v => s.BackupBeforeShutdown = v);
                ScheduleNumber(panel, L("保留份数（0 为不限）","Retention (0 = unlimited)"), s.BackupRetentionCount, 0, 100000, v => s.BackupRetentionCount = v);
                ScheduleRules(panel, s.BackupSchedules, () => new(), (fields, b) =>
                {
                    ScheduleToggle(fields, enabled, b.Enabled, v => b.Enabled = v);
                    BuildPeriod(fields, b, rebuild);
                }, rebuild);
                break;
            case 2:
                ScheduleToggle(panel, L("定时广播","Scheduled broadcasts"), s.BroadcastEnabled, v => s.BroadcastEnabled = v);
                ScheduleRules(panel, s.BroadcastMessages, () => new(), (fields, b) =>
                {
                    ScheduleToggle(fields, enabled, b.Enabled, v => b.Enabled = v);
                    ScheduleText(fields, L("时间","Time"), b.Time, v => b.Time = v);
                    ScheduleText(fields, L("广播内容","Message"), b.Message, v => b.Message = v);
                }, rebuild);
                break;
            case 3:
                ScheduleToggle(panel, L("定时命令","Scheduled commands"), s.CommandEnabled, v => s.CommandEnabled = v);
                ScheduleRules(panel, s.ScheduledCommands, () => new(), (fields, c) =>
                {
                    var period = c.Schedule ??= new BackupSchedule { Time = c.Time };
                    ScheduleToggle(fields, enabled, c.Enabled && period.Enabled, v => period.Enabled = c.Enabled = v);
                    ScheduleText(fields, L("服务器命令","Server command"), c.Command, v => c.Command = v);
                    BuildPeriod(fields, period, rebuild);
                }, rebuild);
                break;
            case 4:
                ScheduleToggle(panel, L("定时导出","Scheduled export"), s.ExportLogEnabled, v => s.ExportLogEnabled = v);
                ScheduleToggle(panel, L("计划关服前导出","Before scheduled stop"), s.ExportBeforeShutdown, v => s.ExportBeforeShutdown = v);
                ScheduleToggle(panel, L("包含聊天","Include chat"), s.ExportIncludeChat, v => s.ExportIncludeChat = v);
                ScheduleToggle(panel, L("包含服务器信息","Include server info"), s.ExportIncludeServerInfo, v => s.ExportIncludeServerInfo = v);
                ScheduleText(panel, L("导出时间（逗号分隔）","Export times (CSV)"), string.Join(", ", s.ExportTimes),
                    v => s.ExportTimes = v.Split([',','，'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList());
                break;
            case 5:
                ScheduleToggle(panel, L("开服前清理缓存","Clear cache before start"), s.ClearCacheBeforeStart, v => s.ClearCacheBeforeStart = v);
                break;
            case 6:
                ScheduleToggle(panel, L("执行生命周期脚本","Run lifecycle scripts"), s.AutomationScriptsEnabled, v => s.AutomationScriptsEnabled = v);
                ScheduleRules(panel, s.AutomationScripts, () => new(), (fields, script) =>
                {
                    ScheduleToggle(fields, enabled, script.Enabled, v => script.Enabled = v);
                    ScheduleChoice(fields, L("触发时机","Trigger"), script.Trigger,
                        [L("开服前","Before start"),L("开服后","After start"),L("关服前","Before stop"),L("关服后","After stop")], v => script.Trigger = v);
                    var path = new TextBox { Text = script.ScriptPath };
                    path.TextChanged += (_, _) => script.ScriptPath = path.Text?.Trim() ?? "";
                    var browse = TableIconButton(LucideIconKind.FolderOpen, L("选择批处理脚本","Choose a batch script"));
                    browse.Click += async (_, _) => await RunAction(L("选择脚本", "Choose script"), async () =>
                    {
                        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                            FileTypeFilter = [new("Windows batch") { Patterns = ["*.cmd","*.bat"] }] });
                        if (files.FirstOrDefault()?.TryGetLocalPath() is { } selected) path.Text = selected;
                    }, showSuccessToast: false);
                    var input = new DockPanel();
                    DockPanel.SetDock(browse, Dock.Right);
                    input.Children.Add(browse);
                    input.Children.Add(path);
                    ScheduleField(fields, L("脚本路径","Script path"), input);
                }, rebuild);
                break;
        }
    }

    private void BuildPeriod(ConfigSection fields, BackupSchedule b, Action rebuild)
    {
        ScheduleChoice(fields, L("周期","Period"), b.Type,
            [L("每月","Monthly"),L("每周","Weekly"),L("每日","Daily"),L("每小时","Hourly"),
             L("每 N 天","Every N days"),L("每 N 小时","Every N hours"),L("每 N 分钟","Every N minutes")],
            v => { b.Type = v; rebuild(); });
        if (b.Type == BackupScheduleType.Hourly)
            ScheduleNumber(fields, L("分钟","Minute"), b.MinuteOfHour, 0, 59, v => b.MinuteOfHour = v);
        else ScheduleText(fields, L("时间","Time"), b.Time, v => b.Time = v);
        if (b.Type == BackupScheduleType.Weekly)
            ScheduleNumber(fields, L("星期 (1–7)","Weekday (1–7)"), b.DayOfWeek, 1, 7, v => b.DayOfWeek = v);
        if (b.Type == BackupScheduleType.Monthly)
            ScheduleNumber(fields, L("每月第几天","Day of month"), b.DayOfMonth, 1, 31, v => b.DayOfMonth = v);
        if (b.Type is BackupScheduleType.EveryNDays or BackupScheduleType.EveryNHours or BackupScheduleType.EveryNMinutes)
        {
            if (b.AnchorDate.Length == 0) b.AnchorDate = DateTime.Today.ToString("yyyy-MM-dd");
            ScheduleText(fields, L("起始日期","Anchor date"), b.AnchorDate, v => b.AnchorDate = v);
            ScheduleNumber(fields, L("间隔","Interval"), b.Interval, 1, 100000, v => b.Interval = v);
        }
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var show = TableIconButton(LucideIconKind.CalendarClock, L("预览执行时间", "Preview run times"));
        show.Click += (_, _) => preview.Text = string.Join("   ·   ", BackupScheduleCalculator.GetNextOccurrences(b, DateTime.Now, 3).Select(t => t.ToString("MM-dd HH:mm")));
        var content = new DockPanel();
        content.Children.Add(show);
        content.Children.Add(preview);
        ScheduleField(fields, L("执行时间预览", "Upcoming runs"), content);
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
            s.AutomationScripts.Any(a => !new[] { ".bat", ".cmd" }.Contains(Path.GetExtension(a.ScriptPath), StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException(L("请填写广播内容、命令或有效的批处理脚本路径。","Enter a broadcast message, command or valid batch script path."));
    }
}
