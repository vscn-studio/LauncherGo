using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using LauncherGo.QQBot.Views;

namespace LauncherGo.QQBot;

public sealed class QQBotExtension : ILauncherGoExtension
{
    private RobotFleet? _bot;
    private IDisposable[] _events = [];
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("qqbot", "QQ Bot", "MessageCircle") { ChineseTitle = "QQ 机器人" }];
    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
    {
        _bot = new RobotFleet(api);
        var fleet = _bot;
        Task<bool> Supports(InstanceProfile profile, CancellationToken token) => fleet.SupportsProfileAsync(profile.Id, token);
        _events =
        [
            api.Webhooks.RegisterEvent(new("qqbot.connected", "QQ bot connected", "QQ 机器人已连接"), Supports),
            api.Webhooks.RegisterEvent(new("qqbot.disconnected", "QQ bot disconnected", "QQ 机器人已断开"), Supports)
        ];
        await _bot.StartAsync(token);
    }
    public async Task StopAsync(CancellationToken token)
    {
        try { if (_bot != null) await _bot.DisposeAsync(); }
        finally
        {
            foreach (var registration in _events) registration.Dispose();
            _events = [];
            _bot = null;
        }
    }
    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
        pageId == "qqbot" ? BotPage.Build(api, _bot!, ui) : throw new ArgumentOutOfRangeException(nameof(pageId));
}
