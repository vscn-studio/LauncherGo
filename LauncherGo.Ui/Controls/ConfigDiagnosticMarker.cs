using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Controls;

internal sealed class ConfigDiagnosticMarker : IBackgroundRenderer
{
    private readonly TextView _view;
    private readonly LucideIcon _icon = new() { Kind = LucideIconKind.CircleX, Size = 14, IsVisible = false };
    private ConfigDiagnostic? _problem;
    private string? _message;
    public KnownLayer Layer => KnownLayer.Selection;

    public ConfigDiagnosticMarker(TextEditor editor)
    {
        _view = editor.TextArea.TextView;
        var margin = new Canvas { Width = 18, ClipToBounds = true };
        margin.Children.Add(_icon);
        editor.TextArea.LeftMargins.Insert(0, margin);
        _view.BackgroundRenderers.Add(this);
        _view.VisualLinesChanged += (_, _) => PlaceIcon();
        _view.ScrollOffsetChanged += (_, _) => PlaceIcon();
        _view.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            var position = e.GetPosition(_view);
            var hit = _problem != null && Rectangles().Any(r => r.Contains(position));
            var tip = hit ? _message : null;
            if (Equals(ToolTip.GetTip(_view), tip)) return;
            ButtonToolTips.SetCustomTip(_view, tip, PlacementMode.Pointer);
            ToolTip.SetVerticalOffset(_view, 14);
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        _view.PointerExited += (_, _) => ToolTip.SetTip(_view, null);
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
        _message = message;
        ButtonToolTips.SetCustomTip(_icon, message);
        AutomationProperties.SetName(_icon, message);
        ToolTip.SetTip(_view, null);
        PlaceIcon();
        _view.InvalidateLayer(Layer);
    }

    private IEnumerable<Rect> Rectangles()
    {
        if (_problem == null || !_view.VisualLinesValid) yield break;
        foreach (var rect in BackgroundGeometryBuilder.GetRectsForSegment(_view, new SimpleSegment(_problem.Offset, _problem.Length)))
            yield return new Rect(rect.X, rect.Y, Math.Max(6, rect.Width), rect.Height);
    }

    private void PlaceIcon()
    {
        var rect = Rectangles().FirstOrDefault();
        _icon.IsVisible = rect.Height > 0;
        if (!_icon.IsVisible) return;
        _icon.Foreground = _view.FindResource(_view.ActualThemeVariant, "LogErrorBrush") as IBrush;
        Canvas.SetTop(_icon, rect.Center.Y - _icon.Size / 2);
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
