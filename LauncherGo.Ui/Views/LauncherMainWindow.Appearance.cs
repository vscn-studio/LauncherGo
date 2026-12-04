using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private string? _backdropPath;
    private Bitmap? _backdrop;

    private void InitializeAppearanceSettings()
    {
        LanguageChoice.ItemsSource = SupportedLanguages.All.Select(l => new ComboBoxItem { Tag = l.Code, Content = l.NativeName }).ToArray();
        PaletteChoice.SelectionChanged += (_, _) => UpdateSwatches();
        AccentInput.TextChanged += (_, _) => UpdateSwatches();
        CanvasInput.TextChanged += (_, _) => UpdateSwatches();
        ThemeComboBox.SelectionChanged += (_, _) => UpdateSwatches();
        SidebarRegion.GotFocus += (_, _) => SidebarToggleSurface.IsVisible = true;
        SidebarRegion.LostFocus += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (!SidebarRegion.IsKeyboardFocusWithin && !SidebarRegion.IsPointerOver) SidebarToggleSurface.IsVisible = false;
        });
        foreach (var field in new Control[] { PaletteChoice, AccentInput, CanvasInput, WallpaperPath, BackgroundOpacity,
                     InterfaceScale, BodyFontSize, HighContrast, ReduceMotion, StrongFocus })
        {
            field.PropertyChanged += (_, change) =>
            {
                if (change.Property == TextBox.TextProperty || change.Property == ComboBox.SelectedIndexProperty ||
                    change.Property == NumericUpDown.ValueProperty || change.Property == CheckBox.IsCheckedProperty)
                    UpdateSettingsApply();
            };
        }
        foreach (var panel in new Control[] { InstanceCreateOverlay, TerminalOverlay, AdministrationDrawer, ModDetailOverlay, UpdateOverlay, NotificationPanel })
            ManagePanelFocus(panel);
        KeyDown += OnShellKeyDown;
        Closed += (_, _) => { BackdropImage.Source = null; _backdrop?.Dispose(); };
    }

    private AppearanceSettings ReadAppearance() => new()
    {
        Preset = (ThemePreset)Math.Max(0, PaletteChoice.SelectedIndex), AccentColor = AccentInput.Text?.Trim() ?? "",
        BackgroundColor = CanvasInput.Text?.Trim() ?? "", BackgroundImage = WallpaperPath.Text?.Trim() ?? "",
        BackgroundOpacity = (int)(BackgroundOpacity.Value ?? 100), InterfaceScale = (int)(InterfaceScale.Value ?? 100),
        FontSize = (int)(BodyFontSize.Value ?? 14), HighContrast = HighContrast.IsChecked == true,
        ReduceMotion = ReduceMotion.IsChecked == true, StrongFocus = StrongFocus.IsChecked == true
    };

    private void LoadAppearance(AppearanceSettings settings)
    {
        PaletteChoice.SelectedIndex = (int)settings.Preset;
        AccentInput.Text = settings.AccentColor;
        CanvasInput.Text = settings.BackgroundColor;
        WallpaperPath.Text = settings.BackgroundImage;
        BackgroundOpacity.Value = settings.BackgroundOpacity;
        InterfaceScale.Value = settings.InterfaceScale;
        BodyFontSize.Value = settings.FontSize;
        HighContrast.IsChecked = settings.HighContrast;
        ReduceMotion.IsChecked = settings.ReduceMotion;
        StrongFocus.IsChecked = settings.StrongFocus;
        UpdateSwatches();
    }

    private void UpdateSwatches()
    {
        var (accent, surface) = LauncherAppearance.Colors(ReadAppearance().Normalize(),
            ThemeComboBox.SelectedIndex == 2 || ThemeComboBox.SelectedIndex <= 0 && ActualThemeVariant == ThemeVariant.Dark);
        AccentSwatch.Background = new SolidColorBrush(accent);
        CanvasSwatch.Background = new SolidColorBrush(surface);
    }

    private void OnResetAppearance(object? sender, RoutedEventArgs e)
    {
        LoadAppearance(ReadAppearance() with { Preset = ThemePreset.Default, AccentColor = "", BackgroundColor = "", BackgroundImage = "", BackgroundOpacity = 100 });
        ThemeComboBox.SelectedIndex = 0;
    }

    private async void OnPickWallpaper(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { Title = L("选择背景图片", "Choose background image"),
            FileTypeFilter = [new FilePickerFileType(L("图片", "Images")) { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"] }] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path) WallpaperPath.Text = path;
    }

    private void OnRemoveWallpaper(object? sender, RoutedEventArgs e) => WallpaperPath.Clear();

    private static Bitmap ReadBackdrop(string path)
    {
        using var stream = File.OpenRead(path);
        return Bitmap.DecodeToWidth(stream, 1600);
    }

    internal void UpdateBackdrop(string path)
    {
        if (path == _backdropPath) return;
        Bitmap? image = null;
        try { if (path.Length > 0) image = ReadBackdrop(path); }
        catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException) { }
        BackdropImage.Source = image;
        _backdrop?.Dispose();
        _backdrop = image;
        _backdropPath = image != null ? path : "";
    }

    private bool ValidateAppearance()
    {
        bool Error(Control field, string message)
        {
            ShowSettingsCategory("appearance");
            UpdateMessage.Text = message;
            field.Focus();
            return false;
        }
        foreach (var field in new[] { AccentInput, CanvasInput })
            if (!string.IsNullOrWhiteSpace(field.Text) && AppearanceSettings.NormalizeColor(field.Text).Length == 0)
                return Error(field, L("颜色应为六位十六进制值，例如 #3366AA。", "Enter a six-digit hex color, such as #3366AA."));
        var path = WallpaperPath.Text?.Trim();
        if (!string.IsNullOrEmpty(path) && path != _preferencesService.Load().Appearance.BackgroundImage)
        {
            try { using var image = ReadBackdrop(path); }
            catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
            { return Error(WallpaperPath, L("无法读取背景图片。", "Could not read the background image.")); }
        }
        return true;
    }

    private void ManagePanelFocus(Control panel)
    {
        KeyboardNavigation.SetTabNavigation(panel, KeyboardNavigationMode.Cycle);
        Control? previous = null;
        panel.PropertyChanged += (_, e) =>
        {
            if (e.Property != IsVisibleProperty || !IsVisible) return;
            if (panel.IsVisible)
            {
                previous = FocusManager?.GetFocusedElement() as Control;
                Dispatcher.UIThread.Post(() =>
                {
                    if (panel.IsEffectivelyVisible && !(FocusManager?.GetFocusedElement() is Control focused && panel.IsVisualAncestorOf(focused)))
                        panel.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Focusable && c.IsEffectivelyEnabled && c.IsEffectivelyVisible)?.Focus(NavigationMethod.Tab);
                }, DispatcherPriority.Input);
            }
            else if (previous is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true }) previous.Focus(NavigationMethod.Tab);
        };
    }

    private void OnShellKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;
        if (e.Key == Key.Escape)
        {
            if (NotificationPanel.IsVisible) NotificationPanel.IsVisible = false;
            else if (AdministrationDrawer.IsVisible) CloseAdministrationDrawer();
            else if (ModDetailOverlay.IsVisible) CloseModDetails();
            else if (TerminalOverlay.IsVisible) TerminalOverlay.IsVisible = false;
            else if (InstanceCreateOverlay.IsVisible) InstanceCreateOverlay.IsVisible = false;
            else if (UpdateOverlay.IsVisible) UpdateOverlay.IsVisible = false;
            else return;
        }
        else if (e.Key == Key.OemComma && e.KeyModifiers == KeyModifiers.Control)
        {
            OpenUtility(true);
            SettingsSearch.Focus(NavigationMethod.Tab);
        }
        else return;
        e.Handled = true;
    }
}
