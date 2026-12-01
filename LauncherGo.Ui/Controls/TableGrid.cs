using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace LauncherGo.Ui.Controls;

public class TableGrid : Grid
{
    private readonly TranslateTransform _headerOffset = new();
    private ScrollContentPresenter[] _viewports = [];
    protected override Type StyleKeyOverride => typeof(Grid);

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        foreach (var header in Children.Where(child => GetRow(child) == 0))
        {
            header.RenderTransform = _headerOffset;
            header.ZIndex = header is Thumb ? 3 : 2;
        }
        _viewports = this.GetVisualAncestors().OfType<ScrollContentPresenter>().ToArray();
        LayoutUpdated += UpdateHeader;
        UpdateHeader(null, EventArgs.Empty);
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        LayoutUpdated -= UpdateHeader;
        _viewports = [];
        base.OnUnloaded(e);
    }

    private void UpdateHeader(object? sender, EventArgs e)
    {
        if (!IsEffectivelyVisible || RowDefinitions.Count == 0) return;
        double offset = 0;
        foreach (var viewport in _viewports)
            if (this.TranslatePoint(default, viewport) is { } origin) offset = Math.Max(offset, -origin.Y);
        _headerOffset.Y = Math.Clamp(offset, 0, Math.Max(0, Bounds.Height - RowDefinitions[0].ActualHeight));
    }
}
