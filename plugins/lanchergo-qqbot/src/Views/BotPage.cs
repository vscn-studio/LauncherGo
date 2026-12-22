using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class BotPage
{
    private sealed record BotChoice(string? ProfileId, string Name)
    {
        public override string ToString() => Name;
    }

    public static Control Build(ILauncherGoExtensionApi api, RobotFleet fleet, ILauncherGoExtensionUi ui)
    {
        var profiles = api.Instances.GetProfiles().Select(p => new BotChoice(p.Id, p.Name)).ToArray();
        var picker = new ComboBox { ItemsSource = profiles.Prepend(new(null, L("共用连接", "Shared connection"))).ToArray(),
            SelectedIndex = 0, MinWidth = 110, MaxWidth = 200, VerticalAlignment = VerticalAlignment.Center };
        RobotService selected = fleet.ForProfile(null);
        bool enabled = true;
        bool embeddingsEnabled = false;
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var bindings = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var commands = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var teleports = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var embeddingsStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8 };
        row.Children.Add(picker);
        summary.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(summary, 1);
        row.Children.Add(summary);
        var page = IconTabs((L("实例联动", "Instance links"), "Link", Page(bindings)),
            (L("指令帮助", "Command help"), "BookOpen", Page(commands, Heading(L("传送点", "Teleport points")), teleports)),
            ("AI Embeddings", "Brain", Page(Heading(L("模组语义搜索索引", "Mod semantic search index")), embeddingsStatus)),
            (L("日志", "Logs"), "ScrollText", ui.LogView()));
        var start = ui.AddPageAction("Play", L("启动机器人", "Start bot"));
        var stop = ui.AddPageAction("Square", L("停止机器人", "Stop bot"));
        start.Click += async (_, _) =>
        {
            try { await selected.StartAsync(); }
            catch (Exception ex) { summary.Text = ex.Message; return; }
            PaintStatus();
        };
        stop.Click += async (_, _) =>
        {
            try { await selected.StopAsync(TimeSpan.FromSeconds(5)); }
            catch (Exception ex) { summary.Text = ex.Message; return; }
            PaintStatus();
        };
        ui.AddPageAction("Settings", L("机器人设置", "Bot settings"), async () =>
        {
            var bot = selected;
            BotSettingsDrawer.Open(api, ui, bot, await bot.LoadSettingsAsync(), Refresh);
        });
        ui.AddPageAction("RefreshCw", L("刷新", "Refresh"), Refresh);
        void PaintStatus()
        {
            var runtime = selected.GetCurrentStatus();
            start.IsEnabled = enabled && !runtime.IsRunning;
            stop.IsEnabled = runtime.IsRunning;
            summary.Text = !enabled ? L("已停用", "Disabled") : !runtime.IsRunning ? L("已停止", "Stopped")
                : runtime.IsConnected ? L("已连接", "Connected") + $" · {runtime.OneBotWsUrl}"
                : L("等待 OneBot 连接", "Waiting for OneBot");
            embeddingsStatus.Text = embeddingsEnabled
                ? selected.GetAiEmbeddingsStatus()
                : L("AI Embeddings 已停用。可在机器人设置中配置模型与数据。", "AI Embeddings is disabled. Configure the model and data in bot settings.");
        }
        async Task Refresh()
        {
            var bot = selected;
            var settings = await bot.LoadSettingsAsync();
            if (bot != selected) return;
            enabled = settings.Enabled;
            embeddingsEnabled = settings.AiEmbeddings.Enabled;
            bindings.Content = ui.Table([(L("实例", "Instance"), 140), (L("群号", "Group ID"), 102),
                (L("群名", "Group name"), 120), (L("实例管理员 QQ", "QQ administrator"), 144)], settings.ProfileBindings.Select(b =>
                new object?[] { profiles.FirstOrDefault(p => p.ProfileId == b.ProfileId)?.Name ?? b.ProfileId,
                    b.GroupId, b.GroupName, b.SuperUserId }), 0, L("暂无实例绑定", "No instance links"));
            var help = Vs2QQProcessService.BuiltInCommands(settings.Ai)
                .Select(command => new object?[] { command.Command, command.Description });
            commands.Content = ui.Table([(L("指令", "Command"),195),(L("功能", "Description"),230)], help.Concat(settings.CustomCommands.Select(c =>
                new object?[] { c.Command, c.MessageType + " · " + c.Content })), 1, L("暂无指令", "No commands"));
            teleports.Content = ui.Table([(L("名称", "Name"),125),("X",80),("Y",80),("Z",80)],
                settings.TeleportPoints.Select(p => new object?[] { p.Name, p.X, p.Y, p.Z }), 0, L("暂无传送点", "No teleport points"));
            embeddingsStatus.Text = settings.AiEmbeddings.Enabled
                ? bot.GetAiEmbeddingsStatus()
                : L("AI Embeddings 已停用。可在机器人设置中配置模型与数据。", "AI Embeddings is disabled. Configure the model and data in bot settings.");
            PaintStatus();
        }
        picker.SelectionChanged += async (_, _) =>
        {
            try
            {
                selected = fleet.ForProfile((picker.SelectedItem as BotChoice)?.ProfileId);
                enabled = false;
                PaintStatus();
                await Refresh();
            }
            catch (Exception ex) { summary.Text = ex.Message; }
        };
        page.AttachedToVisualTree += async (_, _) => { try { await Refresh(); } catch(Exception ex) { summary.Text = ex.Message; } };
        RefreshWhileVisible(page, () => { PaintStatus(); return Task.CompletedTask; }, TimeSpan.FromSeconds(2), ex => summary.Text = ex.Message);
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 8 };
        Grid.SetRow(page, 1);
        root.Children.Add(row);
        root.Children.Add(page);
        return root;
    }
}
