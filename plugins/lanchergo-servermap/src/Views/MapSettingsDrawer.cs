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
        var cert = PathField(ui, draft.CertificatePath, L("选择证书", "Choose certificate"), v => draft.CertificatePath = v);
        var key = PathField(ui, draft.PrivateKeyPath, L("选择私钥", "Choose private key"), v => draft.PrivateKeyPath = v);
        cert.IsEnabled = key.IsEnabled = draft.UseHttps;
        var schema = Check(L("使用 HTTPS", "Use HTTPS"), draft.UseHttps, v => { draft.UseHttps = v; cert.IsEnabled = key.IsEnabled = v; });
        var web = Fields((L("监听地址", "Listen address"), Input(draft.ListenAddress, v => draft.ListenAddress = v.Trim())),
            (L("网页端口", "Web port"), Integer(draft.ListenPort, 1, 65535, v => draft.ListenPort = v)), (L("公开地址", "Public URL"), Input(draft.PublicUrl, v => draft.PublicUrl = v.Trim())),
            (L("网页目录", "Web directory"), PathField(ui, draft.WebRoot, L("选择网页目录", "Choose web directory"), v => draft.WebRoot = v, true)),
            (L("状态刷新间隔（秒）", "Status refresh interval (seconds)"), Integer(draft.RefreshSeconds, 2, 300, v => draft.RefreshSeconds = v)));
        web.Children.Insert(0, Check(L("启用地图", "Enable map"), draft.Enabled, v => draft.Enabled = v));
        web.Children.Add(Check(L("随扩展启动此实例的地图", "Start this instance's map with the extension"), draft.AutoStart, v => draft.AutoStart = v));
        var tls = Fields((L("证书 PEM", "Certificate PEM"), cert), (L("私钥 PEM", "Private key PEM"), key));
        tls.Children.Insert(0, schema);
        var backend = Fields((L("游戏后端端口", "Game backend port"), Integer(draft.BackendPort, 1, 65535, v => draft.BackendPort = v)),
            (L("后端令牌", "Backend token"), Input(draft.BackendToken, v => draft.BackendToken = v.Trim(), true)));
        ui.OpenForm(L("地图设置 · ", "Map settings · ") + profile.Name, IconTabs((L("网页", "Web"), "Globe", web), ("HTTPS", "Lock", tls), (L("游戏后端", "Game backend"), "Server", backend)), async () =>
        {
            if (!System.Net.IPAddress.TryParse(draft.ListenAddress, out _)) throw new InvalidDataException(L("请输入有效的监听 IP 地址。", "Enter a valid listen IP address."));
            if (draft.BackendPort == draft.ListenPort) throw new InvalidDataException(L("网页和游戏后端需要使用不同端口。", "Use separate ports for the web host and game backend."));
            if (!await map.ValidateCertificateAsync(profile, draft)) throw new InvalidDataException(L("证书或私钥无效，请检查文件和有效期。", "Check that the certificate and private key are valid and current."));
            await map.SaveSettingsAsync(profile, draft);
            report(map.GetStatus(profile).IsRunning ? L("已保存配置，重启地图网页服务后生效。", "Settings saved. Restart the web host to apply them.") : L("已保存地图配置 · ", "Map settings saved · ") + profile.Name);
            await refresh();
        });
    }
}
