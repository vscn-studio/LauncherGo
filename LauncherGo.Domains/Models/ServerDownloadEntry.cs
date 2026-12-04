namespace LauncherGo.Domains.Models;

public sealed class ServerDownloadEntry
{
    public required string Version { get; init; }

    public required string Platform { get; init; }

    public required string FileSize { get; init; }

    public long? FileSizeBytes { get; init; }

    public string Md5 { get; init; } = string.Empty;

    public required string FileName { get; init; }

    public required string CdnUrl { get; init; }

    public static string CurrentPlatform => OperatingSystem.IsLinux() ? "linux-x64" : "win-x64";
    public static bool IsCurrentPlatform(string platform) => platform.Equals(CurrentPlatform, StringComparison.OrdinalIgnoreCase);

    public override string ToString()
    {
        return $"{Version} ({FileSize})";
    }
}
