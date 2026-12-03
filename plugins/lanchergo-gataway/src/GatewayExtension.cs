using Avalonia.Controls;
using LauncherGo.Gateway.Services;
using LauncherGo.Gateway.Views;
using LauncherGo.PluginSdk;

namespace LauncherGo.Gateway;

public sealed class GatewayExtension : ILauncherGoExtension
{
    private GatewayService? _gateway;
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("gateway", "TCP 网关", "Network")];
    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
    {
        _gateway = new GatewayService(api);
        await _gateway.InitializeAsync(token);
    }
    public async Task StopAsync(CancellationToken token)
    {
        if (_gateway != null) await _gateway.Host.StopAsync(TimeSpan.FromSeconds(5), token);
        _gateway = null;
    }
    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
        pageId == "gateway" ? GatewayPage.Build(api, _gateway!, ui) : throw new ArgumentOutOfRangeException(nameof(pageId));
}
