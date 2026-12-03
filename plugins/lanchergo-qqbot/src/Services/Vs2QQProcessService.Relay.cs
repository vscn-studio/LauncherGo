using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;

using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal sealed partial class Vs2QQProcessService
{
    private async Task HandleBridgeEventAsync(Vs2QQRuntimeContext runtime, string profileId, ServerBridgeEvent evt, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var name = NormalizeDisplayText(evt.Data["name"]?.GetValue<string>());
        var content = NormalizeInboundServerText(name, evt.Data["message"]?.GetValue<string>());
        if (evt.Event == "chat" && runtime.Settings.EnablePlayerBinding)
        {
            var completed = runtime.PlayerBindings.TryComplete(
                profileId,
                ReadString(evt.Data, "uid"),
                name,
                content);
            if (completed is not null)
            {
                var profileName = _instanceProfileService.GetProfileById(profileId)?.Name ?? profileId;
                var confirmation = $"绑定成功：QQ {completed.QqUserId} 已绑定玩家 {completed.PlayerName}（{profileName}）。";
                try { await runtime.OneBot.SendGroupMsgAsync(completed.GroupId, confirmation, cancellationToken).ConfigureAwait(false); } catch { }
                cancellationToken.ThrowIfCancellationRequested();
                try { await runtime.OneBot.SendPrivateMsgAsync(completed.QqUserId, confirmation, cancellationToken).ConfigureAwait(false); } catch { }
            }
        }

        // Chat is still consumed above for player-binding verification even when
        // its relay is disabled. The switches only control server-to-QQ relays.
        if (!ShouldRelayBridgeEvent(runtime.Settings, evt.Event))
        {
            return;
        }

        var deathReason = evt.Event == "player.died" ? FormatDeathReason(evt.Data) : string.Empty;
        var deathNotification = evt.Event == "player.died" ? FormatDeathNotification(evt.Data, name) : string.Empty;
        // The server may echo the bridge's own /announce payload back through
        // its notification logger. Do not send that group relay back to QQ.
        if (IsServerRelayEchoText(content) || GroupRelayEchoRegex.IsMatch(content)) return;
        if (!_api.CanRelayText(name, content)) return;
        var time = evt.TimestampUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        var message = evt.Event switch
        {
            "player.joined" => $"[服务器 {time}]{name} 进入服务器",
            "player.left" => $"[服务器 {time}]{name} 离开服务器",
            "player.died" => string.IsNullOrWhiteSpace(deathReason)
                ? $"[服务器 {time}]{name} 死亡"
                : $"[服务器 {time}]{deathNotification}",
            "chat" => $"[服务器 {time}]{name}：{content}",
            "server.notification" => $"[服务器 {time}]{content}",
            _ => string.Empty
        };
        if (string.IsNullOrWhiteSpace(message)) return;
        foreach (var groupId in runtime.ProfileBindings
                     .Where(x => string.Equals(x.ProfileId, profileId, StringComparison.OrdinalIgnoreCase) && x.GroupId > 0)
                     .Select(x => x.GroupId).Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { await runtime.OneBot.SendGroupMsgAsync(groupId, message, cancellationToken).ConfigureAwait(false); } catch { }
        }
    }

    private static bool ShouldRelayBridgeEvent(RobotSettings settings, string eventName)
    {
        return eventName.Trim().ToLowerInvariant() switch
        {
            "chat" => settings.RelayChatMessages,
            "player.joined" or "player.left" or "player.died" => settings.RelayPlayerEvents,
            "server.notification" => settings.RelayServerNotifications,
            _ => false
        };
    }

    private async Task MaintainBridgeSubscriptionAsync(
        Vs2QQRuntimeContext runtime,
        InstanceProfile profile,
        CancellationToken cancellationToken)
    {
        string? lastFailure = null;
        while (!cancellationToken.IsCancellationRequested && _serverBridgeService is not null)
        {
            try
            {
                if (!await _serverBridgeService.GetServerBridgeModEnabledAsync(profile, cancellationToken).ConfigureAwait(false) ||
                    !(await _serverBridgeService.LoadSettingsAsync(profile, cancellationToken).ConfigureAwait(false)).Enabled) return;
                var subscription = await _serverBridgeService.SubscribeAsync(profile,
                    new ServerBridgeSubscriptionOptions { Events = ["player.joined", "player.left", "player.died", "chat", "server.notification"], StartFromLatest = true },
                    evt => HandleBridgeEventAsync(runtime, profile.Id, evt, cancellationToken), cancellationToken).ConfigureAwait(false);
                runtime.BridgeSubscriptions.Add(subscription);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                if (lastFailure != ex.Message) EmitOutput($"[warn] server bridge subscription failed ({profile.Id}): {ex.Message}");
                lastFailure = ex.Message;
                try { await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    private IReadOnlyList<InstanceProfile> GetReadableProfilesForGroup(Vs2QQRuntimeContext runtime, long groupId)
    {
        var ids = runtime.CommandScope.GetProfileIdsForGroup(groupId);
        var profiles = _instanceProfileService.GetProfiles();
        return profiles.Where(p => ids.Contains(p.Id, StringComparer.OrdinalIgnoreCase) ||
            (ids.Count == 0 && !runtime.HasProfileBindings && profiles.Count == 1)).ToArray();
    }

    private async Task<ServerBridgeQueryResult?> QueryBridgeForGroupAsync(
        Vs2QQRuntimeContext runtime,
        long groupId,
        string method,
        CancellationToken cancellationToken)
    {
        if (_serverBridgeService is null) return null;
        var profiles = GetReadableProfilesForGroup(runtime, groupId);
        var profile = profiles.Count == 1 ? profiles[0] : null;
        if (profile is null) return null;
        return await QueryBridgeForProfileAsync(profile, method, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ServerBridgeQueryResult?> QueryBridgeForProfileAsync(
        InstanceProfile profile,
        string method,
        CancellationToken cancellationToken,
        JsonObject? arguments = null)
    {
        if (_serverBridgeService is null) return null;
        try
        {
            if (!await _serverBridgeService.GetServerBridgeModEnabledAsync(profile, cancellationToken).ConfigureAwait(false)) return null;
            return await _serverBridgeService.QueryAsync(profile, method, arguments, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            EmitOutput($"[warn] server bridge query failed ({method}): {ex.Message}");
            return null;
        }
    }

    private string BuildBridgeStatusMessage(
        JsonObject data,
        JsonObject? playersData = null,
        IReadOnlyList<ServerBridgeEvent>? recentEvents = null)
    {
        var onlinePlayers = ReadInt(data, "onlinePlayers");
        var maxPlayers = ReadInt(data, "maxPlayers");
        var address = Safe(ReadString(data, "address"));
        var lines = new List<string>
        {
            $"服务器：{Safe(ReadString(data, "name"))}",
            $"状态：{FormatBridgeServerStatus(ReadString(data, "status"))}",
            $"版本：{Safe(ReadString(data, "version"))}",
            $"API版本：{Safe(ReadString(data, "apiVersion"))}",
            $"人数：{(onlinePlayers?.ToString(CultureInfo.InvariantCulture) ?? "-")}/{(maxPlayers?.ToString(CultureInfo.InvariantCulture) ?? "-")}",
            $"世界：{Safe(ReadString(data, "worldName"))}",
            $"世界时间：{Safe(ReadString(data, "worldTime"))}",
            $"季节：{FormatSeason(ReadString(data, "season"))}",
            $"地址：{address}",
            $"描述：{Safe(ReadString(data, "description"))}",
            $"欢迎语：{Safe(ReadString(data, "welcomeMessage"))}",
            $"白名单：{FormatBoolean(data, "whitelistEnabled")}",
            $"密码：{FormatBoolean(data, "passwordProtected")}",
            $"运行时间：{FormatDuration(ReadDouble(data, "uptimeSeconds"))}"
        };

        if (data["performance"] is JsonObject performance && performance.Count > 0)
        {
            var metrics = performance.Select(item => $"{item.Key}={item.Value}").ToList();
            lines.Add("性能：" + string.Join(", ", metrics));
        }

        if (playersData?["players"] is JsonArray players)
        {
            var names = players.OfType<JsonObject>()
                .Select(player => Safe(ReadString(player, "name")))
                .Where(name => name != "-")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(12)
                .ToList();
            if (names.Count > 0)
                lines.Add("玩家：" + string.Join("、", names) + (onlinePlayers > names.Count ? $" 等 {onlinePlayers} 人" : string.Empty));
        }

        if (recentEvents is { Count: > 0 })
        {
            var eventSummary = recentEvents
                .Where(evt => evt.Event is "player.joined" or "player.left" or "player.died")
                .TakeLast(3)
                .Select(evt =>
                {
                    var eventName = evt.Event switch
                    {
                        "player.joined" => "join",
                        "player.left" => "leave",
                        "player.died" => "death",
                        _ => evt.Event
                    };
                    var playerName = Safe(ReadString(evt.Data, "name"));
                    var connectionState = Safe(ReadString(evt.Data, "connectionState"));
                    var reason = evt.Event == "player.died"
                        ? FormatDeathReason(evt.Data)
                        : string.Empty;
                    var entry = connectionState == "-"
                        ? $"{playerName}-{eventName}"
                        : $"{playerName}-{eventName}-{connectionState}";
                    return string.IsNullOrWhiteSpace(reason) || reason == "-" ? entry : $"{entry}：{reason}";
                })
                .ToList();
            if (eventSummary.Count > 0)
                lines.Add("连接事件：" + string.Join("；", eventSummary));

            var chatSummary = recentEvents
                .Where(evt => evt.Event == "chat")
                .TakeLast(3)
                .Select(evt =>
                {
                    var name = Safe(ReadString(evt.Data, "name"));
                    var message = NormalizeInboundServerText(name, ReadString(evt.Data, "message"));
                    return !_api.CanRelayText(name, message) || string.IsNullOrWhiteSpace(message)
                        ? string.Empty
                        : $"{name}: {message}";
                })
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .ToList();
            if (chatSummary.Count > 0)
                lines.Add("聊天：" + string.Join(" | ", chatSummary));
        }

        var body = LimitText(string.Join('\n', lines), MaxOneBotMessageLength - 32);
        return LimitText($"[服务器状态 {DateTime.Now:HH:mm:ss}]\n{body}", MaxOneBotMessageLength);
    }

    private static string BuildBridgePlayersMessage(JsonObject data)
    {
        var players = data["players"] as JsonArray;
        var online = players?.OfType<JsonObject>()
            .Where(player => ReadBool(player, "playing") ?? ReadBool(player, "online") == true)
            .OrderBy(player => ReadString(player, "name"), StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];
        var time = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        var maxPlayers = ReadInt(data, "maxPlayers");
        var header = $"[在线玩家 {time}] {online.Count}/{(maxPlayers?.ToString(CultureInfo.InvariantCulture) ?? "?")}";
        if (online.Count == 0) return $"{header}\n当前无在线玩家。";

        var lines = new List<string> { header };
        foreach (var player in online)
        {
            var state = Safe(ReadString(player, "connectionState"));
            var ping = ReadInt(player, "pingMs");
            var latency = ping is null ? "-" : $"{ping.Value.ToString(CultureInfo.InvariantCulture)}ms";
            lines.Add($"- {Safe(ReadString(player, "name"))} ({state}, {latency})");
        }
        return LimitText(string.Join('\n', lines), MaxOneBotMessageLength);
    }

    internal static IReadOnlyList<string> BuildMyInfoLines(string profileName, JsonObject player)
    {
        var lines = new List<string>
        {
            $"[我的玩家信息 {DateTime.Now:HH:mm:ss}]",
            $"服务器：{Safe(profileName)}",
            $"玩家：{Safe(ReadString(player, "name"))}",
            $"状态：{Safe(ReadString(player, "connectionState"))}",
            $"延迟：{FormatNumber(ReadInt(player, "pingMs"), "ms")}",
            $"坐标：{FormatPlayerPosition(player)}",
            $"维度：{FormatNumber(ReadInt(player, "dimension"))}",
            $"游戏模式：{Safe(ReadString(player, "gameMode"))}",
            $"生命值：{FormatRange(ReadDouble(player, "health"), ReadDouble(player, "maxHealth"))}",
            $"饱食度：{FormatRange(ReadDouble(player, "hunger"), ReadDouble(player, "maxHunger"))}",
            $"加入时间：{FormatPlayerTimestamp(ReadString(player, "joinedAtUtc"))}",
            $"最近活动：{FormatPlayerTimestamp(ReadString(player, "lastActivityUtc"))}"
        };

        if (player["inventory"] is not JsonArray inventory)
        {
            lines.Add("背包：未启用扩展玩家信息或当前版本不支持");
            return lines;
        }
        if (inventory.Count == 0)
        {
            lines.Add("背包：空");
            return lines;
        }

        lines.Add($"背包物品（{inventory.Count} 类）：");
        foreach (var item in inventory.OfType<JsonObject>())
        {
            var quantity = ReadInt(item, "quantity") ?? 0;
            lines.Add($"- {Safe(ReadString(item, "name"))} x{quantity.ToString(CultureInfo.InvariantCulture)}");
        }
        return lines;
    }

    internal static string FormatDeathReason(JsonObject data)
    {
        var exactMessage = NormalizeDisplayText(ReadString(data, "deathMessage"));
        if (!string.IsNullOrWhiteSpace(exactMessage))
        {
            var playerName = NormalizeDisplayText(ReadString(data, "name"));
            return !string.IsNullOrWhiteSpace(playerName) && exactMessage.StartsWith(playerName, StringComparison.OrdinalIgnoreCase)
                ? exactMessage[playerName.Length..].TrimStart()
                : exactMessage;
        }
        return string.Empty;
    }

    internal static string FormatDeathNotification(JsonObject data, string playerName)
    {
        var exactMessage = NormalizeDisplayText(ReadString(data, "deathMessage"));
        if (!string.IsNullOrWhiteSpace(exactMessage))
            return exactMessage.StartsWith(playerName, StringComparison.OrdinalIgnoreCase)
                ? exactMessage
                : $"{playerName}{exactMessage}";
        return $"{playerName} 死亡";
    }

    private static string FormatPlayerPosition(JsonObject player)
    {
        var x = ReadDouble(player, "x");
        var y = ReadDouble(player, "y");
        var z = ReadDouble(player, "z");
        if (x is null || y is null || z is null) return "-";
        return $"X={x.Value:F1}, Y={y.Value:F1}, Z={z.Value:F1}（相对出生点）";
    }

    private static string FormatRange(double? current, double? maximum) =>
        current is null ? "-" : maximum is null ? $"{current.Value:F1}" : $"{current.Value:F1}/{maximum.Value:F1}";

    private static string FormatNumber(int? value, string suffix = "") =>
        value is null ? "-" : $"{value.Value.ToString(CultureInfo.InvariantCulture)}{suffix}";

    private static string FormatPlayerTimestamp(string rawTimestamp)
    {
        return DateTimeOffset.TryParse(rawTimestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp)
            ? timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            : "-";
    }

    private static string ReadString(JsonObject data, string name) =>
        data[name]?.GetValue<string>() ?? string.Empty;

    private static int? ReadInt(JsonObject data, string name)
    {
        if (data[name] is not JsonValue value) return null;
        if (value.TryGetValue<int>(out var integer)) return integer;
        if (value.TryGetValue<long>(out var longInteger) && longInteger is >= int.MinValue and <= int.MaxValue)
            return (int)longInteger;
        if (value.TryGetValue<double>(out var number) && double.IsFinite(number) && number is >= int.MinValue and <= int.MaxValue)
            return (int)Math.Round(number);
        return null;
    }

    private static double? ReadDouble(JsonObject data, string name)
    {
        if (data[name] is not JsonValue value) return null;
        if (value.TryGetValue<double>(out var number) && double.IsFinite(number)) return number;
        if (value.TryGetValue<int>(out var integer)) return integer;
        if (value.TryGetValue<long>(out var longInteger)) return longInteger;
        return null;
    }

    private static bool? ReadBool(JsonObject data, string name)
    {
        try { return data[name]?.GetValue<bool?>(); }
        catch (InvalidOperationException) { return null; }
        catch (FormatException) { return null; }
    }

    private static string FormatBoolean(JsonObject data, string name) =>
        ReadBool(data, name) switch
        {
            true => "是",
            false => "否",
            _ => "-"
        };

    private static string FormatBridgeServerStatus(string? status) =>
        Safe(status).ToLowerInvariant() switch
        {
            "rungame" or "running" or "run" => "运行中",
            "standby" => "待机",
            "starting" => "启动中",
            "stopping" => "停止中",
            "stopped" => "已停止",
            "offline" => "离线",
            var value => value
        };

    private static string FormatSeason(string? season) =>
        Safe(season).ToLowerInvariant() switch
        {
            "spring" => "春季",
            "summer" => "夏季",
            "autumn" or "fall" => "秋季",
            "winter" => "冬季",
            var value => value
        };

    private static string FormatDuration(double? seconds)
    {
        if (seconds is null || seconds < 0) return "-";
        var span = TimeSpan.FromSeconds(seconds.Value);
        return span.TotalDays >= 1
            ? $"{(int)span.TotalDays}天{span.Hours:00}时{span.Minutes:00}分"
            : $"{span.Hours:00}时{span.Minutes:00}分{span.Seconds:00}秒";
    }

    private static string LimitText(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
        return value[..Math.Max(0, maxLength - 3)] + "...";
    }

    private async Task SendToGameServerAsync(Vs2QQRuntimeContext runtime, long groupId, string message, CancellationToken cancellationToken)
    {
        if (!runtime.BoundGroupIds.Contains(groupId))
        {
            return;
        }

        var outbound = message.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (string.IsNullOrWhiteSpace(outbound))
        {
            return;
        }

        var boundProfileIds = runtime.CommandScope.GetProfileIdsForGroup(groupId);
        if (boundProfileIds.Count > 1)
        {
            EmitOutput($"[warn] 群绑定了多个服务器档案，已拒绝转发群消息 group={groupId}");
            return;
        }

        if (boundProfileIds.Count == 0 && runtime.HasProfileBindings)
        {
            return;
        }

        var boundProfileId = boundProfileIds.Count == 1 ? boundProfileIds[0] : string.Empty;

        Exception? lastError = null;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (string.IsNullOrWhiteSpace(boundProfileId))
                {
                    _serverProcessService.GetCurrentStatus();
                    await _serverTransport.SendGroupMessageToServerAsync(groupId, outbound, cancellationToken);
                }
                else
                {
                    await _serverProcessService.SendCommandAsync(boundProfileId, $"/announce {outbound}", cancellationToken);
                }
                if (attempt > 1)
                {
                    EmitOutput($"[vs2qq] 群消息补发成功 group={groupId}");
                }

                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                EmitOutput($"[warn] 群消息转发到服务器失败 group={groupId} attempt={attempt}: {ex.Message}");
                if (attempt < 2)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
                }
            }
        }

        throw new InvalidOperationException($"群消息转发到服务器失败 group={groupId}", lastError);
    }

    private static bool TryBuildOutboundGroupMessage(Vs2QQRuntimeContext runtime, JsonObject eventPayload, string rawMessage, out string outboundMessage)
    {
        outboundMessage = string.Empty;
        if (!runtime.Settings.RelayGroupChatToServer || !IsGroupMessage(eventPayload))
        {
            return false;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            return false;
        }

        if (!runtime.BoundGroupIds.Contains(groupId))
        {
            return false;
        }

        var senderName = GetSenderDisplayName(eventPayload);
        var plain = NormalizeOutboundText(rawMessage);
        if (string.IsNullOrWhiteSpace(plain))
        {
            return false;
        }

        if (IsServerRelayEchoText(plain))
        {
            return false;
        }

        var timeLabel = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        outboundMessage = $"[群聊 {timeLabel}]{Safe(senderName)}：{plain}";
        return true;
    }

    private static string NormalizeOutboundText(string rawMessage)
    {
        var text = NormalizeDisplayText(rawMessage);
        text = CqImageRegex.Replace(text, "[图片]");
        text = CqCodeRegex.Replace(text, "[消息]");
        text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        text = MultiWhitespaceRegex.Replace(text, " ");
        text = SanitizeOutboundMentionText(text);
        return text;
    }

    private static string GetSenderDisplayName(JsonObject eventPayload)
    {
        if (eventPayload["sender"] is JsonObject senderObject)
        {
            var card = GetString(senderObject, "card");
            if (!string.IsNullOrWhiteSpace(card))
            {
                return card;
            }

            var nickname = GetString(senderObject, "nickname");
            if (!string.IsNullOrWhiteSpace(nickname))
            {
                return nickname;
            }
        }

        var name = GetString(eventPayload, "sender_name");
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return GetString(eventPayload, "nickname");
    }
}
