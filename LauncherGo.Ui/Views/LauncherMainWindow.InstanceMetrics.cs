using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly InstanceMetricHistory _metricHistory = new();
    private readonly List<MetricTimelineChart> _sparks = [];
    private long _nextOverviewSample;
    private bool _samplingOverview;
    private bool _restoreMetricSidebar;
    private InstanceMetricsView? _metricDetails;

    private void InitializeInstanceMetrics()
    {
        void Spark(OverviewMetric metric, ContentControl host, string resource)
        {
            var series = new ReportMetric(metric.ToString(), "", "", Colors.Gray);
            var spark = new MetricTimelineChart(_metricHistory.Series, [series], 0, 0, false, compact: true, maxGap: 15_000, sampleCount: 0);
            spark.Bind(MetricTimelineChart.ForegroundProperty, new DynamicResourceExtension(resource));
            host.Content = spark;
            _sparks.Add(spark);
        }
        Spark(OverviewMetric.Players, PlayersSpark, "PageTabGreen");
        Spark(OverviewMetric.Tps, TpsTrendButton, "PageTabBlue");
        Spark(OverviewMetric.Memory, MemoryTrendButton, "PageTabViolet");
    }

    private static void OnOverviewSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is UniformGrid grid)
            grid.Columns = e.NewSize.Width >= 760 ? 5 : e.NewSize.Width >= 460 ? 3 : 2;
    }

    private void PaintInstanceOverview(IReadOnlyList<ServerRuntimeStatus> running)
    {
        if (_networkClosed) return;
        InstanceCountValue.Text = $"{running.Count(s => s.IsReady)} / {_profiles.Count}";
        HostResourcesValue.Text = $"{Environment.ProcessorCount} {L("线程", "logical CPUs")}";
        long now = Stopwatch.GetTimestamp();
        if (_samplingOverview || now < _nextOverviewSample) return;
        long period = Stopwatch.Frequency * InstanceMetricHistory.SampleSeconds;
        // The shell timer also runs on status changes. Keep the original cadence across late ticks.
        if (_nextOverviewSample == 0 || now - _nextOverviewSample >= period) _nextOverviewSample = now;
        _nextOverviewSample += period;
        _ = SampleOverviewAsync(running);
    }

    private async Task SampleOverviewAsync(IReadOnlyList<ServerRuntimeStatus> running)
    {
        _samplingOverview = true;
        try
        {
            var time = DateTimeOffset.UtcNow;
            const double mib = 1_048_576d;
            using var app = Process.GetCurrentProcess();
            double working = app.WorkingSet64 / mib, privateMemory = app.PrivateMemorySize64 / mib;
            double managed = GC.GetGCMemoryInfo().HeapSizeBytes / mib;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_networkLifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            var readings = await Task.WhenAll(running.Select(async status =>
            {
                string id = status.ProfileId ?? "";
                var profile = _profiles.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                JsonObject? metrics = null;
                if (profile != null && status.IsReady)
                {
                    try { metrics = (await Bridge.QueryAsync(profile, "server.status", cancellationToken: timeout.Token)).Data?["performance"] as JsonObject; }
                    catch (Exception) { /* A stopped or unavailable bridge leaves this instance's TPS missing. */ }
                }
                double? Number(string key) => metrics?[key] is JsonValue v && v.TryGetValue<double>(out var n) && double.IsFinite(n) ? n : null;
                var instanceMemory = status.MemoryBytes > 0 ? status.MemoryBytes / mib : Number("workingSetMb");
                return new InstanceMetricReading(id, profile?.Name ?? id, status.OnlinePlayers, status.PeakOnlinePlayers,
                    Number("tps"), Number("msptP95"), status.ProcessId.HasValue ? status.CpuPercent : Number("cpuPercent"),
                    instanceMemory >= 0 ? instanceMemory : null, status.ProcessId);
            }));
            if (_networkClosed) return;
            var sample = new InstanceMetricSample(time, readings, working, privateMemory, managed);
            _metricHistory.Append(sample);
            foreach (var spark in _sparks)
                spark.SetSamples(_metricHistory.Series, _metricHistory.Start, _metricHistory.End, _metricHistory.Count);
            OnlinePlayersValue.Text = sample.Players.ToString("N0", _localization.CurrentCulture);
            InstanceTickValue.Text = sample.Tps is { } tps ? $"{tps:0.#} TPS" : "—";
            ProcessUsageValue.Text = sample.TotalWorkingSetMiB is { } total
                ? total >= 1024 ? $"{total / 1024:N2} GiB" : $"{total:N0} MiB"
                : "—";
            _metricDetails?.Update();
        }
        finally { _samplingOverview = false; }
    }

    private string MetricTitle(OverviewMetric metric) => (string)Resources[metric switch
    {
        OverviewMetric.Players => "InstanceOverviewPlayers",
        OverviewMetric.Tps => "InstanceOverviewTicks",
        _ => "InstanceOverviewApp"
    }]!;

    private void OnOverviewMetric(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string key } || !Enum.TryParse<OverviewMetric>(key, out var metric)) return;
        var details = new InstanceMetricsView(metric, _metricHistory, _localization, MetricTitle(metric),
            _serverProcessService.GetOnlinePlayers, QueryPlayerDetails);
        OpenAdministrationDrawer(MetricTitle(metric), details);
        _metricDetails = details;
        _restoreMetricSidebar = !_sidebarCollapsed;
        SetSidebarCollapsed(true);
    }

    private Task<ServerBridgeQueryResult> QueryPlayerDetails(ServerOnlinePlayerInfo player, CancellationToken token)
    {
        var profile = _profiles.FirstOrDefault(p => p.Id.Equals(player.ProfileId, StringComparison.OrdinalIgnoreCase));
        if (profile == null) return Task.FromResult(new ServerBridgeQueryResult { ErrorCode = "instance-unavailable" });
        var identity = string.IsNullOrWhiteSpace(player.PlayerUid)
            ? new JsonObject { ["name"] = player.PlayerName }
            : new JsonObject { ["uid"] = player.PlayerUid };
        return Bridge.QueryAsync(profile, "player.info", identity, token);
    }

    private void CloseInstanceMetrics()
    {
        _metricDetails = null;
        if (_restoreMetricSidebar) SetSidebarCollapsed(false);
        _restoreMetricSidebar = false;
    }
}
