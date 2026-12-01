using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class ConfirmationWindow : Window
{
    public ConfirmationWindow()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, ButtonRipple.OnPointerPressed, RoutingStrategies.Tunnel);
        Opened += (_, _) => CancelAction.Focus();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(false); } };
    }

    internal static Task<bool> Ask(Window owner, string title, string message, string action, bool destructive = false)
    {
        var dialog = new ConfirmationWindow { Title = title, RequestedThemeVariant = owner.ActualThemeVariant };
        dialog.Heading.Text = title;
        dialog.Description.Text = message;
        dialog.AcceptAction.Content = action;
        dialog.AcceptAction.Classes.Set("danger", destructive);
        if (destructive) dialog.DialogIcon.Kind = LucideIconKind.Trash;
        dialog.CancelAction.Content = ServiceLocator.GetRequiredService<ILocalizationService>().Resolve("取消", "Cancel");
        return dialog.ShowDialog<bool>(owner);
    }

    private void OnAccept(object? sender, RoutedEventArgs e) => Close(true);
    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
