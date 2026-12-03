namespace LauncherGo.Domains.Models;

public sealed class ServerPerformanceReport
{
    public int Schema { get; init; }
    public string Kind { get; init; } = "";
    public DateTimeOffset GeneratedAt { get; init; }
    public PerformanceEnvironment Server { get; init; } = new();
    public List<PerformanceMod> Mods { get; init; } = [];
    public List<TickHealthWindow> Windows { get; init; } = [];
    public Dictionary<string, double?> Census { get; init; } = [];
    public PerformanceSeries Series { get; init; } = new();
    public PerformanceProfile? Profile { get; init; }

    public string BridgeVersion => Mods.FirstOrDefault(mod => mod.Id.Equals("serverbridge", StringComparison.OrdinalIgnoreCase))?.Version ?? "—";
    public double? Latest(string metric)
    {
        var tier = Series.Tiers.Where(t => t.Times.Length > 0 && t.Values.ContainsKey(metric))
            .OrderByDescending(t => t.Times[^1]).ThenBy(t => t.SpanSeconds).FirstOrDefault();
        return tier?.Value(metric, tier.Times.Length - 1) ??
            (Census.GetValueOrDefault(metric) is { } value && double.IsFinite(value) ? value : null);
    }
}

public sealed class PerformanceEnvironment
{
    public string LithosVersion { get; init; } = "";
    public string GameVersion { get; init; } = "";
    public string Runtime { get; init; } = "";
    public string Os { get; init; } = "";
    public string Architecture { get; init; } = "";
    public int? ProcessorCount { get; init; }
    public bool? ServerGc { get; init; }
    public double? UptimeSeconds { get; init; }
    public long? TotalTicks { get; init; }
    public double? TickTimeMs { get; init; }
    public int? MaxClients { get; init; }
}

public sealed class PerformanceMod
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Version { get; init; } = "";
    public string Side { get; init; } = "";
}

public sealed class TickHealthWindow
{
    public string Name { get; init; } = "";
    public double Seconds { get; init; }
    public double CoveredSeconds { get; init; }
    public long Ticks { get; init; }
    public double? Tps { get; init; }
    public double? MeanMs { get; init; }
    public double? MedianMs { get; init; }
    public double? P95Ms { get; init; }
    public double? P99Ms { get; init; }
    public double? MaxMs { get; init; }
}

public sealed class PerformanceSeries
{
    public List<PerformanceTier> Tiers { get; init; } = [];
}

public sealed class PerformanceTier
{
    public int SpanSeconds { get; init; }
    public long[] Times { get; init; } = [];
    public Dictionary<string, double?[]> Values { get; init; } = [];

    public double? Value(string metric, int index) => Values.TryGetValue(metric, out var values) &&
        index >= 0 && index < values.Length && values[index] is { } value && double.IsFinite(value) ? value : null;
}

public sealed class PerformanceProfile
{
    public double DurationSeconds { get; init; }
    public double IntervalMs { get; init; }
    public long TotalSamples { get; init; }
    public long ManagedSamples { get; init; }
    public List<PerformanceThread> Threads { get; init; } = [];
    public List<PerformanceModCost> Mods { get; init; } = [];
    public List<PerformanceModuleCost> Modules { get; init; } = [];
}

public sealed class PerformanceThread
{
    public string Name { get; init; } = "";
    public long Samples { get; init; }
    public long Managed { get; init; }
    public long Parked { get; init; }
    public List<PerformanceCallNode> Children { get; init; } = [];
}

public sealed class PerformanceCallNode
{
    public string Name { get; init; } = "";
    public string Full { get; init; } = "";
    public string Module { get; init; } = "";
    public string? Mod { get; init; }
    public long Total { get; init; }
    public long Self { get; init; }
    public long? SelfManaged { get; init; }
    public List<PerformanceCallNode> Children { get; init; } = [];

    public IEnumerable<PerformanceCallNode> DescendantsAndSelf()
    {
        yield return this;
        foreach (var child in Children)
            foreach (var node in child.DescendantsAndSelf()) yield return node;
    }
}

public sealed class PerformanceModCost
{
    public string Id { get; init; } = "";
    public long Self { get; init; }
}

public sealed class PerformanceModuleCost
{
    public string Name { get; init; } = "";
    public long Self { get; init; }
}

public sealed record ServerReportFile(string Path, DateTimeOffset UpdatedAt, long Size);
