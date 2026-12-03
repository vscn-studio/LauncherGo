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
        var add = ui.IconButton("Plus", "添加后端", () => Edit(null));
        var page = IconTabs(("后端", "Server", Page(summary, Heading("后端服务器", add), backends)),
            ("路由历史", "ListClock", Page(history)), ("日志", "ScrollText", ui.LogView()));
        var start = ui.AddPageAction("Play", "启动网关", async () => { await service.StartAsync(); await redraw(); });
        var stop = ui.AddPageAction("Square", "停止网关", async () => { await service.StopAsync(); await redraw(); });
        ui.AddPageAction("Settings", "网关设置", () => { GatewaySettingsDrawer.Open(ui, service, redraw); return Task.CompletedTask; });
        ui.AddPageAction("Package", "部署重定向模组", async () =>
        {
            var draft = service.Draft();
            var targets = draft.Backends.Where(b => b.ProfileId.Length > 0).Select(b => b.Name);
            if (await ui.ConfirmAsync("部署重定向模组", string.Join("、", targets), "部署"))
                api.Log($"已向 {await service.Redirect.DeployAsync(draft, api.Instances.GetProfiles())} 个实例部署重定向模组。");
        });
        ui.AddPageAction("RefreshCw", "刷新", () => redraw());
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
                ? $"{live.ListenAddress}  ·  当前连接 {live.ActiveConnections}  ·  已接受 {live.AcceptedConnections}  ·  已拒绝 {live.RejectedConnections}"
                : $"已停止  ·  {service.ListenAddress}  {live.LastError}";
            if (live.RequiresRestart) summary.Text += "  ·  重启网关后应用新的监听地址和端口";
            if (displayedRevision != service.Revision)
            {
                rowUpdates.Clear();
                var draft = service.Draft();
                backends.Content = ui.Table([("名称",90),("地址",126),("状态",75),("权重",50),("连接",50),("操作",158)],
                    draft.Backends.Select(BuildRow), 0, "暂无后端");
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
                    history.Content = ui.Table([("时间",148),("操作",115),("来源",92),("目标",92),("详情",170)],
                        entries.Select(e => new object?[] { e.OccurredAtUtc.ToLocalTime().ToString("MM-dd HH:mm:ss"),
                            e.Action, e.SourceServerId, e.TargetServerId, e.Details }), 4, "暂无路由记录");
                }
            }
        }

        object?[] BuildRow(TcpGatewayBackend backend)
        {
            var state = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var connections = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var stats = ui.IconButton("ChartColumn", "后端统计", () =>
            {
                if (service.Host.GetCurrentStatus().Backends.FirstOrDefault(b => b.Id == backend.Id) is { } current)
                    ShowStats(ui, current, backend.Name);
                return Task.CompletedTask;
            });
            var transfer = ui.IconButton("ArrowRightLeft", "玩家转移或疏散", () =>
            {
                OpenTransfer(api, ui, service, backend, service.Host.GetCurrentStatus(), Refresh);
                return Task.CompletedTask;
            });
            async Task Maintain()
            {
                if (!await ui.ConfirmAsync("进入维护", backend.Name + " 将停止接收新玩家，保留已有连接。", "进入维护")) return;
                var draft = service.Draft();
                var source = draft.Backends.Single(b => b.Id == backend.Id);
                source.RoutingState = TcpGatewayBackendRoutingState.Draining;
                source.MaintenanceTargetServerId = "";
                await service.SaveAsync(draft);
                await service.Host.RecordRoutingHistoryAsync(new() { Action = "Maintenance", SourceServerId = source.Id, Details = "后端进入维护模式" });
                await Refresh();
            }
            async Task Remove()
            {
                if (!await ui.ConfirmAsync("删除后端", backend.Name, "删除", true)) return;
                var draft = service.Draft();
                draft.Backends.RemoveAll(b => b.Id == backend.Id);
                foreach (var other in draft.Backends.Where(b => b.MaintenanceTargetServerId == backend.Id)) other.MaintenanceTargetServerId = "";
                await service.SaveAsync(draft);
                await Refresh();
            }
            var more = backend.RoutingState == TcpGatewayBackendRoutingState.Online
                ? ui.MenuButton("更多后端操作", ("Wrench", "进入维护", Maintain), ("Trash", "删除后端", Remove))
                : ui.MenuButton("更多后端操作", ("Trash", "删除后端", Remove));
            rowUpdates.Add(live =>
            {
                var current = live.Backends.FirstOrDefault(b => b.Id == backend.Id);
                state.Text = current is { IsHealthy: false, Enabled: true } ? "不可达" : StateLabel(backend.RoutingState);
                connections.Text = current?.ActiveConnections.ToString() ?? "—";
                stats.IsEnabled = current != null;
                transfer.IsEnabled = live.IsListening && !live.RequiresRestart && backend.ProfileId.Length > 0;
            });
            return [backend.Name, $"{backend.Host}:{backend.Port}", state, backend.Weight, connections,
                Actions(ui.IconButton("Pencil", "编辑后端", () => Edit(backend.Id)), stats, transfer, more)];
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
        TcpGatewayBackendRoutingState.Online => "接收连接",
        TcpGatewayBackendRoutingState.Draining => "维护中",
        TcpGatewayBackendRoutingState.Disabled => "已停用",
        _ => "离线"
    };

    private static void ShowStats(ILauncherGoExtensionUi ui, TcpGatewayBackendRuntimeStatus runtime, string name)
    {
        var s = runtime.Statistics;
        var rows = new (string Label, string Value)[] {
            ("当前 / 峰值连接", $"{s.CurrentConnections} / {s.PeakConnections}"), ("成功 / 失败连接", $"{s.EstablishedConnections} / {s.FailedConnections}"),
            ("建立速率 / 分钟", $"{s.ConnectionEstablishRatePerMinute:F2}"), ("失败率", $"{s.ConnectionFailureRate:P1}"),
            ("平均连接延迟", $"{s.AverageBackendConnectLatencyMilliseconds:F1} ms"),
            ("上传 / 下载总字节", $"{s.ClientToBackendBytes:N0} / {s.BackendToClientBytes:N0}"),
            ("实时上传 / 下载", $"{s.CurrentClientToBackendMbps:F2} / {s.CurrentBackendToClientMbps:F2} Mbps"),
            ("峰值上传 / 下载", $"{s.PeakClientToBackendMbps:F2} / {s.PeakBackendToClientMbps:F2} Mbps"),
            ("平均上传 / 下载", $"{s.AverageClientToBackendMbps:F2} / {s.AverageBackendToClientMbps:F2} Mbps")
        };
        ui.OpenDrawer(name + " · 统计", Page(ui.Table([("指标",145),("数值",170)], rows.Select(x => new object?[]{x.Label, x.Value}), 1, ""),
            Heading("最近断开"), ui.Table([("时间",140),("类型",80),("详情",150)], s.RecentDisconnects.Select(x => new object?[] {
                x.OccurredAtUtc.ToLocalTime().ToString("MM-dd HH:mm:ss"), x.Type, x.Details }), 2, "暂无记录")));
    }

    private static void OpenTransfer(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, GatewayService service,
        TcpGatewayBackend source, TcpGatewayRuntimeStatus live, Func<Task> refresh)
    {
        var targets = live.Backends.Where(x => x.Id != source.Id && x.IsHealthy && x.RoutingState is TcpGatewayBackendRoutingState.Online or TcpGatewayBackendRoutingState.Draining).ToArray();
        if (targets.Length == 0) throw new InvalidOperationException("没有可用的目标后端。");
        var target = targets.FirstOrDefault(x => x.Id == source.MaintenanceTargetServerId)?.Id ?? targets[0].Id;
        var player = new TextBox();
        bool evacuate = false;
        var mode = Choice([("单个玩家", false), ("整服疏散", true)], false, v => { evacuate = v; player.IsEnabled = !v; });
        var form = Fields(("操作",mode),("玩家名称或 UID", player),("目标服务器", Choice(targets.Select(x => (x.Name, x.Id)), target, v => target = v)));
        ui.OpenForm("转移玩家 · " + source.Name, form, async () =>
        {
            var now = await service.Host.RefreshStatusAsync();
            if (!now.IsListening || now.RequiresRestart || !now.Backends.Any(x => x.Id == target && x.IsHealthy && x.RoutingState is TcpGatewayBackendRoutingState.Online or TcpGatewayBackendRoutingState.Draining))
                throw new InvalidOperationException("目标状态已变化，请刷新后重试。");
            string user = player.Text?.Trim() ?? "";
            if (!evacuate && (user.Length == 0 || user.Any(char.IsWhiteSpace) || user.Contains('"'))) throw new InvalidDataException("请输入有效的玩家名或 UID。");
            if (evacuate && !await ui.ConfirmAsync("整服疏散", source.Name + " → " + targets.Single(x => x.Id == target).Name, "疏散")) return;
            var command = evacuate ? $"/launchergateway evacuate {target}" : $"/launchergateway redirect {user} {target}";
            await api.Servers.SendCommandAsync(source.ProfileId, command);
            await service.Host.RecordRoutingHistoryAsync(new() { Action = evacuate ? "Evacuate" : "PlayerRedirect", SourceServerId = source.Id, TargetServerId = target, Details = user });
            await refresh();
        }, "执行");
    }
}
