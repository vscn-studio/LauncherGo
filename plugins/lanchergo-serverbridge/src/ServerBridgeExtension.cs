using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.ServerBridge.Services;
using LauncherGo.ServerBridge.Views;

namespace LauncherGo.ServerBridge;

public sealed class ServerBridgeExtension : ILauncherGoExtension
{
    private readonly BridgeSubscriptions _subscriptions = new();
    private ILauncherGoExtensionApi? _api;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("serverbridge", "ServerBridge", "Cable")];

    public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        api.Log("ServerBridge 扩展已启动。");
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _subscriptions.DisposeAsync();
        _api?.Log("ServerBridge 扩展已停止。");
        _api = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "serverbridge") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));
        return ServerBridgePage.Build(api, ui, _subscriptions);
    }
}
