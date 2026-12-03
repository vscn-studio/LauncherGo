using System.Text.Json.Nodes;
using LauncherGo.Domains.Models;
using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal sealed partial class BotService
{
    private async Task HandleEventAsync(OneBotClient client, JsonObject payload)
    {
        if (!ReferenceEquals(client, _client) || !string.Equals(Text(payload["post_type"]), "message", StringComparison.OrdinalIgnoreCase)) return;
        var settings = await Settings.LoadAsync();
        var groupId = Number(payload["group_id"]);
        var userId = Number(payload["user_id"]);
        var isGroup = groupId > 0;
        if (isGroup && settings.GroupIds.Count > 0 && !settings.GroupIds.Contains(groupId)) return;
        if (!isGroup && settings.AdminIds.Count > 0 && !settings.AdminIds.Contains(userId)) return;
        var message = ExtractMessage(payload);
        if (string.IsNullOrWhiteSpace(message)) return;
        var profile = ResolveProfile(settings, groupId, api.Instances.GetProfiles());
        var (command, arguments) = ParseCommand(message);
        if (!string.IsNullOrWhiteSpace(command))
        {
            await HandleCommandAsync(client, settings, payload, userId, groupId, profile, command, arguments);
            return;
        }
        if (isGroup && settings.RelayGroupChatToServer && profile is not null)
        {
            var sender = Text(payload["sender"]?["card"]) ?? Text(payload["sender"]?["nickname"]) ?? userId.ToString();
            var forwarded = $"[QQ群 {groupId}] {sender}: {message}";
            try { await api.Servers.SendCommandAsync(profile.Id, "/announce " + forwarded); }
            catch (Exception ex) { Log("群消息转发失败：" + ex.Message, "Warning"); }
        }
    }

    private async Task HandleCommandAsync(OneBotClient client, BotSettings settings, JsonObject payload, long userId,
        long groupId, InstanceProfile? profile, string command, string arguments)
    {
        var target = groupId > 0 ? $"群 {groupId}" : $"用户 {userId}";
        switch (command)
        {
            case "help":
                await ReplyAsync(client, groupId, userId, HelpText(), payload); break;
            case "myinfo":
                await ReplyAsync(client, groupId, userId, $"QQ：{userId}\n群：{(groupId > 0 ? groupId.ToString() : "私聊")}", payload); break;
            case "send":
                if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); break; }
                if (string.IsNullOrWhiteSpace(arguments)) { await ReplyAsync(client, groupId, userId, "用法：/send <服务器指令>", payload); break; }
                await api.Servers.SendCommandAsync(profile.Id, arguments.StartsWith('/') ? arguments : "/" + arguments);
                await ReplyAsync(client, groupId, userId, "指令已发送。", payload); break;
            case "server":
                await HandleServerCommandAsync(client, payload, userId, groupId, profile, arguments); break;
            case "bind":
                await HandleBindCommandAsync(client, settings, payload, userId, groupId, arguments); break;
            case "tp":
                if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); break; }
                if (string.IsNullOrWhiteSpace(arguments)) { await ReplyAsync(client, groupId, userId, "用法：/tp <设置点名称>", payload); break; }
                await api.Servers.SendCommandAsync(profile.Id, "/tp " + arguments);
                await ReplyAsync(client, groupId, userId, "传送指令已发送。", payload); break;
            case "modslist":
                if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); break; }
                var mods = await api.Mods.GetModsAsync(profile);
                var modText = mods.Count == 0 ? "没有已安装模组。" : string.Join('\n', mods.Select(x => $"{x.Name} {x.Version}"));
                await ReplyAsync(client, groupId, userId, Limit(modText, 1700), payload); break;
            default:
                await ReplyAsync(client, groupId, userId, "未知指令，发送 /help 查看帮助。", payload); break;
        }
        Log($"{target} 执行 /{command}。 ");
    }

    private async Task HandleServerCommandAsync(OneBotClient client, JsonObject payload, long userId, long groupId,
        InstanceProfile? profile, string arguments)
    {
        var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) { await ReplyAsync(client, groupId, userId, "用法：/server status|players|start|stop", payload); return; }
        if (profile is null) { await ReplyAsync(client, groupId, userId, "当前群没有绑定实例。", payload); return; }
        if (parts.Length > 1)
        {
            profile = api.Instances.GetProfiles().FirstOrDefault(x =>
                x.Id.Equals(parts[1], StringComparison.OrdinalIgnoreCase) ||
                x.Name.Equals(parts[1], StringComparison.OrdinalIgnoreCase));
            if (profile is null) { await ReplyAsync(client, groupId, userId, "找不到目标实例。", payload); return; }
        }
        var sub = parts[0].ToLowerInvariant();
        switch (sub)
        {
            case "status":
                var status = api.Servers.GetCurrentStatus(profile.Id);
                await ReplyAsync(client, groupId, userId, $"{profile.Name}\n状态：{(status.IsRunning ? "运行中" : "已停止")}\n在线玩家：{status.OnlinePlayers}\n{status.Message}", payload); break;
            case "players":
                var players = api.Servers.GetOnlinePlayers().Where(x => x.ProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
                await ReplyAsync(client, groupId, userId, players.Length == 0 ? "当前没有在线玩家。" : "在线玩家：\n" + string.Join('\n', players.Select(x => x.PlayerName)), payload); break;
            case "password":
                var serverSettings = await api.Configurations.LoadServerSettingsAsync(profile);
                await ReplyAsync(client, groupId, userId, string.IsNullOrWhiteSpace(serverSettings.Password) ? "服务器未设置加入密码。" : $"服务器加入密码：{serverSettings.Password}", payload); break;
            case "start":
                await api.Servers.StartAsync(profile);
                await ReplyAsync(client, groupId, userId, "服务器启动指令已发送。", payload); break;
            case "stop":
                await api.Servers.StopAsync(profile.Id, TimeSpan.FromSeconds(15));
                await ReplyAsync(client, groupId, userId, "服务器停止指令已发送。", payload); break;
            default:
                await ReplyAsync(client, groupId, userId, "用法：/server status|players|start|stop", payload); break;
        }
    }

    private async Task HandleBindCommandAsync(OneBotClient client, BotSettings settings, JsonObject payload, long userId,
        long groupId, string arguments)
    {
        if (groupId <= 0 || !settings.AdminIds.Contains(userId))
        {
            await ReplyAsync(client, groupId, userId, "只有群管理员或配置中的管理员 QQ 可以绑定实例。", payload); return;
        }
        var profile = api.Instances.GetProfiles().FirstOrDefault(x => x.Id.Equals(arguments, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(arguments, StringComparison.OrdinalIgnoreCase));
        if (profile is null) { await ReplyAsync(client, groupId, userId, "找不到实例，请使用实例 ID 或名称。", payload); return; }
        var next = await Settings.LoadAsync();
        next.Bindings.RemoveAll(x => x.GroupId == groupId);
        next.Bindings.Add(new BindingSetting { ProfileId = profile.Id, GroupId = groupId });
        await Settings.SaveAsync(next);
        if (_runCts is not null) await ConfigureSubscriptionsAsync(next, _runCts.Token);
        await ReplyAsync(client, groupId, userId, $"已将群绑定到实例 {profile.Name}。", payload);
    }

    private static async Task ReplyAsync(OneBotClient client, long groupId, long userId, string text, JsonObject payload)
    {
        if (groupId > 0) await client.SendGroupMessageAsync(groupId, Limit(text, 1800));
        else await client.SendPrivateMessageAsync(userId, Limit(text, 1800));
    }

    private InstanceProfile? ResolveProfile(BotSettings settings, long groupId, IReadOnlyList<InstanceProfile> profiles)
    {
        var id = settings.Bindings.FirstOrDefault(x => x.GroupId == groupId)?.ProfileId;
        return profiles.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? (profiles.Count == 1 ? profiles[0] : null);
    }

    private static (string Command, string Arguments) ParseCommand(string message)
    {
        var value = message.Trim();
        if (!value.StartsWith('/')) return (string.Empty, string.Empty);
        var space = value.IndexOf(' ');
        var command = (space < 0 ? value[1..] : value[1..space]).Trim().ToLowerInvariant();
        var args = space < 0 ? string.Empty : value[(space + 1)..].Trim();
        return (command, args);
    }

    private static string ExtractMessage(JsonObject payload)
    {
        var raw = Text(payload["raw_message"]);
        if (!string.IsNullOrWhiteSpace(raw)) return raw;
        if (payload["message"] is JsonArray array)
            return string.Concat(array.Select(item => item is JsonObject node && Text(node["type"]) == "text" ? Text(node["data"]?["text"]) : string.Empty));
        return Text(payload["message"]);
    }

    private static string HelpText() => "/help\n/send <指令>\n/server status|players|password|start|stop [实例]\n/bind <实例 ID或名称>\n/myinfo\n/tp <设置点>\n/modslist";
    private static string Limit(string text, int max) => text.Length <= max ? text : text[..Math.Max(0, max - 1)] + "…";
    private static string Text(JsonNode? node) => node?.ToString() ?? string.Empty;
    private static long Number(JsonNode? node) => long.TryParse(Text(node), out var value) ? value : 0;
}
