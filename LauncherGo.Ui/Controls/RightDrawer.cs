using Avalonia;
using Avalonia.Controls;

namespace LauncherGo.Ui.Controls;

public sealed class RightDrawer : ContentControl
{
    public static readonly StyledProperty<GridLength> DrawerWidthProperty =
        AvaloniaProperty.Register<RightDrawer, GridLength>(nameof(DrawerWidth), new GridLength(560));

    public GridLength DrawerWidth
    {
        get => GetValue(DrawerWidthProperty);
        set => SetValue(DrawerWidthProperty, value);
    }
}
