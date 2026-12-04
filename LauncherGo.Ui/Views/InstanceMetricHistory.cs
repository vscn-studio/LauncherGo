using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

internal enum OverviewMetric { Players, Tps, Memory }

internal sealed record InstanceMetricReading(string Id, string Name, int Players, int PeakPlayers, double? Tps,
    double? TickP95, double? Cpu, double? MemoryMiB);

internal sealed class InstanceMetricSample(DateTimeOffset time, IReadOnlyList<InstanceMetricReading> instances,
    double workingSet, double privateMemory, double managed)
{
    public long Timestamp { get; } = time.ToUnixTimeMilliseconds();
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
    internal const int WindowMinutes = 2;
    private const int MaxSamples = WindowMinutes * 60 / SampleSeconds + 1;
    internal int Count { get; private set; }
    internal InstanceMetricSample? Latest { get; private set; }
    internal long Start => Count == 0 ? 0 : Series.Times[0];
    internal long End => Latest?.Timestamp ?? 0;
    internal PerformanceTier Series { get; } = new()
    {
        SpanSeconds = SampleSeconds,
        Times = new long[MaxSamples],
        Values = new()
        {
            [nameof(OverviewMetric.Players)] = new double?[MaxSamples],
            [nameof(OverviewMetric.Tps)] = new double?[MaxSamples],
            [nameof(OverviewMetric.Memory)] = new double?[MaxSamples],
            [nameof(InstanceMetricSample.PrivateMiB)] = new double?[MaxSamples],
            [nameof(InstanceMetricSample.ManagedMiB)] = new double?[MaxSamples]
        }
    };

    internal void Append(InstanceMetricSample sample)
    {
        var times = Series.Times;
        if (Count > 0 && sample.Timestamp <= End)
            Count = sample.Timestamp == End ? Count - 1 : 0;
        long cutoff = sample.Timestamp - WindowMinutes * 60_000L;
        int discard = Count == MaxSamples ? 1 : 0;
        while (discard < Count && times[discard] < cutoff) discard++;
        if (discard > 0)
        {
            Count -= discard;
            Array.Copy(times, discard, times, 0, Count);
            foreach (var values in Series.Values.Values)
                Array.Copy(values, discard, values, 0, Count);
        }
        times[Count] = sample.Timestamp;
        Series.Values[nameof(OverviewMetric.Players)][Count] = sample.Players;
        Series.Values[nameof(OverviewMetric.Tps)][Count] = sample.Tps;
        Series.Values[nameof(OverviewMetric.Memory)][Count] = sample.WorkingSetMiB;
        Series.Values[nameof(InstanceMetricSample.PrivateMiB)][Count] = sample.PrivateMiB;
        Series.Values[nameof(InstanceMetricSample.ManagedMiB)][Count] = sample.ManagedMiB;
        Count++;
        Latest = sample;
    }
}
