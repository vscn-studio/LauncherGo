using static LauncherGo.PluginSdk.ExtensionLayout;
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
    private async Task HandleServerCommandAsync(Vs2QQRuntimeContext runtime, JsonObject eventPayload, string args, CancellationToken cancellationToken)
    {
        var parts = args.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            await ReplyAsync(runtime, eventPayload, ServerCommandUsage(), cancellationToken);
            return;
        }

        var subCommand = parts[0].ToLowerInvariant();
        if (subCommand == "status")
        {
            await HandleServerStatusCommandAsync(runtime, eventPayload, cancellationToken);
            return;
        }

        if (subCommand == "players")
        {
            await HandleServerPlayersCommandAsync(runtime, eventPayload, cancellationToken);
            return;
        }

        if (subCommand == "password")
        {
            await HandleServerPasswordCommandAsync(runtime, eventPayload, parts, cancellationToken);
            return;
        }

        if (subCommand == "start")
        {
            await HandleServerStartCommandAsync(
                runtime,
                eventPayload,
                string.Join(' ', parts.Skip(1)),
                cancellationToken);
            return;
        }

        if (subCommand == "stop")
        {
            await HandleServerStopCommandAsync(
                runtime,
                eventPayload,
                string.Join(' ', parts.Skip(1)),
                cancellationToken);
            return;
        }

        await ReplyAsync(runtime, eventPayload, ServerCommandUsage(), cancellationToken);
    }

    private static string ServerCommandUsage() => L(
        "用法：/server status | /server players | /server start [实例名或 ID] | /server stop [实例名或 ID] | /server password get | /server password set <新密码>",
        "Usage: /server status | /server players | /server start [instance name or ID] | /server stop [instance name or ID] | /server password get | /server password set <new password>");

    private async Task HandleServerStatusCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        CancellationToken cancellationToken)
    {
        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, L("请在群聊中使用。", "Use in group chat."), cancellationToken);
            return;
        }

        if (!runtime.BoundGroupIds.Contains(groupId))
        {
            await ReplyAsync(runtime, eventPayload, L("请先在机器人设置中绑定此群。", "This group is not bound in robot settings."), cancellationToken);
            return;
        }

        var bridgeStatus = await QueryBridgeForGroupAsync(runtime, groupId, "server.status", cancellationToken);
        if (bridgeStatus?.Success == true && bridgeStatus.Data is not null)
        {
            var bridgePlayers = await QueryBridgeForGroupAsync(runtime, groupId, "players.list", cancellationToken);
            var profileId = runtime.GetPrimaryProfileIdForGroup(groupId);
            var events = !string.IsNullOrWhiteSpace(profileId)
                ? _api.GetBridgeEvents(profileId)
                    .ToList()
                : null;
            await ReplyAsync(runtime, eventPayload, BuildBridgeStatusMessage(bridgeStatus.Data, bridgePlayers?.Data, events), cancellationToken);
            return;
        }

        await ReplyLocalStatusAsync(runtime, eventPayload, groupId, playersOnly: false, cancellationToken);
    }

    private async Task HandleServerPasswordCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        IReadOnlyList<string> parts,
        CancellationToken cancellationToken)
    {
        if (parts.Count < 2)
        {
            await ReplyAsync(runtime, eventPayload, L("用法：/server password get | /server password set <新密码>", "Usage: /server password get | /server password set <new_password>"), cancellationToken);
            return;
        }

        var action = parts[1].ToLowerInvariant();
        var isGet = action == "get";
        var isSet = action == "set";
        if (!isGet && !isSet)
        {
            await ReplyAsync(runtime, eventPayload, L("用法：/server password get | /server password set <新密码>", "Usage: /server password get | /server password set <new_password>"), cancellationToken);
            return;
        }

        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, L("权限不足。仅超级管理员可执行。", "Permission denied. Super admin only."), cancellationToken);
            return;
        }

        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, string.Empty);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage) || targetResolution.Profile is null)
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        var status = _serverProcessService.GetCurrentStatus(targetResolution.Profile.Id);
        if (!status.IsRunning)
        {
            await ReplyAsync(runtime, eventPayload, L("绑定的本地实例未运行，无法使用密码指令。", "No local running profile. Password command only supports local bound server."), cancellationToken);
            return;
        }

        var profile = GetScopedProfile(targetResolution.Profile.Id);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, L("找不到要修改密码的实例。", "Cannot resolve local profile for password operation."), cancellationToken);
            return;
        }

        var serverSettings = await _instanceServerConfigService.LoadServerSettingsAsync(profile, cancellationToken);
        var worldSettings = await _instanceServerConfigService.LoadWorldSettingsAsync(profile, cancellationToken);
        var worldRules = await _instanceServerConfigService.LoadWorldRulesAsync(profile, cancellationToken);

        if (isGet)
        {
            var passwordText = string.IsNullOrWhiteSpace(serverSettings.Password) ? L("（空）", "(empty)") : serverSettings.Password.Trim();
            var userId = GetInt64(eventPayload, "user_id");
            if (userId > 0)
            {
                await runtime.OneBot.SendPrivateMsgAsync(userId, L($"服务器加入密码：{passwordText}", $"Server password: {passwordText}"), cancellationToken);
                if (IsGroupMessage(eventPayload))
                {
                    await ReplyAsync(runtime, eventPayload, L("密码已通过私聊发送。", "The password was sent privately."), cancellationToken);
                }
            }
            else
            {
                await ReplyAsync(runtime, eventPayload, L("无法识别用户，不能发送密码。", "Could not identify the recipient."), cancellationToken);
            }
            return;
        }

        if (parts.Count < 3)
        {
            await ReplyAsync(runtime, eventPayload, L("用法：/server password set <新密码>", "Usage: /server password set <new_password>"), cancellationToken);
            return;
        }

        var newPassword = string.Join(' ', parts.Skip(2)).Trim();
        if (newPassword.Length > 128)
        {
            await ReplyAsync(runtime, eventPayload, L("密码最多可包含 128 个字符。", "Password too long. Maximum 128 characters."), cancellationToken);
            return;
        }

        serverSettings.Password = string.Equals(newPassword, "-", StringComparison.Ordinal)
            ? null
            : newPassword;
        await _instanceServerConfigService.SaveSettingsAsync(profile, serverSettings, worldSettings, worldRules, cancellationToken);

        await ReplyAsync(runtime, eventPayload, string.IsNullOrWhiteSpace(serverSettings.Password) ? L("密码已清空。", "Password cleared.") : L("密码已更新。", "Password updated."), cancellationToken);
    }

    private async Task HandleServerPlayersCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        CancellationToken cancellationToken)
    {
        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, L("请在群聊中使用。", "Use in group chat."), cancellationToken);
            return;
        }

        if (!runtime.BoundGroupIds.Contains(groupId))
        {
            await ReplyAsync(runtime, eventPayload, L("请先在机器人设置中绑定此群。", "This group is not bound in robot settings."), cancellationToken);
            return;
        }

        var bridgePlayers = await QueryBridgeForGroupAsync(runtime, groupId, "players.list", cancellationToken);
        if (bridgePlayers?.Success == true && bridgePlayers.Data is not null)
        {
            await ReplyAsync(runtime, eventPayload, BuildBridgePlayersMessage(bridgePlayers.Data), cancellationToken);
            return;
        }

        await ReplyLocalStatusAsync(runtime, eventPayload, groupId, playersOnly: true, cancellationToken);
    }

    private async Task ReplyLocalStatusAsync(Vs2QQRuntimeContext runtime, JsonObject message, long groupId, bool playersOnly, CancellationToken token)
    {
        var rows = new List<string>();
        foreach (var profile in GetReadableProfilesForGroup(runtime, groupId))
        {
            var status = _serverProcessService.GetCurrentStatus(profile.Id);
            var players = string.Join("、", status.OnlinePlayerNames);
            var description = playersOnly ? L($"在线 {status.OnlinePlayers} 人 {players}", $"{status.OnlinePlayers} online {players}").TrimEnd() :
                status.IsRunning ? L($"运行中 · CPU {status.CpuPercent:F1}% · RAM {status.MemoryBytes / 1048576d:F0} MB · 在线 {status.OnlinePlayers} 人", $"Running · CPU {status.CpuPercent:F1}% · RAM {status.MemoryBytes / 1048576d:F0} MB · {status.OnlinePlayers} online") : L("已停止", "Stopped");
            rows.Add($"{profile.Name} · {description}");
        }
        await ReplyAsync(runtime, message, rows.Count == 0 ? L("请先为此群绑定实例。", "Link this group to an instance first.") : string.Join(Environment.NewLine, rows), token);
    }

    private async Task HandleServerStartCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string targetSelector,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, L("权限不足。仅超级管理员可执行。", "Permission denied. Super admin only."), cancellationToken);
            return;
        }

        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, targetSelector);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage))
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        var profile = targetResolution.Profile;
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, L("未解析到可启动的服务器档案。", "No instance matched the start request."), cancellationToken);
            return;
        }

        if (_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
        {
            await ReplyAsync(runtime, eventPayload, L($"服务器已在运行：{profile.Name}", $"Server already running: {profile.Name}"), cancellationToken);
            return;
        }

        var launchableProfile = await EnsureLaunchableProfileAsync(profile, profile.ActiveSaveFile, cancellationToken);
        await _serverProcessService.StartAsync(launchableProfile, cancellationToken);
        await ReplyAsync(runtime, eventPayload, L($"已启动服务器：{launchableProfile.Name}", $"Server started: {launchableProfile.Name}"), cancellationToken);
    }

    private async Task HandleServerStopCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string targetSelector,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, L("权限不足。仅超级管理员可执行。", "Permission denied. Super admin only."), cancellationToken);
            return;
        }

        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, targetSelector);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage))
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        if (targetResolution.Profile is null)
        {
            await ReplyAsync(runtime, eventPayload, L("未解析到可停止的服务器档案。", "No instance matched the stop request."), cancellationToken);
            return;
        }

        var profile = targetResolution.Profile;
        if (!_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
        {
            await ReplyAsync(runtime, eventPayload, L($"服务器档案未运行：{profile.Name}", $"Server stopped: {profile.Name}"), cancellationToken);
            return;
        }

        await _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(15), cancellationToken);
        await ReplyAsync(runtime, eventPayload, L($"已停止服务器：{profile.Name}", $"Stopped server: {profile.Name}"), cancellationToken);
    }

    private RobotServerCommandTargetResolution ResolveServerCommandProfile(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string targetSelector)
    {
        var preferences = _launcherPreferencesService.Load();
        var fallbackProfileIds = SplitProfileIds(
            preferences.AutoStartServerProfileIds,
            preferences.AutoStartServerProfileId);
        if (fallbackProfileIds.Count == 0)
        {
            fallbackProfileIds = SplitProfileIds(
                preferences.DefaultLaunchProfileIds,
                preferences.DefaultLaunchProfileId);
        }

        var groupId = IsGroupMessage(eventPayload)
            ? GetInt64(eventPayload, "group_id")
            : 0;
        return RobotServerCommandTargetResolver.Resolve(
            GetScopedProfiles(),
            fallbackProfileIds,
            runtime.CommandScope,
            GetInt64(eventPayload, "user_id"),
            groupId > 0 ? groupId : null,
            targetSelector);
    }

    private static HashSet<string> SplitProfileIds(IEnumerable<string>? values, string legacyValue = "")
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values ?? [])
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                result.Add(value.Trim());
            }
        }

        foreach (var value in (legacyValue ?? string.Empty).Split(
                     [';', ',', '|'],
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                result.Add(value.Trim());
            }
        }

        return result;
    }
}
