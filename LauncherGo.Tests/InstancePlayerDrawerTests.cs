using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Services.I18n;
using LauncherGo.Ui.Views;
using Xunit;

namespace LauncherGo.Tests;

[Collection("Localization")]
public sealed class InstancePlayerDrawerTests
{
    [Fact]
    public async Task PlayerTabShowsLivePingMissingValuesAndRosterChanges()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var language = new LocalizationService();
            language.SetLanguage("zh-CN");
            var history = new InstanceMetricHistory();
            var joined = DateTimeOffset.Parse("2026-09-05T01:02:03Z");
            var players = new List<ServerOnlinePlayerInfo>
            {
                new() { PlayerName = "Alice", ProfileName = "East", PingMilliseconds = 0, ConnectionState = "Playing", JoinedAtUtc = joined },
                new() { PlayerName = "Alice", ProfileName = "West" }
            };
            void Sample(int east, int west) => history.Append(new(DateTimeOffset.UtcNow, [
                new("a", "East", east, 4, null, null, null, null),
                new("b", "West", west, 5, null, null, null, null)], 100, 90, 40));
            Sample(1, 2);
            var view = new InstanceMetricsView(OverviewMetric.Players, history, language, "在线玩家", () => players);
            var window = new Window { Width = 720, Height = 600, Content = view };
            window.Show();
            try
            {
                RefreshLayout();
                var tabs = Assert.Single(view.GetVisualDescendants().OfType<TabControl>());
                Assert.Equal(0, tabs.SelectedIndex);
                var roster = VisibleTable();
                Assert.Equal(["玩家", "延迟 (ms)", "实例", "状态", "加入时间"], roster.Columns.Select(c => c.Header));
                Assert.Equal(["Alice", "0", "East", "Playing", joined.ToLocalTime().ToString("g", language.CurrentCulture)], Cells(roster, 0));
                Assert.Equal(["Alice", "—", "West", "—", "—"], Cells(roster, 1));
                Assert.Contains(view.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "已获取 2 / 3 位在线玩家的名单");

                var source = roster.ItemsSource;
                players.Clear();
                players.Add(new() { PlayerName = "Alice", ProfileName = "West", PingMilliseconds = 31 });
                Sample(0, 1);
                view.Update();
                RefreshLayout();
                Assert.Same(source, roster.ItemsSource);
                Assert.Single(roster.ItemsSource.Cast<object>());
                Assert.Equal(["Alice", "31", "West", "—", "—"], Cells(roster, 0));

                tabs.SelectedIndex = 1;
                RefreshLayout();
                var instances = VisibleTable();
                Assert.Equal("当前各实例", ((TabItem)tabs.SelectedItem!).Header);
                Assert.Equal(["East", "0", "4"], Cells(instances, 0).Take(3));
                Assert.Equal(["West", "1", "5"], Cells(instances, 1).Take(3));

                tabs.SelectedIndex = 0;
                players.Clear();
                Sample(0, 0);
                view.Update();
                RefreshLayout();
                Assert.Empty(roster.ItemsSource.Cast<object>());
                Assert.False(roster.IsVisible);
                Assert.Contains(view.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "暂无在线玩家");
            }
            finally { window.Close(); }

            void RefreshLayout()
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
            }
            DataGrid VisibleTable() => Assert.Single(view.GetVisualDescendants().OfType<DataGrid>(), t => t.IsEffectivelyVisible);
            static string[] Cells(DataGrid table, int index)
            {
                var item = table.ItemsSource.Cast<object>().ElementAt(index);
                return table.Columns.Select(c => Assert.IsType<TextBlock>(c.GetCellContent(item)).Text ?? "").ToArray();
            }
        }, CancellationToken.None);
    }
}
