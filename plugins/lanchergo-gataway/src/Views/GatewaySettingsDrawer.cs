using Avalonia.Controls;
using LauncherGo.Gateway.Configuration;
using LauncherGo.Gateway.Services;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.Gateway.Views;

internal static class GatewaySettingsDrawer
{
    public static void Open(ILauncherGoExtensionUi ui, GatewayService service, Func<Task> refresh)
    {
        var draft = service.Draft();
        var allow = new TextBox { Text = draft.AllowListText, AcceptsReturn = true, MinHeight = 68 };
        var block = new TextBox { Text = draft.BlockListText, AcceptsReturn = true, MinHeight = 68 };
        var fields = Fields((L("监听地址", "Listen address"), Input(draft.ListenHost, v => draft.ListenHost = v.Trim())),
            (L("监听端口", "Listen port"), Integer(draft.ListenPort, 1, 65535, v => draft.ListenPort = v)),
            (L("总连接数上限", "Total connection limit"), Integer(draft.MaxConnections, 1, 100000, v => draft.MaxConnections = v)),
            (L("单 IP 连接数上限", "Connection limit per IP"), Integer(draft.MaxConnectionsPerIp, 1, 100000, v => draft.MaxConnectionsPerIp = v)),
            (L("连接超时（秒）", "Connection timeout (seconds)"), Integer(draft.ConnectTimeoutSec, 1, 120, v => draft.ConnectTimeoutSec = v)),
            (L("健康检查间隔（秒）", "Health check interval (seconds)"), Integer(draft.HealthCheckIntervalSec, 1, 300, v => draft.HealthCheckIntervalSec = v)),
            (L("允许的 IP 或 CIDR", "Allowed IPs or CIDRs"), allow), (L("阻止的 IP 或 CIDR", "Blocked IPs or CIDRs"), block));
        fields.Children.Add(Check(L("随扩展启动网关", "Start gateway with the extension"), draft.AutoStart, v => draft.AutoStart = v));
        ui.OpenForm(L("网关设置", "Gateway settings"), fields, async () =>
        {
            draft.AllowListText = allow.Text ?? "";
            draft.BlockListText = block.Text ?? "";
            await service.SaveAsync(draft);
            await refresh();
        });
    }

    public static void Backend(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, GatewayService service, string? id, Func<Task> refresh)
    {
        var draft = service.Draft();
        var backend = id == null ? new TcpGatewayBackend { Host = "127.0.0.1", Port = 42420 }
            : draft.Backends.Single(b => b.Id == id);
        if (id == null) draft.Backends.Add(backend);
        var profiles = api.Instances.GetProfiles().Select(p => (p.Name, p.Id)).Prepend((L("无", "None"), ""));
        var targets = draft.Backends.Where(b => b.Id != backend.Id).Select(b => (b.Name, b.Id)).Prepend((L("无", "None"), ""));
        var fields = Fields((L("名称", "Name"), Input(backend.Name, v => backend.Name = v.Trim())),
            ("Server ID", new SelectableTextBlock { Text = backend.Id }), (L("地址", "Address"), Input(backend.Host, v => backend.Host = v.Trim())),
            (L("端口", "Port"), Integer(backend.Port, 1, 65535, v => backend.Port = v)), (L("权重", "Weight"), Integer(backend.Weight, 0, 100, v => backend.Weight = v)),
            (L("路由状态", "Routing state"), Choice(backend.RoutingStateOptions.Select(v => (GatewayPage.StateLabel(v), v)), backend.RoutingState, v => backend.RoutingState = v)),
            (L("关联实例", "Linked instance"), Choice(profiles, backend.ProfileId, v => backend.ProfileId = v)),
            (L("维护疏散目标", "Maintenance destination"), Choice(targets, backend.MaintenanceTargetServerId, v => backend.MaintenanceTargetServerId = v)));
        ui.OpenForm(id == null ? L("添加后端", "Add backend") : L("编辑后端", "Edit backend"), fields, async () =>
        {
            if (backend.Name.Length == 0) throw new InvalidDataException(L("请输入后端名称。", "Enter a backend name."));
            await service.SaveAsync(draft);
            await refresh();
        });
    }
}
