using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

internal enum OverviewMetric { Players, Tps, Memory }

internal sealed record InstanceMetricReading(string Id, string Name, int Players, int PeakPlayers, double? Tps,
    double? TickP95, double? Cpu, double? MemoryMiB);

internal sealed class InstanceMetricSample(DateTimeOffset time, IReadOnlyList<InstanceMetricReading> instances,
    double workingSet, double privateMemory, double managed)
{
    public long Timestamp { get; } = time.ToUnixTimeMilliseconds();
    public string LocalTime => DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("T");
    public IReadOnlyList<InstanceMetricReading> Instances { get; } = instances;
    public int Running => Instances.Count;
    public int Players { get; } = instances.Sum(i => i.Players);
    public int Reporting { get; } = instances.Count(i => i.Tps.HasValue);
    public double? Tps { get; } = instances.Average(i => i.Tps);
    public double WorkingSetMiB { get; } = workingSet;
    public double PrivateMiB { get; } = privateMemory;
    public double ManagedMiB { get; } = managed;
}

internal sealed class InstanceMetricHistory
{
    internal const int SampleSeconds = 5;
    internal const int WindowMinutes = 10;
    private const int MaxSamples = WindowMinutes * 60 / SampleSeconds + 1;
    private readonly Queue<InstanceMetricSample> _samples = new(MaxSamples);
    internal IReadOnlyCollection<InstanceMetricSample> Samples => _samples;

    internal void Append(InstanceMetricSample sample)
    {
        long oldest = sample.Timestamp - WindowMinutes * 60_000L;
        while (_samples.TryPeek(out var first) && (first.Timestamp < oldest || _samples.Count >= MaxSamples))
            _samples.Dequeue();
        _samples.Enqueue(sample);
    }

    internal PerformanceTier AsSeries() => new()
    {
        SpanSeconds = SampleSeconds,
        Times = _samples.Select(s => s.Timestamp).ToArray(),
        Values = new()
        {
            [nameof(OverviewMetric.Players)] = _samples.Select(s => (double?)s.Players).ToArray(),
            [nameof(OverviewMetric.Tps)] = _samples.Select(s => s.Tps).ToArray(),
            [nameof(OverviewMetric.Memory)] = _samples.Select(s => (double?)s.WorkingSetMiB).ToArray(),
            [nameof(InstanceMetricSample.PrivateMiB)] = _samples.Select(s => (double?)s.PrivateMiB).ToArray(),
            [nameof(InstanceMetricSample.ManagedMiB)] = _samples.Select(s => (double?)s.ManagedMiB).ToArray()
        }
    };
}
