using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Controls;

internal sealed partial class LogLevelColorizer : DocumentColorizingTransformer
{
    private const string Timestamp = @"(?:(?:\d{1,2}\.\d{1,2}\.\d{4}|\d{4}-\d{2}-\d{2}) )?\d{1,2}:\d{2}:\d{2}(?:\.\d+)?";

    // Vintage Story writes "timestamp [Server Level]"; LauncherGo writes "[timestamp LEVEL]".
    [GeneratedRegex(@"^(?:" + Timestamp + @"\s+)?\[(?:" + Timestamp + @"\s+|Server\s+)?(?<level>[a-z]+)\]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LevelPrefix();

    protected override void ColorizeLine(DocumentLine line)
    {
        var prefix = CurrentContext.Document.GetText(line.Offset, Math.Min(line.Length, 96));
        var match = LevelPrefix().Match(prefix);
        if (!match.Success) return;

        var label = match.Groups["level"];
        var severity = LogSeverityParser.FromLabel(label.Value);
        var view = CurrentContext.TextView;
        if (severity == LogSeverity.Unknown ||
            view.FindResource(view.ActualThemeVariant, $"Log{severity}Brush") is not IBrush brush) return;

        var start = line.Offset + label.Index;
        ChangeLinePart(start, start + label.Length, element => element.TextRunProperties.SetForegroundBrush(brush));
    }
}
