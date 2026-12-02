using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Controls;

internal sealed class ConfigDiagnosticMarker : IBackgroundRenderer
{
    private const double TipGap = 4;
    private readonly TextView _view;
    private readonly LucideIcon _icon = new() { Kind = LucideIconKind.CircleX, Size = 14, IsVisible = false };
    private readonly ToolTip _tip = new() { Opacity = 1 };
    private readonly Popup _popup;
    private readonly MatrixTransform _arrowTransform = new();
    private readonly DispatcherTimer _hoverDelay = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private Control? _arrow;
    private PointerEventArgs? _lastPointer;
    private ConfigDiagnostic? _problem;
    public KnownLayer Layer => KnownLayer.Selection;

    public ConfigDiagnosticMarker(TextEditor editor)
    {
        _view = editor.TextArea.TextView;
        _popup = new Popup
        {
            Child = _tip,
            PlacementTarget = _view,
            Placement = PlacementMode.Custom,
            CustomPopupPlacementCallback = PlaceToolTip,
            ShouldUseOverlayLayer = true,
            IsHitTestVisible = false,
            TakesFocusFromNativeControl = false
        };
        var margin = new Canvas { Width = 18, ClipToBounds = true };
        margin.Children.Add(_icon);
        margin.Children.Add(_popup);
        editor.TextArea.LeftMargins.Insert(0, margin);
        _view.BackgroundRenderers.Add(this);
        _view.VisualLinesChanged += (_, _) => RefreshMarkers();
        _view.ScrollOffsetChanged += (_, _) => RefreshMarkers();
        _view.SizeChanged += (_, _) => RefreshMarkers();
        // The pointer can leave and re-enter a squiggle without ever leaving the TextView.
        _hoverDelay.Tick += (_, _) =>
        {
            _hoverDelay.Stop();
            _popup.IsOpen = true;
        };
        _tip.TemplateApplied += (_, e) =>
        {
            _arrow = e.NameScope.Find<Control>("TipArrow");
            if (_arrow != null) _arrow.RenderTransform = _arrowTransform;
        };
        _view.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            _lastPointer = e.Pointer.Captured == null ? e : null;
            UpdateHover();
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        _view.PointerExited += (_, _) => EndHover();
        _view.AddHandler(InputElement.PointerPressedEvent, (_, _) => EndHover(), RoutingStrategies.Tunnel, handledEventsToo: true);
        _view.DetachedFromVisualTree += (_, _) => EndHover();
        _icon.PointerPressed += (_, _) =>
        {
            if (_problem is not { } problem) return;
            editor.TextArea.Focus();
            editor.Select(problem.Offset, problem.Length);
        };
    }

    public void Show(ConfigDiagnostic? problem, string? message)
    {
        _problem = problem;
        _tip.Content = message;
        ButtonToolTips.SetCustomTip(_icon, message);
        AutomationProperties.SetName(_icon, message);
        RefreshMarkers();
        _view.InvalidateLayer(Layer);
    }

    private IEnumerable<Rect> Rectangles()
    {
        if (_problem == null || !_view.VisualLinesValid) yield break;
        foreach (var rect in BackgroundGeometryBuilder.GetRectsForSegment(_view, new SimpleSegment(_problem.Offset, _problem.Length)))
            yield return new Rect(rect.X, rect.Y, Math.Max(6, rect.Width), rect.Height);
    }

    private void RefreshMarkers()
    {
        UpdateHover();
        var rect = Rectangles().FirstOrDefault();
        _icon.IsVisible = rect.Height > 0;
        if (!_icon.IsVisible) return;
        _icon.Foreground = _view.FindResource(_view.ActualThemeVariant, "LogErrorBrush") as IBrush;
        Canvas.SetTop(_icon, rect.Center.Y - _icon.Size / 2);
    }

    private void UpdateHover()
    {
        if (_lastPointer != null && _problem != null)
        {
            var point = _lastPointer.GetPosition(_view);
            var segment = Rectangles().FirstOrDefault(r => r.Contains(point)).Intersect(new Rect(_view.Bounds.Size));
            if (segment.Width > 0 && segment.Height > 0 && segment.Contains(point))
            {
                // PlacementRect and the underline are both in TextView viewport coordinates.
                _popup.PlacementRect = new Rect(point.X - 0.5, segment.Top, 1, segment.Height);
                if (!_popup.IsOpen) _hoverDelay.Start();
                return;
            }
        }
        _hoverDelay.Stop();
        _popup.IsOpen = false;
    }

    private void EndHover()
    {
        _lastPointer = null;
        UpdateHover();
    }

    private void PlaceToolTip(CustomPopupPlacement placement)
    {
        if (TopLevel.GetTopLevel(_view) is not { } window) return;
        var anchor = placement.AnchorRectangle;
        var size = placement.PopupSize;
        double roomBelow = window.ClientSize.Height - anchor.Bottom;
        bool below = anchor.Top < size.Height + TipGap && roomBelow > anchor.Top;
        double idealLeft = anchor.Center.X - size.Width / 2;
        double left = Math.Clamp(idealLeft, 0, Math.Max(0, window.ClientSize.Width - size.Width));
        double shift = left - idealLeft;

        placement.Anchor = below ? PopupAnchor.Bottom : PopupAnchor.Top;
        placement.Gravity = below ? PopupGravity.Bottom : PopupGravity.Top;
        placement.Offset = new Point(shift, below ? TipGap : -TipGap);
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideY;
        _tip.MaxHeight = Math.Max(1, Math.Max(anchor.Top, roomBelow) - TipGap);
        if (_arrow != null) DockPanel.SetDock(_arrow, below ? Dock.Top : Dock.Bottom);
        // Keep the arrow on the hovered character when the balloon slides at a window edge.
        _arrowTransform.Matrix = Matrix.CreateScale(1, below ? -1 : 1) * Matrix.CreateTranslation(-shift, 0);
    }

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (_problem == null || textView.FindResource(textView.ActualThemeVariant, "LogErrorBrush") is not IBrush brush) return;
        var pen = new Pen(brush, 1.4);
        foreach (var rect in Rectangles())
        {
            double y = rect.Bottom - 1;
            var end = Math.Min(rect.Right, textView.Bounds.Width);
            for (double x = Math.Max(0, rect.Left); x < end; x += 4)
            {
                var peak = new Point(Math.Min(x + 2, end), y - 2);
                drawingContext.DrawLine(pen, new Point(x, y), peak);
                drawingContext.DrawLine(pen, peak, new Point(Math.Min(x + 4, end), y));
            }
        }
    }
}
