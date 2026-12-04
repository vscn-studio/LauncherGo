using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace LauncherGo.Ui.Controls;

public sealed class ToolTipPositioning : AvaloniaObject
{
    public sealed record Layout(Dock Edge, double ArrowOffset, double MaxWidth, double MaxHeight)
    {
        private static readonly Geometry Down = StreamGeometry.Parse("M 0,0 L 12,0 L 6,6 Z");
        private static readonly Geometry Up = StreamGeometry.Parse("M 0,6 L 12,6 L 6,0 Z");
        private static readonly Geometry Left = StreamGeometry.Parse("M 6,0 L 6,12 L 0,6 Z");
        private static readonly Geometry Right = StreamGeometry.Parse("M 0,0 L 0,12 L 6,6 Z");

        public Geometry Arrow => Edge switch { Dock.Top => Up, Dock.Left => Left, Dock.Right => Right, _ => Down };
        public TranslateTransform? Translation => ArrowOffset == 0 ? null : Edge is Dock.Left or Dock.Right
            ? new TranslateTransform(0, ArrowOffset) : new TranslateTransform(ArrowOffset, 0);
    }

    public static readonly AttachedProperty<Layout> LayoutProperty =
        AvaloniaProperty.RegisterAttached<ToolTipPositioning, Control, Layout>("Layout",
            new Layout(Dock.Bottom, 0, double.PositiveInfinity, double.PositiveInfinity));

    public static Layout GetLayout(Control owner) => owner.GetValue(LayoutProperty);
    private static readonly AttachedProperty<PlacementMode> PreferredSideProperty =
        AvaloniaProperty.RegisterAttached<ToolTipPositioning, Control, PlacementMode>("PreferredSide", PlacementMode.Top);

    internal static void Initialize()
    {
        ToolTip.ToolTipOpeningEvent.AddClassHandler<Control>((owner, _) =>
        {
            if (!owner.IsSet(ToolTip.PlacementProperty)) Prefer(owner, PlacementMode.Top);
        });
        Control.LoadedEvent.AddClassHandler<ToolTip>((tip, _) =>
        {
            if (tip.Parent is Popup { PlacementTarget: { } owner } popup && popup.CustomPopupPlacementCallback == Place &&
                ToolTip.GetIsOpen(owner) && TopLevel.GetTopLevel(owner) is { } window)
                TrackOpenTip(tip, popup, owner, window);
        });
    }

    internal static void Prefer(Control owner, PlacementMode placement)
    {
        if (placement is PlacementMode.Left or PlacementMode.Top or PlacementMode.Right or PlacementMode.Bottom)
        {
            owner.SetValue(PreferredSideProperty, placement);
            ToolTip.SetCustomPopupPlacementCallback(owner, Place);
            ToolTip.SetShouldUseOverlayLayer(owner, true);
            ToolTip.SetVerticalOffset(owner, 0);
            placement = PlacementMode.Custom;
        }
        ToolTip.SetPlacement(owner, placement);
    }

    private static Rect Viewport(TopLevel window) =>
        new Rect(window.ClientSize).Deflate(window.InsetsManager?.SafeAreaPadding ?? default);

    private static Rect VisibleBounds(Control owner, Rect viewport) => owner.GetTransformedBounds() is { } bounds
        ? bounds.Bounds.TransformToAABB(bounds.Transform).Intersect(bounds.Clip).Intersect(viewport) : default;

    private static void TrackOpenTip(ToolTip tip, Popup popup, Control owner, TopLevel window)
    {
        var scroll = tip.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        bool hitTesting = popup.IsHitTestVisible;
        Rect viewport = default, anchor = default;
        owner.LayoutUpdated += Update;
        popup.Closed += Closed;
        Update(null, EventArgs.Empty);

        void Update(object? sender, EventArgs args)
        {
            // Short labels must allow hovering the next row beneath them. Long hints remain scrollable.
            popup.IsHitTestVisible = hitTesting && (tip.Content is not string || scroll?.ScrollBarMaximum.Y > 0);
            var nextViewport = Viewport(window);
            var nextAnchor = VisibleBounds(owner, nextViewport);
            if (nextAnchor.Width <= 0 || nextAnchor.Height <= 0)
            {
                ToolTip.SetIsOpen(owner, false);
                return;
            }
            if (nextAnchor == anchor && nextViewport == viewport) return;
            anchor = nextAnchor;
            viewport = nextViewport;
            if (window.TransformToVisual(owner) is not { } transform) return;
            // Popup watches the owner's local Bounds. A moving ancestor can leave those bounds unchanged.
            var local = anchor.TransformToAABB(transform).Intersect(new Rect(owner.Bounds.Size));
            if (popup.PlacementRect == local) popup.ClearValue(Popup.PlacementRectProperty);
            popup.PlacementRect = local;
        }

        void Closed(object? sender, EventArgs args)
        {
            owner.LayoutUpdated -= Update;
            popup.Closed -= Closed;
            popup.ClearValue(Popup.PlacementRectProperty);
            popup.IsHitTestVisible = hitTesting;
        }
    }

    internal static void Place(CustomPopupPlacement placement)
    {
        if (placement.Target is not Control owner || TopLevel.GetTopLevel(owner) is not { } window) return;
        // Avalonia supplies the anchor in client DIPs, including any scroll or drawer transforms.
        var viewport = Viewport(window);
        var anchor = placement.AnchorRectangle.Intersect(VisibleBounds(owner, viewport));
        if (anchor.Width <= 0 || anchor.Height <= 0) return;
        placement.AnchorRectangle = anchor;
        var preferred = owner.GetValue(PreferredSideProperty);
        bool horizontal = preferred is PlacementMode.Left or PlacementMode.Right;
        double gap = horizontal ? 8 : 6;
        var size = placement.PopupSize;
        double before = horizontal ? anchor.X - viewport.X : anchor.Y - viewport.Y;
        double after = horizontal ? viewport.Right - anchor.Right : viewport.Bottom - anchor.Bottom;
        bool positive = preferred is PlacementMode.Right or PlacementMode.Bottom;
        double preferredSpace = positive ? after : before;
        if (preferredSpace < (horizontal ? size.Width : size.Height) + gap && (positive ? before : after) > preferredSpace)
            positive = !positive;

        // Slide the bubble along the edge; keep the arrow over the visible part of its owner.
        double center = horizontal ? anchor.Center.Y : anchor.Center.X;
        double length = horizontal ? size.Height : size.Width;
        double minimum = horizontal ? viewport.Top : viewport.Left;
        double maximum = horizontal ? viewport.Bottom : viewport.Right;
        double ideal = center - length / 2;
        double slide = Math.Clamp(ideal, minimum, Math.Max(minimum, maximum - length)) - ideal;
        double arrowLimit = Math.Max(0, length / 2 - 6);
        double arrowOffset = Math.Clamp(-slide, -arrowLimit, arrowLimit);
        double sideSpace = Math.Max(1, Math.Max(before, after) - gap);
        Dock edge = horizontal ? (positive ? Dock.Left : Dock.Right) : (positive ? Dock.Top : Dock.Bottom);
        var layout = new Layout(edge, arrowOffset, horizontal ? sideSpace : viewport.Width, horizontal ? viewport.Height : sideSpace);
        owner.SetCurrentValue(LayoutProperty, layout);
        (placement.Anchor, placement.Gravity) = edge switch
        {
            Dock.Left => (PopupAnchor.Right, PopupGravity.Right),
            Dock.Right => (PopupAnchor.Left, PopupGravity.Left),
            Dock.Top => (PopupAnchor.Bottom, PopupGravity.Bottom),
            _ => (PopupAnchor.Top, PopupGravity.Top)
        };
        double distance = positive ? gap : -gap;
        placement.Offset += horizontal ? new Point(distance, slide) : new Point(slide, distance);
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX | PopupPositionerConstraintAdjustment.SlideY;
    }
}
