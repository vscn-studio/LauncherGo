using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services.Paths;

internal static partial class LauncherWorkspacePathHelper
{
    public static string InstalledServerRoot(LauncherPreferences preferences) =>
        Path.Combine(preferences.ServerDirectory, "installed");

    public static IReadOnlyDictionary<string, string> InstalledVanillaDirectories(string serverDirectory)
    {
        var root = Path.Combine(serverDirectory, "installed");
        return Directory.Exists(root) ? Directory.EnumerateDirectories(root)
            .Where(d => File.Exists(ResolveServerExecutablePath(d)))
            .ToDictionary(d => Path.GetFileName(d), StringComparer.Ordinal) : new Dictionary<string, string>();
    }

    public static string TempRoot(LauncherPreferences preferences) =>
        Path.Combine(preferences.ServerDirectory, ".tmp");

    public static string ProfilesIndexPath(LauncherPreferences preferences) =>
        Path.Combine(preferences.ProfileDirectory, "profiles.json");

    public static string ProfileDataPath(LauncherPreferences preferences, string profileId) =>
        Path.Combine(preferences.ProfileDirectory, SanitizeFileName(profileId));

    public static string ProfileSaveDirectory(LauncherPreferences preferences, string profileId) =>
        Path.Combine(ProfileDataPath(preferences, profileId), "Saves");

    public static string ProfileDefaultSaveFile(LauncherPreferences preferences, string profileId) =>
        Path.Combine(ProfileSaveDirectory(preferences, profileId), "default.vcdbs");

    public static string ProfileConfigPath(InstanceProfile profile) =>
        Path.Combine(profile.DirectoryPath, "serverconfig.json");

    public static string ProfileLogsPath(InstanceProfile profile) =>
        Path.Combine(profile.DirectoryPath, "Logs");

    public static string ServerInstallPath(LauncherPreferences preferences, string version) =>
        Path.Combine(InstalledServerRoot(preferences), SanitizeFileName(version));

    public static string ServerEntryFileName => OperatingSystem.IsLinux() ? "VintagestoryServer.dll" : "VintagestoryServer.exe";

    public static string ResolveServerExecutablePath(string installPath) => Path.Combine(installPath, ServerEntryFileName);

    public static string ResolveServerExecutablePath(string installPath, InstanceProfile profile) =>
        profile.Engine == ServerEngine.Stratum ? Path.Combine(installPath, StratumInstallation.Executable) : ResolveServerExecutablePath(installPath);

    public static void EnsureWorkspace(LauncherPreferences preferences)
    {
        LauncherPathHelper.EnsureBaseDirectories(preferences);
        Directory.CreateDirectory(InstalledServerRoot(preferences));
        Directory.CreateDirectory(TempRoot(preferences));
    }

    public static string SanitizeFileName(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join('_', value.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(sanitized) ? "unnamed" : sanitized.Trim();
    }

    public static string? TryExtractVersionFromPackageName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var match = VanillaServerPackageVersionRegex().Match(fileName.Trim());
        return match.Success ? match.Groups["version"].Value.Trim() : null;
    }

    public static bool IsCurrentPlatformPackage(string name)
    {
        var match = VanillaServerPackageVersionRegex().Match(name);
        return match.Success && ServerDownloadEntry.IsCurrentPlatform(match.Groups["platform"].Value);
    }

    public static bool IsSameOrChildPath(string? candidatePath, string? rootPath)
    {
        var candidate = NormalizePath(candidatePath);
        var root = NormalizePath(rootPath);
        if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(root))
        {
            return false;
        }

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return candidate.Equals(root, comparison) || candidate.StartsWith(root + Path.DirectorySeparatorChar, comparison);
    }

    public static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFullPath(path.Trim())
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return string.Empty;
        }
    }

    [GeneratedRegex(@"^vs_server_(?<platform>[a-z0-9-]+)_(?<version>\d+(?:\.\d+)+(?:[-+][a-z0-9.-]+)?)\.(?:zip|tar\.gz)\z", RegexOptions.IgnoreCase)]
    private static partial Regex VanillaServerPackageVersionRegex();

}
