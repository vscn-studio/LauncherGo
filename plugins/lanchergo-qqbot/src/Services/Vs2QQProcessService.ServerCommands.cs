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
            await ReplyAsync(runtime, eventPayload, "Usage: /server status | /server players | /server start [档案名或ID] | /server stop [档案名或ID] | /server password get | /server password set <new_password>", cancellationToken);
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

        await ReplyAsync(runtime, eventPayload, "Only /server status, /server players, /server start [档案名或ID], /server stop [档案名或ID], and /server password get|set are supported.", cancellationToken);
    }

    private async Task HandleServerStatusCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        CancellationToken cancellationToken)
    {
        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, "Use in group chat.", cancellationToken);
            return;
        }

        if (!runtime.BoundGroupIds.Contains(groupId))
        {
            await ReplyAsync(runtime, eventPayload, "This group is not bound in robot settings.", cancellationToken);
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
            await ReplyAsync(runtime, eventPayload, "Usage: /server password get | /server password set <new_password>", cancellationToken);
            return;
        }

        var action = parts[1].ToLowerInvariant();
        var isGet = action == "get";
        var isSet = action == "set";
        if (!isGet && !isSet)
        {
            await ReplyAsync(runtime, eventPayload, "Usage: /server password get | /server password set <new_password>", cancellationToken);
            return;
        }

        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "Permission denied. Super admin only.", cancellationToken);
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
            await ReplyAsync(runtime, eventPayload, "No local running profile. Password command only supports local bound server.", cancellationToken);
            return;
        }

        var profile = _instanceProfileService.GetProfileById(targetResolution.Profile.Id);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, "Cannot resolve local profile for password operation.", cancellationToken);
            return;
        }

        var serverSettings = await _instanceServerConfigService.LoadServerSettingsAsync(profile, cancellationToken);
        var worldSettings = await _instanceServerConfigService.LoadWorldSettingsAsync(profile, cancellationToken);
        var worldRules = await _instanceServerConfigService.LoadWorldRulesAsync(profile, cancellationToken);

        if (isGet)
        {
            var passwordText = string.IsNullOrWhiteSpace(serverSettings.Password) ? "(empty)" : serverSettings.Password.Trim();
            var userId = GetInt64(eventPayload, "user_id");
            if (userId > 0)
            {
                await runtime.OneBot.SendPrivateMsgAsync(userId, $"服务器加入密码：{passwordText}", cancellationToken);
                if (IsGroupMessage(eventPayload))
                {
                    await ReplyAsync(runtime, eventPayload, "密码已通过私聊发送。", cancellationToken);
                }
            }
            else
            {
                await ReplyAsync(runtime, eventPayload, "无法识别用户，不能发送密码。", cancellationToken);
            }
            return;
        }

        if (parts.Count < 3)
        {
            await ReplyAsync(runtime, eventPayload, "Usage: /server password set <new_password>", cancellationToken);
            return;
        }

        var newPassword = string.Join(' ', parts.Skip(2)).Trim();
        if (newPassword.Length > 128)
        {
            await ReplyAsync(runtime, eventPayload, "Password too long. Maximum 128 characters.", cancellationToken);
            return;
        }

        serverSettings.Password = string.Equals(newPassword, "-", StringComparison.Ordinal)
            ? null
            : newPassword;
        await _instanceServerConfigService.SaveSettingsAsync(profile, serverSettings, worldSettings, worldRules, cancellationToken);

        await ReplyAsync(runtime, eventPayload, string.IsNullOrWhiteSpace(serverSettings.Password) ? "密码已清空。" : "密码已更新。", cancellationToken);
    }

    private async Task HandleServerPlayersCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        CancellationToken cancellationToken)
    {
        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, "Use in group chat.", cancellationToken);
            return;
        }

        if (!runtime.BoundGroupIds.Contains(groupId))
        {
            await ReplyAsync(runtime, eventPayload, "This group is not bound in robot settings.", cancellationToken);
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
            var description = playersOnly ? $"在线 {status.OnlinePlayers} 人 {players}".TrimEnd() :
                status.IsRunning ? $"运行中 · CPU {status.CpuPercent:F1}% · RAM {status.MemoryBytes / 1048576d:F0} MB · 在线 {status.OnlinePlayers} 人" : "已停止";
            rows.Add($"{profile.Name} · {description}");
        }
        await ReplyAsync(runtime, message, rows.Count == 0 ? "请先为此群绑定实例。" : string.Join(Environment.NewLine, rows), token);
    }

    private async Task HandleServerStartCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string targetSelector,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "Permission denied. Super admin only.", cancellationToken);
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
            await ReplyAsync(runtime, eventPayload, "未解析到可启动的服务器档案。", cancellationToken);
            return;
        }

        if (_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
        {
            await ReplyAsync(runtime, eventPayload, $"服务器已在运行：{profile.Name}", cancellationToken);
            return;
        }

        var launchableProfile = await EnsureLaunchableProfileAsync(profile, profile.ActiveSaveFile, cancellationToken);
        await _serverProcessService.StartAsync(launchableProfile, cancellationToken);
        await ReplyAsync(runtime, eventPayload, $"已启动服务器：{launchableProfile.Name}", cancellationToken);
    }

    private async Task HandleServerStopCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string targetSelector,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "Permission denied. Super admin only.", cancellationToken);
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
            await ReplyAsync(runtime, eventPayload, "未解析到可停止的服务器档案。", cancellationToken);
            return;
        }

        var profile = targetResolution.Profile;
        if (!_serverProcessService.GetCurrentStatus(profile.Id).IsRunning)
        {
            await ReplyAsync(runtime, eventPayload, $"服务器档案未运行：{profile.Name}", cancellationToken);
            return;
        }

        await _serverProcessService.StopAsync(profile.Id, TimeSpan.FromSeconds(15), cancellationToken);
        await ReplyAsync(runtime, eventPayload, $"已停止服务器：{profile.Name}", cancellationToken);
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
            _instanceProfileService.GetProfiles(),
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
