using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class ServerReportView : UserControl
{
    private readonly InstanceProfile _instance;
    private readonly IServerReportService _service;
    private readonly Func<string, string, string> _translate;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ComboBox _reports = new() { MinWidth = 160, MaxWidth = 270, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly NumericUpDown _duration = new() { Value = 10, Minimum = 1, Maximum = 300, Increment = 1, FormatString = "0", Width = 82 };
    private readonly TextBlock _feedback = new() { TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly ContentControl _body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly SelectableTextBlock _footer = new() { FontSize = 11, Opacity = 0.7, TextWrapping = TextWrapping.Wrap };
    private readonly TabControl _navigation;
    private readonly WrapPanel _toolbar = new() { ItemSpacing = 8, LineSpacing = 8 };
    private CancellationTokenSource? _reading;
    private ServerPerformanceReport? _report;
    private string? _currentPath;
    private bool _updatingReports;
    private bool _capturing;
    private bool _closed;

    private string L(string chinese, string english) => _translate(chinese, english);
    private static string Number(double? number, string unit = "") => number is { } value && double.IsFinite(value)
        ? value.ToString("0.##", CultureInfo.CurrentCulture) + (unit.Length > 0 ? " " + unit : "") : "—";
    private static string Percent(long part, long total) => total > 0 ? (part * 100d / total).ToString("0.##") + "%" : "—";
    private static string LocalTime(long time) => DateTimeOffset.FromUnixTimeMilliseconds(time).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

    public ServerReportView() : this(new InstanceProfile(), ServiceLocator.GetRequiredService<IServerReportService>(),
        ExtensionLayout.L) { }

    public ServerReportView(InstanceProfile instance, IServerReportService service, bool chinese)
        : this(instance, service, (zh, en) => chinese ? zh : en) { }

    internal ServerReportView(InstanceProfile instance, IServerReportService service, Func<string, string, string> translate)
    {
        _instance = instance;
        _service = service;
        _translate = translate;
        AvaloniaXamlLoader.Load(this);
        _reports.PlaceholderText = L("选择历史报告", "Select a saved report");
        AutomationProperties.SetName(_reports, L("采集报告", "Collected reports"));
        AutomationProperties.SetName(_duration, L("性能采样时长（秒）", "Profiler duration (seconds)"));
        _toolbar.Children.Add(_reports);
        _toolbar.Children.Add(IconButton(LucideIconKind.RefreshCw, L("刷新报告列表", "Refresh report list"), RefreshReportsAsync));
        _toolbar.Children.Add(ActionButton(L("采集健康报告", "Collect health report"), () => CaptureAsync(null)));
        var sampler = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
            Children = { _duration, new TextBlock { Text = L("秒", "s"), VerticalAlignment = VerticalAlignment.Center },
                ActionButton(L("性能采样", "Run profiler"), () => CaptureAsync((int)(_duration.Value ?? 10))) } };
        _toolbar.Children.Add(sampler);
        _toolbar.Children.Add(IconButton(LucideIconKind.Import, L("打开报告文件", "Open report file"), ImportAsync));
        _navigation = ExtensionLayout.IconTabs(
            (L("性能总览", "Overview"), "Gauge", new Border()),
            (L("Tick 健康状况", "Tick health"), "HeartPulse", new Border()),
            (L("性能时间线", "Timeline"), "ChartNoAxesCombined", new Border()),
            (L("异常时刻", "Worst moments"), "AlarmClock", new Border()),
            (L("性能分析器", "Profiler"), "Workflow", new Border()),
            (L("模组分析", "Mods"), "Puzzle", new Border()));
        _navigation.SelectionChanged += (_, e) => { if (e.Source == _navigation) ShowSection(); };
        _reports.SelectionChanged += async (_, _) =>
        {
            if (!_updatingReports && _reports.SelectedItem is ComboBoxItem { Tag: ServerReportFile file }) await LoadAsync(file.Path);
        };
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto"), RowSpacing = 8 };
        layout.Children.Add(_toolbar);
        Grid.SetRow(_navigation, 1);
        layout.Children.Add(_navigation);
        Grid.SetRow(_feedback, 2);
        layout.Children.Add(_feedback);
        Grid.SetRow(_body, 3);
        layout.Children.Add(_body);
        var footer = new Border { Padding = new Thickness(0, 10, 0, 0), BorderThickness = new Thickness(0, 1, 0, 0), Child = _footer };
        footer.Bind(Border.BorderBrushProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("SemiColorBorder"));
        Grid.SetRow(footer, 4);
        layout.Children.Add(footer);
        Content = layout;
        ShowSection();
        AttachedToVisualTree += async (_, _) => await RefreshReportsAsync();
        DetachedFromVisualTree += (_, _) => Close();
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _reading?.Cancel();
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private Button ActionButton(string label, Func<Task> action)
    {
        var button = new Button { Content = label, Height = 32, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(button, label);
        button.Click += async (_, _) => await action();
        return button;
    }

    private Button IconButton(LucideIconKind icon, string label, Func<Task> action)
    {
        var button = ActionButton(label, action);
        button.Content = new LucideIcon { Kind = icon, Size = 16 };
        button.Bind(ThemeProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("RoundStatusIconButton"));
        ToolTip.SetTip(button, label);
        return button;
    }

    private void Feedback(string? text)
    {
        _feedback.Text = text;
        _feedback.IsVisible = !string.IsNullOrEmpty(text);
    }

    private async Task RefreshReportsAsync()
    {
        try
        {
            var files = await Task.Run(() => _service.ListReports(_instance), _lifetime.Token);
            if (_closed) return;
            var selected = files.FirstOrDefault(file => file.Path.Equals(_currentPath, StringComparison.OrdinalIgnoreCase)) ?? files.FirstOrDefault();
            UpdateReportChoices(files, selected?.Path);
            if (selected != null) await LoadAsync(selected.Path);
            else Feedback(L("暂无采集报告。服务器运行后可采集，也可以打开已有的 JSON 或 GZip 报告。",
                "No reports collected. Collect from a running server or open an existing JSON or GZip report."));
        }
        catch (OperationCanceledException) when (_closed) { }
        catch (Exception ex) { if (!_closed) Feedback(ex.Message); }
    }

    private void UpdateReportChoices(IReadOnlyList<ServerReportFile> files, string? selected)
    {
        _updatingReports = true;
        try
        {
            var items = files.Select(file => new ComboBoxItem
            {
                Content = file.UpdatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), Tag = file
            }).ToList();
            _reports.ItemsSource = items;
            _reports.SelectedItem = items.FirstOrDefault(item => ((ServerReportFile)item.Tag!).Path.Equals(selected, StringComparison.OrdinalIgnoreCase));
            ToolTip.SetTip(_reports, selected);
        }
        finally { _updatingReports = false; }
    }

    internal async Task LoadAsync(string path)
    {
        _reading?.Cancel();
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _reading = reading;
        Feedback(L("正在读取报告…", "Reading report…"));
        try
        {
            var report = await _service.ReadAsync(path, reading.Token);
            if (reading.IsCancellationRequested || _closed) return;
            _report = report;
            _currentPath = path;
            _focusTime = null;
            var available = report.Series.Tiers.Where(tier => tier.Times.Length > 0).OrderBy(tier => tier.SpanSeconds).FirstOrDefault();
            _spanSeconds = available?.SpanSeconds ?? 1;
            Feedback(null);
            _footer.Text = $"Server Bridge {report.BridgeVersion}  ·  Vintage Story {report.Server.GameVersion}  ·  " +
                (report.Profile == null ? L("健康报告", "Health report") : L("性能采样", "Profiler capture")) +
                $"  ·  {report.GeneratedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz}  ·  Schema {report.Schema}";
            ToolTip.SetTip(_footer, path);
            ShowSection();
        }
        catch (OperationCanceledException) when (reading.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!_closed && !reading.IsCancellationRequested)
            {
                _updatingReports = true;
                try
                {
                    _reports.SelectedItem = _reports.Items.OfType<ComboBoxItem>().FirstOrDefault(item =>
                        item.Tag is ServerReportFile file && file.Path.Equals(_currentPath, StringComparison.OrdinalIgnoreCase));
                }
                finally { _updatingReports = false; }
                Feedback(L("读取报告失败 · ", "Could not read report · ") + ex.Message);
            }
        }
        finally { if (_reading == reading) _reading = null; }
    }

    private async Task CaptureAsync(int? seconds)
    {
        if (_capturing || _closed) return;
        _capturing = true;
        _toolbar.IsEnabled = false;
        Feedback(seconds.HasValue ? string.Format(L("正在采样 {0} 秒，等待服务端生成报告…", "Sampling for {0} seconds. Waiting for the server report…"), seconds) :
            L("正在采集健康报告…", "Collecting health report…"));
        try
        {
            var file = await _service.CaptureAsync(_instance, seconds, _lifetime.Token);
            if (_closed) return;
            var files = await Task.Run(() => _service.ListReports(_instance), _lifetime.Token);
            UpdateReportChoices(files, file.Path);
            await LoadAsync(file.Path);
            if (seconds.HasValue) _navigation.SelectedIndex = 4;
        }
        catch (OperationCanceledException) when (_closed) { }
        catch (Exception ex) { if (!_closed) Feedback(L("采集失败 · ", "Collection failed · ") + ex.Message); }
        finally { _capturing = false; if (!_closed) _toolbar.IsEnabled = true; }
    }

    private async Task ImportAsync()
    {
        try
        {
            if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage) return;
            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = L("打开服务器报告", "Open server report"), AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("LithosProbe") { Patterns = ["*.json", "*.json.gz", "*.gz"] }]
            });
            using var file = files.FirstOrDefault();
            if (!_closed && file?.TryGetLocalPath() is { } path)
            {
                UpdateReportChoices([], null);
                await LoadAsync(path);
            }
        }
        catch (Exception ex) { if (!_closed) Feedback(ex.Message); }
    }

    private void ShowSection()
    {
        _charts.Clear();
        if (_report == null)
        {
            _body.Content = new TextBlock { Text = L("暂无服务器报告", "No server report"), Opacity = 0.6,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            return;
        }
        _body.Content = _navigation.SelectedIndex switch
        {
            1 => BuildTickHealth(_report),
            2 => BuildTimeline(_report),
            3 => BuildWorstMoments(_report),
            4 => BuildProfiler(_report),
            5 => BuildMods(_report),
            _ => BuildOverview(_report)
        };
    }

    private static TextBlock Heading(string title) => new() { Text = title, Classes = { "reportHeading" } };
    private static TextBlock Caption(string text) => new() { Text = text, Opacity = 0.7, TextWrapping = TextWrapping.Wrap };
    private static Border Card(Control content) => new() { Classes = { "reportCard" }, Child = content };
    private static ScrollViewer Scroll(Control content) => new()
    {
        Content = content, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 8, 8)
    };

    private static WrapPanel Cards(IEnumerable<(string Label, string Value)> fields, double minimumWidth = 160)
    {
        var panel = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        foreach (var (label, value) in fields)
            panel.Children.Add(Card(new StackPanel { Spacing = 5, Children =
            {
                Caption(label), new SelectableTextBlock { Text = value, FontSize = 17, TextWrapping = TextWrapping.Wrap }
            } }));
        panel.SizeChanged += (_, e) =>
        {
            var columns = Math.Max(1, (int)((e.NewSize.Width + 8) / (minimumWidth + 8)));
            panel.ItemWidth = Math.Max(1, (e.NewSize.Width - (columns - 1) * 8) / columns);
        };
        return panel;
    }

    private Control BuildOverview(ServerPerformanceReport report)
    {
        var server = report.Server;
        var environment = Cards(new (string, string)[]
        {
            (L("Profiler 版本", "Profiler version"), server.LithosVersion),
            (L("游戏版本", "Game version"), server.GameVersion), (".NET Runtime", server.Runtime),
            (L("操作系统", "Operating system"), server.Os),
            (L("CPU 架构 / 逻辑核心", "CPU architecture / logical cores"), $"{server.Architecture} / {server.ProcessorCount?.ToString() ?? "—"}"),
            (L("GC 模式", "GC mode"), server.ServerGc is { } gc ? gc ? "Server GC" : "Workstation GC" : "—"),
            (L("服务器运行时间", "Server uptime"), server.UptimeSeconds is >= 0 and < 922337203684 && server.UptimeSeconds is { } uptime
                ? TimeSpan.FromSeconds(uptime).ToString(@"d\.hh\:mm\:ss") : "—"),
            (L("Tick 数量", "Total ticks"), server.TotalTicks?.ToString("N0") ?? "—"),
            (L("Tick 间隔", "Tick interval"), Number(server.TickTimeMs, "ms")),
            (L("最大在线玩家数", "Maximum players"), server.MaxClients?.ToString() ?? "—"), (L("数据 Schema", "Data schema"), report.Schema.ToString())
        }, 190);
        var metrics = Cards(new (string, string)[]
        {
            ("TPS", Number(report.Latest("tps"))), ("Tick p95", Number(report.Latest("msptP95"), "ms")),
            (L("CPU 使用率", "Process CPU"), Number(report.Latest("cpuPercent"), "%")),
            (L("托管堆内存", "Managed heap"), Number(report.Latest("managedHeapMb"), "MiB")),
            (L("工作集内存", "Working set"), Number(report.Latest("workingSetMb"), "MiB")),
            (L("内存分配速率", "Allocation rate"), Number(report.Latest("allocationMbPerSecond"), "MiB/s")),
            (L("GC 暂停占比", "GC pause"), Number(report.Latest("gcPausePercent"), "%")),
            (L("已加载区块", "Loaded chunks"), Number(report.Latest("loadedChunks"))),
            (L("实体数量", "Loaded entities"), Number(report.Latest("loadedEntities"))),
            (L("在线玩家", "Players online"), Number(report.Latest("players")))
        });
        return Scroll(new StackPanel { Spacing = 12, Children =
        {
            Heading(L("采集环境", "Collection environment")), environment,
            Heading(L("性能总览", "Overview")), metrics,
            Heading(L("异常与性能诊断", "What stands out")), BuildDiagnostics(report)
        } });
    }

    private Control BuildTickHealth(ServerPerformanceReport report)
    {
        var rows = report.Windows.Select(window => new
        {
            Window = window.Name, Covered = Number(window.CoveredSeconds, "s"), Ticks = window.Ticks,
            window.Tps, window.MeanMs, window.MedianMs, window.P95Ms, window.P99Ms, window.MaxMs
        }).ToArray();
        return Scroll(new StackPanel { Spacing = 12, Children =
        {
            Caption(L("5 秒、1 分钟、5 分钟和 15 分钟的实际 Tick 统计。覆盖时长显示当前窗口已采集的数据范围。",
                "Tick statistics over 5-second, 1-minute, 5-minute and 15-minute windows. Coverage shows the recorded duration.")),
            Table(rows, Math.Max(120, rows.Length * 36 + 54), (L("窗口", "Window"), "Window", 92), (L("覆盖时长", "Coverage"), "Covered", 110),
                (L("Tick 数量", "Ticks"), "Ticks", 100), ("TPS", "Tps", 90), ("Mean (ms)", "MeanMs", 105),
                ("Median (ms)", "MedianMs", 110), ("P95 (ms)", "P95Ms", 100), ("P99 (ms)", "P99Ms", 100), ("Max (ms)", "MaxMs", 100))
        } });
    }

    private static DataGrid Table(System.Collections.IEnumerable rows, double height, params (string Label, string Path, double Width)[] columns)
    {
        var table = new DataGrid
        {
            ItemsSource = rows, IsReadOnly = true, AutoGenerateColumns = false, CanUserResizeColumns = true,
            CanUserReorderColumns = false, CanUserSortColumns = true, HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, RowHeight = 36, ColumnHeaderHeight = 34,
            Height = height, MinHeight = 120
        };
        foreach (var (label, path, width) in columns)
            table.Columns.Add(new DataGridTextColumn
            {
                Header = label, Binding = new Binding(path) { StringFormat = "{0:0.##}" },
                Width = path == columns[0].Path && path is "Name" or "Function"
                    ? new DataGridLength(1, DataGridLengthUnitType.Star) : DataGridLength.SizeToHeader,
                MinWidth = width
            });
        return table;
    }
}
