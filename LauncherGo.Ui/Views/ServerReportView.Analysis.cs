using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class ServerReportView
{
    private Control BuildDiagnostics(ServerPerformanceReport report)
    {
        var panel = new StackPanel { Spacing = 8 };
        double? budget = report.Server.TickTimeMs is > 0 ? report.Server.TickTimeMs : null;
        double? target = budget.HasValue ? 1000 / budget : null;
        var tps = report.Latest("tps");
        var p95 = report.Latest("msptP95");
        var gc = report.Latest("gcPausePercent");
        var cpu = report.Latest("cpuPercent");
        var findings = new List<string>();
        if (target.HasValue && tps < target * 0.95) findings.Add(string.Format(L("TPS {0} 低于目标 {1}", "TPS {0} is below target {1}"), Number(tps), Number(target)));
        if (budget.HasValue && p95 > budget) findings.Add(string.Format(L("Tick p95 {0} 超过 {1} Tick 预算", "Tick p95 {0} exceeds the {1} tick budget"), Number(p95, "ms"), Number(budget, "ms")));
        if (gc > 5) findings.Add(string.Format(L("GC 暂停占比 {0}", "GC pause is {0}"), Number(gc, "%")));
        if (cpu > 85) findings.Add(string.Format(L("进程 CPU 使用率 {0}", "Process CPU is {0}"), Number(cpu, "%")));
        void Add(string label, string message) => panel.Children.Add(Card(new StackPanel { Spacing = 4, Children =
        {
            new TextBlock { Text = label, FontWeight = Avalonia.Media.FontWeight.SemiBold }, Caption(message)
        } }));
        bool measured = tps.HasValue && p95.HasValue && target.HasValue;
        Add(L("Healthy · 正常性能状态", "Healthy"), measured && findings.Count == 0
            ? string.Format(L("TPS {0}，Tick p95 {1}，当前指标处于 Tick 预算内。", "TPS {0}, tick p95 {1}. Current metrics are within the tick budget."), Number(tps), Number(p95, "ms"))
            : measured ? L("请结合下方异常指标检查本次采集。", "Review this capture alongside the findings below.")
            : L("需要 Tick 速率、耗时和服务器 Tick 间隔来判断。", "Tick rate, duration and the server tick interval are needed to assess health."));
        Add(L("Investigate · 需要调查", "Investigate"), findings.Count > 0 ? string.Join(" · ", findings)
            : measured && cpu.HasValue && gc.HasValue
                ? L("当前采集指标处于 TPS、Tick 预算、CPU 和 GC 暂停阈值内。", "Current metrics are within the TPS, tick-budget, CPU and GC-pause thresholds.")
                : L("采集指标不足，等待完整的 TPS、Tick、CPU 和 GC 数据。", "Additional TPS, tick, CPU and GC measurements are needed."));
        var tier = report.Series.Tiers.Where(item => item.Times.Length > 0).OrderBy(item => item.SpanSeconds).FirstOrDefault();
        var related = tier == null ? [] : new[] { ("cpuPercent", L("CPU", "CPU")), ("loadedChunks", L("区块", "chunks")),
            ("loadedEntities", L("实体", "entities")), ("allocationMbPerSecond", L("分配速率", "allocation rate")) }
            .Select(metric => (metric.Item2, Correlation(tier, "msptP95", metric.Item1))).Where(item => item.Item2.HasValue)
            .OrderByDescending(item => Math.Abs(item.Item2!.Value)).ToArray();
        Add(L("Pattern · 指标关联", "Pattern"), related.Length > 0
            ? string.Format(L("Tick p95 与{0}的 Pearson 相关系数为 {1:0.00}。", "Pearson correlation between tick p95 and {0} is {1:0.00}."), related[0].Item1, related[0].Item2)
            : L("需要至少 6 个有变化的配对采样点来分析相关性。", "Correlation requires at least 6 varying paired samples."));
        var heap = report.Latest("managedHeapMb");
        var working = report.Latest("workingSetMb");
        string trend = "";
        if (tier != null && tier.Times.Length > 1 && tier.Value("workingSetMb", 0) is { } initial && tier.Value("workingSetMb", tier.Times.Length - 1) is { } latest)
            trend = string.Format(L(" 记录期间工作集变化 {0}。", " Working-set change over the recorded interval is {0}."), Number(latest - initial, "MiB"));
        Add(L("Context · 内存与运行趋势", "Context"), string.Format(L("托管堆 {0}，工作集 {1}。", "Managed heap {0}, working set {1}."), Number(heap, "MiB"), Number(working, "MiB")) + trend);
        var profile = report.Profile;
        var hotspot = profile?.Threads.SelectMany(thread => thread.Children).SelectMany(node => node.DescendantsAndSelf())
            .GroupBy(node => (node.Full, node.Module)).Select(group => (group.Key.Full, Self: group.Sum(node => node.Self)))
            .OrderByDescending(item => item.Self).FirstOrDefault();
        Add(L("Profiler · 热点函数", "Profiler"), profile != null && hotspot.HasValue
            ? $"{hotspot.Value.Full} · {Percent(hotspot.Value.Self, profile.TotalSamples)} " + L("自身采样占比", "of self samples")
            : L("运行性能采样后可查看线程、函数热点、调用树和模组开销。", "Run the profiler to inspect threads, hotspots, call trees and mod costs."));
        return panel;
    }

    internal static double? Correlation(PerformanceTier tier, string first, string second)
    {
        var pairs = Enumerable.Range(0, tier.Times.Length).Select(i => (X: tier.Value(first, i), Y: tier.Value(second, i)))
            .Where(pair => pair.X.HasValue && pair.Y.HasValue).ToArray();
        if (pairs.Length < 6) return null;
        double meanX = pairs.Average(pair => pair.X!.Value), meanY = pairs.Average(pair => pair.Y!.Value);
        double covariance = 0, varianceX = 0, varianceY = 0;
        foreach (var pair in pairs)
        {
            double x = pair.X!.Value - meanX, y = pair.Y!.Value - meanY;
            covariance += x * y;
            varianceX += x * x;
            varianceY += y * y;
        }
        return varianceX > 0 && varianceY > 0 ? Math.Clamp(covariance / Math.Sqrt(varianceX * varianceY), -1, 1) : null;
    }

    private Control BuildMods(ServerPerformanceReport report)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(Heading(L("模组性能开销", "Cost by mod")));
        if (report.Profile is { } profile)
        {
            var rows = profile.Mods.OrderByDescending(mod => mod.Self).Select(mod => new
            {
                Name = report.Mods.FirstOrDefault(loaded => loaded.Id.Equals(mod.Id, StringComparison.OrdinalIgnoreCase))?.Name ?? mod.Id,
                mod.Id, mod.Self, Share = Percent(mod.Self, profile.ManagedSamples)
            }).ToArray();
            panel.Children.Add(Table(rows, Math.Clamp(rows.Length * 36 + 40, 120, 400),
                (L("模组名称", "Mod name"), "Name", 270), ("Mod ID", "Id", 180),
                ("Self Samples", "Self", 140), (L("占托管采样", "Share of managed samples"), "Share", 205)));
        }
        else panel.Children.Add(Caption(L("运行性能采样后显示各模组的自身代码采样开销。", "Run the profiler to view self-sample costs attributed to each mod.")));
        panel.Children.Add(Heading(L("已加载模组", "Loaded mods")));
        panel.Children.Add(Table(report.Mods.OrderBy(mod => mod.Name).ToArray(), Math.Clamp(report.Mods.Count * 36 + 40, 160, 500),
            (L("模组名称", "Mod name"), "Name", 300), ("Mod ID", "Id", 210), (L("版本", "Version"), "Version", 130),
            (L("运行端", "Side"), "Side", 150)));
        return Scroll(panel);
    }
}
