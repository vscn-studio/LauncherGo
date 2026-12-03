using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class BotSettingsDrawer
{
    public static void Open(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, RobotService bot, RobotSettings draft, Func<Task> refresh)
    {
        var groups = new TextBox { Text = string.Join(", ", draft.BoundGroupIds) };
        var admins = new TextBox { Text = string.Join(", ", draft.SuperUsers) };
        var general = Fields(("WebSocket 地址", Input(draft.OneBotWsUrl, v => draft.OneBotWsUrl = v.Trim())),
            ("Access Token", Input(draft.AccessToken ?? "", v => draft.AccessToken = v, true)),
            ("重连间隔（秒）", Integer(draft.ReconnectIntervalSec, 1, 300, v => draft.ReconnectIntervalSec = v)),
            ("全局群号", groups), ("全局管理员 QQ", admins),
            ("玩家绑定数据库", PathField(ui, draft.DatabasePath, "选择 SQLite 数据库", v => draft.DatabasePath = v.Trim())),
            ("文本编码", Input(draft.DefaultEncoding, v => draft.DefaultEncoding = v.Trim())),
            ("回退编码", Input(draft.FallbackEncoding, v => draft.FallbackEncoding = v.Trim())));
        general.Children.Add(Check("随扩展启动机器人", draft.AutoStart, v => draft.AutoStart = v));
        general.Children.Add(Check("启用玩家绑定", draft.EnablePlayerBinding, v => draft.EnablePlayerBinding = v));
        general.Children.Add(Check("转发群聊到服务器", draft.RelayGroupChatToServer, v => draft.RelayGroupChatToServer = v));
        general.Children.Add(Check("转发游戏聊天", draft.RelayChatMessages, v => draft.RelayChatMessages = v));
        general.Children.Add(Check("转发玩家加入、离开和死亡", draft.RelayPlayerEvents, v => draft.RelayPlayerEvents = v));
        general.Children.Add(Check("转发服务器通知", draft.RelayServerNotifications, v => draft.RelayServerNotifications = v));
        var profiles = api.Instances.GetProfiles().Select(p => (p.Name, p.Id)).ToList();
        var bindings = draft.ProfileBindings.ToList();
        var bindingEditor = EditableRows(ui, "实例绑定", bindings, [("实例",140),("群号",110),("管理员 QQ",110)],
            b => [Choice(profiles, b.ProfileId, v => b.ProfileId = v), Input(b.GroupId,v => b.GroupId = v.Trim()),
                Input(b.SuperUserId,v => b.SuperUserId = v.Trim())], () => new() { ProfileId = profiles.FirstOrDefault().Id ?? "" });
        var commands = draft.CustomCommands.ToList();
        var commandEditor = EditableRows(ui, "自定义指令", commands, [("指令",105),("类型",92),("消息或图片",170)], c =>
        {
            var value = new ContentControl();
            void Content() => value.Content = c.MessageType == RobotCustomMessageType.Image
                ? PathField(ui, c.Content, "选择图片", v => c.Content = v) : Input(c.Content, v => c.Content = v);
            var type = Choice([("文本", RobotCustomMessageType.Text), ("图片", RobotCustomMessageType.Image)], c.MessageType,
                v => { c.MessageType = v; Content(); });
            Content();
            return [Input(c.Command, v => c.Command = v), type, value];
        }, () => new());
        var points = draft.TeleportPoints.ToList();
        var pointEditor = EditableRows(ui, "传送点", points, [("名称",110),("X",96),("Y",96),("Z",96)], p =>
            [Input(p.Name, v => p.Name = v.Trim()), Coordinate(p.X,v => p.X = v), Coordinate(p.Y,v => p.Y = v), Coordinate(p.Z,v => p.Z = v)], () => new());
        ui.OpenForm("机器人设置", IconTabs(("连接", "Plug", general), ("实例联动", "Link", bindingEditor),
            ("指令", "Terminal", commandEditor), ("传送点", "MapPin", pointEditor)), async () =>
        {
            if (!Uri.TryCreate(draft.OneBotWsUrl, UriKind.Absolute, out var address) || address.Scheme is not ("ws" or "wss"))
                throw new InvalidDataException("请输入 ws:// 或 wss:// 的 OneBot 地址。");
            draft.BoundGroupIds = ParseIds(groups.Text);
            draft.SuperUsers = ParseIds(admins.Text);
            foreach (var b in bindings)
                if (b.ProfileId.Length == 0 || (b.GroupId.Length == 0 && b.SuperUserId.Length == 0) ||
                    (b.GroupId.Length > 0 && !PositiveId(b.GroupId)) || (b.SuperUserId.Length > 0 && !PositiveId(b.SuperUserId)))
                    throw new InvalidDataException("每行绑定需要实例和有效的群号或管理员 QQ。");
            if (RobotCustomCommandRules.NormalizeMany(commands).Count != commands.Count) throw new InvalidDataException("自定义指令为空、重复或与内置指令冲突。");
            if (RobotTeleportPointRules.NormalizeMany(points).Count != points.Count) throw new InvalidDataException("传送点名称重复或坐标无效。");
            draft.ProfileBindings = bindings;
            draft.CustomCommands = commands;
            draft.TeleportPoints = points;
            await bot.SaveSettingsAsync(draft);
            if (bot.GetCurrentStatus().IsRunning) { await bot.StopAsync(TimeSpan.FromSeconds(5)); await bot.StartAsync(draft); }
            await refresh();
        });
    }

    private static bool PositiveId(string value) => long.TryParse(value, out var id) && id > 0;

    private static long[] ParseIds(string? text)
    {
        var values = (text ?? "").Split([',','，',';','；',' ','\n','\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (values.Any(v => !PositiveId(v))) throw new InvalidDataException("群号和 QQ 号必须为正整数。");
        return values.Select(long.Parse).Distinct().ToArray();
    }

    private static NumericUpDown Coordinate(double value, Action<double> change)
    {
        var field = new NumericUpDown { Minimum = -1000000000, Maximum = 1000000000, Value = (decimal)value, FormatString = "0.###" };
        field.ValueChanged += (_, _) => { if (field.Value is { } n) change((double)n); };
        return field;
    }
}
