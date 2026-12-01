using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace LauncherGo.Ui.Controls;

public sealed class TableTextTip : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, TextBlock, bool>("Enabled");
    public static bool GetEnabled(TextBlock text) => text.GetValue(EnabledProperty);
    public static void SetEnabled(TextBlock text, bool value) => text.SetValue(EnabledProperty, value);

    static TableTextTip()
    {
        EnabledProperty.Changed.AddClassHandler<TextBlock>((text, _) =>
        {
            if (GetEnabled(text))
            {
                // Supply the content when opening so recycled cells and resized columns use their current layout.
                ToolTip.SetTip(text, string.Empty);
                ToolTip.SetPlacement(text, PlacementMode.Top);
                ToolTip.SetShowDelay(text, 120);
                ToolTip.SetBetweenShowDelay(text, 800);
                ToolTip.SetVerticalOffset(text, -6);
                ToolTip.AddToolTipOpeningHandler(text, OnOpening);
            }
            else
            {
                ToolTip.RemoveToolTipOpeningHandler(text, OnOpening);
                ToolTip.SetTip(text, null);
            }
        });
    }

    private static void OnOpening(object? sender, CancelRoutedEventArgs e)
    {
        var text = (TextBlock)sender!;
        var full = text.Text ?? text.Inlines?.Text;
        if (text.Tag is LogMessagePreview preview) full = preview.FullText;
        if (string.IsNullOrEmpty(full) || !(text.Tag is LogMessagePreview || text.TextLayout.TextLines.Any(line => line.HasCollapsed || line.HasOverflowed)))
        {
            e.Cancel = true;
            return;
        }
        ToolTip.SetTip(text, full);
    }
}

internal sealed record LogMessagePreview(string FullText);
