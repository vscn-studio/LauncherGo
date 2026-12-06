using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IAutomationSettingsService _automationSettings;
    private readonly IAutomationService _automation;
    private readonly IAutomationHistory _automationHistory;
    private readonly IPlayerReviewService _playerReview;
    private readonly DetailLayout _scheduleLayout = new() { Hidden = { 1, 2 } }; // Instance ID and directory
    private readonly DetailLayout _playerLayout = new() { Hidden = { 1 } };      // Created
    private bool _showPlayers;
    private readonly DispatcherTimer _administrationTimer = new() { Interval = TimeSpan.FromSeconds(15) };
    private CancellationTokenSource? _administrationRead;
    private int _drawerGeneration;
    private LogBrowserView? _scopedLogs;
    private IReadOnlyList<ReviewedPlayer> _players = [];
    private IReadOnlyList<ScheduleRow> _schedules = [];
    private string? _administrationMessage;
    private sealed record ScheduleRow(InstanceProfile Profile, AutomationSettings Settings, string Path, DateTime? Last);

    private async Task ReloadScheduledProfilesAsync()
    {
        try { await Task.Run(() => _automation.ReloadAsync()); }
        catch (Exception ex) { Report(L("加载计划任务失败", "Could not load schedules"), ex.Message, isError: true); }
    }

    private void OpenAdministrationPage(object? sender)
    {
        StopAdministrationPage();
        _showPlayers = sender == PlayersNav;
        AdministrationPage.IsVisible = _showPlayers || sender == SchedulesNav;
        if (!AdministrationPage.IsVisible) return;
        _players = [];
        _schedules = [];
        _administrationMessage = L("正在读取…", "Loading…");
        AdministrationSearch.Clear();
        UpdateAdministrationLanguage();
        _administrationTimer.Tick += OnAdministrationTimer;
        _administrationTimer.Start();
        _ = RefreshAdministrationAsync();
    }

    private void StopAdministrationPage()
    {
        _administrationRead?.Cancel();
        _administrationRead = null;
        _administrationTimer.Stop();
        _administrationTimer.Tick -= OnAdministrationTimer;
    }

    private void UpdateAdministrationLanguage()
    {
        AdministrationTitle.Text = _showPlayers ? L("玩家", "Players") : L("计划任务", "Scheduled tasks");
        AdministrationSearch.PlaceholderText = _showPlayers ? L("搜索玩家或实例", "Search players or instances") : L("搜索计划任务", "Search scheduled tasks");
        RenderAdministration();
    }

    private void OnAdministrationSearch(object? sender, TextChangedEventArgs e) => RenderAdministration();
    private void OnRefreshAdministration(object? sender, RoutedEventArgs e) => _ = RefreshAdministrationAsync();
    private void OnAdministrationTimer(object? sender, EventArgs e)
    {
        if (AdministrationPage.IsEffectivelyVisible && _administrationRead == null) _ = RefreshAdministrationAsync();
    }

    private async Task RefreshAdministrationAsync()
    {
        if (!AdministrationPage.IsVisible) return;
        _administrationRead?.Cancel();
        using var load = new CancellationTokenSource();
        _administrationRead = load;
        var profiles = _profiles.ToArray();
        try
        {
            if (_showPlayers)
            {
                var players = await Task.Run(() => _playerReview.Read(profiles, load.Token), load.Token);
                load.Token.ThrowIfCancellationRequested();
                _players = players;
            }
            else
            {
                var schedules = await Task.Run(async () =>
                {
                    var rows = new List<ScheduleRow>();
                    foreach (var profile in profiles)
                    {
                        var settings = await _automationSettings.LoadAsync(profile, load.Token);
                        rows.Add(new(profile, settings, _automationSettings.GetSettingsPath(profile), _automationHistory.LastExecution(profile)));
                    }
                    return rows;
                }, load.Token);
                load.Token.ThrowIfCancellationRequested();
                _schedules = schedules;
            }
            _administrationMessage = null;
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested) { return; }
        catch (Exception ex) { if (!load.IsCancellationRequested) _administrationMessage = ex.Message; }
        finally { if (_administrationRead == load) _administrationRead = null; }
        if (!load.IsCancellationRequested) RenderAdministration();
    }

    private void RenderAdministration()
    {
        if (AdministrationTable == null || !AdministrationPage.IsVisible) return;
        var query = AdministrationSearch.Text?.Trim() ?? "";
        var table = _showPlayers ? PlayerTable(query) : ScheduleTable(query);
        if (_administrationMessage != null || table.RowDefinitions.Count == 1)
            AddTableMessage(table, _administrationMessage ?? (query.Length > 0 ? L("没有匹配项", "No matches") :
                _showPlayers ? L("暂无玩家记录", "No player records") : L("暂无实例", "No instances")));
        AdministrationTable.Content = table;
    }

    private static readonly (string Light, string Dark)[] TagColors =
        [("#206447", "#ABE0BD"), ("#2255A5", "#ACCBFF"), ("#864821", "#F5C29C"),
         ("#725299", "#D5BBEF"), ("#12676D", "#9EDBE0"), ("#94485C", "#F1BECE"), ("#5F651F", "#DAE39B")];

    private WrapPanel Tags(IEnumerable<(string Text, int Color)> items)
    {
        var panel = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        var labels = new List<string>();
        foreach (var (label, index) in items)
        {
            var (light, dark) = TagColors[index % TagColors.Length];
            var text = new TextBlock { Text = label, FontSize = 12 };
            var pill = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(7, 1),
                Margin = new Thickness(0, 2, 4, 2), Child = text };
            void Paint()
            {
                var color = Color.Parse(pill.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark ? dark : light);
                text.Foreground = new SolidColorBrush(color);
                pill.Background = new SolidColorBrush(Color.FromArgb(32, color.R, color.G, color.B));
            }
            pill.ActualThemeVariantChanged += (_, _) => Paint();
            Paint();
            panel.Children.Add(pill);
            labels.Add(label);
        }
        panel.Tag = string.Join(", ", labels);
        return panel;
    }

    private IEnumerable<(string Text, int Color, int Count)> EnabledTasks(AutomationSettings s)
    {
        if (s.RestartSchedulerEnabled) yield return (L("开关服", "Power"), 0, s.ActionWindows.Count(w => w.Enabled));
        if (s.BackupEnabled || s.RestartSchedulerEnabled && s.BackupBeforeShutdown)
            yield return (L("备份", "Backup"), 1, (s.BackupEnabled ? s.BackupSchedules.Count(b => b.Enabled) : 0) +
                (s.RestartSchedulerEnabled && s.ActionWindows.Any(w => w.Enabled) && s.BackupBeforeShutdown ? 1 : 0));
        if (s.BroadcastEnabled) yield return (L("广播", "Broadcast"), 2, s.BroadcastMessages.Count(b => b.Enabled));
        if (s.CommandEnabled) yield return (L("命令", "Command"), 3, s.ScheduledCommands.Count(b => b.Enabled && b.Schedule?.Enabled != false));
        if (s.ExportLogEnabled || s.RestartSchedulerEnabled && s.ExportBeforeShutdown)
            yield return (L("日志导出", "Export"), 4, (s.ExportLogEnabled ? s.ExportTimes.Count : 0) +
                (s.RestartSchedulerEnabled && s.ActionWindows.Any(w => w.Enabled) && s.ExportBeforeShutdown ? 1 : 0));
        if (s.ClearCacheBeforeStart) yield return (L("清理缓存", "Cache"), 5, 1);
        if (s.AutomationScriptsEnabled) yield return (L("脚本", "Script"), 6, s.AutomationScripts.Count(b => b.Enabled));
    }

    private Grid ScheduleTable(string query)
    {
        var table = CreateDetailTable(_scheduleLayout, (L("名称","Name"), 146), (L("实例ID","Instance ID"), 135),
            (L("目录","Directory"), 184), (L("任务数量","Tasks"), 90), (L("最近执行","Last run"), 146),
            (L("状态","Status"), 174), (L("操作","Actions"), 114));
        foreach (var row in _schedules)
        {
            var p = row.Profile;
            var active = EnabledTasks(row.Settings).Where(t => t.Count > 0).ToArray();
            if (!string.Join(' ', p.Name, p.Id, row.Path, string.Join(' ', active.Select(t => t.Text))).Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            var edit = TableIconButton(LucideIconKind.Pencil, L("配置计划任务", "Edit scheduled tasks"));
            edit.Click += (_, _) => _ = OpenScheduleEditorAsync(p);
            var terminal = DetailButton(LucideIconKind.Terminal, L("计划任务终端", "Task terminal"), null);
            var logs = TableIconButton(LucideIconKind.ScrollText, L("计划任务日志", "Task logs"));
            logs.Click += (_, _) => OpenScopedLogs(p.Name + " · " + L("计划任务日志", "Task logs"), [p], _ => _automationHistory.Read(p));
            AddDetailRow(table, p.Name, CopyCell(CreateProfileText(p.Id), L("复制实例 ID","Copy instance ID")),
                DirectoryCell(row.Path, Path.GetDirectoryName(row.Path)), active.Sum(t => t.Count),
                DateCell(row.Last), active.Length == 0 ? CreateProfileText("—") : Tags(active.Select(t => (t.Text, t.Color))),
                Actions(edit, terminal, logs));
        }
        return table;
    }

    private static TextBlock DateCell(DateTime? time)
    {
        var text = CreateProfileText(time?.ToString("yyyy-MM-dd HH:mm") ?? "—");
        text.Tag = time;
        return text;
    }

    private Grid PlayerTable(string query)
    {
        var table = CreateDetailTable(_playerLayout, (L("名称","Name"), 147), (L("创建于","Created"), 142),
            (L("更新于","Updated"), 142), (L("游戏时间","Play time"), 105), (L("成功率","Join rate"), 100),
            (L("实例","Instances"), 146), (L("操作","Actions"), 138));
        foreach (var p in _players)
        {
            if (!p.Names.Append(p.Name).Append(p.Uid ?? "").Concat(p.Instances.SelectMany(i => new[] { i.Name, i.Id }))
                    .Any(s => s.Contains(query, StringComparison.OrdinalIgnoreCase))) continue;
            var delete = PlayerDeleteButton(p);
            var ban = DetailSwitch(p.Banned, L("禁止进入服务器", "Block server access"));
            ban.IsEnabled = p.Uid != null;
            ban.Click += async (_, _) =>
            {
                ban.IsEnabled = false;
                await RunAction(L("更改玩家禁入状态", "Change player access") + " · " + p.Name,
                    () => _playerReview.SetBannedAsync(p, ban.IsChecked == true));
                await RefreshAdministrationAsync();
            };
            var logs = TableIconButton(LucideIconKind.ScrollText, L("玩家日志", "Player logs"));
            logs.Click += (_, _) => OpenScopedLogs(p.Name + " · " + L("玩家日志", "Player logs"), p.Instances,
                token => _playerReview.ReadLogs(p, token), includeLauncher: p.Uid != null);
            var duration = CreateProfileText($"{(int)p.GameTime.TotalHours} h {p.GameTime.Minutes} min");
            duration.Tag = p.GameTime;
            var rate = CreateProfileText(p.Attempts > 0 ? $"{(double)p.Joins / p.Attempts:P0} ({p.Joins}/{p.Attempts})" : "—");
            rate.Tag = p.Attempts == 0 ? -1d : (double)p.Joins / p.Attempts;
            var name = CreateProfileText(p.Name);
            if (p.Uid != null) ToolTip.SetTip(name, p.Uid);
            name.Tag = p.Name;
            AddDetailRow(table, name, DateCell(p.Created), DateCell(p.Updated), duration, rate,
                Tags(p.Instances.Select(i => (i.Name, i.Id.Aggregate(0, (hash, c) => (hash * 31 + c) % 997)))),
                Actions(delete, ban, logs));
        }
        return table;
    }

    private void OpenAdministrationDrawer(string title, Control content, Button? primaryAction = null)
    {
        CloseInstanceDrawers();
        NotificationPanel.IsVisible = false;
        AdministrationDrawerTitle.Text = title;
        AdministrationDrawerContent.Content = content;
        if (primaryAction != null)
        {
            primaryAction.MinWidth = 92;
            primaryAction.Height = 32;
            primaryAction.Theme = (Avalonia.Styling.ControlTheme)this.FindResource("PrimaryActionButton")!;
            AdministrationDrawerPrimary.Content = primaryAction;
            AdministrationDrawerFooter.IsVisible = true;
        }
        AdministrationDrawer.IsVisible = true;
    }

    private void OpenScopedLogs(string title, IReadOnlyList<InstanceProfile> profiles, Func<CancellationToken, IReadOnlyList<LogEntry>> read, bool includeLauncher = false)
    {
        var view = new LogBrowserView();
        OpenAdministrationDrawer(title, view);
        _scopedLogs = view;
        view.StartScoped(profiles, read, includeLauncher);
    }

    private Button PlayerDeleteButton(ReviewedPlayer player)
    {
        var scope = player.Uid == null ?
            L("清除该名称在此实例的审查历史。", "Clear the review history for this name in this instance.") :
            L("删除各实例中的原生玩家档案、存档角色和背包，并清除审查历史。原始日志和历史备份将保留。",
              "Delete the native player records, characters, inventories and review history across instances. Raw logs and backups are retained.");
        return DeleteButton(L("删除玩家数据", "Delete player data"), string.Join(Environment.NewLine, player.Name, player.Uid, scope), async () =>
        {
            await _playerReview.DeleteAsync(player, _profiles.ToArray());
            CloseAdministrationDrawer();
            await RefreshAdministrationAsync();
        });
    }

    private void OnCloseAdministrationDrawer(object? sender, RoutedEventArgs e) => CloseAdministrationDrawer();
    private void CloseAdministrationDrawer()
    {
        _drawerGeneration++;
        CloseServerReport();
        CloseInstanceMetrics();
        if (_previousAdministrationWidth is { } previousWidth)
        {
            _scheduleEditorWidth = AdministrationDrawer.DrawerWidth;
            AdministrationDrawer.DrawerWidth = previousWidth;
            _previousAdministrationWidth = null;
            if (_restoreScheduleSidebar) SetSidebarCollapsed(false);
            _restoreScheduleSidebar = false;
        }
        _scopedLogs?.Close();
        _scopedLogs = null;
        AdministrationDrawer.IsVisible = false;
        AdministrationDrawerContent.Content = null;
        AdministrationDrawerPrimary.Content = null;
        AdministrationDrawerFooter.IsVisible = false;
        AdministrationDrawerCancel.IsEnabled = true;
    }
}
