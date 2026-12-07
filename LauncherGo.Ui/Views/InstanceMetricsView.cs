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
    private readonly DataGrid _usageTable = Table();
    private readonly TextBlock _tableHeading = new();
    private readonly Func<IReadOnlyList<ServerOnlinePlayerInfo>> _getPlayers;
    private readonly ObservableCollection<OnlinePlayerRow> _playerRows = [];
    private readonly DataGrid? _playersTable;
    private readonly TextBlock? _rosterMessage;
    private readonly TabItem? _playersTab;
    private readonly TabItem? _instancesTab;
    private readonly TextBlock? _launcherDetails;
    private readonly TextBlock _notice = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _period = new() { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly ContentControl _chartHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private MetricTimelineChart? _chart;

    internal InstanceMetricsView(OverviewMetric metric, InstanceMetricHistory history,
        ILocalizationService language, string title, Func<IReadOnlyList<ServerOnlinePlayerInfo>> getPlayers)
    {
        Metric = metric; _history = history; _language = language; _getPlayers = getPlayers;
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,2*,Auto,Auto,3*"), RowSpacing = 8 };
        void Add(Control control, int row) { Grid.SetRow(control, row); layout.Children.Add(control); }
        Add(_period, 0); Add(_chartHost, 1); Add(_notice, 2);
        _chartHost.MinHeight = 90;
        Styles.Add(new Semi.Avalonia.DataGrid.DataGridSemiTheme());
        if (metric == OverviewMetric.Players)
        {
            _playersTable = Table();
            _playersTable.ItemsSource = _playerRows;
            _rosterMessage = new TextBlock { TextWrapping = TextWrapping.Wrap };
            var roster = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 4 };
            Grid.SetRow(_playersTable, 1);
            roster.Children.Add(_rosterMessage);
            roster.Children.Add(_playersTable);
            _playersTab = new TabItem { Content = roster };
            _instancesTab = new TabItem { Content = _usageTable };
            var tabs = new TabControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
                Items = { _playersTab, _instancesTab }, SelectedIndex = 0 };
            Grid.SetRowSpan(tabs, 2);
            Add(tabs, 3);
        }
        else
        {
            Add(_tableHeading, 3);
            Add(_usageTable, 4);
        }
        if (metric == OverviewMetric.Memory)
        {
            layout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _launcherDetails = new TextBlock { TextWrapping = TextWrapping.Wrap };
            Add(_launcherDetails, 5);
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
        _tableHeading.Text = T(Metric == OverviewMetric.Memory ? "MetricsMemoryUsage" : "MetricsByInstance");
        AutomationProperties.SetName(_usageTable, _tableHeading.Text);
        _usageTable.Columns.Clear();
        Column(_usageTable, T("SaveIdeColName"), nameof(InstanceMetricReading.Name));
        if (Metric == OverviewMetric.Memory)
        {
            lines.Add(new(Metric.ToString(), T("MetricsTotal"), "MiB", primary));
            lines.Add(new(nameof(InstanceMetricSample.LauncherWorkingSetMiB), "LauncherGo", "MiB", Ink("LogWarningBrush", Colors.DarkOrange)));
            lines.Add(new(nameof(InstanceMetricSample.InstancesWorkingSetMiB), T("ShellInstances"), "MiB", Ink("LogStringBrush", Colors.SeaGreen)));
            Column(_usageTable, "PID", nameof(MemoryUsageRow.ProcessId));
            Column(_usageTable, T("ReportaxamlWorkingSet") + " (MiB)", nameof(MemoryUsageRow.WorkingSetMiB), "{0:N1}");
            Column(_usageTable, T("MetricsMemoryShare"), nameof(MemoryUsageRow.Share), "{0:P1}");
        }
        else
        {
            bool players = Metric == OverviewMetric.Players;
            lines.Add(new(Metric.ToString(), title, players ? "" : "TPS", primary));
            if (players)
            {
                Column(_usageTable, title, nameof(InstanceMetricReading.Players));
                Column(_usageTable, T("MetricsPeakPlayers"), nameof(InstanceMetricReading.PeakPlayers));
                _playersTab!.Header = title;
                _instancesTab!.Header = _tableHeading.Text;
                var roster = _playersTable!;
                AutomationProperties.SetName(roster, title);
                roster.Columns.Clear();
                Column(roster, T("AuthPlayersHeaderName"), nameof(OnlinePlayerRow.Name));
                Column(roster, T("QqbotLatency") + " (ms)", nameof(OnlinePlayerRow.Ping));
                Column(roster, T("InstanceMenuTitle"), nameof(OnlinePlayerRow.Instance));
                Column(roster, T("ModHeaderStatus"), nameof(OnlinePlayerRow.State));
                Column(roster, T("QqbotJoined"), nameof(OnlinePlayerRow.Joined));
            }
            else
            {
                Column(_usageTable, "TPS", nameof(InstanceMetricReading.Tps), "{0:0.##}");
                Column(_usageTable, "Tick p95 (ms)", nameof(InstanceMetricReading.TickP95), "{0:0.##}");
            }
            Column(_usageTable, "CPU (%)", nameof(InstanceMetricReading.Cpu), "{0:0.##}");
            Column(_usageTable, "RAM (MiB)", nameof(InstanceMetricReading.MemoryMiB), "{0:N1}");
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
        _usageTable.IsVisible = _tableHeading.IsVisible = sample != null && (Metric == OverviewMetric.Memory || sample.Running > 0);
        if (_launcherDetails != null)
        {
            _usageTable.ItemsSource = sample?.MemoryBreakdown(_language["MetricsTotal"]).ToArray();
            _launcherDetails.Text = sample == null ? null : $"LauncherGo · {_language["MetricsPrivateMemory"]} {sample.PrivateMiB:N1} MiB · {_language["ReportaxamlManagedHeap"]} {sample.ManagedMiB:N1} MiB";
        }
        else _usageTable.ItemsSource = sample?.Instances;
        if (_playersTable != null) ShowPlayers(sample);
        _notice.Text = sample == null ? _language["MetricsWaiting"]
            : Metric == OverviewMetric.Memory && sample.TotalWorkingSetMiB == null ? _language["MetricsMemoryPending"]
            : Metric == OverviewMetric.Tps && sample.Reporting == 0 ? _language["MetricsNoTps"]
            : Metric == OverviewMetric.Players && sample.Running == 0 ? _language["MetricsNoServers"] : null;
        _notice.IsVisible = _notice.Text != null;
    }

    private sealed record OnlinePlayerRow(string Name, int? Ping, string Instance, string? State, string? Joined);

    private void ShowPlayers(InstanceMetricSample? sample)
    {
        var players = _getPlayers();
        // GetOnlinePlayers sorts by instance and name. Keep the collection so refreshing ping preserves the scroll position.
        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var row = new OnlinePlayerRow(player.PlayerName, player.PingMilliseconds,
                player.ProfileName, string.IsNullOrWhiteSpace(player.ConnectionState) ? null : player.ConnectionState,
                player.JoinedAtUtc?.ToLocalTime().ToString("g", _language.CurrentCulture));
            if (i >= _playerRows.Count) _playerRows.Add(row);
            else if (row != _playerRows[i]) _playerRows[i] = row;
        }
        while (_playerRows.Count > players.Count) _playerRows.RemoveAt(_playerRows.Count - 1);
        _playersTable!.IsVisible = players.Count > 0;
        var message = _rosterMessage!;
        message.Text = sample?.Players > players.Count ? _language.Format("MetricsPlayerNamesAvailable", players.Count, sample.Players)
            : players.Count == 0 && sample?.Running > 0 ? _language["ServermapNoPlayersOnline"] : null;
        message.IsVisible = message.Text != null;
    }
}
