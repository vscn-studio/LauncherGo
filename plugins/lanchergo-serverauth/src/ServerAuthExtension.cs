using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.ServerAuth.Views;

namespace LauncherGo.ServerAuth;

public sealed class ServerAuthExtension : ILauncherGoExtension
{
    private ILauncherGoExtensionApi? _api;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("serverauth", "ServerAuth", "ShieldCheck")];

    public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        api.Log("ServerAuth 扩展已启动。");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _api?.Log("ServerAuth 扩展已停止。");
        _api = null;
        return Task.CompletedTask;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "serverauth") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));
        return ServerAuthPage.Build(api, ui);
    }
}
