using Avalonia.Controls;
using System.Globalization;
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
        general.Children.Add(Check(L("启用 QQ 原生 Markdown", "Enable native QQ Markdown"), draft.EnableNativeMarkdown, v => draft.EnableNativeMarkdown = v));
        general.Children.Add(new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Text = L("需要支持 markdown 消息段的 OneBot 服务。关闭时使用纯文本，发送被明确拒绝时自动改用纯文本重试一次。",
                "Requires a OneBot service that supports markdown segments. When disabled, the bot uses plain text. If the service rejects Markdown, the bot retries once in plain text.") });
        general.Children.Add(Check(L("启用玩家绑定", "Enable player linking"), draft.EnablePlayerBinding, v => draft.EnablePlayerBinding = v));
        general.Children.Add(Check(L("转发群聊到服务器", "Relay QQ group chat to the server"), draft.RelayGroupChatToServer, v => draft.RelayGroupChatToServer = v));
        general.Children.Add(Check(L("转发游戏聊天", "Relay game chat"), draft.RelayChatMessages, v => draft.RelayChatMessages = v));
        general.Children.Add(Check(L("转发玩家加入、离开和死亡", "Relay player joins, departures and deaths"), draft.RelayPlayerEvents, v => draft.RelayPlayerEvents = v));
        general.Children.Add(Check(L("转发服务器通知", "Relay server notifications"), draft.RelayServerNotifications, v => draft.RelayServerNotifications = v));
        general.Children.Add(Check(L("实例启动后向绑定群发送全部模组包", "Send all mods to linked groups after the instance starts"),
            draft.SendModArchiveOnServerStart, v => draft.SendModArchiveOnServerStart = v));
        var profiles = api.Instances.GetProfiles().Where(p => bot.ProfileId == null || p.Id == bot.ProfileId)
            .Select(p => (p.Name, p.Id)).ToList();
        var bindings = draft.ProfileBindings.ToList();
        var bindingEditor = EditableRows(ui, L("实例绑定", "Instance links"), bindings,
            [(L("实例", "Instance"),120),(L("群号", "Group ID"),100),(L("群名", "Group name"),105),(L("管理员 QQ", "QQ administrator"),110)],
            b => [Choice(profiles, b.ProfileId, v => b.ProfileId = v), Input(b.GroupId,v => b.GroupId = v.Trim()),
                Input(b.GroupName, v => b.GroupName = v.Trim()), Input(b.SuperUserId,v => b.SuperUserId = v.Trim())],
            () => new() { ProfileId = profiles.FirstOrDefault().Id ?? "" });
        var links = new StackPanel { Spacing = 8, Children =
        {
            Check(L("所有绑定群和服务器互通聊天", "Share chat across all linked groups and servers"),
                draft.RelayAcrossAllLinks, value => draft.RelayAcrossAllLinks = value),
            new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                Text = L("每行绑定一个群和一个实例。群名可选，留空显示群号。开启互通后，此连接下所有绑定群和服务器都能收到彼此的普通聊天。关闭时仅按每行绑定双向转发。",
                    "Link one group and one instance per row. The group name defaults to the group ID. When enabled, all linked groups and servers on this connection share ordinary chat. Otherwise each row relays chat only between its two ends.") },
            bindingEditor
        } };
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
        var assistant = draft.Ai ?? new RobotAiSettings();
        var aiForm = Fields(
            (L("兼容 Chat Completions 的地址", "Chat Completions base URL"), Input(assistant.BaseUrl, value => assistant.BaseUrl = value)),
            (L("模型", "Model"), Input(assistant.Model, value => assistant.Model = value.Trim())),
            ("API Key", Input(assistant.ApiKey, value => assistant.ApiKey = value, true)),
            (L("系统提示词", "System prompt"), Input(assistant.Instructions, value => assistant.Instructions = value)));
        aiForm.Children.Add(Check(L("启用 AI 问答（管理员 /ai，绑定群内 @机器人）", "Enable AI answers (/ai for admins, @bot in linked groups)"), assistant.Enabled, value => assistant.Enabled = value));
        aiForm.Children.Add(Check(L("允许 /ai 调用 LauncherGo MCP 工具", "Allow /ai to use LauncherGo MCP tools"), assistant.UseMcp, value => assistant.UseMcp = value));
        var embeddings = draft.AiEmbeddings ?? new RobotAiEmbeddingsSettings();
        var embeddingsForm = Fields(
            (L("Embeddings API 地址", "Embeddings API URL"), Input(embeddings.BaseUrl, value => embeddings.BaseUrl = value.Trim())),
            (L("嵌入模型", "Embedding model"), Input(embeddings.Model, value => embeddings.Model = value.Trim())),
            ("API Key", Input(embeddings.ApiKey, value => embeddings.ApiKey = value.Trim(), true)),
            (L("每批索引数量", "Items per indexing batch"), Integer(embeddings.BatchSize, 1, 200, value => embeddings.BatchSize = value)),
            (L("目录同步间隔（小时）", "Catalog refresh interval (hours)"), Integer(embeddings.RefreshHours, 1, 168, value => embeddings.RefreshHours = value)),
            (L("搜索结果数量（每条消息最多 5 个）", "Search results (up to 5 per message)"), Integer(embeddings.SearchResultCount, 1, 5, value => embeddings.SearchResultCount = value)),
            (L("SQLite 数据库", "SQLite database"), PathField(ui, embeddings.DatabasePath, L("选择 SQLite 数据库", "Choose SQLite database"), value => embeddings.DatabasePath = value.Trim())));
        embeddingsForm.Children.Add(Check(L("启用 AI Embeddings 模组语义搜索和后台索引", "Enable AI Embeddings mod search and background indexing"),
            embeddings.Enabled, value => embeddings.Enabled = value));
        embeddingsForm.Children.Add(new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Text = L("使用兼容 OpenAI Embeddings 的接口。留空数据库路径时使用 QQ 机器人数据目录下的 moddb-embeddings.db。艾特机器人并询问“搜索关于茶叶的模组”即可按语义搜索。",
                "Uses an OpenAI-compatible embeddings endpoint. Leave the database path empty to store moddb-embeddings.db in the QQ bot data directory. Mention the bot and ask it to find mods by meaning.") });
        var news = draft.ModDbNews ?? new RobotModDbNewsSettings();
        long[] LinkedGroups() => SplitIds(groups.Text).Concat(bindings.Select(b => b.GroupId))
            .Select(value => long.TryParse(value, out var id) ? id : 0)
            .Where(id => id > 0).Distinct().Order().ToArray();

        ComboBox GroupChoice(long selected, Action<long> select)
        {
            var ids = LinkedGroups();
            IEnumerable<(string Label, long Value)> Options(long[] choices) =>
                new[] { (L("选择群", "Choose a group"), 0L) }.Concat(choices.Select(id => (id.ToString(CultureInfo.InvariantCulture), id)));
            var box = Choice(Options(ids), ids.Contains(selected) ? selected : 0L, select);
            box.DropDownOpened += (_, _) =>
            {
                var updated = LinkedGroups();
                if (ids.SequenceEqual(updated)) return;
                var previous = (box.SelectedItem as ComboBoxItem)?.Tag;
                ids = updated;
                var items = Options(ids).Select(item => new ComboBoxItem { Content = item.Label, Tag = item.Value }).ToArray();
                box.ItemsSource = items;
                box.SelectedItem = items.FirstOrDefault(item => Equals(item.Tag, previous)) ?? items[0];
            };
            return box;
        }
        var aiPrompt = new TextBox
        {
            Text = news.AiPrompt,
            AcceptsReturn = true,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            MinHeight = 96,
            PlaceholderText = L("模组类型筛选、排除条件和简介要求", "Mod types, exclusions and summary rules")
        };
        aiPrompt.TextChanged += (_, _) => news.AiPrompt = aiPrompt.Text ?? "";
        var dailyNewsForm = Fields(
            (L("发布到群", "Publish to group"), GroupChoice(news.GroupId, value => news.GroupId = value)),
            (L("发布时间（本机时间）", "Publish time (local)"), Input(news.PublishTime, value => news.PublishTime = value.Trim())),
            (L("推送间隔（分钟）", "Interval (minutes)"), Integer(news.IntervalMinutes, 1, 1440, value => news.IntervalMinutes = value)),
            (L("间隔推送每次数量", "Mods per interval"), Integer(news.IntervalCount, 1, 100, value => news.IntervalCount = value)),
            (L("允许开始时间（本机 HH:mm）", "Window start (local HH:mm)"), Input(news.WindowStart, value => news.WindowStart = value.Trim())),
            (L("允许结束时间（本机 HH:mm）", "Window end (local HH:mm)"), Input(news.WindowEnd, value => news.WindowEnd = value.Trim())),
            (L("AI 筛选提示词", "AI selection prompt"), aiPrompt));
        dailyNewsForm.Children.Add(Check(L("启用每日 ModDB 最新发布推送", "Enable daily ModDB release posts"), news.Enabled, value => news.Enabled = value));
        dailyNewsForm.Children.Add(Check(L("启用间隔推送", "Enable interval posts"), news.IntervalEnabled, value => news.IntervalEnabled = value));
        dailyNewsForm.Children.Add(Check(L("启用 AI 筛选和中文简介", "Use AI to filter mods and write Chinese summaries"), news.UseAi, value => news.UseAi = value));
        dailyNewsForm.Children.Add(new TextBlock
        {
            Text = L("/moddb 和每日推送分别从最新发布、最新更新各选最多 5 个。间隔推送支持跨午夜，起止相同表示全天。启用 AI 后可按提示词筛选。",
                "/moddb and daily posts select up to 5 newly published and 5 recently updated mods. Interval windows can cross midnight; equal times allow all day. Enable AI to filter by prompt."),
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        });
        var webhook = draft.Webhook ?? new RobotWebhookSettings();
        var webhookForm = Fields(
            (L("监听 IP", "Listen IP"), Input(webhook.ListenAddress, v => webhook.ListenAddress = v.Trim())),
            (L("端口", "Port"), Integer(webhook.Port, 1, 65535, v => webhook.Port = v)),
            (L("目标群号（已绑定）", "Target group ID (linked)"), GroupChoice(webhook.GroupId, value => webhook.GroupId = value)),
            (L("共享密钥", "Shared secret"), Input(webhook.Secret, v => webhook.Secret = v, true)));
        webhookForm.Children.Add(Check(L("接收 HTTP POST", "Receive HTTP POST"), webhook.Enabled, v => webhook.Enabled = v));
        webhookForm.Children.Add(new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Text = L("请求路径为 /webhook。在 Discourse 的网络钩子中选择 JSON 并填写相同的密钥。其他服务可使用 Bearer 密钥发送文本或包含 text 字段的 JSON。",
                "POST to /webhook. Select JSON and enter the same secret in Discourse. Other services can send plain text or JSON with a text field using Bearer authentication.") });
        ui.OpenForm(L("机器人设置", "Bot settings"), IconTabs((L("连接", "Connection"), "Plug", general), (L("实例联动", "Instance links"), "Link", links),
            (L("指令", "Command"), "Terminal", commandEditor), (L("传送点", "Teleport points"), "MapPin", pointEditor),
            (L("ModDB 推送", "ModDB news"), "Newspaper", dailyNewsForm), (L("入站 Webhook", "Incoming webhook"), "Webhook", webhookForm),
            ("AI", "Sparkles", aiForm), ("AI Embeddings", "Brain", embeddingsForm)), async () =>
        {
            if (!Uri.TryCreate(draft.OneBotWsUrl, UriKind.Absolute, out var address) || address.Scheme is not ("ws" or "wss"))
                throw new InvalidDataException(L("请输入 ws:// 或 wss:// 的 OneBot 地址。", "Enter a OneBot address starting with ws:// or wss://."));
            draft.BoundGroupIds = ParseIds(groups.Text);
            draft.SuperUsers = ParseIds(admins.Text);
            foreach (var b in bindings)
                if (b.ProfileId.Length == 0 || (b.GroupId.Length == 0 && b.SuperUserId.Length == 0) ||
                    (b.GroupId.Length > 0 && !PositiveId(b.GroupId)) || (b.SuperUserId.Length > 0 && !PositiveId(b.SuperUserId)))
                    throw new InvalidDataException(L("每行绑定需要实例和有效的群号或管理员 QQ。", "Each link needs an instance and a valid group or QQ administrator ID."));
            if (bindings.Any(b => b.GroupName.Length > 0 && b.GroupId.Length == 0))
                throw new InvalidDataException(L("填写群名时也需要填写群号。", "Enter a group ID for each group name."));
            if (bindings.Where(b => b.GroupName.Length > 0).GroupBy(b => long.Parse(b.GroupId))
                .Any(group => group.Select(b => b.GroupName).Distinct().Skip(1).Any()))
                throw new InvalidDataException(L("同一群号请使用相同的群名，或只填写一次群名。", "Use the same name for a group ID or enter it only once."));
            if (RobotCustomCommandRules.NormalizeMany(commands).Count != commands.Count) throw new InvalidDataException(L("自定义指令为空、重复或与内置指令冲突。", "Custom commands must be unique and must not overlap with built-in commands."));
            if (RobotTeleportPointRules.NormalizeMany(points).Count != points.Count) throw new InvalidDataException(L("传送点名称重复或坐标无效。", "Teleport point names must be unique and coordinates must be valid."));
            if (assistant.Enabled) _ = Vs2QQProcessService.GetAiEndpoint(assistant);
            if (embeddings.Enabled)
            {
                _ = ModDbSemanticCatalog.GetEmbeddingEndpoint(embeddings.BaseUrl);
                if (string.IsNullOrWhiteSpace(embeddings.Model)) throw new InvalidDataException(L("请填写嵌入模型名称。", "Enter an embedding model name."));
                if (embeddings.BatchSize is < 1 or > 200 || embeddings.RefreshHours is < 1 or > 168 || embeddings.SearchResultCount is < 1 or > 5)
                    throw new InvalidDataException(L("索引批次、同步间隔或结果数量超出范围。", "The indexing batch, refresh interval or result count is out of range."));
            }
            if ((news.Enabled || news.IntervalEnabled) && !LinkedGroups().Contains(news.GroupId))
                throw new InvalidDataException(L("推送群必须在此机器人已绑定的群中。", "Choose a group linked to this bot."));
            if (news.IntervalEnabled && (!TimeOnly.TryParseExact(news.WindowStart, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                !TimeOnly.TryParseExact(news.WindowEnd, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
                throw new InvalidDataException(L("间隔推送起止时间请使用 24 小时制 HH:mm。", "Enter the interval window in 24-hour HH:mm format."));
            if (news.Enabled)
            {
                if (!TimeOnly.TryParseExact(news.PublishTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var publishTime))
                    throw new InvalidDataException(L("每日推送时间请使用 24 小时制 HH:mm。", "Enter the daily publish time in 24-hour HH:mm format."));
                news.PublishTime = publishTime.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
            if (news.UseAi)
            {
                if (news.AiPrompt.Length > 4000) throw new InvalidDataException(L("AI 推送提示词不能超过 4000 个字符。", "The AI news prompt cannot exceed 4,000 characters."));
                if (!assistant.Enabled) throw new InvalidDataException(L("使用 AI 推送前请先启用 AI。", "Enable AI before using AI for ModDB news."));
                _ = Vs2QQProcessService.GetAiEndpoint(assistant);
            }
            draft.ProfileBindings = bindings;
            if (RobotWebhook.Validate(webhook, LinkedGroups()) is { } error) throw new InvalidDataException(error);
            draft.Webhook = webhook;
            draft.CustomCommands = commands;
            draft.TeleportPoints = points;
            draft.Ai = assistant;
            draft.AiEmbeddings = embeddings;
            draft.ModDbNews = news;
            await bot.ApplySettingsAsync(draft, wasEnabled);
            await refresh();
        }, L("保存", "Save"));
    }

    private static bool PositiveId(string value) => long.TryParse(value, out var id) && id > 0;

    private static string[] SplitIds(string? text) =>
        (text ?? "").Split([',','，',';','；',' ','\n','\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static long[] ParseIds(string? text)
    {
        var values = SplitIds(text);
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
