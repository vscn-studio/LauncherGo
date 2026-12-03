using Avalonia.Controls;
using LauncherGo.Gateway.Services;
using LauncherGo.Gateway.Views;
using LauncherGo.PluginSdk;
using LauncherGo.Domains.Models;

namespace LauncherGo.Gateway;

public sealed class GatewayExtension : ILauncherGoExtension
{
    private GatewayService? _gateway;
    private IDisposable[] _events = [];
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("gateway", "TCP Gateway", "Network") { ChineseTitle = "TCP 网关" }];
    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
    {
        _gateway = new GatewayService(api);
        var gateway = _gateway;
        Task<bool> Supports(InstanceProfile profile, CancellationToken token) => Task.FromResult(gateway.Supports(profile.Id));
        _events =
        [
            api.Webhooks.RegisterEvent(new("gateway.started", "Gateway started", "网关已启动"), Supports),
            api.Webhooks.RegisterEvent(new("gateway.stopped", "Gateway stopped", "网关已停止"), Supports)
        ];
        await _gateway.InitializeAsync(token);
    }
    public async Task StopAsync(CancellationToken token)
    {
        try { if (_gateway != null) await _gateway.StopAsync(token); }
        finally
        {
            foreach (var registration in _events) registration.Dispose();
            _events = [];
            _gateway = null;
        }
    }
    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
        pageId == "gateway" ? GatewayPage.Build(api, _gateway!, ui) : throw new ArgumentOutOfRangeException(nameof(pageId));
}
