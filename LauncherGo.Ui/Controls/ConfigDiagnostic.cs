using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Tomlyn.Parsing;
using Tomlyn.Syntax;

namespace LauncherGo.Ui.Controls;

internal sealed record ConfigDiagnostic(string Format, int Offset, int Length, string Reason)
{
    public static bool Supports(string extension) => extension is ".json" or ".jsonc" or ".xml" or ".toml";

    public static ConfigDiagnostic? Parse(string text, string extension)
    {
        try
        {
            if (extension is ".json" or ".jsonc")
            {
                using var document = JsonDocument.Parse(text, new JsonDocumentOptions
                {
                    AllowTrailingCommas = extension == ".jsonc",
                    CommentHandling = extension == ".jsonc" ? JsonCommentHandling.Skip : JsonCommentHandling.Disallow
                });
            }
            else if (extension == ".xml") XDocument.Parse(text, LoadOptions.PreserveWhitespace);
            else if (extension == ".toml")
            {
                var doc = SyntaxParser.Parse(text.EndsWith('\n') ? text : text + "\n");
                if (doc.HasErrors)
                {
                    var error = doc.Diagnostics.First(d => d.Kind == DiagnosticMessageKind.Error);
                    return At(text, "TOML", Math.Clamp(error.Span.Offset, 0, text.Length), error.Message);
                }
            }
            return null;
        }
        catch (JsonException ex)
        {
            // System.Text.Json counts LF-delimited lines and UTF-8 bytes. The editor uses UTF-16 offsets.
            int offset = 0;
            for (long i = 0; i < ex.LineNumber && offset < text.Length; i++)
            {
                var next = text.IndexOf('\n', offset);
                offset = next < 0 ? text.Length : next + 1;
            }
            long bytes = ex.BytePositionInLine ?? 0;
            foreach (var rune in text.AsSpan(offset).EnumerateRunes())
            {
                if (rune.Utf8SequenceLength > bytes) break;
                bytes -= rune.Utf8SequenceLength;
                offset += rune.Utf16SequenceLength;
            }
            var detail = ex.Message.Split(" LineNumber:", 2, StringSplitOptions.None)[0].TrimEnd(' ', '|');
            return At(text, extension == ".jsonc" ? "JSONC" : "JSON", offset, detail);
        }
        catch (XmlException ex)
        {
            int offset = 0;
            for (int line = 1; line < ex.LineNumber && offset < text.Length; line++)
            {
                int next = text.AsSpan(offset).IndexOfAny('\r', '\n');
                if (next < 0) { offset = text.Length; break; }
                offset += next + 1;
                if (text[offset - 1] == '\r' && offset < text.Length && text[offset] == '\n') offset++;
            }
            return At(text, "XML", Math.Min(text.Length, offset + Math.Max(0, ex.LinePosition - 1)), ex.Message);
        }
    }

    private static ConfigDiagnostic At(string text, string format, int offset, string reason)
    {
        var end = offset;
        if (offset < text.Length && text[offset] is not ('\r' or '\n'))
        {
            end += char.IsSurrogatePair(text, offset) ? 2 : 1;
            if (char.IsLetterOrDigit(text[offset]))
                while (end < text.Length && char.IsLetterOrDigit(text[end])) end++;
        }
        return new(format, offset, end - offset, reason);
    }
}
