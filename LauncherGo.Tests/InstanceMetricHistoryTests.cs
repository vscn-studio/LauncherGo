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
            new("b", "B", 1, 2, null, null, null, null),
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
        Assert.Equal(120, series.Value("Memory", 0));
        Assert.Equal(180, series.Value("PrivateMiB", 0));
        Assert.Equal(35, series.Value("ManagedMiB", 0));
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
