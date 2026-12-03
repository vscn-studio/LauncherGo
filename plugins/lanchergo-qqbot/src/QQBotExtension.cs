using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using LauncherGo.QQBot.Views;

namespace LauncherGo.QQBot;

public sealed class QQBotExtension : ILauncherGoExtension
{
    private RobotService? _bot;
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("qqbot", "QQ 机器人", "MessageCircle")];
    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
    {
        _bot = new RobotService(api);
        var settings = await _bot.LoadSettingsAsync(token);
        if (settings.AutoStart) await _bot.StartAsync(settings, token);
    }
    public async Task StopAsync(CancellationToken token)
    {
        if (_bot != null) await _bot.DisposeAsync();
        _bot = null;
    }
    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
        pageId == "qqbot" ? BotPage.Build(api, _bot!, ui) : throw new ArgumentOutOfRangeException(nameof(pageId));
}
