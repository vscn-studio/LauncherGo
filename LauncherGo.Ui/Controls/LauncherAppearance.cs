using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Views;

namespace LauncherGo.Ui.Controls;

public static class LauncherAppearance
{
    private static readonly HashSet<Window> Windows = [];
    public static AppearanceSettings Current { get; private set; } = new();

    public static void Initialize()
    {
        Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) =>
        {
            if (!Windows.Add(window)) return;
            window.ActualThemeVariantChanged += OnVariantChanged;
            Paint(window);
        });
        Window.WindowClosedEvent.AddClassHandler<Window>((window, _) =>
        {
            Windows.Remove(window);
            window.ActualThemeVariantChanged -= OnVariantChanged;
        });
    }

    public static void Apply(LauncherPreferences prefs)
    {
        Current = prefs.Appearance.Normalize();
        if (Application.Current is not { } app) return;
        // Tooltips are hosted in the popup layer, outside the window's LayoutTransformControl.
        app.Resources["LauncherToolTipSize"] = Current.FontSize * Current.InterfaceScale / 100d;
        app.RequestedThemeVariant = prefs.ThemeMode switch
        {
            ThemeMode.Light => ThemeVariant.Light, ThemeMode.Dark => ThemeVariant.Dark, _ => ThemeVariant.Default
        };
        foreach (var window in Windows) Paint(window);
    }

    private static void OnVariantChanged(object? sender, EventArgs e)
    {
        if (sender is Window window) Paint(window);
    }

    internal static (Color Accent, Color Surface) Colors(AppearanceSettings settings, bool dark)
    {
        var (accent, surface) = (settings.Preset, dark) switch
        {
            (ThemePreset.Forest, false) => ("#236849", "#F2F7F1"),
            (ThemePreset.Forest, true) => ("#91D4AA", "#19241F"),
            (ThemePreset.Ocean, false) => ("#006B80", "#F1F7F9"),
            (ThemePreset.Ocean, true) => ("#82D6E4", "#18272D"),
            (ThemePreset.Graphite, false) => ("#55566B", "#F5F5F6"),
            (ThemePreset.Graphite, true) => ("#C2C0D4", "#242428"),
            (_, true) => ("#9CBEFF", "#232B37"),
            _ => ("#2955D1", "#FFFFFF")
        };
        return (Color.Parse(settings.AccentColor.Length == 0 ? accent : settings.AccentColor),
            Color.Parse(settings.BackgroundColor.Length == 0 ? surface : settings.BackgroundColor));
    }

    private static Color Mix(Color first, Color second, double weight) =>
        Color.FromRgb((byte)(first.R + (second.R - first.R) * weight), (byte)(first.G + (second.G - first.G) * weight),
            (byte)(first.B + (second.B - first.B) * weight));

    private static double Luminance(Color color)
    {
        static double Channel(byte component) => component <= 10 ? component / 3294.6 : Math.Pow((component / 255.0 + .055) / 1.055, 2.4);
        return .2126 * Channel(color.R) + .7152 * Channel(color.G) + .0722 * Channel(color.B);
    }

    private static Color Legible(Color color, Color background)
    {
        double back = Luminance(background);
        Color target = back > .179 ? ColorsBlack : ColorsWhite;
        for (int step = 0; step < 20; step++)
        {
            var value = Luminance(color);
            if ((Math.Max(value, back) + .05) / (Math.Min(value, back) + .05) >= 4.5) break;
            color = Mix(color, target, .22);
        }
        return color;
    }

    private static readonly Color ColorsBlack = Color.FromRgb(0, 0, 0), ColorsWhite = Color.FromRgb(255, 255, 255);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Window, HashSet<string>> Overrides = new();

    private static void Paint(Window window)
    {
        var settings = Current;
        var keys = Overrides.GetOrCreateValue(window);
        foreach (var key in keys) window.Resources.Remove(key);
        keys.Clear();
        void SetColor(Color color, params string[] names)
        {
            var brush = new SolidColorBrush(color);
            foreach (var name in names) { window.Resources[name] = brush; keys.Add(name); }
        }
        bool dark = window.ActualThemeVariant == ThemeVariant.Dark;
        bool contrast = settings.HighContrast;
        var (accent, surface) = Colors(settings, dark);
        if (contrast) { surface = dark ? ColorsBlack : ColorsWhite; accent = Color.Parse(dark ? "#FFE95B" : "#002A88"); }
        bool palette = contrast || settings.Preset != ThemePreset.Default || settings.AccentColor.Length > 0 || settings.BackgroundColor.Length > 0;
        if (palette)
        {
            var ink = Luminance(surface) > .179 ? ColorsBlack : ColorsWhite;
            var link = Legible(accent, surface);
            var fill = Legible(accent, ColorsWhite);
            var panel = contrast ? surface : Mix(surface, ink, .05);
            var border = contrast ? ink : Mix(surface, ink, .42);
            SetColor(surface, "SemiColorBackground0", "SemiColorBackground1", "UpdateOverlayBrush", "ToastSurface", "SidebarToggleFill");
            SetColor(panel, "SidebarBrush", "TableHeaderBackground", "NotificationCardBrush", "PageTabSurface", "SemiColorFill0");
            SetColor(ink, "NavText", "NotificationTextBrush", "SemiColorText0", "PageTabText", "PageTabSelectedText");
            SetColor(contrast ? ink : Legible(Mix(ink, surface, .28), surface), "NotificationMutedBrush", "SemiColorText1", "SemiColorText2");
            SetColor(border, "SemiColorBorder", "TextBoxDefaultBorderBrush", "ComboBoxPopupBorderBrush", "SidebarToggleBorder", "ToastBorder");
            SetColor(link, "SemiColorPrimary", "ActionForeground", "TextBoxFocusBorderBrush", "PageTabBlue", "PageTabGreen", "PageTabOrange", "PageTabViolet");
            SetColor(fill, "PrimaryFill", "CaptionFill");
            SetColor(Mix(fill, ColorsBlack, .16), "PrimaryHover", "CaptionHover");
            SetColor(Mix(fill, ColorsBlack, .32), "PrimaryPressed", "CaptionPressed");
            SetColor(Mix(surface, link, .12), "ActionHover", "PageTabHover", "ToastHover", "SemiColorFill1");
            SetColor(Mix(surface, link, .24), "ActionSelected", "PageTabSelected", "ToastPressed");
        }
        else if (window.TryFindResource("SemiColorBackground0", window.ActualThemeVariant, out var background) && background is ISolidColorBrush brush)
            surface = brush.Color;
        var opacity = contrast ? 100 : settings.BackgroundOpacity;
        SetColor(Color.FromArgb((byte)Math.Round(255 * opacity / 100d), surface.R, surface.G, surface.B), "LauncherCanvas");
        window.Resources["InterfaceTransform"] = new ScaleTransform(settings.InterfaceScale / 100d, settings.InterfaceScale / 100d);
        window.Resources["LauncherBodySize"] = (double)settings.FontSize;
        window.Classes.Set("customPalette", palette);
        window.Resources["LauncherFocusHintsEnabled"] = settings.StrongFocus;
        window.Resources["LauncherFieldFocusThickness"] = new Thickness(settings.StrongFocus ? 2 : 1);
        if (window.TryFindResource(settings.StrongFocus ? "TextBoxFocusBorderBrush" : "TextBoxDefaultBorderBrush",
                window.ActualThemeVariant, out var focusBrush))
            window.Resources["LauncherFieldFocusBrush"] = focusBrush;
        window.Classes.Set("strongFocus", settings.StrongFocus);
        window.Classes.Set("reducedMotion", settings.ReduceMotion);
        window.Classes.Set("highContrast", contrast);
        if (window is LauncherMainWindow main)
        {
            window.TransparencyLevelHint = opacity < 100 ? [WindowTransparencyLevel.Transparent, WindowTransparencyLevel.None] : [WindowTransparencyLevel.None];
            window.Background = opacity < 100 ? Brushes.Transparent : new SolidColorBrush(surface);
            main.UpdateBackdrop(contrast ? "" : settings.BackgroundImage);
        }
    }
}
