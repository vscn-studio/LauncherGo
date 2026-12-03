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
    private async Task HandleSendCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string args,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "Permission denied. Super admin only.", cancellationToken);
            return;
        }

        var commandText = NormalizeServerCommand(args);
        if (string.IsNullOrWhiteSpace(commandText))
        {
            await ReplyAsync(runtime, eventPayload, "Usage: /send <server_command>", cancellationToken);
            return;
        }

        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, string.Empty);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage) || targetResolution.Profile is null)
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        await _serverProcessService.SendCommandAsync(
            targetResolution.Profile.Id,
            commandText,
            cancellationToken);
        await ReplyAsync(runtime, eventPayload, $"已发送服务端指令：{commandText}", cancellationToken);
    }

    private async Task HandleBindCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string playerName,
        CancellationToken cancellationToken)
    {
        if (!runtime.Settings.EnablePlayerBinding)
        {
            await ReplyAsync(runtime, eventPayload, "QQ 玩家绑定已关闭。", cancellationToken);
            return;
        }

        if (!IsGroupMessage(eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "请在已绑定服务器的 QQ 群中使用 /bind <游戏玩家名>。", cancellationToken);
            return;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        var qqUserId = GetInt64(eventPayload, "user_id");
        var normalizedName = NormalizeDisplayText(playerName);
        if (groupId <= 0 || !runtime.BoundGroupIds.Contains(groupId))
        {
            await ReplyAsync(runtime, eventPayload, "当前群未绑定服务器档案。", cancellationToken);
            return;
        }
        if (qqUserId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, "无法识别当前 QQ 用户。", cancellationToken);
            return;
        }
        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 64 || normalizedName.Any(char.IsWhiteSpace))
        {
            await ReplyAsync(runtime, eventPayload, "用法：/bind <游戏玩家名>", cancellationToken);
            return;
        }

        var profileId = runtime.GetPrimaryProfileIdForGroup(groupId);
        if (string.IsNullOrWhiteSpace(profileId))
        {
            await ReplyAsync(runtime, eventPayload, "当前群绑定了多个服务器档案，无法确定玩家所在服务器。", cancellationToken);
            return;
        }
        var profile = _instanceProfileService.GetProfileById(profileId);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, "绑定的服务器档案不存在。", cancellationToken);
            return;
        }

        var result = await QueryBridgeForProfileAsync(profile, "players.list", cancellationToken);
        if (result?.Success != true || result.Data is null)
        {
            await ReplyAsync(runtime, eventPayload, "服务器桥接不可用，暂时无法发起绑定验证。", cancellationToken);
            return;
        }
        var player = result.Data["players"] is JsonArray players
            ? players.OfType<JsonObject>().FirstOrDefault(item =>
                string.Equals(ReadString(item, "name"), normalizedName, StringComparison.OrdinalIgnoreCase) &&
                (ReadBool(item, "playing") ?? ReadBool(item, "online") is not false))
            : null;
        if (player is null)
        {
            await ReplyAsync(runtime, eventPayload, $"未在服务器 {profile.Name} 找到在线玩家：{normalizedName}", cancellationToken);
            return;
        }

        var canonicalName = Safe(ReadString(player, "name"));
        runtime.PlayerBindings.CreatePending(
            qqUserId,
            groupId,
            profile.Id,
            ReadString(player, "uid"),
            canonicalName);
        await ReplyAsync(
            runtime,
            eventPayload,
            $"绑定验证已开始：请使用游戏玩家 {canonicalName} 在服务器聊天中发送 QQ 号 {qqUserId}。验证在 10 分钟内有效。",
            cancellationToken);
    }

    private async Task HandleMyInfoCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string args,
        CancellationToken cancellationToken)
    {
        if (IsGroupMessage(eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "该指令包含个人信息，请私聊机器人使用 /myinfo。", cancellationToken);
            return;
        }
        if (!string.IsNullOrWhiteSpace(args))
        {
            await ReplyAsync(runtime, eventPayload, "用法：/myinfo", cancellationToken);
            return;
        }

        var qqUserId = GetInt64(eventPayload, "user_id");
        var binding = qqUserId > 0 ? runtime.PlayerBindings.GetBinding(qqUserId) : null;
        if (binding is null)
        {
            await ReplyAsync(runtime, eventPayload, "尚未绑定游戏玩家，请先在服务器绑定群使用 /bind <游戏玩家名>。", cancellationToken);
            return;
        }
        var profile = _instanceProfileService.GetProfileById(binding.ProfileId);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, "绑定的服务器档案已不存在，请重新绑定。", cancellationToken);
            return;
        }

        var result = await QueryBridgeForProfileAsync(
            profile,
            "player.info",
            cancellationToken,
            new JsonObject { ["uid"] = binding.PlayerUid, ["name"] = binding.PlayerName });
        var player = result?.Success == true ? result.Data : null;
        if (player is null)
        {
            var message = result is null
                ? "服务器桥接不可用，暂时无法读取玩家信息。"
                : string.Equals(result.ErrorCode, "unsupported-capability", StringComparison.OrdinalIgnoreCase)
                    ? "服务器桥接未启用扩展玩家信息，请由管理员启用后重试。"
                    : string.Equals(result.ErrorCode, "player-not-online", StringComparison.OrdinalIgnoreCase)
                        ? $"绑定玩家 {binding.PlayerName} 当前不在线，无法读取实时信息。"
                        : $"玩家信息查询失败：{Safe(result.Error)}";
            await ReplyAsync(runtime, eventPayload, message, cancellationToken);
            return;
        }

        foreach (var message in SplitOneBotMessages(BuildMyInfoLines(profile.Name, player)))
            await ReplyAsync(runtime, eventPayload, message, cancellationToken);
    }

    private async Task HandleTeleportCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string pointName,
        CancellationToken cancellationToken)
    {
        if (!IsGroupMessage(eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "请在已绑定服务器的 QQ 群中使用 /tp <设置点名称>。", cancellationToken);
            return;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        var qqUserId = GetInt64(eventPayload, "user_id");
        var boundProfileIds = runtime.CommandScope.GetProfileIdsForGroup(groupId);
        if (groupId <= 0 || boundProfileIds.Count == 0)
        {
            await ReplyAsync(runtime, eventPayload, "当前群未绑定服务器档案。", cancellationToken);
            return;
        }

        var binding = qqUserId > 0 ? runtime.PlayerBindings.GetBinding(qqUserId) : null;
        if (binding is null)
        {
            await ReplyAsync(runtime, eventPayload, "尚未绑定游戏玩家，请先使用 /bind <游戏玩家名> 完成绑定。", cancellationToken);
            return;
        }

        if (!IsTeleportProfileBoundToGroup(binding.ProfileId, boundProfileIds))
        {
            await ReplyAsync(runtime, eventPayload, "当前群未绑定你所绑定玩家所在的服务器档案。", cancellationToken);
            return;
        }

        var requestedName = pointName.Trim();
        if (string.IsNullOrWhiteSpace(requestedName))
        {
            await ReplyAsync(runtime, eventPayload, BuildTeleportPointUsage(runtime), cancellationToken);
            return;
        }

        if (!runtime.TeleportPoints.TryGetValue(requestedName, out var point))
        {
            await ReplyAsync(runtime, eventPayload, $"未找到设置点：{requestedName}\n{BuildTeleportPointUsage(runtime)}", cancellationToken);
            return;
        }

        if (!TryBuildTeleportServerCommand(binding.PlayerName, point, out var command))
        {
            await ReplyAsync(runtime, eventPayload, "玩家绑定或设置点坐标无效，请重新绑定或联系管理员检查配置。", cancellationToken);
            return;
        }

        var profile = _instanceProfileService.GetProfileById(binding.ProfileId);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, "绑定的服务器档案不存在。", cancellationToken);
            return;
        }

        var consumeResult = await QueryBridgeForProfileAsync(
            profile,
            "player.consume",
            cancellationToken,
            new JsonObject
            {
                ["uid"] = binding.PlayerUid,
                ["name"] = binding.PlayerName,
                ["code"] = TemporalGearCode,
                ["id"] = TemporalGearId,
                ["quantity"] = 1
            });
        if (consumeResult?.Success != true || consumeResult.Data?["consumed"]?.GetValue<bool>() != true)
        {
            var message = consumeResult?.ErrorCode switch
            {
                "unsupported-capability" => "服务器桥接未启用扩展玩家信息，暂时无法验证时空齿轮。",
                "player-not-online" => $"绑定玩家 {binding.PlayerName} 当前不在线。",
                _ => "传送需要消耗 1 个时空齿轮，你的背包中没有该物品。"
            };
            await ReplyAsync(runtime, eventPayload, message, cancellationToken);
            return;
        }

        await _serverProcessService.SendCommandAsync(binding.ProfileId, command, cancellationToken);
        await ReplyAsync(
            runtime,
            eventPayload,
            $"已将 {binding.PlayerName} 传送到设置点 {point.Name}（{FormatTeleportCoordinate(point.X)}, {FormatTeleportCoordinate(point.Y)}, {FormatTeleportCoordinate(point.Z)}）。",
            cancellationToken);
    }

    private static string BuildTeleportPointUsage(Vs2QQRuntimeContext runtime)
    {
        var names = runtime.TeleportPoints.Values
            .Select(static point => point.Name)
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return names.Count == 0
            ? "用法：/tp <设置点名称>。管理员尚未配置设置点。"
            : LimitText($"用法：/tp <设置点名称>\n可用设置点：{string.Join("、", names)}", MaxOneBotMessageLength);
    }

    internal static bool TryBuildTeleportServerCommand(
        string? playerName,
        RobotTeleportPoint? point,
        out string command)
    {
        command = string.Empty;
        var normalizedPlayerName = playerName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedPlayerName) ||
            normalizedPlayerName.Length > 64 ||
            normalizedPlayerName.Any(char.IsWhiteSpace) ||
            normalizedPlayerName.Any(char.IsControl) ||
            !RobotTeleportPointRules.TryNormalize(point, out var normalizedPoint))
        {
            return false;
        }

        command = $"/tp {normalizedPlayerName} {FormatTeleportCoordinate(normalizedPoint.X)} {FormatTeleportCoordinate(normalizedPoint.Y)} {FormatTeleportCoordinate(normalizedPoint.Z)}";
        return true;
    }

    internal static bool IsTeleportProfileBoundToGroup(
        string? playerProfileId,
        IEnumerable<string>? groupProfileIds)
    {
        var profileId = playerProfileId?.Trim() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(profileId) &&
               (groupProfileIds ?? []).Any(id => string.Equals(id?.Trim(), profileId, StringComparison.OrdinalIgnoreCase));
    }

    private static string FormatTeleportCoordinate(double value) =>
        value.ToString("0.######", CultureInfo.InvariantCulture);

    private async Task HandleModsListCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string args,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "Permission denied. Super admin only.", cancellationToken);
            return;
        }

        if (!TryParseModListExportFormat(args, out var format))
        {
            await ReplyAsync(runtime, eventPayload, "Usage: /modslist txt|pdf|md|xlsx|csv", cancellationToken);
            return;
        }

        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, string.Empty);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage) || targetResolution.Profile is null)
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        var profile = targetResolution.Profile;
        var mods = await _instanceModService.GetModsAsync(profile, cancellationToken);
        if (format == ModListExportFormat.Txt)
        {
            var lines = mods
                .OrderBy(static mod => mod.ModId, StringComparer.OrdinalIgnoreCase)
                .Select(static mod => $"{(string.IsNullOrWhiteSpace(mod.Name) ? mod.ModId : mod.Name).Trim()} {mod.Version.Trim()}")
                .ToList();
            foreach (var message in SplitOneBotMessages(lines))
            {
                await ReplyAsync(runtime, eventPayload, message, cancellationToken);
            }

            return;
        }

        var exportDirectory = Path.Combine(_api.DataDirectory, "exports");
        Directory.CreateDirectory(exportDirectory);
        var extension = _modListExportService.GetFileExtension(format);
        var fileName = $"mods-{SanitizeFileName(profile.Name)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.{extension}";
        var outputPath = Path.Combine(exportDirectory, fileName);

        await using (var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read))
        {
            await _modListExportService.ExportAsync(profile, mods, format, output, cancellationToken);
        }

        try
        {
            if (IsGroupMessage(eventPayload))
            {
                var groupId = GetInt64(eventPayload, "group_id");
                if (groupId <= 0)
                    throw new InvalidOperationException("Unable to identify the group.");
                await runtime.OneBot.UploadGroupFileAsync(groupId, outputPath, fileName, cancellationToken);
            }
            else
            {
                var userId = GetInt64(eventPayload, "user_id");
                if (userId <= 0)
                    throw new InvalidOperationException("Unable to identify the user.");
                await runtime.OneBot.UploadPrivateFileAsync(userId, outputPath, fileName, cancellationToken);
            }

            await ReplyAsync(runtime, eventPayload, $"已输出模组清单：{fileName}", cancellationToken);
        }
        finally
        {
            TryDeleteFile(outputPath);
        }
    }

    private async Task HandleModFileCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string args,
        ModFileArchiveScope scope,
        CancellationToken cancellationToken)
    {
        var commandName = scope == ModFileArchiveScope.All ? "/modfileall" : "/modfile";
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, "Permission denied. Super admin only.", cancellationToken);
            return;
        }

        if (!IsGroupMessage(eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, $"Use {commandName} in a group chat.", cancellationToken);
            return;
        }

        if (!string.IsNullOrWhiteSpace(args))
        {
            await ReplyAsync(runtime, eventPayload, $"Usage: {commandName}", cancellationToken);
            return;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, "Unable to identify the group.", cancellationToken);
            return;
        }

        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, string.Empty);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage) || targetResolution.Profile is null)
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        var profile = targetResolution.Profile;
        var mods = await _instanceModService.GetModsAsync(profile, cancellationToken);
        var includedCount = mods.Count(mod => scope == ModFileArchiveScope.All ||
            mod.Side?.Trim().ToLowerInvariant() is "universal" or "both" or "通用");
        if (includedCount == 0)
        {
            await ReplyAsync(
                runtime,
                eventPayload,
                scope == ModFileArchiveScope.All
                    ? "当前档案没有可发送的模组。"
                    : "当前档案没有可发送的 Universal 模组。",
                cancellationToken);
            return;
        }

        var exportDirectory = Path.Combine(_api.DataDirectory, "exports");
        Directory.CreateDirectory(exportDirectory);
        var scopeToken = scope == ModFileArchiveScope.All ? "all" : "universal";
        var fileName = $"mods-{scopeToken}-{SanitizeFileName(profile.Name)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.zip";
        var outputPath = Path.Combine(exportDirectory, fileName);
        try
        {
            await using (var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                await _modFileArchiveService.CreateModArchiveAsync(profile, mods, scope, output, cancellationToken);
            }

            await runtime.OneBot.UploadGroupFileAsync(groupId, outputPath, fileName, cancellationToken);
            var scopeText = scope == ModFileArchiveScope.All ? "全部模组" : "Universal 模组";
            await ReplyAsync(runtime, eventPayload, $"已发送模组压缩包：{fileName}（{includedCount} 个{scopeText}）", cancellationToken);
        }
        finally
        {
            TryDeleteFile(outputPath);
        }
    }

    private static bool TryParseModListExportFormat(string args, out ModListExportFormat format)
    {
        format = default;
        var value = (args ?? string.Empty).Trim().ToLowerInvariant();
        if (value.Contains(' ') || value.Contains('\t'))
            return false;

        switch (value)
        {
            case "txt": format = ModListExportFormat.Txt; return true;
            case "pdf": format = ModListExportFormat.Pdf; return true;
            case "md":
            case "markdown": format = ModListExportFormat.Markdown; return true;
            case "xlsx": format = ModListExportFormat.Xlsx; return true;
            case "csv": format = ModListExportFormat.Csv; return true;
            default: return false;
        }
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string((value ?? string.Empty).Select(character => invalid.Contains(character) ? '_' : character).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "profile" : sanitized;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Upload completion is authoritative; failed cleanup is harmless and will be retried by later exports.
        }
    }
}
