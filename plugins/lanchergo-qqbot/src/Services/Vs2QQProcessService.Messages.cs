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
    private async Task<string> ExtractPlainTextAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        CancellationToken cancellationToken)
    {
        if (eventPayload.TryGetPropertyValue("message", out var messageNode) && messageNode is not null)
        {
            var segmentText = await ExtractOneBotMessageNodeTextAsync(runtime, eventPayload, messageNode, cancellationToken);
            if (!string.IsNullOrWhiteSpace(segmentText))
            {
                return NormalizeOutboundText(segmentText);
            }
        }

        var message = GetString(eventPayload, "raw_message");
        if (!string.IsNullOrWhiteSpace(message))
        {
            var expandedMessage = await ExpandCqAtSegmentsAsync(runtime, eventPayload, message, cancellationToken);
            return NormalizeOutboundText(expandedMessage);
        }

        var fallbackMessage = await ExpandCqAtSegmentsAsync(
            runtime,
            eventPayload,
            GetString(eventPayload, "message"),
            cancellationToken);
        return NormalizeOutboundText(fallbackMessage);
    }

    private async Task<string> ExtractOneBotMessageNodeTextAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        JsonNode messageNode,
        CancellationToken cancellationToken)
    {
        if (messageNode is JsonValue valueNode && valueNode.TryGetValue<string>(out var textValue))
        {
            return await ExpandCqAtSegmentsAsync(runtime, eventPayload, textValue, cancellationToken);
        }

        if (messageNode is not JsonArray segments)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        foreach (var segment in segments.OfType<JsonObject>())
        {
            var type = GetString(segment, "type").Trim().ToLowerInvariant();
            var data = segment["data"] as JsonObject;
            switch (type)
            {
                case "text":
                    parts.Add(data is null ? string.Empty : GetString(data, "text"));
                    break;
                case "image":
                case "mface":
                case "face":
                case "marketface":
                    parts.Add(L("[图片]", "[Image]"));
                    break;
                case "at":
                    parts.Add(await FormatAtSegmentTextAsync(runtime, eventPayload, data, cancellationToken));
                    break;
                case "record":
                    parts.Add(L("[语音]", "[Voice message]"));
                    break;
                case "video":
                    parts.Add(L("[视频]", "[Video]"));
                    break;
                case "file":
                    parts.Add(L("[文件]", "[File]"));
                    break;
                case "reply":
                    break;
                default:
                    if (!string.IsNullOrWhiteSpace(type))
                    {
                        parts.Add(L("[消息]", "[Message]"));
                    }
                    break;
            }
        }

        return string.Concat(parts);
    }

    private async Task<string> ExpandCqAtSegmentsAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string text,
        CancellationToken cancellationToken)
    {
        var source = text ?? string.Empty;
        var matches = CqAtRegex.Matches(source);
        if (matches.Count == 0)
        {
            return source;
        }

        var result = new StringBuilder(source.Length);
        var position = 0;
        foreach (Match match in matches)
        {
            result.Append(source, position, match.Index - position);
            var qqMatch = CqAtQqParameterRegex.Match(match.Groups["params"].Value);
            if (!qqMatch.Success)
            {
                result.Append(L("@用户", "@user"));
            }
            else
            {
                var data = new JsonObject
                {
                    ["qq"] = WebUtility.HtmlDecode(qqMatch.Groups["qq"].Value)
                };
                result.Append(await FormatAtSegmentTextAsync(runtime, eventPayload, data, cancellationToken));
            }

            position = match.Index + match.Length;
        }

        result.Append(source, position, source.Length - position);
        return result.ToString();
    }

    private async Task<string> FormatAtSegmentTextAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        JsonObject? data,
        CancellationToken cancellationToken)
    {
        if (data is null)
        {
            return L("@用户", "@user");
        }

        var qq = GetString(data, "qq");
        if (string.Equals(qq, "all", StringComparison.OrdinalIgnoreCase))
        {
            return L("@全体成员", "@everyone");
        }

        var displayName = GetSafeAtDisplayName(data, qq);
        if (string.IsNullOrWhiteSpace(displayName)
            && long.TryParse(qq, NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId)
            && userId > 0)
        {
            var groupId = GetInt64(eventPayload, "group_id");
            if (groupId > 0)
            {
                try
                {
                    displayName = await runtime.OneBot.GetGroupMemberDisplayNameAsync(
                        groupId,
                        userId,
                        cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    EmitOutput(string.Format(L("[warn] 无法在群 {0} 查询被提及的昵称。{1}", "[warn] Could not resolve a mentioned nickname in group {0}. {1}"), groupId, ex.Message));
                }
            }
        }

        return string.IsNullOrWhiteSpace(displayName)
            ? L("@用户", "@user")
            : "@" + Safe(displayName);
    }

    private static string GetSafeAtDisplayName(JsonObject data, string qq)
    {
        var displayName = NormalizeSafeAtDisplayName(GetString(data, "card"), qq);
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return displayName;
        }

        displayName = NormalizeSafeAtDisplayName(GetString(data, "name"), qq);
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return displayName;
        }

        return NormalizeSafeAtDisplayName(GetString(data, "nickname"), qq);
    }

    private static string NormalizeSafeAtDisplayName(string candidate, string qq)
    {
        var displayName = NormalizeDisplayText(candidate).Trim();
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return string.Empty;
        }

        if (IsQqIdentifierText(displayName))
        {
            return string.Empty;
        }

        var normalizedCandidate = displayName.TrimStart('@').Trim();
        if (string.IsNullOrWhiteSpace(normalizedCandidate))
        {
            return string.Empty;
        }

        var normalizedQq = (qq ?? string.Empty).Trim().TrimStart('@').Trim();
        return !string.IsNullOrWhiteSpace(normalizedQq) &&
               string.Equals(normalizedCandidate, normalizedQq, StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : normalizedCandidate;
    }

    private static bool IsQqIdentifierText(string value)
    {
        var text = (value ?? string.Empty).Trim().TrimStart('@').Trim();
        return QqIdentifierRegex.IsMatch(text);
    }

    private static string SanitizeOutboundMentionText(string text)
    {
        return QqNumberMentionRegex.Replace(text ?? string.Empty, L("@用户", "@user"));
    }

    private async Task ReplyAsync(Vs2QQRuntimeContext runtime, JsonObject eventPayload, string message, CancellationToken cancellationToken)
    {
        if (IsGroupMessage(eventPayload))
        {
            var groupId = GetInt64(eventPayload, "group_id");
            if (groupId > 0)
            {
                await runtime.OneBot.SendGroupMsgAsync(groupId, message, cancellationToken);
                return;
            }
        }

        var userId = GetInt64(eventPayload, "user_id");
        if (userId > 0)
        {
            await runtime.OneBot.SendPrivateMsgAsync(userId, message, cancellationToken);
        }
    }

    private async Task ReplyAsync(Vs2QQRuntimeContext runtime, JsonObject eventPayload, JsonNode message, CancellationToken cancellationToken)
    {
        if (IsGroupMessage(eventPayload))
        {
            var groupId = GetInt64(eventPayload, "group_id");
            if (groupId > 0)
            {
                await runtime.OneBot.SendGroupMsgAsync(groupId, message, cancellationToken);
                return;
            }
        }

        var userId = GetInt64(eventPayload, "user_id");
        if (userId > 0)
        {
            await runtime.OneBot.SendPrivateMsgAsync(userId, message, cancellationToken);
        }
    }

    private static bool IsGroupMessage(JsonObject eventPayload)
    {
        return string.Equals(GetString(eventPayload, "message_type"), "group", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool TryGetMentionPrompt(JsonObject eventPayload, string rawMessage, long selfId, out string prompt)
    {
        prompt = string.Empty;
        if (eventPayload["message"] is not JsonArray segments) return false;
        bool mentioned = segments.OfType<JsonObject>().Any(segment =>
            GetString(segment, "type").Equals("at", StringComparison.OrdinalIgnoreCase) &&
            GetInt64(segment["data"] as JsonObject ?? new JsonObject(), "qq") == selfId);
        if (!mentioned) return false;
        prompt = Regex.Replace(rawMessage, @"\s+", " ").Trim();
        prompt = Regex.Replace(prompt, @"@[^\s]+\s*", string.Empty).Trim();
        return true;
    }

    private static bool HasAdminPermission(Vs2QQRuntimeContext runtime, JsonObject eventPayload)
    {
        return runtime.CommandScope.IsAdmin(GetInt64(eventPayload, "user_id"));
    }

    internal static IReadOnlyList<(string Command, string Description)> BuiltInCommands(RobotAiSettings ai)
    {
        List<(string Command, string Description)> commands =
        [
            ("/help", L("显示指令帮助", "Show command help")),
            ("/moddb", L("管理员在绑定群推送 ModDB 最新发布和最新更新各 5 个", "Post 5 new and 5 updated ModDB mods in a linked group (admins)")),
            ("/send <command>", L("发送服务端指令（管理员）", "Send a server command (admins)")),
            ("/modslist txt|pdf|md|xlsx|csv", L("导出绑定实例的模组清单（管理员）", "Export the linked instance's mod list (admins)")),
            ("/modfile", L("发送通用模组包（群聊管理员）", "Send universal mods (group admins)")),
            ("/modfileall", L("发送全部模组（群聊管理员）", "Send all mods (group admins)")),
            ("<模组ID>@<版本号>", L("下载 ModDB 指定版本并上传到绑定群文件", "Download a ModDB release and upload it to the linked group")),
            ("/server status", L("查看实例状态", "Show instance status")),
            ("/server players", L("查看在线玩家", "Show online players")),
            ("/server start [instance]", L("启动指定或唯一绑定的实例（管理员）", "Start the specified or only linked instance (admins)")),
            ("/server stop [instance]", L("停止指定或唯一绑定的实例（管理员）", "Stop the specified or only linked instance (admins)")),
            ("/server password get", L("私聊获取服务器密码", "Get the server password by private message")),
            ("/server password set <password>", L("设置服务器密码，使用 - 清空（管理员）", "Set the password. Use - to clear it (admins)")),
            ("/bind <player>", L("在群聊发起游戏玩家绑定", "Link a game player in a group chat")),
            ("/myinfo", L("私聊查看已绑定玩家的信息", "Show linked player information in a private chat")),
            ("/tp <point>", L("传送到配置好的位置（绑定群）", "Teleport to a configured point (linked groups)"))
        ];
        if (ai.Enabled)
            commands.Add(("/ai <question>", ai.UseMcp
                ? L("让 AI 查日志或调用 MCP 工具（管理员）", "Ask AI to search logs or use MCP tools (admins)")
                : L("向 AI 提问（管理员）", "Ask the AI assistant (admins)")));
        return commands;
    }

    private static string BuildHelpText(Vs2QQRuntimeContext runtime)
    {

        var commands = BuiltInCommands(runtime.Settings.Ai).Select(item => $"{item.Command} - {item.Description}");
        if (runtime.CustomCommands.Count == 0)
            return string.Join(Environment.NewLine, commands);
        var custom = runtime.CustomCommands.Values
            .OrderBy(static item => item.Command, StringComparer.OrdinalIgnoreCase)
            .Select(static item => $"{item.Command} - " + (item.MessageType == RobotCustomMessageType.Image
                ? L("自定义图片", "Custom image") : L("自定义文本", "Custom text")));
        return string.Join(Environment.NewLine, commands.Append(L("自定义指令", "Custom commands")).Concat(custom));
    }

    private async Task<InstanceProfile> EnsureLaunchableProfileAsync(
        InstanceProfile profile,
        string preferredSavePath,
        CancellationToken cancellationToken)
    {
        var normalizedPreferredSavePath = NormalizeFullPath(preferredSavePath);
        if (!string.IsNullOrWhiteSpace(normalizedPreferredSavePath))
        {
            var saves = await _instanceSaveService.GetSavesAsync(profile, cancellationToken);
            var preferredSave = saves.FirstOrDefault(save =>
                NormalizeFullPath(save.FullPath).Equals(normalizedPreferredSavePath, StringComparison.OrdinalIgnoreCase));
            if (preferredSave is not null)
            {
                await PrepareProfileSaveForLaunchAsync(profile, preferredSave.FullPath, cancellationToken);
                return GetScopedProfile(profile.Id) ?? profile;
            }
        }

        var currentSavePath = NormalizeFullPath(profile.ActiveSaveFile);
        if (string.IsNullOrWhiteSpace(currentSavePath))
        {
            currentSavePath = NormalizeFullPath(_instanceProfileService.GetDefaultSaveFilePath(profile.Id));
        }

        if (!string.IsNullOrWhiteSpace(currentSavePath))
        {
            await PrepareProfileSaveForLaunchAsync(profile, currentSavePath, cancellationToken);
        }

        return GetScopedProfile(profile.Id) ?? profile;
    }

    private async Task PrepareProfileSaveForLaunchAsync(
        InstanceProfile profile,
        string savePath,
        CancellationToken cancellationToken)
    {
        var normalizedSavePath = NormalizeFullPath(savePath);
        if (string.IsNullOrWhiteSpace(normalizedSavePath))
        {
            return;
        }

        if (File.Exists(normalizedSavePath))
        {
            var fileInfo = new FileInfo(normalizedSavePath);
            if (fileInfo.Length == 0)
            {
                File.Delete(normalizedSavePath);
            }
        }

        await _instanceSaveService.SetActiveSaveAsync(profile, normalizedSavePath, cancellationToken);
    }

    private static string NormalizeFullPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFullPath(path.Trim());
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string NormalizeServerCommand(string? value)
    {
        var text = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        text = string.Join(' ', text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries));
        return text.StartsWith('/') ? text : "/" + text;
    }

    private static string GetString(JsonObject obj, string key)
    {
        return obj.TryGetPropertyValue(key, out var node) && node is not null
            ? node.ToString()
            : string.Empty;
    }

    internal static long GetInt64(JsonObject obj, string key, long fallback = 0)
    {
        if (!obj.TryGetPropertyValue(key, out var node) || node is null)
        {
            return fallback;
        }

        if (node is JsonValue valueNode)
        {
            if (valueNode.TryGetValue<long>(out var longValue))
            {
                return longValue;
            }

            if (valueNode.TryGetValue<int>(out var intValue))
            {
                return intValue;
            }
        }

        return long.TryParse(node.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;
    }

    private void EmitOutput(string message)
    {
        OutputReceived?.Invoke(this, message);
    }

    private static IReadOnlyList<string> SplitOneBotMessages(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return [];
        }

        var result = new List<string>();
        var builder = new StringBuilder();
        foreach (var line in lines)
        {
            var safeLine = line ?? string.Empty;
            if (builder.Length > 0 &&
                builder.Length + Environment.NewLine.Length + safeLine.Length > MaxOneBotMessageLength)
            {
                result.Add(builder.ToString());
                builder.Clear();
            }

            if (safeLine.Length > MaxOneBotMessageLength)
            {
                if (builder.Length > 0)
                {
                    result.Add(builder.ToString());
                    builder.Clear();
                }

                for (var offset = 0; offset < safeLine.Length; offset += MaxOneBotMessageLength)
                {
                    result.Add(safeLine.Substring(offset, Math.Min(MaxOneBotMessageLength, safeLine.Length - offset)));
                }
                continue;
            }

            if (builder.Length > 0)
            {
                builder.AppendLine();
            }
            builder.Append(safeLine);
        }

        if (builder.Length > 0)
        {
            result.Add(builder.ToString());
        }

        return result;
    }

    private static bool IsServerRelayEchoText(string? text)
    {
        var normalized = NormalizeDisplayText(text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        return ServerRelayEchoRegex.IsMatch(normalized) || GroupRelayEchoRegex.IsMatch(normalized);
    }

    private static string NormalizeInboundServerText(string? senderName, string? rawText)
    {
        var text = NormalizeDisplayText(rawText);

        if (!string.IsNullOrWhiteSpace(senderName) && !string.IsNullOrWhiteSpace(text))
        {
            var escapedSender = Regex.Escape(senderName.Trim());
            text = Regex.Replace(
                text,
                $"^{escapedSender}\\s*[:：]\\s*",
                string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            text = text.Trim();
        }

        return text;
    }

    private static string NormalizeDisplayText(string? rawText)
    {
        var text = WebUtility.HtmlDecode(rawText ?? string.Empty);
        text = HtmlTagRegex.Replace(text, string.Empty);
        text = CqImageRegex.Replace(text, L("[图片]", "[Image]"));
        text = CqCodeRegex.Replace(text, L("[消息]", "[Message]"));
        text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        text = MultiWhitespaceRegex.Replace(text, " ");
        return text;
    }

    private static string FormatDisplayTime(string? rawTimestamp)
    {
        if (!string.IsNullOrWhiteSpace(rawTimestamp))
        {
            var value = rawTimestamp.Trim();

            if (HasExplicitTimeZone(value) &&
                DateTimeOffset.TryParse(
                    value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal,
                    out var offsetParsed))
            {
                return offsetParsed.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            }

            if (DateTime.TryParse(
                    value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal,
                    out var parsed))
            {
                return parsed.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            }

            var match = TimePartRegex.Match(value);
            if (match.Success)
            {
                return match.Groups["time"].Value;
            }
        }

        return DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static bool HasExplicitTimeZone(string value)
    {
        var trimmed = value.Trim();
        return trimmed.EndsWith('Z')
               || trimmed.EndsWith('z')
               || Regex.IsMatch(trimmed, @"[+-]\d{2}:?\d{2}$", RegexOptions.CultureInvariant);
    }

    private static string Safe(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
    }
}
