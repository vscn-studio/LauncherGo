using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using LauncherGo.QQBot.Views;

namespace LauncherGo.QQBot;

public sealed class QQBotExtension : ILauncherGoExtension
{
    private BotService? _bot;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("qqbot", "QQ 机器人", "MessageCircle")];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        var bot = new BotService(api);
        _bot = bot;
        bot.Log("QQ 机器人扩展已加载。 ");
        var settings = await bot.Settings.LoadAsync(cancellationToken);
        if (settings.AutoStart)
        {
            try { await bot.StartAsync(settings, cancellationToken); }
            catch (Exception ex) { bot.Log("自动启动失败：" + ex.Message, "Error"); }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_bot is not { } bot) return;
        await bot.StopAsync(cancellationToken);
        bot.Log("QQ 机器人扩展已停止。");
        _bot = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "qqbot") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));
        return BotPage.Build(_bot ?? throw new InvalidOperationException("扩展尚未启动。"), ui);
    }
}
