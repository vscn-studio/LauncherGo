using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

internal sealed partial class InstanceMetricsView
{
    private readonly ScrollViewer _playersScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly ScrollViewer _instancesScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };

    private void BuildPlayerTables(string title)
    {
        string T(string key) => _language[key];
        var sort = T("CommonSort");
        _playersTable = LauncherMainWindow.CreateMetricTable(sort,
            (T("AuthPlayersHeaderName"), 160), (T("QqbotLatency") + " (ms)", 100), (T("InstanceMenuTitle"), 140),
            (T("ModHeaderStatus"), 112), (T("QqbotJoined"), 158));
        _instancesTable = LauncherMainWindow.CreateMetricTable(sort,
            (T("SaveIdeColName"), 160), (title, 100), (T("MetricsPeakPlayers"), 100), ("CPU (%)", 100), ("RAM (MiB)", 110));
        AutomationProperties.SetName(_playersTable, title);
        AutomationProperties.SetName(_instancesTable, _tableHeading.Text);
        _playersScroll.Content = _playersTable;
        _instancesScroll.Content = _instancesTable;
    }

    private Border[] MetricRow(LauncherMainWindow.DetailGrid table, int index)
    {
        if (index < table.Rows.Count) return table.Rows[index];
        var values = new object?[table.ColumnDefinitions.Count];
        if (table == _playersTable)
        {
            var name = new HyperlinkButton
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0)
            };
            name.Click += (_, _) => { if (name.Tag is ServerOnlinePlayerInfo player) OpenPlayerDetails(player); };
            values[0] = name;
        }
        return LauncherMainWindow.AddDetailRow(table, values);
    }

    private void SetCell(Border cell, IComparable? value, string? format = null)
    {
        cell.Tag = value;
        var text = value is IFormattable number ? number.ToString(format, _language.CurrentCulture) : value?.ToString();
        ((TextBlock)cell.Child!).Text = string.IsNullOrWhiteSpace(text) ? "—" : text;
    }

    private static void FinishRows(LauncherMainWindow.DetailGrid table, int count)
    {
        while (table.Rows.Count > count)
        {
            int last = table.Rows.Count - 1;
            foreach (var cell in table.Rows[last]) table.Children.Remove(cell);
            table.Rows.RemoveAt(last);
            table.RowDefinitions.RemoveAt(last + 1);
        }
        table.SortRows();
        table.IsVisible = count > 0;
    }

    private void ShowPlayers(InstanceMetricSample? sample)
    {
        var players = _getPlayers();
        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var cells = MetricRow(_playersTable!, i);
            var link = (HyperlinkButton)cells[0].Child!;
            link.Content = player.PlayerName;
            link.Tag = player;
            cells[0].Tag = player.PlayerName;
            SetCell(cells[1], player.PingMilliseconds);
            SetCell(cells[2], player.ProfileName);
            SetCell(cells[3], player.ConnectionState);
            SetCell(cells[4], player.JoinedAtUtc?.ToLocalTime(), "g");
        }
        FinishRows(_playersTable!, players.Count);
        var instances = sample?.Instances ?? [];
        for (int i = 0; i < instances.Count; i++)
        {
            var instance = instances[i];
            var cells = MetricRow(_instancesTable!, i);
            SetCell(cells[0], instance.Name);
            SetCell(cells[1], instance.Players);
            SetCell(cells[2], instance.PeakPlayers);
            SetCell(cells[3], instance.Cpu, "0.##");
            SetCell(cells[4], instance.MemoryMiB, "N1");
        }
        FinishRows(_instancesTable!, instances.Count);
        _rosterMessage.Text = sample?.Players > players.Count ? _language.Format("MetricsPlayerNamesAvailable", players.Count, sample.Players)
            : players.Count == 0 && sample?.Running > 0 ? _language["ServermapNoPlayersOnline"] : null;
        _rosterMessage.IsVisible = _rosterMessage.Text != null;
    }

    private void OpenPlayerDetails(ServerOnlinePlayerInfo player)
    {
        if (_playerDetails != null) return;
        _playerDetails = new OnlinePlayerDetailsView(player, _language, _queryPlayer, () =>
        {
            _pages.Children.Remove(_playerDetails!);
            _playerDetails = null;
            _pages.Children[0].IsVisible = true;
        });
        _pages.Children[0].IsVisible = false;
        _pages.Children.Add(_playerDetails);
    }
}
