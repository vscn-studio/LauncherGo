using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;

namespace LauncherGo.Ui.Controls;

public sealed class TableTextTip : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, TextBlock, bool>("Enabled");
    public static bool GetEnabled(TextBlock text) => text.GetValue(EnabledProperty);
    public static void SetEnabled(TextBlock text, bool value) => text.SetValue(EnabledProperty, value);
    private static readonly AttachedProperty<object> PreviewProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, TextBlock, object>("Preview", new object());
    private static readonly AttachedProperty<IDisposable?> PreviewBindingProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, TextBlock, IDisposable?>("PreviewBinding");

    static TableTextTip()
    {
        EnabledProperty.Changed.AddClassHandler<TextBlock>((text, _) =>
        {
            if (GetEnabled(text))
            {
                // Supply the content when opening so recycled cells and resized columns use their current layout.
                // An explicit cell hint (for example a player's UID) takes precedence over the preview.
                var binding = text.Bind(ToolTip.TipProperty, text.GetObservable(PreviewProperty), BindingPriority.Style);
                text.SetValue(PreviewBindingProperty, binding);
                ToolTip.SetShowDelay(text, 120);
                ToolTip.SetBetweenShowDelay(text, 800);
                ToolTip.AddToolTipOpeningHandler(text, OnOpening);
            }
            else
            {
                ToolTip.RemoveToolTipOpeningHandler(text, OnOpening);
                text.GetValue(PreviewBindingProperty)?.Dispose();
                text.ClearValue(PreviewBindingProperty);
                text.ClearValue(PreviewProperty);
            }
        });
    }

    private static void OnOpening(object? sender, CancelRoutedEventArgs e)
    {
        var text = (TextBlock)sender!;
        var preview = text.GetValue(PreviewProperty);
        if (!ReferenceEquals(preview, ToolTip.GetTip(text))) return;
        var full = text.Text ?? text.Inlines?.Text;
        if (text.Tag is LogMessagePreview log) full = log.FullText;
        if (string.IsNullOrEmpty(full) || !(text.Tag is LogMessagePreview || text.TextLayout.TextLines.Any(line => line.HasCollapsed || line.HasOverflowed)))
        {
            e.Cancel = true;
            return;
        }
        var tip = preview as ToolTip ?? new ToolTip();
        tip.Content = full;
        text.SetValue(PreviewProperty, tip);
    }
}

internal sealed record LogMessagePreview(string FullText);
