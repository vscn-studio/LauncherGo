using LauncherGo.Ui.Views;
using Xunit;

namespace LauncherGo.Tests;

public class InstanceMetricHistoryTests
{
    [Fact]
    public void MissingTpsDoesNotCountAsZeroAndMemoryUsesSeparateSeries()
    {
        var history = new InstanceMetricHistory();
        var now = DateTimeOffset.UtcNow;
        var instances = new InstanceMetricReading[]
        {
            new("a", "A", 2, 4, 30, null, 2, 130),
            new("b", "B", 1, 2, null, null, null, 0),
            new("c", "C", 3, 5, 20, 21, 3, 200)
        };
        history.Append(new(now, instances, 120, 180, 35));
        var first = Assert.IsType<InstanceMetricSample>(history.Latest);
        Assert.Equal(6, first.Players);
        Assert.Equal(2, first.Reporting);
        Assert.Equal(3, first.Running);
        var series = history.Series;
        history.Append(new(now.AddSeconds(5), [], 100, 160, 25));
        Assert.Empty(history.Latest!.Instances);
        Assert.Equal(25, series.Value("Tps", 0));
        Assert.Null(series.Value("Tps", 1));
        Assert.Equal(0, series.Value("Players", 1));
        Assert.Equal(450, series.Value("Memory", 0));
        Assert.Equal(120, series.Value("LauncherWorkingSetMiB", 0));
        Assert.Equal(330, series.Value("InstancesWorkingSetMiB", 0));
        var rows = first.MemoryBreakdown("Total").ToArray();
        Assert.Equal(new[] { "LauncherGo", "A", "B", "C", "Total" }, rows.Select(r => r.Name));
        Assert.Equal(new double?[] { 120, 130, 0, 200, 450 }, rows.Select(r => r.WorkingSetMiB));
        Assert.Equal(1d, rows.SkipLast(1).Sum(r => r.Share!.Value), 10);
        Assert.Equal(100, series.Value("Memory", 1));
        Assert.Equal(0, series.Value("InstancesWorkingSetMiB", 1));
        Assert.Equal(new[] { "LauncherGo", "Total" }, history.Latest.MemoryBreakdown("Total").Select(r => r.Name));
    }

    [Fact]
    public void MissingInstanceMemoryLeavesAGapUntilAllRunningInstancesReport()
    {
        var now = DateTimeOffset.UtcNow;
        var instance = new InstanceMetricReading("a", "A", 0, 0, null, null, 0, null, 123);
        var history = new InstanceMetricHistory();
        var partial = new InstanceMetricSample(now, [instance], 80, 120, 30);
        history.Append(partial);
        Assert.Null(history.Series.Value("Memory", 0));
        Assert.Equal(80, history.Series.Value("LauncherWorkingSetMiB", 0));
        var rows = partial.MemoryBreakdown("Total").ToArray();
        Assert.Equal(123, rows[1].ProcessId);
        Assert.Null(rows[1].WorkingSetMiB);
        Assert.All(rows, row => Assert.Null(row.Share));
        history.Append(new(now.AddSeconds(5), [instance with { MemoryMiB = 160 }], 80, 120, 30));
        Assert.Equal(240, history.Series.Value("Memory", 1));
        Assert.Equal(1d, history.Latest!.MemoryBreakdown("Total").Last().Share);
    }

    [Fact]
    public void HistoryBoundsSamplesAndDropsExpiredReadingsAfterASuspend()
    {
        var history = new InstanceMetricHistory();
        var now = DateTimeOffset.UtcNow;
        for (int i = 0; i < 200; i++)
            history.Append(new(now.AddSeconds(i * 5), [], i, i, i));
        Assert.Equal(25, history.Count);
        Assert.Equal(25, history.Series.Times.Length);
        Assert.Equal(now.AddSeconds(175 * 5).ToUnixTimeMilliseconds(), history.Start);
        Assert.Equal(175, history.Series.Value("Memory", 0));
        Assert.Equal(199, history.Series.Value("Memory", history.Count - 1));
        history.Append(new(now.AddHours(1), [], 20, 30, 10));
        Assert.Equal(1, history.Count);
        Assert.Equal(history.Start, history.End);
        Assert.Equal(20, history.Series.Value("Memory", 0));
    }

    [Fact]
    public void ClockChangesReplaceTheLastPointOrStartANewWindow()
    {
        var history = new InstanceMetricHistory();
        var now = DateTimeOffset.UtcNow;
        history.Append(new(now, [], 1, 2, 3));
        history.Append(new(now.AddSeconds(5), [], 4, 5, 6));
        history.Append(new(now.AddSeconds(5), [], 7, 8, 9));
        Assert.Equal(2, history.Count);
        Assert.Equal(7, history.Series.Value("Memory", 1));
        history.Append(new(now.AddMinutes(-1), [], 10, 11, 12));
        Assert.Equal(1, history.Count);
        Assert.Equal(now.AddMinutes(-1).ToUnixTimeMilliseconds(), history.Start);
        Assert.Equal(10, history.Series.Value("Memory", 0));
    }
}
