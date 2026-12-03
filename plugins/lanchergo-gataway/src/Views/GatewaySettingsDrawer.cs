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
        var fields = Fields(("监听地址", Input(draft.ListenHost, v => draft.ListenHost = v.Trim())),
            ("监听端口", Integer(draft.ListenPort, 1, 65535, v => draft.ListenPort = v)),
            ("总连接数上限", Integer(draft.MaxConnections, 1, 100000, v => draft.MaxConnections = v)),
            ("单 IP 连接数上限", Integer(draft.MaxConnectionsPerIp, 1, 100000, v => draft.MaxConnectionsPerIp = v)),
            ("连接超时（秒）", Integer(draft.ConnectTimeoutSec, 1, 120, v => draft.ConnectTimeoutSec = v)),
            ("健康检查间隔（秒）", Integer(draft.HealthCheckIntervalSec, 1, 300, v => draft.HealthCheckIntervalSec = v)),
            ("允许的 IP 或 CIDR", allow), ("阻止的 IP 或 CIDR", block));
        fields.Children.Add(Check("随扩展启动网关", draft.AutoStart, v => draft.AutoStart = v));
        ui.OpenForm("网关设置", fields, async () =>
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
        var profiles = api.Instances.GetProfiles().Select(p => (p.Name, p.Id)).Prepend(("无", ""));
        var targets = draft.Backends.Where(b => b.Id != backend.Id).Select(b => (b.Name, b.Id)).Prepend(("无", ""));
        var fields = Fields(("名称", Input(backend.Name, v => backend.Name = v.Trim())),
            ("Server ID", new SelectableTextBlock { Text = backend.Id }), ("地址", Input(backend.Host, v => backend.Host = v.Trim())),
            ("端口", Integer(backend.Port, 1, 65535, v => backend.Port = v)), ("权重", Integer(backend.Weight, 0, 100, v => backend.Weight = v)),
            ("路由状态", Choice(backend.RoutingStateOptions.Select(v => (GatewayPage.StateLabel(v), v)), backend.RoutingState, v => backend.RoutingState = v)),
            ("关联实例", Choice(profiles, backend.ProfileId, v => backend.ProfileId = v)),
            ("维护疏散目标", Choice(targets, backend.MaintenanceTargetServerId, v => backend.MaintenanceTargetServerId = v)));
        ui.OpenForm(id == null ? "添加后端" : "编辑后端", fields, async () =>
        {
            if (backend.Name.Length == 0) throw new InvalidDataException("请输入后端名称。");
            await service.SaveAsync(draft);
            await refresh();
        });
    }
}
