using Avalonia.Controls;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class BotPage
{
    public static Control Build(BotService bot, ILauncherGoExtensionUi ui)
    {
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var logBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 260 };
        var reload = ui.AddPageAction("RefreshCw", "刷新");
        var configure = ui.AddPageAction("Settings", "配置机器人");
        var start = ui.AddPageAction("Play", "启动机器人");
        var stop = ui.AddPageAction("Square", "停止机器人");

        async Task RefreshAsync()
        {
            var settings = await bot.Settings.LoadAsync();
            var running = bot.IsRunning;
            start.IsEnabled = !running;
            stop.IsEnabled = running;
            status.Text = running
                ? $"运行中 · {(bot.IsConnected ? "OneBot 已连接" : "等待 OneBot 连接")} · 群 {settings.GroupIds.Count}"
                : $"未运行 · WebSocket {settings.WebSocketUrl}";
            logBox.Text = bot.GetLogText();
        }

        start.Click += async (_, _) =>
        {
            start.IsEnabled = false;
            try { await bot.StartAsync(await bot.Settings.LoadAsync()); }
            catch (Exception ex) { status.Text = ex.Message; bot.Log(ex.Message, "Error"); }
            finally { await RefreshAsync(); }
        };
        stop.Click += async (_, _) =>
        {
            stop.IsEnabled = false;
            try { await bot.StopAsync(); }
            catch (Exception ex) { status.Text = ex.Message; bot.Log(ex.Message, "Error"); }
            finally { await RefreshAsync(); }
        };
        reload.Click += async (_, _) => await RefreshAsync();
        configure.Click += (_, _) => _ = BotSettingsDrawer.OpenAsync(bot, ui, status, RefreshAsync);
        _ = RefreshAsync();
        return Page(Heading("运行状态"), status, Heading("机器人日志"), logBox);
    }
}
