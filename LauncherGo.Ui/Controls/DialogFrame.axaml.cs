using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace LauncherGo.Ui.Controls;

public partial class DialogFrame : UserControl
{
    public static readonly StyledProperty<Control?> BodyProperty =
        AvaloniaProperty.Register<DialogFrame, Control?>(nameof(Body));

    public Control? Body { get => GetValue(BodyProperty); set => SetValue(BodyProperty, value); }

    public DialogFrame()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
    }

    private void OnTitlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window window || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.ClickCount == 2 && window.CanMaximize) ToggleMaximized(window);
        else window.BeginMoveDrag(e);
        e.Handled = true;
    }

    private void OnMinimize(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window window) window.WindowState = WindowState.Minimized;
    }

    private void OnMaximize(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window window) ToggleMaximized(window);
    }

    private static void ToggleMaximized(Window window) =>
        window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs e) => (TopLevel.GetTopLevel(this) as Window)?.Close();
}
