using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

internal sealed class InstanceMetricsView : UserControl
{
    internal OverviewMetric Metric { get; }
    private readonly InstanceMetricHistory _history;
    private readonly ILocalizationService _language;
    private readonly ObservableCollection<InstanceMetricSample> _rows;
    private readonly DataGrid _samples = Table(), _instances = Table();
    private readonly TabControl _tabs = new();
    private readonly TextBlock _notice = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _period = new() { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly ContentControl _tableHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly ContentControl _chartHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private MetricTimelineChart? _chart;
    private PerformanceTier _series;

    internal InstanceMetricsView(OverviewMetric metric, InstanceMetricHistory history, PerformanceTier series,
        ILocalizationService language, string title)
    {
        Metric = metric; _history = history; _language = language; _series = series;
        _rows = new(history.Samples.Reverse());
        Styles.Add(new Semi.Avalonia.DataGrid.DataGridSemiTheme());
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,2*,Auto,Auto,3*"), RowSpacing = 8 };
        void Add(Control control, int row) { Grid.SetRow(control, row); layout.Children.Add(control); }
        Add(_period, 0); Add(_chartHost, 1); Add(_notice, 2); Add(_tabs, 3); Add(_tableHost, 4);
        _chartHost.MinHeight = 90;
        _samples.ItemsSource = _rows;
        _tabs.SelectionChanged += (_, _) => _tableHost.Content = _tabs.SelectedIndex == 1 ? _instances : _samples;
        _samples.SelectionChanged += (_, _) => _chart?.SetCursor((_samples.SelectedItem as InstanceMetricSample)?.Timestamp);
        Content = layout;
        ApplyLanguage(title);
    }

    private static DataGrid Table() => new()
    {
        IsReadOnly = true, AutoGenerateColumns = false, CanUserResizeColumns = true, CanUserSortColumns = false,
        HeadersVisibility = DataGridHeadersVisibility.Column, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
        RowHeight = 32, ColumnHeaderHeight = 34
    };

    private static void Column(DataGrid table, string label, string property, string? format = null)
    {
        table.Columns.Add(new DataGridTextColumn
        {
            Header = label, Binding = new Binding(property) { StringFormat = format, TargetNullValue = "—" },
            Width = new DataGridLength(property == nameof(InstanceMetricReading.Name) ? 1.6 : 1, DataGridLengthUnitType.Star),
            MinWidth = 76
        });
    }

    internal void ApplyLanguage(string title)
    {
        string T(string key) => _language[key];
        var history = T("MetricsSamples");
        var instances = T("MetricsByInstance");
        int selected = Math.Max(0, _tabs.SelectedIndex);
        _tabs.ItemsSource = (Metric == OverviewMetric.Memory ? new[] { history } : new[] { history, instances })
            .Select(label => new TabItem { Header = label }).ToArray();
        _tabs.SelectedIndex = selected;
        _tabs.IsVisible = Metric != OverviewMetric.Memory;
        _tableHost.Content = selected == 1 ? _instances : _samples;
        AutomationProperties.SetName(_samples, history);
        AutomationProperties.SetName(_instances, instances);
        _period.Text = _language.Format("MetricsWindow", InstanceMetricHistory.WindowMinutes, InstanceMetricHistory.SampleSeconds);
        _samples.Columns.Clear(); _instances.Columns.Clear();
        Column(_samples, T("MetricsSampleTime"), nameof(InstanceMetricSample.LocalTime));
        Column(_instances, T("SaveIdeColName"), nameof(InstanceMetricReading.Name));
        var lines = new List<ReportMetric>();
        Color Ink(string resource, Color fallback) => this.TryFindResource(resource, out var value) && value is ISolidColorBrush b ? b.Color : fallback;
        var primary = Ink("ActionForeground", Colors.SteelBlue);
        if (Metric == OverviewMetric.Memory)
        {
            void Memory(string key, string property, string label, Color color)
            {
                lines.Add(new(key, label, "MiB", color));
                Column(_samples, label + " (MiB)", property, "{0:N1}");
            }
            Memory(Metric.ToString(), nameof(InstanceMetricSample.WorkingSetMiB), T("ReportaxamlWorkingSet"), primary);
            Memory(nameof(InstanceMetricSample.PrivateMiB), nameof(InstanceMetricSample.PrivateMiB), T("MetricsPrivateMemory"), Ink("LogWarningBrush", Colors.DarkOrange));
            Memory(nameof(InstanceMetricSample.ManagedMiB), nameof(InstanceMetricSample.ManagedMiB), T("ReportaxamlManagedHeap"), Ink("LogStringBrush", Colors.SeaGreen));
        }
        else
        {
            bool players = Metric == OverviewMetric.Players;
            lines.Add(new(Metric.ToString(), title, players ? "" : "TPS", primary));
            Column(_samples, players ? title : "TPS", players ? nameof(InstanceMetricSample.Players) : nameof(InstanceMetricSample.Tps), players ? "{0:N0}" : "{0:0.##}");
            Column(_samples, _language.Resolve("运行实例", "Running instances"), nameof(InstanceMetricSample.Running));
            if (players)
            {
                Column(_instances, title, nameof(InstanceMetricReading.Players));
                Column(_instances, T("MetricsPeakPlayers"), nameof(InstanceMetricReading.PeakPlayers));
            }
            else
            {
                Column(_samples, T("MetricsReporting"), nameof(InstanceMetricSample.Reporting));
                Column(_instances, "TPS", nameof(InstanceMetricReading.Tps), "{0:0.##}");
                Column(_instances, "Tick p95 (ms)", nameof(InstanceMetricReading.TickP95), "{0:0.##}");
            }
            Column(_instances, "CPU (%)", nameof(InstanceMetricReading.Cpu), "{0:0.##}");
            Column(_instances, "RAM (MiB)", nameof(InstanceMetricReading.MemoryMiB), "{0:N1}");
        }
        _chart = new MetricTimelineChart(_series, lines, _series.Times.FirstOrDefault(), _series.Times.LastOrDefault(),
            false, maxGap: 15_000) { Height = double.NaN, MinHeight = 90 };
        _chart.Hovered += _chart.SetCursor;
        _chartHost.Content = _chart;
        ShowCurrent(_rows.FirstOrDefault());
    }

    internal void Update(InstanceMetricSample sample, PerformanceTier series)
    {
        _series = series;
        _rows.Insert(0, sample);
        while (_rows.Count > _history.Samples.Count) _rows.RemoveAt(_rows.Count - 1);
        _chart?.SetSamples(series, series.Times[0], series.Times[^1]);
        ShowCurrent(sample);
    }

    private void ShowCurrent(InstanceMetricSample? sample)
    {
        _instances.ItemsSource = sample?.Instances;
        _notice.Text = sample == null ? _language["MetricsWaiting"]
            : Metric == OverviewMetric.Tps && sample.Reporting == 0 ? _language["MetricsNoTps"]
            : Metric == OverviewMetric.Players && sample.Running == 0 ? _language["MetricsNoServers"] : null;
        _notice.IsVisible = _notice.Text != null;
    }
}
