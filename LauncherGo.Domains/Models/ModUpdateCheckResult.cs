namespace LauncherGo.Domains.Models;

/// <summary>
///     Official metadata returned by the Vintage Story mod database for one installed mod.
/// </summary>
public sealed class ModUpdateCheckResult
{
    public required string ModId { get; init; }

    public required string CurrentVersion { get; init; }

    public required string LatestVersion { get; init; }

    public required bool IsUpdateAvailable { get; init; }

    public string ReleaseDate { get; init; } = string.Empty;

    public string Changelog { get; init; } = string.Empty;

    public string HomepageUrl { get; init; } = string.Empty;

    public string DownloadUrl { get; init; } = string.Empty;
    public IReadOnlyList<ModRelease> Releases { get; init; } = [];

    public ModRelease GetLatestRelease() =>
        Releases.FirstOrDefault(r => r.Version == LatestVersion && r.DownloadUrl == DownloadUrl)
        ?? new ModRelease(string.Empty, LatestVersion, DownloadUrl, ReleaseDate);
}

public sealed record ModRelease(string FileName, string Version, string DownloadUrl, string Created)
{
    public bool IsInstalledVersion { get; init; }
    public string Changelog { get; init; } = string.Empty;
    public IReadOnlyList<string> GameVersions { get; init; } = [];

    public static bool SameVersion(string left, string right)
    {
        static string WithoutPrefix(string v) => v.Length > 1 && (v[0] is 'v' or 'V') && char.IsAsciiDigit(v[1]) ? v[1..] : v;
        return WithoutPrefix(left.Trim()).Equals(WithoutPrefix(right.Trim()), StringComparison.OrdinalIgnoreCase);
    }

    public static ModRelease[] ForVersion(IReadOnlyList<ModRelease> releases, string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return [];
        var target = version.Trim();
        var exact = releases.Where(r => r.Version.Equals(target, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (exact.Length > 0) return exact;
        return releases.Where(r => SameVersion(r.Version, target)).ToArray();
    }
}
