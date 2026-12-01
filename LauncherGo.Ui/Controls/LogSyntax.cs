using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Markup.Xaml.MarkupExtensions;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Controls;

internal static partial class LogSyntax
{
    [GeneratedRegex("""(?<time>(?:(?:\d{1,2}\.\d{1,2}\.\d{4}|\d{4}-\d\d-\d\d) )?\d{1,2}:\d\d:\d\d(?:\.\d+)?)|(?<exception>\b[\w.]*Exception\b)|(?<quoted>"[^"\r\n]*"|'[^'\r\n]*')|(?<field>\b[\w.:-]+=)|(?<module>\[(?:Server )?[\w.-]+\])|(?<level>\b(?:VRB|DBG|INF|WRN|ERR|FTL|Trace|Debug|Info|Information|Warning|Error|Fatal|Critical)\b)|(?<number>\b\d+(?:\.\d+)*\b)""", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex Tokens();

    public static IEnumerable<(int Start, int Length, string Brush)> Highlights(string value)
    {
        foreach (Match match in Tokens().Matches(value))
        {
            string brush;
            if (match.Groups["module"].Success || match.Groups["level"].Success)
            {
                var label = match.Value.Trim('[', ']');
                if (label.StartsWith("Server ", StringComparison.OrdinalIgnoreCase)) label = label[7..];
                var level = LogSeverityParser.FromLabel(label);
                brush = level == LogSeverity.Unknown ? "LogDebugBrush" : $"Log{level}Brush";
            }
            else if (match.Groups["exception"].Success) brush = "LogErrorBrush";
            else if (match.Groups["time"].Success) brush = "LogTraceBrush";
            else if (match.Groups["quoted"].Success) brush = "LogStringBrush";
            else if (match.Groups["field"].Success) brush = "LogInformationBrush";
            else brush = "LogWarningBrush";
            yield return (match.Index, match.Length, brush);
        }
    }
}

public sealed class LogContentText : SelectableTextBlock
{
    protected override Type StyleKeyOverride => typeof(SelectableTextBlock);
    public static readonly StyledProperty<string?> ValueProperty = AvaloniaProperty.Register<LogContentText, string?>(nameof(Value));
    public string? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ValueProperty) return;
        var value = Value ?? "";
        var inlines = Inlines!;
        inlines.Clear();
        int end = 0;
        foreach (var (start, length, brush) in LogSyntax.Highlights(value))
        {
            if (start > end) inlines.Add(new Run(value[end..start]));
            var run = new Run(value.Substring(start, length));
            run.Bind(TextElement.ForegroundProperty, new DynamicResourceExtension(brush));
            inlines.Add(run);
            end = start + length;
        }
        if (end < value.Length) inlines.Add(new Run(value[end..]));
    }
}
