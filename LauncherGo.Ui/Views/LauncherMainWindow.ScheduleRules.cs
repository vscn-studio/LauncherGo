using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private void BuildScheduleSections(AutomationSettings s, Func<string, LucideIconKind, ScheduleSection> section,
        Action<ScheduleSection, bool> changed, Action dateChanged)
    {
        var enabled = L("启用", "Enabled");
        var time = L("时间", "Time");
        var period = L("周期", "Period");
        var execution = L("执行设置", "Run settings");
        var actions = L("操作", "Actions");

        var power = section(L("定时开关服", "Server power"), LucideIconKind.Power);
        ScheduleOption(power, ScheduleToggle(_localization["ScheduleRulesPowerWindows"], s.RestartSchedulerEnabled, v => s.RestartSchedulerEnabled = v));
        var idleMinutes = ScheduleNumber(_localization["ScheduleRulesIdleMinutes"], s.IdleShutdownMinutes, 1, 100000, v => s.IdleShutdownMinutes = v);
        idleMinutes.Width = 98;
        idleMinutes.IsEnabled = s.IdleShutdownEnabled;
        ScheduleOption(power, ScheduleToggle(_localization["ScheduleRulesIdleShutdown"], s.IdleShutdownEnabled,
            v => idleMinutes.IsEnabled = s.IdleShutdownEnabled = v));
        ScheduleOption(power, idleMinutes);
        ScheduleRules(power, s.ActionWindows, () => new(),
            [(enabled, 56), (L("模式", "Mode"), 102), (L("开始条件", "Start condition"), 100),
             (L("结束条件", "End condition"), 100), (L("开始时间", "Start time"), 76), (L("结束时间", "End time"), 76),
             (L("动作", "Action"), 78), (actions, 58)], 2, (w, _, fit) => PowerRule(w, fit, dateChanged), changed);

        var backups = section(L("备份", "Backups"), LucideIconKind.Archive);
        backups.Enabled = ScheduleToggle(L("定时备份", "Scheduled backups"), s.BackupEnabled, v => s.BackupEnabled = v);
        ScheduleOption(backups, ScheduleToggle(L("计划关服前备份", "Before scheduled stop"), s.BackupBeforeShutdown, v => s.BackupBeforeShutdown = v));
        var retention = ScheduleNumber(L("保留份数", "Retention"), s.BackupRetentionCount, 0, 100000, v => s.BackupRetentionCount = v);
        retention.Width = 98;
        ButtonToolTips.SetCustomTip(retention, L("0 表示不限制保留份数", "0 keeps all backups"));
        ScheduleOption(backups, retention);
        ScheduleRules(backups, s.BackupSchedules, () => new(), [(enabled, 58), (period, 120), (execution, 112), (actions, 82)], 2,
            (b, _, fit) => [ScheduleToggle(enabled, b.Enabled, v => b.Enabled = v), .. PeriodCells(b, fit, dateChanged)], changed, PeriodPreview);

        var broadcasts = section(L("广播", "Broadcasts"), LucideIconKind.Megaphone);
        broadcasts.Enabled = ScheduleToggle(L("定时广播", "Scheduled broadcasts"), s.BroadcastEnabled, v => s.BroadcastEnabled = v);
        ScheduleRules(broadcasts, s.BroadcastMessages, () => new(), [(enabled, 58), (time, 86), (L("广播内容", "Message"), 150), (actions, 58)], 2,
            (b, _, _) => [ScheduleToggle(enabled, b.Enabled, v => b.Enabled = v), ScheduleTime(time, b.Time, v => b.Time = v),
                ScheduleText(L("广播内容", "Message"), b.Message, v => b.Message = v)], changed);

        var commands = section(L("命令", "Commands"), LucideIconKind.Terminal);
        commands.Enabled = ScheduleToggle(L("定时命令", "Scheduled commands"), s.CommandEnabled, v => s.CommandEnabled = v);
        ScheduleRules(commands, s.ScheduledCommands, () => new(), [(enabled, 58), (period, 120), (execution, 112),
            (L("命令", "Command"), 144), (actions, 82)], 3, (c, _, fit) =>
        {
            var b = c.Schedule ??= new BackupSchedule { Time = c.Time, Enabled = c.Enabled };
            return [ScheduleToggle(enabled, c.Enabled && b.Enabled, v => b.Enabled = c.Enabled = v), .. PeriodCells(b, fit, dateChanged),
                ScheduleText(L("服务器命令", "Server command"), c.Command, v => c.Command = v)];
        }, changed, c => PeriodPreview(c.Schedule!));

        var exports = section(L("日志导出", "Log exports"), LucideIconKind.ScrollText);
        exports.Enabled = ScheduleToggle(L("定时导出", "Scheduled export"), s.ExportLogEnabled, v => s.ExportLogEnabled = v);
        ScheduleOption(exports, ScheduleToggle(L("计划关服前导出", "Before scheduled stop"), s.ExportBeforeShutdown, v => s.ExportBeforeShutdown = v));
        ScheduleOption(exports, ScheduleToggle(L("包含聊天", "Include chat"), s.ExportIncludeChat, v => s.ExportIncludeChat = v));
        ScheduleOption(exports, ScheduleToggle(L("包含服务器信息", "Include server info"), s.ExportIncludeServerInfo, v => s.ExportIncludeServerInfo = v));
        var exportTime = L("导出时间", "Export time");
        ScheduleRules(exports, s.ExportTimes, () => "12:00", [(period, 94), (exportTime, 98), (actions, 58)], 1,
            (value, index, _) => [LabeledText(L("每日", "Daily")), ScheduleTime(exportTime, value, v => s.ExportTimes[index] = v)], changed);

        var cache = section(L("启动缓存", "Startup cache"), LucideIconKind.Database);
        ScheduleOption(cache, ScheduleToggle(L("开服前清理缓存", "Clear cache before start"), s.ClearCacheBeforeStart, v => s.ClearCacheBeforeStart = v));

        var scripts = section(L("生命周期脚本", "Lifecycle scripts"), LucideIconKind.FileCode);
        scripts.Enabled = ScheduleToggle(L("执行生命周期脚本", "Run lifecycle scripts"), s.AutomationScriptsEnabled, v => s.AutomationScriptsEnabled = v);
        var trigger = L("触发时机", "Trigger");
        var path = L("脚本路径", "Script path");
        ScheduleRules(scripts, s.AutomationScripts, () => new(), [(enabled, 58), (trigger, 128), (path, 160), (actions, 58)], 2,
            (script, _, _) => [ScheduleToggle(enabled, script.Enabled, v => script.Enabled = v),
                ScheduleChoice(trigger, (int)script.Trigger, [L("开服前", "Before start"), L("开服后", "After start"),
                    L("关服前", "Before stop"), L("关服后", "After stop")], v => script.Trigger = (AutomationScriptTrigger)v),
                ScriptPathCell(script)], changed);
    }

    private Control[] PowerRule(AutomationActionWindow w, Action fit, Action dateChanged)
    {
        var start = new ContentControl { Classes = { "tableEditor" }, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var end = new ContentControl { Classes = { "tableEditor" }, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void SetConditions()
        {
            bool weekly = w.ScheduleMode == AutomationScheduleMode.Weekly;
            start.Content = weekly ? Weekday(L("开始星期", "First weekday"), w.StartDayOfWeek, v => w.StartDayOfWeek = v)
                : ScheduleDate(L("开始日期", "Start date"), w.StartDate, v => w.StartDate = v, dateChanged);
            end.Content = weekly ? Weekday(L("结束星期", "Last weekday"), w.EndDayOfWeek, v => w.EndDayOfWeek = v)
                : ScheduleDate(L("结束日期", "End date"), w.EndDate, v => w.EndDate = v, dateChanged);
            start.MinWidth = end.MinWidth = weekly ? 92 : 136;
        }
        SetConditions();
        return [ScheduleToggle(L("启用", "Enabled"), w.Enabled, v => w.Enabled = v),
            ScheduleChoice(L("模式", "Mode"), (int)w.ScheduleMode, [L("每周", "Weekly"), L("日期范围", "Date range")],
                v => { w.ScheduleMode = (AutomationScheduleMode)v; SetConditions(); fit(); }), start, end,
            ScheduleTime(L("开始时间", "Start time"), w.StartTime, v => w.StartTime = v),
            ScheduleTime(L("结束时间", "End time"), w.EndTime, v => w.EndTime = v),
            ScheduleChoice(L("动作", "Action"), (int)w.Action, [L("开服", "Start"), L("关服", "Stop")], v => w.Action = (AutomationActionType)v)];
    }

    private Control[] PeriodCells(BackupSchedule b, Action fit, Action dateChanged)
    {
        var settings = Actions();
        settings.Classes.Add("tableEditor");
        settings.Spacing = 6;
        void SetInputs()
        {
            settings.Children.Clear();
            void Field(Control input, double width, string? caption = null)
            {
                if (caption != null) settings.Children.Add(LabeledText(caption));
                input.Width = width;
                settings.Children.Add(input);
            }
            switch (b.Type)
            {
                case BackupScheduleType.Hourly:
                    Field(ScheduleNumber(L("分钟", "Minute"), b.MinuteOfHour, 0, 59, v => b.MinuteOfHour = v), 80, L("分钟", "Minute"));
                    break;
                case BackupScheduleType.Weekly:
                    Field(Weekday(L("星期", "Weekday"), b.DayOfWeek, v => b.DayOfWeek = v), 108);
                    break;
                case BackupScheduleType.Monthly:
                    Field(ScheduleNumber(L("每月第几天", "Day of month"), b.DayOfMonth, 1, 31, v => b.DayOfMonth = v), 80, L("日期", "Day"));
                    break;
                case BackupScheduleType.EveryNDays:
                case BackupScheduleType.EveryNHours:
                case BackupScheduleType.EveryNMinutes:
                    if (string.IsNullOrEmpty(b.AnchorDate)) b.AnchorDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    Field(ScheduleNumber(L("间隔", "Interval"), b.Interval, 1, 100000, v => b.Interval = v), 94, L("间隔", "Every"));
                    Field(ScheduleDate(L("起始日期", "Anchor date"), b.AnchorDate, v => b.AnchorDate = v, dateChanged), 136, L("起始", "From"));
                    break;
            }
            if (b.Type != BackupScheduleType.Hourly) Field(ScheduleTime(L("时间", "Time"), b.Time, v => b.Time = v), 72);
            settings.MinWidth = 0;
            settings.Measure(Size.Infinity);
            settings.MinWidth = Math.Ceiling(settings.DesiredSize.Width);
        }
        SetInputs();
        return [ScheduleChoice(L("周期", "Period"), (int)b.Type, [L("每月", "Monthly"), L("每周", "Weekly"), L("每日", "Daily"), L("每小时", "Hourly"),
            L("每 N 天", "Every N days"), L("每 N 小时", "Every N hours"), L("每 N 分钟", "Every N minutes")],
            v => { b.Type = (BackupScheduleType)v; SetInputs(); fit(); }), settings];
    }

    private Button PeriodPreview(BackupSchedule period)
    {
        var preview = TableIconButton(LucideIconKind.CalendarClock, L("预览执行时间", "Preview run times"));
        var list = new StackPanel { Spacing = 4 };
        var flyout = new Flyout { Content = list };
        flyout.Opening += (_, _) =>
        {
            list.Children.Clear();
            foreach (var time in BackupScheduleCalculator.GetNextOccurrences(period, DateTime.Now, 3))
                list.Children.Add(LabeledText(time.ToString("yyyy-MM-dd HH:mm")));
        };
        preview.Flyout = flyout;
        return preview;
    }

    private DockPanel ScriptPathCell(AutomationScript script)
    {
        var path = ScheduleText(L("脚本路径", "Script path"), script.ScriptPath, v => script.ScriptPath = v);
        var browse = TableIconButton(LucideIconKind.FolderOpen, L("选择脚本", "Choose a script"));
        browse.Click += async (_, _) => await RunAction(L("选择脚本", "Choose script"), async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                FileTypeFilter = [OperatingSystem.IsWindows() ? new("Windows batch") { Patterns = ["*.cmd", "*.bat"] } : new("Bash") { Patterns = ["*.sh"] }] });
            if (files.FirstOrDefault()?.TryGetLocalPath() is { } selected) path.Text = selected;
        });
        var cell = new DockPanel();
        DockPanel.SetDock(browse, Dock.Right);
        cell.Children.Add(browse);
        cell.Children.Add(path);
        return cell;
    }

    private static TextBlock LabeledText(string text) => new() { Text = text, VerticalAlignment = VerticalAlignment.Center };

    private static void ScheduleOption(ScheduleSection section, Control input)
    {
        var label = AutomationProperties.GetName(input)!;
        var field = Actions(LabeledText(label), input);
        field.Spacing = 6;
        AutomationProperties.SetName(field, label);
        section.Options.Children.Add(field);
    }

    private static ToggleSwitch ScheduleToggle(string label, bool value, Action<bool> change)
    {
        var input = DetailSwitch(value, label);
        input.IsCheckedChanged += (_, _) => change(input.IsChecked == true);
        return input;
    }

    private static TextBox ScheduleText(string label, string value, Action<string> change)
    {
        var input = new TextBox { Text = value, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(input, label);
        input.TextChanging += (_, _) => change(input.Text?.Trim() ?? "");
        return input;
    }

    private static TextBox ScheduleTime(string label, string value, Action<string> change)
    {
        var input = ScheduleText(label, value, change);
        input.PlaceholderText = "HH:mm";
        input.MinWidth = 72;
        return input;
    }

    private static NumericUpDown ScheduleNumber(string label, int value, int min, int max, Action<int> change)
    {
        var input = new NumericUpDown { Minimum = min, Maximum = max, Increment = 1, FormatString = "0", Value = value };
        AutomationProperties.SetName(input, label);
        input.ValueChanged += (_, _) => { if (input.Value is { } n) change((int)n); };
        return input;
    }

    private static ComboBox ScheduleChoice(string label, int index, string[] choices, Action<int> change)
    {
        var input = new ComboBox { ItemsSource = choices, SelectedIndex = index, HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center, MinWidth = 0 };
        AutomationProperties.SetName(input, label);
        input.SelectionChanged += (_, _) => { if (input.SelectedIndex >= 0) change(input.SelectedIndex); };
        return input;
    }

    private ComboBox Weekday(string label, int day, Action<int> change) => ScheduleChoice(label, day - 1,
        [L("星期一", "Monday"), L("星期二", "Tuesday"), L("星期三", "Wednesday"), L("星期四", "Thursday"),
         L("星期五", "Friday"), L("星期六", "Saturday"), L("星期日", "Sunday")], i => change(i + 1));

    private static CalendarDatePicker ScheduleDate(string label, string value, Action<string> change, Action dateChanged)
    {
        var input = new CalendarDatePicker { SelectedDateFormat = CalendarDatePickerFormat.Custom, CustomDateFormatString = "yyyy-MM-dd",
            MinWidth = 130, PlaceholderText = "yyyy-MM-dd", SelectedDate = DateTime.TryParse(value, out var date) ? date : null };
        AutomationProperties.SetName(input, label);
        input.SelectedDateChanged += (_, _) =>
        {
            change(input.SelectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "");
            dateChanged();
        };
        return input;
    }
}
