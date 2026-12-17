using static LauncherGo.PluginSdk.ExtensionLayout;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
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
    private static readonly HttpClient ModReleaseDownloadClient = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromMinutes(3)
    };

    private static readonly HttpClient ModReleaseMetadataClient = new() { Timeout = TimeSpan.FromSeconds(20) };

    private sealed record ModReleaseDownload(string FileName, string Version, string DownloadUrl, string Created);

    private async Task HandleModReleaseRequestAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string modId,
        string version,
        CancellationToken cancellationToken)
    {
        var groupId = GetInt64(eventPayload, "group_id");
        if (!runtime.CommandScope.IsGroupBound(groupId))
        {
            await ReplyAsync(runtime, eventPayload, L("此群尚未绑定到机器人实例。", "This group is not linked to a bot instance."), cancellationToken);
            return;
        }

        var profileIds = runtime.CommandScope.GetProfileIdsForGroup(groupId);
        if (profileIds.Count != 1 || GetScopedProfile(profileIds[0]) is not { } profile)
        {
            await ReplyAsync(runtime, eventPayload, L("此群必须只绑定一个可用实例，才能请求模组文件。", "This group must be linked to exactly one available instance to request mod files."), cancellationToken);
            return;
        }

        await ReplyAsync(runtime, eventPayload,
            string.Format(L("正在查找 {0} {1} 并下载文件。", "Looking up {0} {1} and downloading the file."), modId, version), cancellationToken);
        var outputPath = Path.Combine(_api.DataDirectory, "downloads", Guid.NewGuid().ToString("N"));
        try
        {
            var releases = await GetModReleasesAsync(modId, cancellationToken).ConfigureAwait(false);
            var exactReleases = releases.Where(candidate => candidate.Version.Equals(version.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
            var matchingReleases = exactReleases.Length > 0
                ? exactReleases
                : releases.Where(candidate => SameModVersion(candidate.Version, version)).ToArray();
            var release = matchingReleases
                .OrderByDescending(candidate => ParseReleaseDate(candidate.Created))
                .FirstOrDefault();
            if (release is null)
            {
                await ReplyAsync(runtime, eventPayload,
                    string.Format(L("ModDB 中未找到模组 {0} 的版本 {1}。", "ModDB has no release {1} for mod {0}."), modId, version), cancellationToken);
                return;
            }

            var downloadUrl = ValidateModReleaseDownloadUrl(release.DownloadUrl);
            var fileName = SafeModReleaseFileName(release.FileName, modId, release.Version);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            await DownloadModReleaseAsync(downloadUrl, outputPath, cancellationToken).ConfigureAwait(false);
            if (!await runtime.OneBot.UploadGroupFileAsync(groupId, outputPath, fileName, cancellationToken).ConfigureAwait(false))
                return;
            await ReplyAsync(runtime, eventPayload,
                string.Format(L("已将 {0} {1} 上传到群文件。", "Uploaded {0} {1} to the group files."), modId, release.Version), cancellationToken);
            EmitOutput($"[system] ModDB release uploaded · {modId}@{release.Version} · {profile.Name} · group {groupId}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex)
        {
            EmitOutput("[warn] ModDB release download failed · " + ex.Message);
            await ReplyAsync(runtime, eventPayload,
                string.Format(L("模组文件下载或上传失败：{0}", "Mod download or upload failed: {0}"), ex.Message), cancellationToken);
        }
        finally { TryDeleteFile(outputPath); }
    }

    private static async Task<IReadOnlyList<ModReleaseDownload>> GetModReleasesAsync(string modId, CancellationToken cancellationToken)
    {
        var url = $"https://mods.vintagestory.at/api/mod/{Uri.EscapeDataString(modId.Trim())}";
        using var response = await ModReleaseMetadataClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = document.RootElement;
        if (!root.TryGetProperty("statuscode", out var status) || status.ToString() != "200" ||
            !root.TryGetProperty("mod", out var mod) || mod.ValueKind != JsonValueKind.Object ||
            !mod.TryGetProperty("releases", out var releases) || releases.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException(L("ModDB 未返回有效的模组版本信息。", "ModDB did not return valid mod release information."));

        return releases.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.Object)
            .Select(item => new ModReleaseDownload(
                ReadElementString(item, "filename"),
                ReadElementString(item, "modversion"),
                ResolveModReleaseDownloadUrl(item),
                ReadElementString(item, "created")))
            .Where(item => !string.IsNullOrWhiteSpace(item.Version) && !string.IsNullOrWhiteSpace(item.DownloadUrl))
            .ToArray();
    }

    private static string ReadElementString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? value.ToString().Trim()
            : string.Empty;

    private static string ResolveModReleaseDownloadUrl(JsonElement release)
    {
        var mainfile = ReadElementString(release, "mainfile");
        var fileId = ReadElementString(release, "fileid");
        var fileName = ReadElementString(release, "filename");
        if (mainfile.Contains("/download//", StringComparison.Ordinal) &&
            long.TryParse(fileId, NumberStyles.None, CultureInfo.InvariantCulture, out var numericFileId) && numericFileId > 0 &&
            !string.IsNullOrWhiteSpace(fileName))
            return $"https://mods.vintagestory.at/download/{numericFileId}/{Uri.EscapeDataString(fileName)}";
        return mainfile;
    }

    private static bool SameModVersion(string left, string right)
    {
        static string Normalize(string value)
        {
            var trimmed = value.Trim();
            return trimmed.Length > 1 && (trimmed[0] is 'v' or 'V') && char.IsAsciiDigit(trimmed[1])
                ? trimmed[1..]
                : trimmed;
        }

        return Normalize(left).Equals(Normalize(right), StringComparison.OrdinalIgnoreCase);
    }

    private static DateTimeOffset ParseReleaseDate(string value) => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date) ? date : DateTimeOffset.MinValue;

    private static Uri ValidateModReleaseDownloadUrl(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
            !Uri.TryCreate(new Uri("https://mods.vintagestory.at/"), value.Trim(), out uri))
            throw new InvalidDataException(L("ModDB 返回了不受支持的下载地址。", "ModDB returned an unsupported download URL."));

        if (uri.Scheme != Uri.UriSchemeHttps ||
            !(uri.Host.Equals("moddbcdn.vintagestory.at", StringComparison.OrdinalIgnoreCase) ||
              uri.Host.Equals("mods.vintagestory.at", StringComparison.OrdinalIgnoreCase)) ||
            !string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidDataException(L("ModDB 返回了不受支持的下载地址。", "ModDB returned an unsupported download URL."));
        return uri;
    }

    private static string SafeModReleaseFileName(string sourceName, string modId, string version)
    {
        var name = Path.GetFileName(sourceName.Replace('\\', '/'));
        var invalid = Path.GetInvalidFileNameChars();
        name = new string(name.Where(character => !invalid.Contains(character) && !char.IsControl(character)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(name)) name = $"{modId}-{version}.zip";
        return name.Length > 180 ? name[^180..] : name;
    }

    private static async Task DownloadModReleaseAsync(Uri initialUri, string outputPath, CancellationToken token)
    {
        var currentUri = initialUri;
        for (int redirects = 0; redirects <= 3; redirects++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, currentUri);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("LauncherGo-QQBot", "3.0"));
            using var response = await ModReleaseDownloadClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location)
            {
                if (redirects == 3) throw new HttpRequestException("ModDB redirected the download too many times.");
                currentUri = ValidateModReleaseDownloadUrl(location.IsAbsoluteUri ? location.AbsoluteUri : new Uri(currentUri, location).AbsoluteUri);
                continue;
            }
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            await using var destination = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 81920, useAsync: true);
            var buffer = new byte[81920];
            while (true)
            {
                int read = await source.ReadAsync(buffer, token).ConfigureAwait(false);
                if (read == 0) break;
                await destination.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
            }
            if (destination.Length == 0) throw new InvalidDataException(L("ModDB 下载的文件为空。", "The downloaded ModDB file is empty."));
            return;
        }
        throw new HttpRequestException("ModDB download redirect could not be resolved.");
    }

    private async Task HandleSendCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string args,
        CancellationToken cancellationToken)
    {
        if (!HasAdminPermission(runtime, eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, L("权限不足。仅超级管理员可执行。", "Permission denied. Super admin only."), cancellationToken);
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
        await ReplyAsync(runtime, eventPayload, string.Format(L("已发送服务端指令：{0}", "Server command sent: {0}"), commandText), cancellationToken);
    }

    private async Task HandleBindCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string playerName,
        CancellationToken cancellationToken)
    {
        if (!runtime.Settings.EnablePlayerBinding)
        {
            await ReplyAsync(runtime, eventPayload, L("QQ 玩家绑定已关闭。", "QQ player linking is disabled."), cancellationToken);
            return;
        }

        if (!IsGroupMessage(eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, L("请在已绑定服务器的 QQ 群中使用 /bind <游戏玩家名>。", "Use /bind <player> in a group linked to a server."), cancellationToken);
            return;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        var qqUserId = GetInt64(eventPayload, "user_id");
        var normalizedName = NormalizeDisplayText(playerName);
        if (groupId <= 0 || !runtime.BoundGroupIds.Contains(groupId))
        {
            await ReplyAsync(runtime, eventPayload, L("当前群未绑定服务器档案。", "This group is not linked to an instance."), cancellationToken);
            return;
        }
        if (qqUserId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, L("无法识别当前 QQ 用户。", "Could not identify this QQ user."), cancellationToken);
            return;
        }
        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 64 || normalizedName.Any(char.IsWhiteSpace))
        {
            await ReplyAsync(runtime, eventPayload, L("用法：/bind <游戏玩家名>", "Usage: /bind <player>"), cancellationToken);
            return;
        }

        var profileId = runtime.GetPrimaryProfileIdForGroup(groupId);
        if (string.IsNullOrWhiteSpace(profileId))
        {
            await ReplyAsync(runtime, eventPayload, L("当前群绑定了多个服务器档案，无法确定玩家所在服务器。", "This group is linked to several server instances."), cancellationToken);
            return;
        }
        var profile = GetScopedProfile(profileId);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, L("绑定的服务器档案不存在。", "The linked server instance is missing."), cancellationToken);
            return;
        }

        var result = await QueryBridgeForProfileAsync(profile, "players.list", cancellationToken);
        if (result?.Success != true || result.Data is null)
        {
            await ReplyAsync(runtime, eventPayload, L("服务器桥接不可用，暂时无法发起绑定验证。", "Server Bridge is unavailable. Player linking cannot start."), cancellationToken);
            return;
        }
        var player = result.Data["players"] is JsonArray players
            ? players.OfType<JsonObject>().FirstOrDefault(item =>
                string.Equals(ReadString(item, "name"), normalizedName, StringComparison.OrdinalIgnoreCase) &&
                (ReadBool(item, "playing") ?? ReadBool(item, "online") is not false))
            : null;
        if (player is null)
        {
            await ReplyAsync(runtime, eventPayload, string.Format(L("未在服务器 {1} 找到在线玩家：{0}", "{0} is not online on {1}."), normalizedName, profile.Name), cancellationToken);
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
            string.Format(L("绑定验证已开始：请使用游戏玩家 {0} 在服务器聊天中发送 QQ 号 {1}。验证在 10 分钟内有效。", "As {0}, send your QQ ID {1} in the game chat within 10 minutes."), canonicalName, qqUserId),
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
            await ReplyAsync(runtime, eventPayload, L("该指令包含个人信息，请私聊机器人使用 /myinfo。", "Use /myinfo in a private chat."), cancellationToken);
            return;
        }
        if (!string.IsNullOrWhiteSpace(args))
        {
            await ReplyAsync(runtime, eventPayload, L("用法：/myinfo", "Usage: /myinfo"), cancellationToken);
            return;
        }

        var qqUserId = GetInt64(eventPayload, "user_id");
        var binding = qqUserId > 0 ? runtime.PlayerBindings.GetBinding(qqUserId) : null;
        if (binding is null)
        {
            await ReplyAsync(runtime, eventPayload, L("尚未绑定游戏玩家，请先在服务器绑定群使用 /bind <游戏玩家名>。", "Use /bind <player> in a linked group first."), cancellationToken);
            return;
        }
        var profile = GetScopedProfile(binding.ProfileId);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, L("绑定的服务器档案已不存在，请重新绑定。", "The linked instance is missing. Link the player again."), cancellationToken);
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
                ? L("服务器桥接不可用，暂时无法读取玩家信息。", "Server Bridge is unavailable. Player details could not be loaded.")
                : string.Equals(result.ErrorCode, "unsupported-capability", StringComparison.OrdinalIgnoreCase)
                    ? L("服务器桥接未启用扩展玩家信息，请由管理员启用后重试。", "Ask an administrator to enable extended player details in Server Bridge.")
                    : string.Equals(result.ErrorCode, "player-not-online", StringComparison.OrdinalIgnoreCase)
                        ? string.Format(L("绑定玩家 {0} 当前不在线，无法读取实时信息。", "{0} is offline. Live details are unavailable."), binding.PlayerName)
                        : string.Format(L("玩家信息查询失败：{0}", "Could not read player details: {0}"), Safe(result.Error));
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
            await ReplyAsync(runtime, eventPayload, L("请在已绑定服务器的 QQ 群中使用 /tp <设置点名称>。", "Use /tp <point> in a linked group."), cancellationToken);
            return;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        var qqUserId = GetInt64(eventPayload, "user_id");
        var boundProfileIds = runtime.CommandScope.GetProfileIdsForGroup(groupId);
        if (groupId <= 0 || boundProfileIds.Count == 0)
        {
            await ReplyAsync(runtime, eventPayload, L("当前群未绑定服务器档案。", "This group is not linked to an instance."), cancellationToken);
            return;
        }

        var binding = qqUserId > 0 ? runtime.PlayerBindings.GetBinding(qqUserId) : null;
        if (binding is null)
        {
            await ReplyAsync(runtime, eventPayload, L("尚未绑定游戏玩家，请先使用 /bind <游戏玩家名> 完成绑定。", "Use /bind <player> before teleporting."), cancellationToken);
            return;
        }

        if (!IsTeleportProfileBoundToGroup(binding.ProfileId, boundProfileIds))
        {
            await ReplyAsync(runtime, eventPayload, L("当前群未绑定你所绑定玩家所在的服务器档案。", "This group is not linked to the player's instance."), cancellationToken);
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
            await ReplyAsync(runtime, eventPayload, string.Format(L("未找到设置点：{0}\n{1}", "Unknown teleport point: {0}\n{1}"), requestedName, BuildTeleportPointUsage(runtime)), cancellationToken);
            return;
        }

        if (!TryBuildTeleportServerCommand(binding.PlayerName, point, out var command))
        {
            await ReplyAsync(runtime, eventPayload, L("玩家绑定或设置点坐标无效，请重新绑定或联系管理员检查配置。", "The player link or teleport coordinates are invalid. Relink the player or check the point."), cancellationToken);
            return;
        }

        var profile = GetScopedProfile(binding.ProfileId);
        if (profile is null)
        {
            await ReplyAsync(runtime, eventPayload, L("绑定的服务器档案不存在。", "The linked server instance is missing."), cancellationToken);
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
                "unsupported-capability" => L("服务器桥接未启用扩展玩家信息，暂时无法验证时空齿轮。", "Enable extended player details in Server Bridge to verify temporal gears."),
                "player-not-online" => string.Format(L("绑定玩家 {0} 当前不在线。", "{0} is offline."), binding.PlayerName),
                _ => L("传送需要消耗 1 个时空齿轮，你的背包中没有该物品。", "Teleporting costs one temporal gear. Your inventory has none.")
            };
            await ReplyAsync(runtime, eventPayload, message, cancellationToken);
            return;
        }

        await _serverProcessService.SendCommandAsync(binding.ProfileId, command, cancellationToken);
        await ReplyAsync(
            runtime,
            eventPayload,
            string.Format(L("已将 {0} 传送到设置点 {1}（{2}, {3}, {4}）。", "Teleported {0} to {1} ({2}, {3}, {4})."), binding.PlayerName, point.Name, FormatTeleportCoordinate(point.X), FormatTeleportCoordinate(point.Y), FormatTeleportCoordinate(point.Z)),
            cancellationToken);
    }

    private static string BuildTeleportPointUsage(Vs2QQRuntimeContext runtime)
    {
        var names = runtime.TeleportPoints.Values
            .Select(static point => point.Name)
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return names.Count == 0
            ? L("用法：/tp <设置点名称>。管理员尚未配置设置点。", "Usage: /tp <point>. No teleport points are configured.")
            : LimitText(string.Format(L("用法：/tp <设置点名称>\n可用设置点：{0}", "Usage: /tp <point>\nAvailable points: {0}"),
                string.Join(CultureInfo.CurrentCulture.TextInfo.ListSeparator + " ", names)), MaxOneBotMessageLength);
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
            await ReplyAsync(runtime, eventPayload, L("权限不足。仅超级管理员可执行。", "Permission denied. Super admin only."), cancellationToken);
            return;
        }

        if (!TryParseModListExportFormat(args, out var format))
        {
            await ReplyAsync(runtime, eventPayload, L("用法：/modslist txt|pdf|md|xlsx|csv", "Usage: /modslist txt|pdf|md|xlsx|csv"), cancellationToken);
            return;
        }

        await SendModListAsync(runtime, eventPayload, format, asAttachment: false, cancellationToken);
    }

    private async Task SendModListAsync(Vs2QQRuntimeContext runtime, JsonObject eventPayload,
        ModListExportFormat format, bool asAttachment, CancellationToken cancellationToken)
    {
        var targetResolution = ResolveServerCommandProfile(runtime, eventPayload, string.Empty);
        if (!string.IsNullOrWhiteSpace(targetResolution.ErrorMessage) || targetResolution.Profile is null)
        {
            await ReplyAsync(runtime, eventPayload, targetResolution.ErrorMessage, cancellationToken);
            return;
        }

        var profile = targetResolution.Profile;
        var mods = await _instanceModService.GetModsAsync(profile, cancellationToken);
        if (format == ModListExportFormat.Txt && !asAttachment)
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

        var extension = _modListExportService.GetFileExtension(format);
        var fileName = $"mods-{SanitizeFileName(profile.Name)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.{extension}";
        await SendAttachmentAsync(runtime, eventPayload, fileName,
            (stream, token) => _modListExportService.ExportAsync(profile, mods, format, stream, token), cancellationToken);
    }

    private async Task SendAttachmentAsync(Vs2QQRuntimeContext runtime, JsonObject eventPayload, string fileName,
        Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        if (await UploadAttachmentAsync(runtime.OneBot, eventPayload, _api.DataDirectory, fileName, write, cancellationToken))
            await ReplyAsync(runtime, eventPayload, string.Format(L("已发送文件：{0}", "File sent: {0}"), fileName), cancellationToken);
    }

    internal static async Task<bool> UploadAttachmentAsync(Vs2QQOneBotClient oneBot, JsonObject eventPayload,
        string dataDirectory, string fileName, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        var directory = Directory.CreateDirectory(Path.Combine(dataDirectory, "exports"));
        var outputPath = Path.Combine(directory.FullName, Guid.NewGuid().ToString("N") + Path.GetExtension(fileName));
        try
        {
            await using (var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await write(output, cancellationToken);

            if (IsGroupMessage(eventPayload))
            {
                var groupId = GetInt64(eventPayload, "group_id");
                if (groupId <= 0)
                    throw new InvalidOperationException(L("无法识别此群。", "Unable to identify the group."));
                return await oneBot.UploadGroupFileAsync(groupId, outputPath, fileName, cancellationToken);
            }
            var userId = GetInt64(eventPayload, "user_id");
            if (userId <= 0)
                throw new InvalidOperationException(L("无法识别此用户。", "Unable to identify the user."));
            await oneBot.UploadPrivateFileAsync(userId, outputPath, fileName, cancellationToken);
            return true;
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
            await ReplyAsync(runtime, eventPayload, L("权限不足。仅超级管理员可执行。", "Permission denied. Super admin only."), cancellationToken);
            return;
        }

        if (!IsGroupMessage(eventPayload))
        {
            await ReplyAsync(runtime, eventPayload, string.Format(L("请在群聊中使用 {0}。", "Use {0} in a group chat."), commandName), cancellationToken);
            return;
        }

        if (!string.IsNullOrWhiteSpace(args))
        {
            await ReplyAsync(runtime, eventPayload, string.Format(L("用法：{0}", "Usage: {0}"), commandName), cancellationToken);
            return;
        }

        var groupId = GetInt64(eventPayload, "group_id");
        if (groupId <= 0)
        {
            await ReplyAsync(runtime, eventPayload, L("无法识别此群。", "Unable to identify the group."), cancellationToken);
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
                    ? L("当前档案没有可发送的模组。", "The instance has no mods to send.")
                    : L("当前档案没有可发送的 Universal 模组。", "The instance has no universal mods to send."),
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

            if (!await runtime.OneBot.UploadGroupFileAsync(groupId, outputPath, fileName, cancellationToken))
                return;
            var scopeText = scope == ModFileArchiveScope.All ? L("全部模组", "all mods") : L("Universal 模组", "universal mods");
            await ReplyAsync(runtime, eventPayload, string.Format(L("已发送模组压缩包：{0}（{1} 个{2}）", "Sent mod archive: {0} ({1}, {2})"), fileName, includedCount, scopeText), cancellationToken);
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
