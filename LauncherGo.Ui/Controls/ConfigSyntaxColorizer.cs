using System.Xml;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;
using AvaloniaEdit.Rendering;

namespace LauncherGo.Ui.Controls;

internal sealed class ConfigSyntaxColorizer(IHighlightingDefinition definition) : HighlightingColorizer(definition)
{
    public static void Install(TextEditor editor, string extension)
    {
        var syntax = extension.ToLowerInvariant() switch
        {
            ".json" or ".jsonc" => Load("JsonConfig"),
            ".scl" => Load("SaveConsole"),
            ".yaml" or ".yml" or ".toml" or ".ini" or ".cfg" => Load("KeyValueConfig"),
            ".xml" => HighlightingManager.Instance.GetDefinitionByExtension(".xml"),
            _ => null
        };
        if (syntax != null) editor.TextArea.TextView.LineTransformers.Insert(0, new ConfigSyntaxColorizer(syntax));
    }

    private static IHighlightingDefinition Load(string name)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://LauncherGo.Ui/Assets/Highlighting/{name}.xshd"));
        using var reader = XmlReader.Create(stream);
        return HighlightingLoader.Load(reader, HighlightingManager.Instance);
    }

    protected override void ApplyColorToElement(VisualLineElement element, HighlightingColor color)
    {
        var resource = color.Name switch
        {
            "Comment" => "LogTraceBrush",
            "String" or "AttributeValue" or "CData" => "LogStringBrush",
            "Number" or "Entity" => "LogWarningBrush",
            "Literal" or "DocType" or "XmlDeclaration" or "XmlTag" => "LogDebugBrush",
            "BrokenEntity" => "LogErrorBrush",
            _ => "LogInformationBrush"
        };
        var view = CurrentContext.TextView;
        if (view.FindResource(view.ActualThemeVariant, resource) is IBrush brush)
            element.TextRunProperties.SetForegroundBrush(brush);
        else
            base.ApplyColorToElement(element, color);
    }
}
