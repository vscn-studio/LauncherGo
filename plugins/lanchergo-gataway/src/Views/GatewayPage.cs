using Avalonia.Controls;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.Gateway.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.Gateway.Views;

internal static class GatewayPage
{
    public static Control Build(GatewayService gateway, ILauncherGoExtensionUi ui)
    {
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var logBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 180 };
        var historyBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var body = new StackPanel { Spacing = 12 };
        var refresh = ui.AddPageAction("RefreshCw", "刷新");
        var configure = ui.AddPageAction("Settings", "配置网关");
        var start = ui.AddPageAction("Play", "启动网关");
        var stop = ui.AddPageAction("Square", "停止网关");

        async Task RenderAsync()
        {
            var settings = await gateway.Settings.LoadAsync();
            var statusSnapshot = gateway.GetStatus();
            var running = statusSnapshot.ListenEndpoint != null;
            start.IsEnabled = !running;
            stop.IsEnabled = running;
            status.Text = running
                ? $"运行中 · {statusSnapshot.ListenEndpoint} · 活跃连接 {statusSnapshot.ActiveConnections} · 接受 {statusSnapshot.Accepted} · 拒绝 {statusSnapshot.Rejected}"
                : $"已停止 · 监听 {settings.ListenAddress}:{settings.ListenPort} · 后端 {settings.Backends.Count}";
            logBox.Text = gateway.GetLogText();
            historyBox.Text = string.Join(Environment.NewLine, gateway.RecentRoutes.Select(x => $"[{x.OccurredAt:HH:mm:ss}] {x.Client} -> {x.Backend} {x.Action} {x.Details}"));
            body.Children.Clear();
            body.Children.Add(Heading("网关状态", null));
            body.Children.Add(new TextBlock { Text = $"客户端→后端 {FormatBytes(statusSnapshot.ClientBytes)} · 后端→客户端 {FormatBytes(statusSnapshot.BackendBytes)} · 失败 {statusSnapshot.Failed}", Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });
            body.Children.Add(Heading("后端", null));
            body.Children.Add(new TextBlock { Text = string.Join(Environment.NewLine, settings.Backends.Select(x => $"{x.Name}  {x.Host}:{x.Port}  {x.State}  权重 {x.Weight}  {(gateway.GetHealthy(x.Id) ? "健康" : "离线")}")), TextWrapping = TextWrapping.Wrap });
            body.Children.Add(Heading("路由历史", null));
            body.Children.Add(historyBox);
            body.Children.Add(Heading("运行日志", null));
            body.Children.Add(logBox);
        }

        start.Click += async (_, _) =>
        {
            start.IsEnabled = false;
            try { await gateway.StartAsync(await gateway.Settings.LoadAsync()); }
            catch (Exception ex) { status.Text = ex.Message; gateway.Log(ex.Message, "Error"); }
            finally { await RenderAsync(); }
        };
        stop.Click += async (_, _) => { stop.IsEnabled = false; await gateway.StopAsync(); await RenderAsync(); };
        refresh.Click += async (_, _) => await RenderAsync();
        configure.Click += (_, _) => _ = GatewaySettingsDrawer.OpenAsync(gateway, ui, status, RenderAsync);
        _ = RenderAsync();
        return Page(status, body);
    }

    private static string FormatBytes(long value) => value switch { < 1024 => value + " B", < 1024 * 1024 => $"{value / 1024d:0.0} KiB", _ => $"{value / 1024d / 1024d:0.0} MiB" };
}
