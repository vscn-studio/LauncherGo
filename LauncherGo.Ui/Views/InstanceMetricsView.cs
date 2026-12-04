using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

internal sealed class InstanceMetricsView : UserControl
{
    internal OverviewMetric Metric { get; }
    private readonly InstanceMetricHistory _history;
    private readonly ILocalizationService _language;
    private readonly DataGrid? _instances;
    private readonly TextBlock _instanceHeading = new();
    private readonly TextBlock _notice = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _period = new() { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly ContentControl _chartHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private MetricTimelineChart? _chart;

    internal InstanceMetricsView(OverviewMetric metric, InstanceMetricHistory history,
        ILocalizationService language, string title)
    {
        Metric = metric; _history = history; _language = language;
        var layout = new Grid { RowDefinitions = new RowDefinitions(metric == OverviewMetric.Memory ? "Auto,*,Auto" : "Auto,2*,Auto,Auto,3*"), RowSpacing = 8 };
        void Add(Control control, int row) { Grid.SetRow(control, row); layout.Children.Add(control); }
        Add(_period, 0); Add(_chartHost, 1); Add(_notice, 2);
        _chartHost.MinHeight = 90;
        if (metric != OverviewMetric.Memory)
        {
            Styles.Add(new Semi.Avalonia.DataGrid.DataGridSemiTheme());
            _instances = Table();
            Add(_instanceHeading, 3);
            Add(_instances, 4);
        }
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
        _period.Text = _language.Format("MetricsWindow", InstanceMetricHistory.WindowMinutes, InstanceMetricHistory.SampleSeconds);
        var lines = new List<ReportMetric>();
        Color Ink(string resource, Color fallback) => this.TryFindResource(resource, out var value) && value is ISolidColorBrush b ? b.Color : fallback;
        var primary = Ink("ActionForeground", Colors.SteelBlue);
        if (_instances == null)
        {
            lines.Add(new(Metric.ToString(), T("ReportaxamlWorkingSet"), "MiB", primary));
            lines.Add(new(nameof(InstanceMetricSample.PrivateMiB), T("MetricsPrivateMemory"), "MiB", Ink("LogWarningBrush", Colors.DarkOrange)));
            lines.Add(new(nameof(InstanceMetricSample.ManagedMiB), T("ReportaxamlManagedHeap"), "MiB", Ink("LogStringBrush", Colors.SeaGreen)));
        }
        else
        {
            _instanceHeading.Text = T("MetricsByInstance");
            AutomationProperties.SetName(_instances, _instanceHeading.Text);
            _instances.Columns.Clear();
            Column(_instances, T("SaveIdeColName"), nameof(InstanceMetricReading.Name));
            bool players = Metric == OverviewMetric.Players;
            lines.Add(new(Metric.ToString(), title, players ? "" : "TPS", primary));
            if (players)
            {
                Column(_instances, title, nameof(InstanceMetricReading.Players));
                Column(_instances, T("MetricsPeakPlayers"), nameof(InstanceMetricReading.PeakPlayers));
            }
            else
            {
                Column(_instances, "TPS", nameof(InstanceMetricReading.Tps), "{0:0.##}");
                Column(_instances, "Tick p95 (ms)", nameof(InstanceMetricReading.TickP95), "{0:0.##}");
            }
            Column(_instances, "CPU (%)", nameof(InstanceMetricReading.Cpu), "{0:0.##}");
            Column(_instances, "RAM (MiB)", nameof(InstanceMetricReading.MemoryMiB), "{0:N1}");
        }
        _chart = new MetricTimelineChart(_history.Series, lines, _history.Start, _history.End,
            false, maxGap: 15_000, sampleCount: _history.Count) { Height = double.NaN, MinHeight = 90 };
        _chart.Hovered += _chart.SetCursor;
        _chartHost.Content = _chart;
        ShowCurrent();
    }

    internal void Update()
    {
        _chart?.SetSamples(_history.Series, _history.Start, _history.End, _history.Count);
        ShowCurrent();
    }

    private void ShowCurrent()
    {
        var sample = _history.Latest;
        if (_instances != null)
        {
            _instances.ItemsSource = sample?.Instances;
            _instances.IsVisible = _instanceHeading.IsVisible = sample?.Running > 0;
        }
        _notice.Text = sample == null ? _language["MetricsWaiting"]
            : Metric == OverviewMetric.Tps && sample.Reporting == 0 ? _language["MetricsNoTps"]
            : Metric == OverviewMetric.Players && sample.Running == 0 ? _language["MetricsNoServers"] : null;
        _notice.IsVisible = _notice.Text != null;
    }
}
