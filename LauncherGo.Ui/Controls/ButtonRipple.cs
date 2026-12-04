using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace LauncherGo.Ui.Controls;

internal sealed class ButtonRipple(Button button, Point origin) : Control
{
    public static readonly AttachedProperty<bool> HoldUntilReleasedProperty =
        AvaloniaProperty.RegisterAttached<ButtonRipple, Button, bool>("HoldUntilReleased");
    public static readonly AttachedProperty<IBrush?> RippleBrushProperty =
        AvaloniaProperty.RegisterAttached<ButtonRipple, Button, IBrush?>("RippleBrush");

    public static bool GetHoldUntilReleased(Button button) => button.GetValue(HoldUntilReleasedProperty);
    public static void SetHoldUntilReleased(Button button, bool value) => button.SetValue(HoldUntilReleasedProperty, value);
    public static IBrush? GetRippleBrush(Button button) => button.GetValue(RippleBrushProperty);
    public static void SetRippleBrush(Button button, IBrush? value) => button.SetValue(RippleBrushProperty, value);

    private readonly bool _holdUntilReleased = GetHoldUntilReleased(button);
    private readonly long _started = Stopwatch.GetTimestamp();
    private long? _released;
    private bool _framePending;
    private double _progress;
    private double _opacity;

    internal static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (LauncherAppearance.Current.ReduceMotion || e.Source is not Visual source ||
            source.FindAncestorOfType<Button>(includeSelf: true) is not { IsEffectivelyEnabled: true } button)
            return;

        var point = e.GetCurrentPoint(button);
        if (point.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed ||
            AdornerLayer.GetAdornerLayer(button) is not { } layer)
            return;

        var ripple = new ButtonRipple(button, point.Position) { IsHitTestVisible = false };
        AdornerLayer.SetAdornedElement(ripple, button);
        layer.Children.Add(ripple);
        button.DetachedFromVisualTree += ripple.OnButtonDetached;
        if (ripple._holdUntilReleased)
            button.PropertyChanged += ripple.OnButtonPropertyChanged;
        ripple.RequestFrame();
    }

    private void OnButtonPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Button.IsPressedProperty && !button.IsPressed)
        {
            _released ??= Stopwatch.GetTimestamp();
            RequestFrame();
        }
    }

    private void RequestFrame()
    {
        if (!_framePending && TopLevel.GetTopLevel(this) is { } window)
        {
            _framePending = true;
            window.RequestAnimationFrame(Advance);
        }
    }

    private void Advance(TimeSpan frameTime)
    {
        _framePending = false;
        if (Parent is not AdornerLayer)
            return;

        _progress = Math.Min(1, Stopwatch.GetElapsedTime(_started).TotalMilliseconds / 360);
        if (_holdUntilReleased && !button.IsPressed)
            _released ??= Stopwatch.GetTimestamp();

        var fade = _released is { } released ? Stopwatch.GetElapsedTime(released).TotalMilliseconds / 160 : 0;
        _opacity = _holdUntilReleased ? 0.30 * (1 - fade) : 0.24 * (1 - _progress);
        if (_opacity <= 0)
        {
            Remove();
            return;
        }

        InvalidateVisual();
        if (_progress < 1 || _released.HasValue)
            RequestFrame();
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        var dx = Math.Max(origin.X, size.Width - origin.X);
        var dy = Math.Max(origin.Y, size.Height - origin.Y);
        var remaining = 1 - _progress;
        var radius = Math.Sqrt(dx * dx + dy * dy) * (1 - remaining * remaining);

        using (context.PushClip(new RoundedRect(new Rect(size), button.CornerRadius)))
        using (context.PushOpacity(_opacity))
            context.DrawEllipse(GetRippleBrush(button) ?? button.Foreground, null, origin, radius, radius);
    }

    private void OnButtonDetached(object? sender, VisualTreeAttachmentEventArgs e) => Remove();

    private void Remove()
    {
        button.DetachedFromVisualTree -= OnButtonDetached;
        button.PropertyChanged -= OnButtonPropertyChanged;
        AdornerLayer.SetAdornedElement(this, null);
        (Parent as AdornerLayer)?.Children.Remove(this);
    }
}
