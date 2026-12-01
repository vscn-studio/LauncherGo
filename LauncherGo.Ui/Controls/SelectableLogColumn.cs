using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using LauncherGo.Ui.Views;

namespace LauncherGo.Ui.Controls;

public sealed class SelectableLogColumn : DataGridTextColumn
{
    protected override Control GenerateElement(DataGridCell cell, object dataItem)
    {
        bool highlight = SortMemberPath is "Entry.Message" or "Entry.Exception" or "Entry.RawMessage";
        SelectableTextBlock text = highlight ? new LogContentText() : new SelectableTextBlock();
        if (IsSet(FontFamilyProperty)) text.FontFamily = FontFamily;
        if (Binding != null) text.Bind(highlight ? LogContentText.ValueProperty : TextBlock.TextProperty, Binding);
        TableTextTip.SetEnabled(text, true);
        if (SortMemberPath == "Entry.Level")
        {
            IDisposable? brush = null;
            void SetColor(object? item)
            {
                brush?.Dispose();
                if (item is LogTableRow row && row.Entry.Level != LauncherGo.Domains.Models.LogSeverity.Unknown)
                    brush = text.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension($"Log{row.Entry.Level}Brush"));
            }
            SetColor(dataItem);
            text.DataContextChanged += (_, _) => SetColor(text.DataContext);
        }
        if (SortMemberPath == "Entry.Message")
        {
            void SetPreview(object? item) => text.Tag = item is LogTableRow row && row.Preview.Length != row.Entry.Message.Length
                ? new LogMessagePreview(row.Entry.Message) : null;
            SetPreview(dataItem);
            text.DataContextChanged += (_, _) => SetPreview(text.DataContext);
        }
        return text;
    }
}
