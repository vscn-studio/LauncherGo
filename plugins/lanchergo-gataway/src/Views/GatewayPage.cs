using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Gateway.Configuration;
using LauncherGo.Gateway.Services;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.Gateway.Views;

internal static class GatewayPage
{
    public static Control Build(ILauncherGoExtensionApi api, GatewayService service, ILauncherGoExtensionUi ui)
    {
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var backends = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var history = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var rowUpdates = new List<Action<TcpGatewayRuntimeStatus>>();
        int displayedRevision = -1;
        DateTimeOffset? lastHistoryEntry = null;
        Func<Task> redraw = null!;
        var add = ui.IconButton("Plus", L("添加后端", "Add backend"), () => Edit(null));
        var page = IconTabs((L("后端", "Backends"), "Server", Page(summary, Heading(L("后端服务器", "Backend servers"), add), backends)),
            (L("路由历史", "Routing history"), "ListClock", Page(history)), (L("日志", "Logs"), "ScrollText", ui.LogView()));
        var start = ui.AddPageAction("Play", L("启动网关", "Start gateway"), async () => { await service.StartAsync(); await redraw(); });
        var stop = ui.AddPageAction("Square", L("停止网关", "Stop gateway"), async () => { await service.StopAsync(); await redraw(); });
        ui.AddPageAction("Settings", L("网关设置", "Gateway settings"), () => { GatewaySettingsDrawer.Open(ui, service, redraw); return Task.CompletedTask; });
        ui.AddPageAction("Package", L("部署重定向模组", "Deploy redirect mod"), async () =>
        {
            var draft = service.Draft();
            var targets = draft.Backends.Where(b => b.ProfileId.Length > 0).Select(b => b.Name);
            if (await ui.ConfirmAsync(L("部署重定向模组", "Deploy redirect mod"), string.Join("、", targets), L("部署", "Deploy")))
            {
                var count = await service.Redirect.DeployAsync(draft, api.Instances.GetProfiles());
                api.Log(L($"已向 {count} 个实例部署重定向模组。", $"Redirect mod deployed to {count} instances."));
            }
        });
        ui.AddPageAction("RefreshCw", L("刷新", "Refresh"), () => redraw());
        Task Edit(string? id)
        {
            GatewaySettingsDrawer.Backend(api, ui, service, id, redraw);
            return Task.CompletedTask;
        }

        async Task Refresh()
        {
            var live = await service.Host.RefreshStatusAsync();
            start.IsEnabled = !live.IsRunning;
            stop.IsEnabled = live.IsRunning;
            summary.Text = live.IsRunning
                ? L($"{live.ListenAddress}  ·  当前连接 {live.ActiveConnections}  ·  已接受 {live.AcceptedConnections}  ·  已拒绝 {live.RejectedConnections}",
                    $"{live.ListenAddress}  ·  Active {live.ActiveConnections}  ·  Accepted {live.AcceptedConnections}  ·  Rejected {live.RejectedConnections}")
                : L("已停止", "Stopped") + $"  ·  {service.ListenAddress}  {live.LastError}";
            if (live.RequiresRestart) summary.Text += L("  ·  重启网关后应用新的监听地址和端口", "  ·  Restart the gateway to apply the new listen address and port");
            if (displayedRevision != service.Revision)
            {
                rowUpdates.Clear();
                var draft = service.Draft();
                backends.Content = ui.Table([(L("名称", "Name"),90),(L("地址", "Address"),126),(L("状态", "Status"),75),(L("权重", "Weight"),50),(L("连接", "Connection"),50),(L("操作", "Actions"),158)],
                    draft.Backends.Select(BuildRow), 0, L("暂无后端", "No backends"));
                displayedRevision = service.Revision;
            }
            foreach (var update in rowUpdates) update(live);
            if (page.SelectedIndex == 1)
            {
                var entries = await service.Host.GetRoutingHistoryAsync();
                var latest = entries.FirstOrDefault()?.OccurredAtUtc;
                if (history.Content == null || latest != lastHistoryEntry)
                {
                    lastHistoryEntry = latest;
                    history.Content = ui.Table([(L("时间", "Time"),148),(L("操作", "Actions"),115),(L("来源", "Source"),92),(L("目标", "Target"),92),(L("详情", "Details"),170)],
                        entries.Select(e => new object?[] { e.OccurredAtUtc.ToLocalTime().ToString("MM-dd HH:mm:ss"),
                            e.Action, e.SourceServerId, e.TargetServerId, e.Details }), 4, L("暂无路由记录", "No routing history"));
                }
            }
        }

        object?[] BuildRow(TcpGatewayBackend backend)
        {
            var state = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var connections = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var stats = ui.IconButton("ChartColumn", L("后端统计", "Backend metrics"), () =>
            {
                if (service.Host.GetCurrentStatus().Backends.FirstOrDefault(b => b.Id == backend.Id) is { } current)
                    ShowStats(ui, current, backend.Name);
                return Task.CompletedTask;
            });
            var transfer = ui.IconButton("ArrowRightLeft", L("玩家转移或疏散", "Transfer player or drain backend"), () =>
            {
                OpenTransfer(api, ui, service, backend, service.Host.GetCurrentStatus(), Refresh);
                return Task.CompletedTask;
            });
            async Task Maintain()
            {
                if (!await ui.ConfirmAsync(L("进入维护", "Enter maintenance"), backend.Name + L(" 将停止接收新玩家，保留已有连接。", " will stop accepting new players and keep existing connections."), L("进入维护", "Enter maintenance"))) return;
                var draft = service.Draft();
                var source = draft.Backends.Single(b => b.Id == backend.Id);
                source.RoutingState = TcpGatewayBackendRoutingState.Draining;
                source.MaintenanceTargetServerId = "";
                await service.SaveAsync(draft);
                await service.Host.RecordRoutingHistoryAsync(new() { Action = "Maintenance", SourceServerId = source.Id, Details = L("后端进入维护模式", "Put backend into maintenance") });
                await Refresh();
            }
            async Task Remove()
            {
                if (!await ui.ConfirmAsync(L("删除后端", "Remove backend"), backend.Name, L("删除", "Remove"), true)) return;
                var draft = service.Draft();
                draft.Backends.RemoveAll(b => b.Id == backend.Id);
                foreach (var other in draft.Backends.Where(b => b.MaintenanceTargetServerId == backend.Id)) other.MaintenanceTargetServerId = "";
                await service.SaveAsync(draft);
                await Refresh();
            }
            var more = backend.RoutingState == TcpGatewayBackendRoutingState.Online
                ? ui.MenuButton(L("更多后端操作", "More backend actions"), ("Wrench", L("进入维护", "Enter maintenance"), Maintain), ("Trash", L("删除后端", "Remove backend"), Remove))
                : ui.MenuButton(L("更多后端操作", "More backend actions"), ("Trash", L("删除后端", "Remove backend"), Remove));
            rowUpdates.Add(live =>
            {
                var current = live.Backends.FirstOrDefault(b => b.Id == backend.Id);
                state.Text = current is { IsHealthy: false, Enabled: true } ? L("不可达", "Unreachable") : StateLabel(backend.RoutingState);
                connections.Text = current?.ActiveConnections.ToString() ?? "—";
                stats.IsEnabled = current != null;
                transfer.IsEnabled = live.IsListening && !live.RequiresRestart && backend.ProfileId.Length > 0;
            });
            return [backend.Name, $"{backend.Host}:{backend.Port}", state, backend.Weight, connections,
                Actions(ui.IconButton("Pencil", L("编辑后端", "Edit backend"), () => Edit(backend.Id)), stats, transfer, more)];
        }
        redraw = Refresh;
        RefreshWhileVisible(page, Refresh, TimeSpan.FromSeconds(3), ex => summary.Text = ex.Message);
        page.SelectionChanged += async (_, e) =>
        {
            if (e.Source != page || page.SelectedIndex != 1) return;
            try { await Refresh(); }
            catch (Exception ex) { history.Content = new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap }; }
        };
        return page;
    }

    internal static string StateLabel(TcpGatewayBackendRoutingState state) => state switch
    {
        TcpGatewayBackendRoutingState.Online => L("接收连接", "Accepting connections"),
        TcpGatewayBackendRoutingState.Draining => L("维护中", "In maintenance"),
        TcpGatewayBackendRoutingState.Disabled => L("已停用", "Disabled"),
        _ => L("离线", "Offline")
    };

    private static void ShowStats(ILauncherGoExtensionUi ui, TcpGatewayBackendRuntimeStatus runtime, string name)
    {
        var s = runtime.Statistics;
        var rows = new (string Label, string Value)[] {
            (L("当前 / 峰值连接", "Current / peak connections"), $"{s.CurrentConnections} / {s.PeakConnections}"), (L("成功 / 失败连接", "Successful / failed connections"), $"{s.EstablishedConnections} / {s.FailedConnections}"),
            (L("建立速率 / 分钟", "Connections established per minute"), $"{s.ConnectionEstablishRatePerMinute:F2}"), (L("失败率", "Failure rate"), $"{s.ConnectionFailureRate:P1}"),
            (L("平均连接延迟", "Average connection latency"), $"{s.AverageBackendConnectLatencyMilliseconds:F1} ms"),
            (L("上传 / 下载总字节", "Total upload / download bytes"), $"{s.ClientToBackendBytes:N0} / {s.BackendToClientBytes:N0}"),
            (L("实时上传 / 下载", "Live upload / download"), $"{s.CurrentClientToBackendMbps:F2} / {s.CurrentBackendToClientMbps:F2} Mbps"),
            (L("峰值上传 / 下载", "Peak upload / download"), $"{s.PeakClientToBackendMbps:F2} / {s.PeakBackendToClientMbps:F2} Mbps"),
            (L("平均上传 / 下载", "Average upload / download"), $"{s.AverageClientToBackendMbps:F2} / {s.AverageBackendToClientMbps:F2} Mbps")
        };
        ui.OpenDrawer(name + L(" · 统计", " · Metrics"), Page(ui.Table([(L("指标", "Metric"),145),(L("数值", "Value"),170)], rows.Select(x => new object?[]{x.Label, x.Value}), 1, ""),
            Heading(L("最近断开", "Last disconnect")), ui.Table([(L("时间", "Time"),140),(L("类型", "Type"),80),(L("详情", "Details"),150)], s.RecentDisconnects.Select(x => new object?[] {
                x.OccurredAtUtc.ToLocalTime().ToString("MM-dd HH:mm:ss"), x.Type, x.Details }), 2, L("暂无记录", "No entries"))));
    }

    private static void OpenTransfer(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, GatewayService service,
        TcpGatewayBackend source, TcpGatewayRuntimeStatus live, Func<Task> refresh)
    {
        var targets = live.Backends.Where(x => x.Id != source.Id && x.IsHealthy && x.RoutingState is TcpGatewayBackendRoutingState.Online or TcpGatewayBackendRoutingState.Draining).ToArray();
        if (targets.Length == 0) throw new InvalidOperationException(L("没有可用的目标后端。", "No destination backend is available."));
        var target = targets.FirstOrDefault(x => x.Id == source.MaintenanceTargetServerId)?.Id ?? targets[0].Id;
        var player = new TextBox();
        bool evacuate = false;
        var mode = Choice([(L("单个玩家", "One player"), false), (L("整服疏散", "Drain all players"), true)], false, v => { evacuate = v; player.IsEnabled = !v; });
        var form = Fields((L("操作", "Actions"),mode),(L("玩家名称或 UID", "Player name or UID"), player),(L("目标服务器", "Destination server"), Choice(targets.Select(x => (x.Name, x.Id)), target, v => target = v)));
        ui.OpenForm(L("转移玩家 · ", "Transfer player · ") + source.Name, form, async () =>
        {
            var now = await service.Host.RefreshStatusAsync();
            if (!now.IsListening || now.RequiresRestart || !now.Backends.Any(x => x.Id == target && x.IsHealthy && x.RoutingState is TcpGatewayBackendRoutingState.Online or TcpGatewayBackendRoutingState.Draining))
                throw new InvalidOperationException(L("目标状态已变化，请刷新后重试。", "The destination state changed. Refresh and try again."));
            string user = player.Text?.Trim() ?? "";
            if (!evacuate && (user.Length == 0 || user.Any(char.IsWhiteSpace) || user.Contains('"'))) throw new InvalidDataException(L("请输入有效的玩家名或 UID。", "Enter a valid player name or UID."));
            if (evacuate && !await ui.ConfirmAsync(L("整服疏散", "Drain all players"), source.Name + " → " + targets.Single(x => x.Id == target).Name, L("疏散", "Drain"))) return;
            var command = evacuate ? $"/launchergateway evacuate {target}" : $"/launchergateway redirect {user} {target}";
            await api.Servers.SendCommandAsync(source.ProfileId, command);
            await service.Host.RecordRoutingHistoryAsync(new() { Action = evacuate ? "Evacuate" : "PlayerRedirect", SourceServerId = source.Id, TargetServerId = target, Details = user });
            await refresh();
        }, L("执行", "Run"));
    }
}
