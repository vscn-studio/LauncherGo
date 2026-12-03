using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class BotPage
{
    public static Control Build(ILauncherGoExtensionApi api, RobotService bot, ILauncherGoExtensionUi ui)
    {
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var bindings = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var commands = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var teleports = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var page = IconTabs(("实例联动", "Link", Page(summary, bindings)), ("指令帮助", "BookOpen", Page(commands, Heading("传送点"), teleports)),
            ("日志", "ScrollText", ui.LogView()));
        Action updateStatus = null!;
        var start = ui.AddPageAction("Play", "启动机器人", async () => { await bot.StartAsync(await bot.LoadSettingsAsync()); updateStatus(); });
        var stop = ui.AddPageAction("Square", "停止机器人", async () => { await bot.StopAsync(TimeSpan.FromSeconds(5)); updateStatus(); });
        ui.AddPageAction("Settings", "机器人设置", async () => BotSettingsDrawer.Open(api, ui, bot, await bot.LoadSettingsAsync(), Refresh));
        ui.AddPageAction("RefreshCw", "刷新", Refresh);
        void PaintStatus()
        {
            var runtime = bot.GetCurrentStatus();
            start.IsEnabled = !runtime.IsRunning;
            stop.IsEnabled = runtime.IsRunning;
            summary.Text = !runtime.IsRunning ? "已停止" : runtime.IsConnected ? $"已连接  ·  {runtime.OneBotWsUrl}" : "运行中  ·  等待 OneBot 连接";
        }
        async Task Refresh()
        {
            var settings = await bot.LoadSettingsAsync();
            var profiles = api.Instances.GetProfiles();
            bindings.Content = ui.Table([("实例",140),("绑定群",130),("实例管理员 QQ",130)], settings.ProfileBindings.Select(b =>
                new object?[] { profiles.FirstOrDefault(p => p.Id == b.ProfileId)?.Name ?? b.ProfileId, b.GroupId, b.SuperUserId }), 0, "暂无实例绑定");
            var help = Vs2QQProcessService.BuiltInCommands.Split('\n').Skip(1).Select(line => line.Trim().Split(" - ", 2))
                .Where(parts => parts.Length == 2).Select(parts => new object?[] { parts[0], parts[1] });
            commands.Content = ui.Table([("指令",195),("功能",230)], help.Concat(settings.CustomCommands.Select(c =>
                new object?[] { c.Command, c.MessageType + " · " + c.Content })), 1, "暂无指令");
            teleports.Content = ui.Table([("名称",125),("X",80),("Y",80),("Z",80)],
                settings.TeleportPoints.Select(p => new object?[] { p.Name, p.X, p.Y, p.Z }), 0, "暂无传送点");
            PaintStatus();
        }
        updateStatus = PaintStatus;
        page.AttachedToVisualTree += async (_, _) => { try { await Refresh(); } catch(Exception ex) { summary.Text = ex.Message; } };
        RefreshWhileVisible(page, () => { PaintStatus(); return Task.CompletedTask; }, TimeSpan.FromSeconds(2), ex => summary.Text = ex.Message);
        return page;
    }
}
