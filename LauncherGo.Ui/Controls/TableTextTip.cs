using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace LauncherGo.Ui.Controls;

public sealed class TableTextTip : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, Control, bool>("Enabled");
    public static bool GetEnabled(Control owner) => owner.GetValue(EnabledProperty);
    public static void SetEnabled(Control owner, bool value) => owner.SetValue(EnabledProperty, value);
    private static readonly AttachedProperty<object> PreviewProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, Control, object>("Preview", new object());
    private static readonly AttachedProperty<IDisposable?> PreviewBindingProperty =
        AvaloniaProperty.RegisterAttached<TableTextTip, Control, IDisposable?>("PreviewBinding");

    internal static bool OwnsTip(Control owner) => GetEnabled(owner) && ReferenceEquals(owner.GetValue(PreviewProperty), ToolTip.GetTip(owner));

    static TableTextTip()
    {
        EnabledProperty.Changed.AddClassHandler<Control>((text, _) =>
        {
            if (GetEnabled(text))
            {
                text.AttachedToVisualTree += OnAttachedToVisualTree;
                text.DetachedFromVisualTree += OnDetachedFromVisualTree;
                if (text.IsAttachedToVisualTree()) Attach(text);
            }
            else
            {
                text.AttachedToVisualTree -= OnAttachedToVisualTree;
                text.DetachedFromVisualTree -= OnDetachedFromVisualTree;
                Detach(text);
            }
        });
    }

    private static void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Control text && GetEnabled(text)) Attach(text);
    }

    private static void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Control text) Detach(text);
    }

    private static void Attach(Control text)
    {
        if (text.GetValue(PreviewBindingProperty) != null) return;

        // Supply the content when opening so recycled cells and resized columns use their current layout.
        // An explicit cell hint (for example a player's UID) takes precedence over the preview.
        var binding = text.Bind(ToolTip.TipProperty, text.GetObservable(PreviewProperty), BindingPriority.Style);
        text.SetValue(PreviewBindingProperty, binding);
        ToolTip.SetShowDelay(text, 120);
        ToolTip.SetBetweenShowDelay(text, 800);
        ToolTip.AddToolTipOpeningHandler(text, OnOpening);
    }

    private static void Detach(Control text)
    {
        ToolTip.RemoveToolTipOpeningHandler(text, OnOpening);
        text.GetValue(PreviewBindingProperty)?.Dispose();
        text.ClearValue(PreviewBindingProperty);
        text.ClearValue(PreviewProperty);
    }

    private static void OnOpening(object? sender, CancelRoutedEventArgs e)
    {
        var owner = (Control)sender!;
        if (!OwnsTip(owner)) return;
        var label = owner as TextBlock ?? owner.GetVisualDescendants().OfType<TextBlock>()
            .FirstOrDefault(t => t.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(t.Text ?? t.Inlines?.Text) && IsClipped(t, owner));
        var full = label?.Tag is LogMessagePreview log ? log.FullText : label?.Text ?? label?.Inlines?.Text;
        if (string.IsNullOrEmpty(full) || label == null || !(label.Tag is LogMessagePreview || IsClipped(label, owner)))
        {
            e.Cancel = true;
            return;
        }
        var tip = owner.GetValue(PreviewProperty) as ToolTip ?? new ToolTip();
        tip.Content = full;
        owner.SetValue(PreviewProperty, tip);
    }

    private static bool IsClipped(TextBlock label, Control owner)
    {
        var layout = label.TextLayout;
        if (layout.TextLines.Any(line => line.HasCollapsed || line.HasOverflowed)) return true;
        if (label.GetTransformedBounds() is not { } bounds || owner.GetTransformedBounds() is not { } parent) return false;
        // A horizontal StackPanel may measure a caption at its natural width, then clip it at the button edge.
        var visible = bounds.Bounds.TransformToAABB(bounds.Transform).Intersect(bounds.Clip)
            .Intersect(parent.Bounds.TransformToAABB(parent.Transform)).Intersect(parent.Clip);
        var ink = new Rect(label.Padding.Left, label.Padding.Top, layout.Width, layout.Height).TransformToAABB(bounds.Transform);
        var shown = ink.Intersect(visible);
        return ink.Width - shown.Width > 1 || ink.Height - shown.Height > 1;
    }
}

internal sealed record LogMessagePreview(string FullText);
