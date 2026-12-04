using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

internal enum OverviewMetric { Players, Tps, Memory }

internal sealed record InstanceMetricReading(string Id, string Name, int Players, int PeakPlayers, double? Tps,
    double? TickP95, double? Cpu, double? MemoryMiB, int? ProcessId = null);

internal sealed record MemoryUsageRow(string Name, int? ProcessId, double? WorkingSetMiB, double? Share);

internal sealed class InstanceMetricSample(DateTimeOffset time, IReadOnlyList<InstanceMetricReading> instances,
    double workingSet, double privateMemory, double managed)
{
    public long Timestamp { get; } = time.ToUnixTimeMilliseconds();
    public IReadOnlyList<InstanceMetricReading> Instances { get; } = instances;
    public int Running => Instances.Count;
    public int Players { get; } = instances.Sum(i => i.Players);
    public int Reporting { get; } = instances.Count(i => i.Tps.HasValue);
    public double? Tps { get; } = instances.Average(i => i.Tps);
    public double LauncherWorkingSetMiB { get; } = workingSet;
    public double? InstancesWorkingSetMiB { get; } = instances.All(i => i.MemoryMiB.HasValue) ? instances.Sum(i => i.MemoryMiB) : null;
    public double? TotalWorkingSetMiB => LauncherWorkingSetMiB + InstancesWorkingSetMiB;
    public double PrivateMiB { get; } = privateMemory;
    public double ManagedMiB { get; } = managed;

    internal IEnumerable<MemoryUsageRow> MemoryBreakdown(string totalLabel)
    {
        double? total = TotalWorkingSetMiB;
        double? Share(double? amount) => total > 0 ? amount / total : null;
        yield return new("LauncherGo", Environment.ProcessId, LauncherWorkingSetMiB, Share(LauncherWorkingSetMiB));
        foreach (var instance in Instances)
            yield return new(instance.Name, instance.ProcessId, instance.MemoryMiB, Share(instance.MemoryMiB));
        yield return new(totalLabel, null, total, Share(total));
    }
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
            [nameof(InstanceMetricSample.LauncherWorkingSetMiB)] = new double?[MaxSamples],
            [nameof(InstanceMetricSample.InstancesWorkingSetMiB)] = new double?[MaxSamples]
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
        Series.Values[nameof(OverviewMetric.Memory)][Count] = sample.TotalWorkingSetMiB;
        Series.Values[nameof(InstanceMetricSample.LauncherWorkingSetMiB)][Count] = sample.LauncherWorkingSetMiB;
        Series.Values[nameof(InstanceMetricSample.InstancesWorkingSetMiB)][Count] = sample.InstancesWorkingSetMiB;
        Count++;
        Latest = sample;
    }
}
