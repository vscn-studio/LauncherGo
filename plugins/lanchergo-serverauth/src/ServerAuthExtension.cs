using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerAuth.Views;

namespace LauncherGo.ServerAuth;

public sealed class ServerAuthExtension : ILauncherGoExtension
{
    private ILauncherGoExtensionApi? _api;
    private IDisposable? _event;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("serverauth", "ServerAuth", "ShieldCheck") { ChineseTitle = "服务器认证" }];

    public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        _event = api.Webhooks.RegisterEvent(new("serverauth.authenticated", "Player authenticated", "玩家认证成功") { FromServerBridge = true },
            async (profile, token) => await api.Authentication.GetAuthModEnabledAsync(profile, token) &&
                                      (await api.Authentication.LoadSettingsAsync(profile, token)).Enabled);
        api.Log(ExtensionLayout.L("ServerAuth 扩展已启动。", "ServerAuth extension started."));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _event?.Dispose();
        _event = null;
        _api?.Log(ExtensionLayout.L("ServerAuth 扩展已停止。", "ServerAuth extension stopped."));
        _api = null;
        return Task.CompletedTask;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "serverauth") throw new ArgumentOutOfRangeException(nameof(pageId));
        return ServerAuthPage.Build(api, ui);
    }
}
