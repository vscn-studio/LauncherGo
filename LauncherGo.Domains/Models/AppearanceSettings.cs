namespace LauncherGo.Domains.Models;

public enum ThemePreset { Default, Forest, Ocean, Graphite }

public sealed record AppearanceSettings
{
    public ThemePreset Preset { get; init; }
    public string AccentColor { get; init; } = "";
    public string BackgroundColor { get; init; } = "";
    public string BackgroundImage { get; init; } = "";
    public int BackgroundOpacity { get; init; } = 100;
    public int InterfaceScale { get; init; } = 100;
    public int FontSize { get; init; } = 14;
    public bool HighContrast { get; init; }
    public bool ReduceMotion { get; init; }
    public bool StrongFocus { get; init; } = true;

    public AppearanceSettings Normalize() => this with
    {
        Preset = Enum.IsDefined(Preset) ? Preset : ThemePreset.Default,
        AccentColor = NormalizeColor(AccentColor),
        BackgroundColor = NormalizeColor(BackgroundColor),
        BackgroundImage = BackgroundImage?.Trim() ?? "",
        BackgroundOpacity = Math.Clamp(BackgroundOpacity, 50, 100),
        InterfaceScale = Math.Clamp(InterfaceScale, 75, 150),
        FontSize = Math.Clamp(FontSize, 12, 22)
    };

    public static string NormalizeColor(string? value)
    {
        var rgb = value?.Trim().TrimStart('#');
        return rgb?.Length == 6 && rgb.All(char.IsAsciiHexDigit) ? "#" + rgb.ToUpperInvariant() : "";
    }
}
