using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerMap.Views;

internal static class MapSettingsDrawer
{
    public static async Task OpenAsync(InstanceProfile profile, ServerMapService map, ILauncherGoExtensionUi ui, Func<Task> refresh, Action<string> report)
    {
        var draft = await map.LoadSettingsAsync(profile);
        var cert = PathField(ui, draft.CertificatePath, "选择证书", v => draft.CertificatePath = v);
        var key = PathField(ui, draft.PrivateKeyPath, "选择私钥", v => draft.PrivateKeyPath = v);
        cert.IsEnabled = key.IsEnabled = draft.UseHttps;
        var schema = Check("使用 HTTPS", draft.UseHttps, v => { draft.UseHttps = v; cert.IsEnabled = key.IsEnabled = v; });
        var web = Fields(("监听地址", Input(draft.ListenAddress, v => draft.ListenAddress = v.Trim())),
            ("网页端口", Integer(draft.ListenPort, 1, 65535, v => draft.ListenPort = v)), ("公开地址", Input(draft.PublicUrl, v => draft.PublicUrl = v.Trim())),
            ("网页目录", PathField(ui, draft.WebRoot, "选择网页目录", v => draft.WebRoot = v, true)),
            ("状态刷新间隔（秒）", Integer(draft.RefreshSeconds, 2, 300, v => draft.RefreshSeconds = v)));
        web.Children.Insert(0, Check("启用地图", draft.Enabled, v => draft.Enabled = v));
        web.Children.Add(Check("随扩展启动此实例的地图", draft.AutoStart, v => draft.AutoStart = v));
        var tls = Fields(("证书 PEM", cert), ("私钥 PEM", key));
        tls.Children.Insert(0, schema);
        var backend = Fields(("游戏后端端口", Integer(draft.BackendPort, 1, 65535, v => draft.BackendPort = v)),
            ("后端令牌", Input(draft.BackendToken, v => draft.BackendToken = v.Trim(), true)));
        ui.OpenForm("地图设置 · " + profile.Name, IconTabs(("网页", "Globe", web), ("HTTPS", "Lock", tls), ("游戏后端", "Server", backend)), async () =>
        {
            if (!System.Net.IPAddress.TryParse(draft.ListenAddress, out _)) throw new InvalidDataException("请输入有效的监听 IP 地址。");
            if (draft.BackendPort == draft.ListenPort) throw new InvalidDataException("网页和游戏后端需要使用不同端口。");
            if (!await map.ValidateCertificateAsync(profile, draft)) throw new InvalidDataException("证书或私钥无效，请检查文件和有效期。");
            await map.SaveSettingsAsync(profile, draft);
            report(map.GetStatus(profile).IsRunning ? "已保存配置，重启地图网页服务后生效。" : "已保存地图配置 · " + profile.Name);
            await refresh();
        });
    }
}
