using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.Gateway.Services;
using LauncherGo.Gateway.Views;

namespace LauncherGo.Gateway;

public sealed class GatewayExtension : ILauncherGoExtension
{
    private GatewayService? _gateway;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("gateway", "TCP 网关", "Network")];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        var gateway = new GatewayService(api);
        _gateway = gateway;
        gateway.Log("TCP 网关扩展已加载。");
        var settings = await gateway.Settings.LoadAsync(cancellationToken);
        if (settings.AutoStart)
        {
            try { await gateway.StartAsync(settings, cancellationToken); }
            catch (Exception ex) { gateway.Log("自动启动网关失败：" + ex.Message, "Error"); }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_gateway is not { } gateway) return;
        await gateway.StopAsync(cancellationToken);
        gateway.Log("TCP 网关扩展已停止。");
        _gateway = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "gateway") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));
        return GatewayPage.Build(_gateway ?? throw new InvalidOperationException("扩展尚未启动。"), ui);
    }
}
