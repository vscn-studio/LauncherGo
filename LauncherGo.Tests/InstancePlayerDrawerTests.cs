using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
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
                new() { PlayerName = "Alice", PlayerUid = "one", ProfileId = "a", ProfileName = "East", PingMilliseconds = 0, ConnectionState = "Playing", JoinedAtUtc = joined },
                new() { PlayerName = "Alice", PlayerUid = "two", ProfileId = "b", ProfileName = "West" }
            };
            void Sample(int east, int west) => history.Append(new(DateTimeOffset.UtcNow, [
                new("a", "East", east, 4, null, null, null, null),
                new("b", "West", west, 5, null, null, null, null)], 100, 90, 40));
            Sample(1, 2);
            var requests = new List<ServerOnlinePlayerInfo>();
            var view = new InstanceMetricsView(OverviewMetric.Players, history, language, "在线玩家", () => players, (player, _) =>
            {
                requests.Add(player);
                return Task.FromResult(player.ProfileId == "a"
                    ? new ServerBridgeQueryResult { ErrorCode = "unsupported-capability" }
                    : new ServerBridgeQueryResult { Success = true, Data = new JsonObject {
                        ["gameMode"] = "Survival", ["health"] = 12, ["maxHealth"] = 15,
                        ["inventory"] = new JsonArray(new JsonObject { ["name"] = "Flint", ["quantity"] = 2 }) } });
            });
            var window = new Window { Width = 720, Height = 600, Content = view };
            window.Show();
            try
            {
                RefreshLayout();
                var tabs = Assert.Single(view.GetVisualDescendants().OfType<TabControl>());
                Assert.Equal(0, tabs.SelectedIndex);
                var roster = VisibleTable();
                CheckNamePosition(roster.Rows[0]);
                Assert.Contains("profileHeader", roster.Classes);
                Assert.Equal(["玩家", "延迟 (ms)", "实例", "状态", "加入时间"], roster.Children.OfType<ContentControl>()
                    .Select(h => ((DockPanel)h.Content!).Children.OfType<TextBlock>().Single().Text));
                Assert.Equal(["Alice", "0", "East", "Playing", joined.ToLocalTime().ToString("g", language.CurrentCulture)], Cells(roster, 0));
                Assert.Equal(["Alice", "—", "West", "—", "—"], Cells(roster, 1));
                Assert.Contains(view.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "已获取 2 / 3 位在线玩家的名单");

                Assert.Empty(requests);
                void Click(Button button)
                {
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    RefreshLayout();
                }
                var latencyHeader = roster.Children.OfType<ContentControl>().Single(h => Grid.GetColumn(h) == 1);
                var sort = Assert.Single(((DockPanel)latencyHeader.Content!).Children.OfType<Button>());
                Click(sort);
                Assert.Equal(1, Grid.GetRow(roster.Rows[1][0]));
                CheckNamePosition(roster.Rows[1]);
                Click((HyperlinkButton)roster.Rows[1][0].Child!);
                var details = Assert.Single(view.GetVisualDescendants().OfType<OnlinePlayerDetailsView>());
                Assert.Same(players[1], Assert.Single(requests));
                var values = details.GetVisualDescendants().OfType<SelectableTextBlock>().Select(t => t.Text).ToArray();
                Assert.Contains("two", values);
                Assert.Contains("Survival", values);
                Assert.Contains("12 / 15", values);
                Assert.Contains("Flint × 2", values);
                Click(Assert.Single(details.GetVisualDescendants().OfType<HyperlinkButton>()));
                Click((HyperlinkButton)roster.Rows[0][0].Child!);
                details = Assert.Single(view.GetVisualDescendants().OfType<OnlinePlayerDetailsView>());
                Assert.Same(players[0], requests.Last());
                Assert.Contains(details.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == language["QqbotExtendedPlayerInformationIsOffOrUnavailable"]);
                Click(Assert.Single(details.GetVisualDescendants().OfType<HyperlinkButton>()));
                players.Clear();
                players.Add(new() { PlayerName = "Alice", ProfileName = "West", PingMilliseconds = 31 });
                Sample(0, 1);
                view.Update();
                RefreshLayout();
                Assert.Same(roster, VisibleTable());
                Assert.Single(roster.Rows);
                CheckNamePosition(roster.Rows[0]);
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
                Assert.Empty(roster.Rows);
                Assert.False(roster.IsVisible);
                Assert.Contains(view.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "暂无在线玩家");
            }
            finally { window.Close(); }

            void RefreshLayout()
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
            }
            LauncherMainWindow.DetailGrid VisibleTable() =>
                Assert.Single(view.GetVisualDescendants().OfType<LauncherMainWindow.DetailGrid>(), t => t.IsEffectivelyVisible);
            static void CheckNamePosition(Border[] cells)
            {
                var name = cells[0].Child!.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Alice");
                var ping = (TextBlock)cells[1].Child!;
                var start = name.TranslatePoint(default, cells[0])!.Value;
                var adjacent = ping.TranslatePoint(default, cells[0])!.Value;
                var nameCenter = start.X + name.Bounds.Width / 2;
                Assert.InRange(nameCenter - cells[0].Bounds.Width / 2, -1, 1);
                Assert.InRange(start.Y - adjacent.Y, -1, 1);
            }
            static string[] Cells(LauncherMainWindow.DetailGrid table, int index) => table.Rows[index]
                .Select(cell => (cell.Child is HyperlinkButton link ? link.Content?.ToString() : ((TextBlock)cell.Child!).Text) ?? "").ToArray();
        }, CancellationToken.None);
    }
}
