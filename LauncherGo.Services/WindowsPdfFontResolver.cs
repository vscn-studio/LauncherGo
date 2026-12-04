using PdfSharp.Fonts;

namespace LauncherGo.Services;

internal sealed class WindowsPdfFontResolver : IFontResolver
{
    internal const string FamilyName = "LauncherGo CJK";
    private const string RegularFace = "LauncherGo-CJK-Regular";
    private const string BoldFace = "LauncherGo-CJK-Bold";
    private static readonly string FontsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        "Fonts");
    private static readonly string? RegularFontPath = FindFont("Deng.ttf", "simhei.ttf");
    private static readonly string? BoldFontPath = FindFont("Dengb.ttf", "simhei.ttf", "Deng.ttf");

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic)
    {
        if (OperatingSystem.IsWindows() && !familyName.Equals(FamilyName, StringComparison.OrdinalIgnoreCase))
            return PlatformFontResolver.ResolveTypeface(familyName, bold, italic);

        var fontPath = bold ? BoldFontPath : RegularFontPath;
        if (fontPath is null)
            return PlatformFontResolver.ResolveTypeface("Arial", bold, italic);

        return new FontResolverInfo(bold ? BoldFace : RegularFace, false, italic);
    }

    public byte[]? GetFont(string faceName)
    {
        return faceName switch
        {
            RegularFace when RegularFontPath is not null => File.ReadAllBytes(RegularFontPath),
            BoldFace when BoldFontPath is not null => File.ReadAllBytes(BoldFontPath),
            _ => null
        };
    }

    private static string? FindFont(params string[] fileNames)
    {
        if (OperatingSystem.IsLinux())
        {
            var bold = fileNames[0] == "Dengb.ttf";
            string[] fonts = ["/usr/share/fonts/truetype/droid/DroidSansFallbackFull.ttf",
                bold ? "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf" : "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                bold ? "/usr/share/fonts/truetype/liberation2/LiberationSans-Bold.ttf" : "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf"];
            return fonts.FirstOrDefault(File.Exists);
        }
        return fileNames
            .Select(fileName => Path.Combine(FontsDirectory, fileName))
            .FirstOrDefault(File.Exists);
    }
}
