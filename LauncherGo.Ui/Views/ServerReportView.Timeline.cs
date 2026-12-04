using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class ServerReportView
{
    private readonly List<MetricTimelineChart> _charts = [];
    private int _spanSeconds = 1;
    private int _rangeSeconds;
    private long? _focusTime;
    private bool _logScale;
    private bool _tableView;

    private ReportMetric[] Metrics =>
    [
        Metric("tps", "TPS", "TPS", "", "#709BEA"),
        Metric("msptMean", "Mean", "Mean", "ms", "#709BEA"),
        Metric("msptP95", "P95", "P95", "ms", "#DEA254"),
        Metric("msptMax", "Max", "Max", "ms", "#D57088"),
        Metric("cpuPercent", "进程 CPU", "Process CPU", "%", "#A893E0"),
        Metric("managedHeapMb", "托管堆", "Managed heap", "MiB", "#709BEA"),
        Metric("workingSetMb", "工作集", "Working set", "MiB", "#6BB7A4"),
        Metric("allocationMbPerSecond", "内存分配", "Allocation", "MiB/s", "#DEA254"),
        Metric("gcPausePercent", "GC 暂停", "GC pause", "%", "#D57088"),
        Metric("gen0PerSecond", "Gen 0", "Gen 0", "/s", "#709BEA"),
        Metric("gen1PerSecond", "Gen 1", "Gen 1", "/s", "#DEA254"),
        Metric("gen2PerSecond", "Gen 2", "Gen 2", "/s", "#D57088"),
        Metric("players", "在线玩家", "Players", "", "#6BB7A4"),
        Metric("loadedChunks", "已加载区块", "Loaded chunks", "", "#709BEA"),
        Metric("loadedEntities", "实体", "Loaded entities", "", "#A893E0"),
        Metric("networkKbPerSecond", "网络流量", "Network", "KiB/s", "#6BB7A4"),
        Metric("packetsPerSecond", "数据包", "Packets", "/s", "#709BEA")
    ];

    private ReportMetric Metric(string key, string chinese, string english, string unit, string color) =>
        new(key, L(chinese, english), unit, Color.Parse(color));

    private ComboBox ResolutionChoice(ServerPerformanceReport report)
    {
        var items = new[] { (1, L("1 秒", "1 second")), (10, L("10 秒", "10 seconds")), (60, L("1 分钟", "1 minute")) }
            .Select(option => new ComboBoxItem { Content = option.Item2, Tag = option.Item1,
                IsEnabled = report.Series.Tiers.Any(tier => tier.SpanSeconds == option.Item1 && tier.Times.Length > 0) }).ToArray();
        var box = new ComboBox { ItemsSource = items, SelectedItem = items.FirstOrDefault(item => Equals(item.Tag, _spanSeconds)), MinWidth = 120 };
        AutomationProperties.SetName(box, L("时间精度", "Time resolution"));
        return box;
    }

    private Control BuildTimeline(ServerPerformanceReport report)
    {
        var metrics = Metrics;
        var resolution = ResolutionChoice(report);
        var ranges = new[] { (0, L("全部时间", "All time")), (300, L("最近 5 分钟", "Last 5 minutes")),
            (900, L("最近 15 分钟", "Last 15 minutes")), (3600, L("最近 1 小时", "Last hour")) };
        var rangeItems = ranges.Select(option => new ComboBoxItem { Content = option.Item2, Tag = option.Item1 }).ToList();
        if (_focusTime.HasValue) rangeItems.Add(new ComboBoxItem { Content = L("异常时刻前后 1 分钟", "1 minute around selected moment"), Tag = -1 });
        var range = new ComboBox { ItemsSource = rangeItems, SelectedItem = rangeItems.FirstOrDefault(item => Equals(item.Tag, _focusTime.HasValue ? -1 : _rangeSeconds)), MinWidth = 150 };
        AutomationProperties.SetName(range, L("时间范围", "Time range"));
        var log = new CheckBox { Content = L("对数坐标", "Log scale"), IsChecked = _logScale };
        ToolTip.SetTip(log, L("正数使用以 10 为底的对数坐标", "Positive values use a base-10 logarithmic scale"));
        var asTable = new CheckBox { Content = L("表格视图", "Table view"), IsChecked = _tableView };
        var controls = new WrapPanel { ItemSpacing = 12, LineSpacing = 8, Children = { resolution, range, log, asTable } };
        var caption = Caption("");
        var hovered = Caption("");
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*"), RowSpacing = 8 };
        grid.Children.Add(controls);
        Grid.SetRow(caption, 1);
        grid.Children.Add(caption);
        Grid.SetRow(hovered, 2);
        grid.Children.Add(hovered);
        Grid.SetRow(host, 3);
        grid.Children.Add(host);

        void Draw()
        {
            _charts.Clear();
            var tier = report.Series.Tiers.FirstOrDefault(t => t.SpanSeconds == _spanSeconds && t.Times.Length > 0);
            if (tier == null)
            {
                host.Content = Caption(L("该精度暂无时间线数据。", "No timeline data at this resolution."));
                return;
            }
            long start = tier.Times[0], end = tier.Times[^1];
            if (_focusTime is { } focus)
            {
                start = Math.Max(start, focus - 60000);
                end = Math.Min(end, focus + 60000);
            }
            else if (_rangeSeconds > 0) start = Math.Max(start, end - _rangeSeconds * 1000L);
            caption.Text = $"{LocalTime(start)} — {LocalTime(end)}  ·  " + string.Format(L("每点 {0} 秒，粗粒度为窗口平均值", "{0} seconds per point. Coarser tiers contain window averages."), _spanSeconds);
            hovered.Text = L("悬停查看同步指标，点击图表放大。", "Hover to inspect synchronized metrics. Click a chart to enlarge.");
            if (_tableView)
            {
                var rows = Enumerable.Range(0, tier.Times.Length).Where(i => tier.Times[i] >= start && tier.Times[i] <= end)
                    .Select(i => new TimelineRow(LocalTime(tier.Times[i]), metrics.ToDictionary(metric => metric.Key, metric => tier.Value(metric.Key, i)))).ToArray();
                host.Content = Table(rows, double.NaN, [(L("时间", "Time"), "Time", 210), .. metrics.Select(metric =>
                    ($"{metric.Label}{(metric.Unit.Length > 0 ? " (" + metric.Unit + ")" : "")}", $"Values[{metric.Key}]", 125d))]);
                return;
            }
            var groups = new (string Label, string[] Keys)[]
            {
                (L("Tick Rate", "Tick rate"), ["tps"]),
                (L("Tick 耗时", "Time per tick"), ["msptMean", "msptP95", "msptMax"]),
                (L("进程 CPU", "Process CPU"), ["cpuPercent"]),
                (L("托管堆内存", "Managed heap"), ["managedHeapMb"]),
                (L("工作集内存", "Working set"), ["workingSetMb"]),
                (L("内存分配速率", "Allocation rate"), ["allocationMbPerSecond"]),
                (L("GC 暂停占比", "GC pause"), ["gcPausePercent"]),
                (L("GC 回收次数", "GC collections"), ["gen0PerSecond", "gen1PerSecond", "gen2PerSecond"]),
                (L("在线玩家", "Players online"), ["players"]),
                (L("已加载区块", "Loaded chunks"), ["loadedChunks"]),
                (L("已加载实体", "Loaded entities"), ["loadedEntities"]),
                (L("网络流量", "Network traffic"), ["networkKbPerSecond"]),
                (L("数据包速率", "Packets per second"), ["packetsPerSecond"])
            };
            void Hover(long? time)
            {
                foreach (var chart in _charts) chart.SetCursor(time ?? _focusTime);
                hovered.Text = time.HasValue ? LocalTime(time.Value) : L("悬停查看同步指标，点击图表放大。", "Hover to inspect synchronized metrics. Click a chart to enlarge.");
            }
            (string Label, string[] Keys)? expanded = null;
            void Charts()
            {
                _charts.Clear();
                var cards = new WrapPanel { ItemSpacing = 12, LineSpacing = 12 };
                foreach (var group in expanded.HasValue ? [expanded.Value] : groups)
                {
                    var chartMetrics = group.Keys.Select(key => metrics.First(metric => metric.Key == key)).ToArray();
                    var chart = new MetricTimelineChart(tier, chartMetrics, start, Math.Max(start + 1000, end), _logScale);
                    if (expanded.HasValue) chart.Height = 380;
                    chart.SetCursor(_focusTime);
                    chart.Hovered += Hover;
                    void Zoom()
                    {
                        expanded = expanded.HasValue ? null : group;
                        Charts();
                        _charts.FirstOrDefault(c => AutomationProperties.GetName(c) == AutomationProperties.GetName(chart))
                            ?.Focus(Avalonia.Input.NavigationMethod.Tab);
                    }
                    AutomationProperties.SetHelpText(chart, L("用左右方向键浏览采样点，按 Enter 放大或还原。", "Use the arrow keys to explore samples. Press Enter to enlarge or restore the chart."));
                    chart.ZoomRequested += Zoom;
                    _charts.Add(chart);
                    var title = new DockPanel();
                    var expand = IconButton(expanded.HasValue ? LucideIconKind.Minimize2 : LucideIconKind.Maximize2,
                        expanded.HasValue ? L("缩小图表", "Restore charts") : L("放大图表", "Enlarge chart"), () => { Zoom(); return Task.CompletedTask; });
                    DockPanel.SetDock(expand, Dock.Right);
                    title.Children.Add(expand);
                    title.Children.Add(new TextBlock { Text = group.Label, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
                    cards.Children.Add(Card(new StackPanel { Spacing = 4, Children = { title, chart } }));
                }
                cards.SizeChanged += (_, e) =>
                {
                    int columns = !expanded.HasValue && e.NewSize.Width >= 740 ? 2 : 1;
                    cards.ItemWidth = Math.Max(1, (e.NewSize.Width - (columns - 1) * 12) / columns);
                };
                host.Content = Scroll(cards);
            }
            Charts();
        }
        resolution.SelectionChanged += (_, _) =>
        {
            if (resolution.SelectedItem is ComboBoxItem { Tag: int seconds }) { _spanSeconds = seconds; Draw(); }
        };
        range.SelectionChanged += (_, _) =>
        {
            if (range.SelectedItem is not ComboBoxItem { Tag: int seconds }) return;
            if (seconds >= 0) { _focusTime = null; _rangeSeconds = seconds; }
            Draw();
        };
        log.IsCheckedChanged += (_, _) => { _logScale = log.IsChecked == true; Draw(); };
        asTable.IsCheckedChanged += (_, _) => { _tableView = asTable.IsChecked == true; Draw(); };
        Draw();
        return grid;
    }

    private sealed record TimelineRow(string Time, Dictionary<string, double?> Values);
    private sealed record WorstMoment(long Timestamp, string Time, double? Mean, double? P95, double? Max,
        double? Cpu, double? Allocation, double? Chunks, double? Entities, double? Network);

    private Control BuildWorstMoments(ServerPerformanceReport report)
    {
        var resolution = ResolutionChoice(report);
        var note = Caption(L("按最大 Tick 耗时排序。点击记录查看该时刻前后的性能时间线。", "Sorted by maximum tick time. Select a row to inspect the surrounding timeline."));
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        void Draw()
        {
            var tier = report.Series.Tiers.FirstOrDefault(t => t.SpanSeconds == _spanSeconds && t.Times.Length > 0);
            if (tier == null) { host.Content = Caption(L("暂无异常时刻数据。", "No recorded moments.")); return; }
            var rows = Enumerable.Range(0, tier.Times.Length).Where(i => tier.Value("msptMax", i).HasValue)
                .OrderByDescending(i => tier.Value("msptMax", i)).ThenByDescending(i => tier.Value("msptP95", i)).Take(50)
                .Select(i => new WorstMoment(tier.Times[i], LocalTime(tier.Times[i]), tier.Value("msptMean", i),
                    tier.Value("msptP95", i), tier.Value("msptMax", i), tier.Value("cpuPercent", i),
                    tier.Value("allocationMbPerSecond", i), tier.Value("loadedChunks", i), tier.Value("loadedEntities", i), tier.Value("networkKbPerSecond", i))).ToArray();
            var table = Table(rows, double.NaN, (L("发生时间", "Time"), "Time", 210), ("Mean (ms)", "Mean", 100),
                ("P95 (ms)", "P95", 100), ("Max (ms)", "Max", 100), ("CPU (%)", "Cpu", 95),
                (L("分配 (MiB/s)", "Allocation (MiB/s)"), "Allocation", 145), (L("区块", "Chunks"), "Chunks", 100),
                (L("实体", "Entities"), "Entities", 100), (L("网络 (KiB/s)", "Network (KiB/s)"), "Network", 130));
            table.SelectionChanged += (_, _) =>
            {
                if (table.SelectedItem is not WorstMoment moment) return;
                _focusTime = moment.Timestamp;
                _tableView = false;
                _navigation.SelectedIndex = 2;
            };
            host.Content = table;
        }
        resolution.SelectionChanged += (_, _) => { if (resolution.SelectedItem is ComboBoxItem { Tag: int seconds }) { _spanSeconds = seconds; Draw(); } };
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), RowSpacing = 12, Children = { resolution } };
        Grid.SetRow(note, 1);
        grid.Children.Add(note);
        Grid.SetRow(host, 2);
        grid.Children.Add(host);
        Draw();
        return grid;
    }
}
