using Avalonia.Controls;

namespace LauncherGo.Ui.Controls;

public sealed class SelectableLogColumn : DataGridTextColumn
{
    protected override Control GenerateElement(DataGridCell cell, object dataItem)
    {
        var text = new SelectableTextBlock();
        if (IsSet(FontFamilyProperty)) text.FontFamily = FontFamily;
        if (Binding != null) text.Bind(TextBlock.TextProperty, Binding);
        return text;
    }
}
