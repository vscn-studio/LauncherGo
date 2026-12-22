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
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal sealed partial class Vs2QQProcessService
{
    private void OnServerStatusChanged(object? sender, ServerRuntimeStatus status)
    {
        if (string.IsNullOrWhiteSpace(status.ProfileId)) return;
        (bool Running, bool Ready) previous;
        lock (_serverStartStates)
        {
            _serverStartStates.TryGetValue(status.ProfileId, out previous);
            _serverStartStates[status.ProfileId] = (status.IsRunning, status.IsReady);
        }

        var transition = GetServerLifecycleTransitions(previous, (status.IsRunning, status.IsReady));
        if (!transition.Started && !transition.Ready) return;
        var runtime = Volatile.Read(ref _runtime);
        if (runtime is null || !_acceptsProfile(status.ProfileId)) return;
        _ = PublishServerLifecycleAsync(runtime, status, transition.Started, transition.Ready, _runCts?.Token ?? CancellationToken.None);
    }

    internal static (bool Started, bool Ready) GetServerLifecycleTransitions(
        (bool Running, bool Ready) previous,
        (bool Running, bool Ready) current) =>
        (!previous.Running && current.Running,
            current.Running && current.Ready && (!previous.Running || !previous.Ready));

    private async Task PublishServerLifecycleAsync(
        Vs2QQRuntimeContext runtime,
        ServerRuntimeStatus status,
        bool started,
        bool ready,
        CancellationToken cancellationToken)
    {
        var profileId = status.ProfileId!;
        var profile = _instanceProfileService.GetProfileById(profileId);
        if (profile is null) return;
        var time = DateTimeOffset.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        foreach (var groupId in runtime.GetBoundGroupIdsForProfile(profileId))
        {
            if (_yieldGroup?.Invoke(_profileId, runtime.Settings, groupId) == true) continue;
            try
            {
                if (started)
                    await runtime.OneBot.SendGroupMsgAsync(groupId,
                        string.Format(L("[服务器 {0}] {1} 开始启动。", "[Server {0}] {1} is starting."), time, profile.Name), cancellationToken).ConfigureAwait(false);
                if (ready)
                {
                    await runtime.OneBot.SendGroupMsgAsync(groupId,
                        string.Format(L("[服务器 {0}] {1} 已启动并就绪。", "[Server {0}] {1} has started and is ready."), time, profile.Name), cancellationToken).ConfigureAwait(false);
                    if (runtime.Settings.SendModArchiveOnServerStart)
                        await SendAllModsArchiveAsync(runtime, profile, groupId, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                EmitOutput($"[warn] Server lifecycle group notification failed · {profile.Name} · group {groupId} · {ex.Message}");
                try
                {
                    await runtime.OneBot.SendGroupMsgAsync(groupId,
                        string.Format(L("{0} 的启动通知或自动模组包发送失败：{1}", "A startup notification or automatic mod archive for {0} failed: {1}"),
                            profile.Name, ex.Message), cancellationToken).ConfigureAwait(false);
                }
                catch { }
            }
        }
    }

    private async Task SendAllModsArchiveAsync(
        Vs2QQRuntimeContext runtime,
        InstanceProfile profile,
        long groupId,
        CancellationToken cancellationToken)
    {
        var mods = await _instanceModService.GetModsAsync(profile, cancellationToken).ConfigureAwait(false);
        var includedCount = mods.Count;
        if (includedCount == 0)
        {
            await runtime.OneBot.SendGroupMsgAsync(groupId,
                string.Format(L("{0} 没有可发送的模组。", "{0} has no mods to send."), profile.Name), cancellationToken).ConfigureAwait(false);
            return;
        }

        var exportDirectory = Path.Combine(_api.DataDirectory, "exports");
        Directory.CreateDirectory(exportDirectory);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var fileName = $"mods-all-{SanitizeFileName(profile.Name)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}-{suffix}.zip";
        var outputPath = Path.Combine(exportDirectory, fileName);
        try
        {
            await using (var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                await _modFileArchiveService.CreateModArchiveAsync(profile, mods, ModFileArchiveScope.All, output, cancellationToken).ConfigureAwait(false);
            if (!await runtime.OneBot.UploadGroupFileAsync(groupId, outputPath, fileName, cancellationToken).ConfigureAwait(false))
                return;
            await runtime.OneBot.SendGroupMsgAsync(groupId,
                string.Format(L("已按自动推送设置发送全部模组包：{0}（{1} 个）", "Sent the automatic full mod archive: {0} ({1} mods)."), fileName, includedCount), cancellationToken).ConfigureAwait(false);
            EmitOutput($"[system] Server startup mod archive uploaded · {profile.Name} · group {groupId} · {includedCount} mods");
        }
        finally { TryDeleteFile(outputPath); }
    }

    internal void DetachServerStatusNotifications() => _serverProcessService.StatusChanged -= OnServerStatusChanged;

    private async Task HandleBridgeEventAsync(Vs2QQRuntimeContext runtime, InstanceProfile profile, ServerBridgeEvent evt, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var profileId = profile.Id;
        if (!_acceptsProfile(profileId)) return;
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
                var confirmation = string.Format(L("已将 QQ {0} 绑定到 {2} 的玩家 {1}。", "Linked QQ {0} to player {1} on {2}."), completed.QqUserId, completed.PlayerName, profileName);
                try { await runtime.OneBot.SendGroupMsgAsync(completed.GroupId, confirmation, cancellationToken).ConfigureAwait(false); } catch { }
                cancellationToken.ThrowIfCancellationRequested();
                try { await runtime.OneBot.SendPrivateMsgAsync(completed.QqUserId, confirmation, cancellationToken).ConfigureAwait(false); } catch { }
                return;
            }
        }

        // Player verification works even when chat relay is disabled.
        if (!ShouldRelayBridgeEvent(runtime.Settings, evt.Event))
        {
            return;
        }

        // The server may echo the bridge's own /announce payload back through
        // its notification logger. Do not send that group relay back to QQ.
        if (IsServerRelayEchoText(content)) return;
        if (!_api.CanRelayText(name, content)) return;
        var time = evt.TimestampUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        var body = evt.Event switch
        {
            "player.joined" => string.Format(L("{0} 进入服务器", "{0} joined the server"), name),
            "player.left" => string.Format(L("{0} 离开服务器", "{0} left the server"), name),
            "player.died" => FormatDeathNotification(evt.Data, name),
            "chat" => $"{name}{L("：", ": ")}{content}",
            "server.notification" => content,
            _ => string.Empty
        };
        if (string.IsNullOrWhiteSpace(body)) return;
        var message = FormatRelayMessage(profile.Name, profileId, time, body);
        if (evt.Event == "chat")
        {
            await RelayChatAsync(runtime, message, cancellationToken, sourceProfile: profileId).ConfigureAwait(false);
            return;
        }
        await Task.WhenAll(runtime.GetBoundGroupIdsForProfile(profileId)
            .Select(id => RelayToGroupAsync(runtime, id, message, false, cancellationToken))).ConfigureAwait(false);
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
                    evt => HandleBridgeEventAsync(runtime, profile, evt, cancellationToken), cancellationToken).ConfigureAwait(false);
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
        var profiles = GetScopedProfiles();
        return profiles.Where(p => ids.Contains(p.Id, StringComparer.OrdinalIgnoreCase) ||
            (ids.Count == 0 && !runtime.HasProfileBindings && profiles.Length == 1)).ToArray();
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
            Field("服务器", "Server", Safe(ReadString(data, "name"))),
            Field("状态", "Status", FormatBridgeServerStatus(ReadString(data, "status"))),
            Field("版本", "Version", Safe(ReadString(data, "version"))),
            Field("API 版本", "API version", Safe(ReadString(data, "apiVersion"))),
            Field("人数", "Players", $"{(onlinePlayers?.ToString(CultureInfo.InvariantCulture) ?? "-")}/{(maxPlayers?.ToString(CultureInfo.InvariantCulture) ?? "-")}"),
            Field("世界", "World", Safe(ReadString(data, "worldName"))),
            Field("世界时间", "World time", Safe(ReadString(data, "worldTime"))),
            Field("季节", "Season", FormatSeason(ReadString(data, "season"))),
            Field("地址", "Address", address),
            Field("描述", "Description", Safe(ReadString(data, "description"))),
            Field("欢迎语", "Welcome message", Safe(ReadString(data, "welcomeMessage"))),
            Field("白名单", "Whitelist", FormatBoolean(data, "whitelistEnabled")),
            Field("密码保护", "Password protected", FormatBoolean(data, "passwordProtected")),
            Field("运行时间", "Uptime", FormatDuration(ReadDouble(data, "uptimeSeconds")))
        };

        if (data["performance"] is JsonObject performance && performance.Count > 0)
        {
            var metrics = performance.Select(item => $"{item.Key}={item.Value}").ToList();
            lines.Add(Field("性能", "Performance", string.Join(", ", metrics)));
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
                lines.Add(Field("在线", "Online", string.Join(L("、", ", "), names) +
                    (onlinePlayers > names.Count ? string.Format(L(" 等 {0} 人", " ({0} total)"), onlinePlayers) : string.Empty)));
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
                        "player.joined" => L("加入", "joined"),
                        "player.left" => L("离开", "left"),
                        "player.died" => L("死亡", "died"),
                        _ => evt.Event
                    };
                    var playerName = Safe(ReadString(evt.Data, "name"));
                    var connectionState = Safe(ReadString(evt.Data, "connectionState"));
                    var reason = evt.Event == "player.died"
                        ? FormatDeathReason(evt.Data)
                        : string.Empty;
                    var entry = connectionState == "-"
                        ? $"{playerName} {eventName}"
                        : $"{playerName} {eventName} ({connectionState})";
                    return string.IsNullOrWhiteSpace(reason) || reason == "-" ? entry : $"{entry}{L("：", ": ")}{reason}";
                })
                .ToList();
            if (eventSummary.Count > 0)
                lines.Add(Field("连接事件", "Recent player events", string.Join(L("；", "; "), eventSummary)));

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
                lines.Add(Field("聊天", "Chat", string.Join(" | ", chatSummary)));
        }

        var body = LimitText(string.Join('\n', lines), MaxOneBotMessageLength - 32);
        return LimitText($"[{L("服务器状态", "Server status")} {DateTime.Now:HH:mm:ss}]\n{body}", MaxOneBotMessageLength);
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
        var header = $"[{L("在线玩家", "Online players")} {time}] {online.Count}/{(maxPlayers?.ToString(CultureInfo.InvariantCulture) ?? "?")}";
        if (online.Count == 0) return $"{header}\n{L("当前无在线玩家。", "No players online.")}";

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
            $"[{L("我的玩家信息", "My player information")} {DateTime.Now:HH:mm:ss}]",
            Field("服务器", "Server", Safe(profileName)),
            Field("玩家", "Player", Safe(ReadString(player, "name"))),
            Field("状态", "Status", Safe(ReadString(player, "connectionState"))),
            Field("延迟", "Latency", FormatNumber(ReadInt(player, "pingMs"), "ms")),
            Field("坐标", "Position", FormatPlayerPosition(player)),
            Field("维度", "Dimension", FormatNumber(ReadInt(player, "dimension"))),
            Field("游戏模式", "Game mode", Safe(ReadString(player, "gameMode"))),
            Field("生命值", "Health", FormatRange(ReadDouble(player, "health"), ReadDouble(player, "maxHealth"))),
            Field("饱食度", "Satiety", FormatRange(ReadDouble(player, "hunger"), ReadDouble(player, "maxHunger"))),
            Field("加入时间", "Joined", FormatPlayerTimestamp(ReadString(player, "joinedAtUtc"))),
            Field("最近活动", "Last active", FormatPlayerTimestamp(ReadString(player, "lastActivityUtc")))
        };

        if (player["inventory"] is not JsonArray inventory)
        {
            lines.Add(Field("背包", "Inventory", L("未启用扩展玩家信息或当前版本不支持", "Extended player information is off or unavailable")));
            return lines;
        }
        if (inventory.Count == 0)
        {
            lines.Add(Field("背包", "Inventory", L("空", "Empty")));
            return lines;
        }

        lines.Add(string.Format(L("背包物品（{0} 类）：", "Inventory ({0} item types):"), inventory.Count));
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
        return string.Format(L("{0} 死亡", "{0} died"), playerName);
    }

    private static string FormatPlayerPosition(JsonObject player)
    {
        var x = ReadDouble(player, "x");
        var y = ReadDouble(player, "y");
        var z = ReadDouble(player, "z");
        if (x is null || y is null || z is null) return "-";
        return $"X={x.Value:F1}, Y={y.Value:F1}, Z={z.Value:F1}{L("（相对出生点）", " (relative to spawn)")}";
    }

    private static string Field(string chinese, string english, string value) =>
        string.Format(L("{0}：{1}", "{0}: {1}"), L(chinese, english), value);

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
            true => L("是", "Yes"),
            false => L("否", "No"),
            _ => "-"
        };

    private static string FormatBridgeServerStatus(string? status) =>
        Safe(status).ToLowerInvariant() switch
        {
            "rungame" or "running" or "run" => L("运行中", "Running"),
            "standby" => L("待机", "Standby"),
            "starting" => L("启动中", "Starting"),
            "stopping" => L("停止中", "Stopping"),
            "stopped" => L("已停止", "Stopped"),
            "offline" => L("离线", "Offline"),
            var value => value
        };

    private static string FormatSeason(string? season) =>
        Safe(season).ToLowerInvariant() switch
        {
            "spring" => L("春季", "Spring"),
            "summer" => L("夏季", "Summer"),
            "autumn" or "fall" => L("秋季", "Autumn"),
            "winter" => L("冬季", "Winter"),
            var value => value
        };

    private static string FormatDuration(double? seconds)
    {
        if (seconds is null || seconds < 0) return "-";
        var span = TimeSpan.FromSeconds(seconds.Value);
        return span.TotalDays >= 1
            ? string.Format(L("{0}天{1:00}时{2:00}分", "{0}d {1:00}h {2:00}m"), (int)span.TotalDays, span.Hours, span.Minutes)
            : string.Format(L("{0:00}时{1:00}分{2:00}秒", "{0:00}h {1:00}m {2:00}s"), span.Hours, span.Minutes, span.Seconds);
    }

    private static string LimitText(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
        return value[..Math.Max(0, maxLength - 3)] + "...";
    }

    private static string FormatRelayMessage(string? source, string fallback, string time, string body)
    {
        var label = NormalizeDisplayText(source);
        if (label.Length == 0) label = fallback;
        // Keep the prefix unambiguous even for names such as "[EU] Survival".
        label = label.Replace('[', '【').Replace(']', '】');
        return string.Format(L("[{0} {1}]{2}", "[{0} {1}] {2}"), label, time, body);
    }

    private Task RelayChatAsync(Vs2QQRuntimeContext runtime, string message, CancellationToken token,
        long sourceGroup = 0, string? sourceProfile = null)
    {
        IEnumerable<long> groups = [];
        IEnumerable<string> profiles = [];
        if (runtime.Settings.RelayAcrossAllLinks && runtime.HasProfileBindings)
        {
            // Dedicated connections can take over a profile or group while this bot is running.
            var linkedProfiles = _instanceProfileService.GetProfiles()
                .Where(p => runtime.GroupsByProfileId.ContainsKey(p.Id) && _acceptsProfile(p.Id))
                .Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var linkedGroups = linkedProfiles.SelectMany(runtime.GetBoundGroupIdsForProfile).ToHashSet();
            if (sourceProfile != null && !linkedProfiles.Remove(sourceProfile)) return Task.CompletedTask;
            if (sourceGroup > 0 && !linkedGroups.Remove(sourceGroup)) return Task.CompletedTask;
            groups = linkedGroups;
            profiles = linkedProfiles;
        }
        else if (sourceProfile != null)
        {
            groups = runtime.GetBoundGroupIdsForProfile(sourceProfile);
        }
        else if (runtime.HasProfileBindings)
        {
            profiles = runtime.CommandScope.GetProfileIdsForGroup(sourceGroup);
        }
        else if (_serverProcessService.GetCurrentStatus().ProfileId is { } active)
        {
            // Legacy configurations only listed global group IDs.
            profiles = [active];
        }

        return Task.WhenAll(profiles.Select(id => RelayToServerAsync(id, message, token))
            .Concat(groups.Select(id => RelayToGroupAsync(runtime, id, message, true, token))));
    }

    private async Task RelayToGroupAsync(Vs2QQRuntimeContext runtime, long groupId, string message,
        bool literal, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_yieldGroup?.Invoke(_profileId, runtime.Settings, groupId) == true) return;
        try
        {
            await runtime.OneBot.SendGroupMsgAsync(groupId, message, token, literal).ConfigureAwait(false);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            EmitOutput($"[warn] Relay to QQ group {groupId} failed · {ex.Message}");
        }
    }

    private async Task RelayToServerAsync(string profileId, string message, CancellationToken token)
    {
        var outbound = message.Replace('\r', ' ').Replace('\n', ' ').Trim();
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            token.ThrowIfCancellationRequested();
            if (!_acceptsProfile(profileId) || !_serverProcessService.GetCurrentStatus(profileId).IsRunning) return;
            try
            {
                await _serverProcessService.SendCommandAsync(profileId, $"/announce {outbound}", token).ConfigureAwait(false);
                return;
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                EmitOutput(string.Format(L("[warn] 转发到服务器 {0} 第 {1} 次失败。{2}", "[warn] Relay to server {0} failed on attempt {1}. {2}"),
                    profileId, attempt, ex.Message));
                if (attempt < 2) await Task.Delay(500, token).ConfigureAwait(false);
            }
        }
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

        var senderName = NormalizeDisplayText(GetSenderDisplayName(eventPayload));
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
        outboundMessage = FormatRelayMessage(runtime.GroupNames.GetValueOrDefault(groupId),
            groupId.ToString(CultureInfo.InvariantCulture), timeLabel, $"{Safe(senderName)}{L("：", ": ")}{plain}");
        return true;
    }

    private static string NormalizeOutboundText(string rawMessage)
    {
        var text = NormalizeDisplayText(rawMessage);
        text = CqImageRegex.Replace(text, L("[图片]", "[Image]"));
        text = CqCodeRegex.Replace(text, L("[消息]", "[Message]"));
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
