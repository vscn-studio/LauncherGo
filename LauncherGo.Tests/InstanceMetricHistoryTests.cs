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
        history.Append(new(now.AddSeconds(5), [], 100, 160, 25));
        var first = history.Samples.First();
        Assert.Equal(6, first.Players);
        Assert.Equal(2, first.Reporting);
        Assert.Equal(3, first.Running);
        var series = history.AsSeries();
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
        Assert.Equal(121, history.Samples.Count);
        Assert.Equal(now.AddSeconds(79 * 5).ToUnixTimeMilliseconds(), history.Samples.First().Timestamp);
        history.Append(new(now.AddHours(1), [], 20, 30, 10));
        Assert.Single(history.Samples);
    }
}
