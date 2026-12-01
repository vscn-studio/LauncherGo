using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace LauncherGo.Ui.Controls;

public sealed class LogSearchBarHost : Decorator
{
    private Vector _offsetFromTopRight;

    public LogSearchBarHost()
    {
        AddHandler(Thumb.DragDeltaEvent, OnGripDrag);
        AddHandler(Thumb.DragCompletedEvent, (_, e) =>
        {
            if (e.Source is Thumb { Name: "SearchGrip" })
                this.FindDescendantOfType<SearchTextBox>()?.Focus();
        });
    }

    private void OnGripDrag(object? sender, VectorEventArgs e)
    {
        if (e.Source is not Thumb { Name: "SearchGrip" } || Child is not { } bar) return;
        // Thumb reports motion relative to the grip's last arranged position.
        _offsetFromTopRight = new Vector(bar.Bounds.Right - Bounds.Width, bar.Bounds.Y) + e.Vector;
        InvalidateArrange();
        e.Handled = true;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not { } bar) return finalSize;
        var width = Math.Min(finalSize.Width, bar.MaxWidth);
        var height = Math.Min(finalSize.Height, bar.DesiredSize.Height);
        var right = finalSize.Width - width;
        _offsetFromTopRight = new Vector(
            Math.Clamp(_offsetFromTopRight.X, -right, 0),
            Math.Clamp(_offsetFromTopRight.Y, 0, finalSize.Height - height));
        bar.Arrange(new Rect(right + _offsetFromTopRight.X, _offsetFromTopRight.Y, width, height));
        return finalSize;
    }
}
