using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal static class RobotOneBotMessageBuilder
{
    public static JsonArray BuildTextMessage(string text) => BuildSegment("text", "text", text);

    // Format only the bot's own labels and HTTP links. Never interpret user text as QQ commands.
    public static JsonArray? BuildNativeMessage(JsonNode message)
    {
        if (message is JsonValue value) message = BuildTextMessage(value.GetValue<string>());
        if (message is not JsonArray segments) return null;
        var result = new JsonArray();
        var formatted = false;
        foreach (var segment in segments)
        {
            if ((string?)segment?["type"] != "text" || (string?)segment["data"]?["text"] is not { Length: > 0 } text)
            {
                result.Add(segment?.DeepClone());
                continue;
            }
            var content = string.Join('\n', text.ReplaceLineEndings("\n").Split('\n').Select(FormatLine));
            result.Add(new JsonObject { ["type"] = "markdown", ["data"] = new JsonObject { ["content"] = content } });
            formatted = true;
        }
        return formatted ? result : null;
    }

    private static string FormatLine(string line)
    {
        static string Escape(string value) => Regex.Replace(value, @"[\\*_~#\[\]<>`]", @"\$0");
        static string Link(Uri uri)
        {
            var label = uri.Host == "mods.vintagestory.at" ? "ModDB" : uri.Host;
            var url = uri.AbsoluteUri.Replace("(", "%28").Replace(")", "%29");
            return $"[{Escape(label)}]({url})";
        }
        static string Body(string value)
        {
            var parts = Regex.Split(value, @"(https?://[^\s<>""（）【】，。！？]+)", RegexOptions.IgnoreCase);
            return string.Concat(parts.Select((part, i) => i % 2 == 1 &&
                Uri.TryCreate(part, UriKind.Absolute, out var uri) && uri.UserInfo.Length == 0
                    ? Link(uri) : Escape(part)));
        }

        if (line.StartsWith("🆕 ") || line.StartsWith("🔄 ") || line.StartsWith("💬 Discourse ") ||
            line.StartsWith("📝 Discourse ") || line.StartsWith("✏️ Discourse "))
            return "## " + Escape(line);
        var fields = line.Split('｜');
        if (fields is [var name, var summary, var url] && url.StartsWith("https://mods.vintagestory.at/", StringComparison.Ordinal))
            return $"**{Escape(name)}** · {Escape(summary)} · {Body(url)}";
        var label = Regex.Match(line, @"^(?:【(?<title>[^】]+)】|\[(?<title>[^\]]+)\]|(?<title>[\p{L} ]{1,24})(?:：|: ))\s*");
        if (label.Success)
            return $"**{Escape(label.Groups["title"].Value)}** " + Body(line[label.Length..]);
        var separator = line.IndexOf(" - ", StringComparison.Ordinal);
        if (line.StartsWith('/') && separator > 0)
            return $"**{Escape(line[..separator])}** {Body(line[(separator + 3)..])}";
        var divider = line.IndexOf(" · ", StringComparison.Ordinal);
        if (divider is > 0 and <= 48 && !line[..divider].Contains("://"))
            return $"**{Escape(line[..divider])}** · {Body(line[(divider + 3)..])}";
        return Body(line);
    }

    public static string PlainText(string text)
    {
        var lines = new List<string>();
        var inCode = false;
        foreach (var raw in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length >= 6 && line.StartsWith("```", StringComparison.Ordinal) && line.EndsWith("```", StringComparison.Ordinal))
            {
                lines.Add(line[3..^3]);
                continue;
            }
            if (line.StartsWith("```", StringComparison.Ordinal) || line.StartsWith("~~~", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }
            if (line.Length == 0) continue;
            if (inCode) { lines.Add(raw); continue; }
            if (Regex.IsMatch(line, @"^(?:[-*_]{3,}|\|?\s*:?-{3,}:?\s*(?:\|\s*:?-{3,}:?\s*)+\|?)$")) continue;
            if (line.StartsWith('|') && line.EndsWith('|') && line.Length > 1)
                line = string.Join(" · ", line[1..^1].Split('|', StringSplitOptions.TrimEntries));
            line = Regex.Replace(line, @"^(?:#{1,6}\s+|>\s*|[-+*]\s+)+", "");
            line = Regex.Replace(line, @"!?\[([^\]]*)\]\((https?://[^\s)]+)\)", "$1（$2）", RegexOptions.NonBacktracking);
            line = Regex.Replace(line, @"\*\*(.+?)\*\*|~~(.+?)~~|`([^`]+)`|__(.+?)__|\*([^\s*][^*]*)\*",
                "$1$2$3$4$5", RegexOptions.NonBacktracking);
            line = Regex.Replace(line, @"(?<![\w/])_([^_\s][^_]*?)_(?!\w)", "$1");
            line = Regex.Replace(line, @"^(【[^】]+】)\s+", "$1");
            if (line.Length > 0) lines.Add(line);
        }
        return lines.Count == 0 ? text.Trim() : string.Join('\n', lines);
    }

    public static JsonArray BuildCustomMessage(RobotCustomCommand command)
    {
        if (!RobotCustomCommandRules.TryNormalize(command, out var normalized))
        {
            throw new ArgumentException("Invalid robot custom command.", nameof(command));
        }

        return normalized.MessageType switch
        {
            RobotCustomMessageType.Text => BuildTextMessage(PlainText(normalized.Content)),
            RobotCustomMessageType.Image => BuildSegment("image", "file", normalized.Content),
            _ => throw new ArgumentOutOfRangeException(nameof(command), normalized.MessageType, null)
        };
    }

    private static JsonArray BuildSegment(string type, string dataKey, string value)
    {
        return
        [
            new JsonObject
            {
                ["type"] = type,
                ["data"] = new JsonObject
                {
                    [dataKey] = value
                }
            }
        ];
    }
}
