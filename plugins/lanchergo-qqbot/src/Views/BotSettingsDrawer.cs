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
        var wasEnabled = draft.Enabled;
        var general = Fields((L("WebSocket 地址", "WebSocket URL"), Input(draft.OneBotWsUrl, v => draft.OneBotWsUrl = v.Trim())),
            ("Access Token", Input(draft.AccessToken ?? "", v => draft.AccessToken = v, true)),
            (L("重连间隔（秒）", "Reconnect interval (seconds)"), Integer(draft.ReconnectIntervalSec, 1, 300, v => draft.ReconnectIntervalSec = v)),
            (L("全局群号", "Global QQ groups"), groups), (L("全局管理员 QQ", "Global QQ administrators"), admins),
            (L("玩家绑定数据库", "Player linking database"), PathField(ui, draft.DatabasePath, L("选择 SQLite 数据库", "Choose SQLite database"), v => draft.DatabasePath = v.Trim())),
            (L("文本编码", "Text encoding"), Input(draft.DefaultEncoding, v => draft.DefaultEncoding = v.Trim())),
            (L("回退编码", "Fallback encoding"), Input(draft.FallbackEncoding, v => draft.FallbackEncoding = v.Trim())));
        general.Children.Add(Check(L("启用此机器人", "Enable this bot"), draft.Enabled, v => draft.Enabled = v));
        general.Children.Add(Check(L("随扩展启动机器人", "Start bot with the extension"), draft.AutoStart, v => draft.AutoStart = v));
        general.Children.Add(Check(L("启用玩家绑定", "Enable player linking"), draft.EnablePlayerBinding, v => draft.EnablePlayerBinding = v));
        general.Children.Add(Check(L("转发群聊到服务器", "Relay QQ group chat to the server"), draft.RelayGroupChatToServer, v => draft.RelayGroupChatToServer = v));
        general.Children.Add(Check(L("转发游戏聊天", "Relay game chat"), draft.RelayChatMessages, v => draft.RelayChatMessages = v));
        general.Children.Add(Check(L("转发玩家加入、离开和死亡", "Relay player joins, departures and deaths"), draft.RelayPlayerEvents, v => draft.RelayPlayerEvents = v));
        general.Children.Add(Check(L("转发服务器通知", "Relay server notifications"), draft.RelayServerNotifications, v => draft.RelayServerNotifications = v));
        var profiles = api.Instances.GetProfiles().Where(p => bot.ProfileId == null || p.Id == bot.ProfileId)
            .Select(p => (p.Name, p.Id)).ToList();
        var bindings = draft.ProfileBindings.ToList();
        var bindingEditor = EditableRows(ui, L("实例绑定", "Instance links"), bindings, [(L("实例", "Instance"),140),(L("群号", "Group ID"),110),(L("管理员 QQ", "QQ administrator"),110)],
            b => [Choice(profiles, b.ProfileId, v => b.ProfileId = v), Input(b.GroupId,v => b.GroupId = v.Trim()),
                Input(b.SuperUserId,v => b.SuperUserId = v.Trim())], () => new() { ProfileId = profiles.FirstOrDefault().Id ?? "" });
        var commands = draft.CustomCommands.ToList();
        var commandEditor = EditableRows(ui, L("自定义指令", "Custom commands"), commands, [(L("指令", "Command"),105),(L("类型", "Type"),92),(L("消息或图片", "Message or image"),170)], c =>
        {
            var value = new ContentControl();
            void Content() => value.Content = c.MessageType == RobotCustomMessageType.Image
                ? PathField(ui, c.Content, L("选择图片", "Choose image"), v => c.Content = v) : Input(c.Content, v => c.Content = v);
            var type = Choice([(L("文本", "Text"), RobotCustomMessageType.Text), (L("图片", "Image"), RobotCustomMessageType.Image)], c.MessageType,
                v => { c.MessageType = v; Content(); });
            Content();
            return [Input(c.Command, v => c.Command = v), type, value];
        }, () => new());
        var points = draft.TeleportPoints.ToList();
        var pointEditor = EditableRows(ui, L("传送点", "Teleport points"), points, [(L("名称", "Name"),110),("X",96),("Y",96),("Z",96)], p =>
            [Input(p.Name, v => p.Name = v.Trim()), Coordinate(p.X,v => p.X = v), Coordinate(p.Y,v => p.Y = v), Coordinate(p.Z,v => p.Z = v)], () => new());
        var assistant = draft.Ai;
        var aiForm = Fields(
            (L("兼容 Chat Completions 的地址", "Chat Completions base URL"), Input(assistant.BaseUrl, value => assistant.BaseUrl = value)),
            (L("模型", "Model"), Input(assistant.Model, value => assistant.Model = value.Trim())),
            ("API Key", Input(assistant.ApiKey, value => assistant.ApiKey = value, true)),
            (L("系统提示词", "System prompt"), Input(assistant.Instructions, value => assistant.Instructions = value)));
        aiForm.Children.Add(Check(L("允许管理员使用 /ai", "Allow admins to use /ai"), assistant.Enabled, value => assistant.Enabled = value));
        aiForm.Children.Add(Check(L("使用 LauncherGo MCP 查询当前实例", "Use LauncherGo MCP to query this instance"), assistant.UseMcp, value => assistant.UseMcp = value));
        ui.OpenForm(L("机器人设置", "Bot settings"), IconTabs((L("连接", "Connection"), "Plug", general), (L("实例联动", "Instance links"), "Link", bindingEditor),
            (L("指令", "Command"), "Terminal", commandEditor), (L("传送点", "Teleport points"), "MapPin", pointEditor), ("AI", "Sparkles", aiForm)), async () =>
        {
            if (!Uri.TryCreate(draft.OneBotWsUrl, UriKind.Absolute, out var address) || address.Scheme is not ("ws" or "wss"))
                throw new InvalidDataException(L("请输入 ws:// 或 wss:// 的 OneBot 地址。", "Enter a OneBot address starting with ws:// or wss://."));
            draft.BoundGroupIds = ParseIds(groups.Text);
            draft.SuperUsers = ParseIds(admins.Text);
            foreach (var b in bindings)
                if (b.ProfileId.Length == 0 || (b.GroupId.Length == 0 && b.SuperUserId.Length == 0) ||
                    (b.GroupId.Length > 0 && !PositiveId(b.GroupId)) || (b.SuperUserId.Length > 0 && !PositiveId(b.SuperUserId)))
                    throw new InvalidDataException(L("每行绑定需要实例和有效的群号或管理员 QQ。", "Each link needs an instance and a valid group or QQ administrator ID."));
            if (RobotCustomCommandRules.NormalizeMany(commands).Count != commands.Count) throw new InvalidDataException(L("自定义指令为空、重复或与内置指令冲突。", "Custom commands must be unique and must not overlap with built-in commands."));
            if (RobotTeleportPointRules.NormalizeMany(points).Count != points.Count) throw new InvalidDataException(L("传送点名称重复或坐标无效。", "Teleport point names must be unique and coordinates must be valid."));
            if (assistant.Enabled) _ = Vs2QQProcessService.GetAiEndpoint(assistant);
            draft.ProfileBindings = bindings;
            draft.CustomCommands = commands;
            draft.TeleportPoints = points;
            await bot.SaveSettingsAsync(draft);
            bool running = bot.GetCurrentStatus().IsRunning;
            if (running) await bot.StopAsync(TimeSpan.FromSeconds(5));
            if (draft.Enabled && (running || !wasEnabled)) await bot.StartAsync(draft);
            await refresh();
        }, L("保存", "Save"));
    }

    private static bool PositiveId(string value) => long.TryParse(value, out var id) && id > 0;

    private static long[] ParseIds(string? text)
    {
        var values = (text ?? "").Split([',','，',';','；',' ','\n','\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (values.Any(v => !PositiveId(v))) throw new InvalidDataException(L("群号和 QQ 号必须为正整数。", "Group and QQ IDs must be positive integers."));
        return values.Select(long.Parse).Distinct().ToArray();
    }

    private static NumericUpDown Coordinate(double value, Action<double> change)
    {
        var field = new NumericUpDown { Minimum = -1000000000, Maximum = 1000000000, Value = (decimal)value, FormatString = "0.###" };
        field.ValueChanged += (_, _) => { if (field.Value is { } n) change((double)n); };
        return field;
    }
}
