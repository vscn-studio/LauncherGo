using System.Buffers.Binary;
using System.Reflection.PortableExecutable;
using Microsoft.Win32;

namespace LauncherGo.Services;

internal static class GameRuntimeInstallations
{
    internal static string DotNetName => OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";

    internal static string[] FindRoots() => Candidates().OfType<string>()
        .Where(Path.IsPathFullyQualified)
        .Select(Path.TrimEndingDirectorySeparator)
        .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
        .Where(IsX64Installation).ToArray();

    private static IEnumerable<string?> Candidates()
    {
        yield return DotNetRuntimeRequirement.GetSharedRoot();
        yield return Environment.GetEnvironmentVariable("DOTNET_ROOT_X64");
        yield return Environment.GetEnvironmentVariable("DOTNET_ROOT");
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            var file = Path.Combine(dir.Trim('"'), DotNetName);
            if (!Path.IsPathFullyQualified(file) || !File.Exists(file)) continue;
            var target = File.ResolveLinkTarget(file, true)?.FullName ?? file;
            if (Path.GetFileName(target).Equals(DotNetName, StringComparison.OrdinalIgnoreCase))
                yield return Path.GetDirectoryName(target);
        }
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet");
        if (OperatingSystem.IsWindows())
        {
            yield return Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\dotnet\Setup\InstalledVersions\x64", "InstallLocation", null) as string;
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");
            yield break;
        }
        foreach (var location in new[] { "/etc/dotnet/install_location_x64", "/etc/dotnet/install_location" })
            if (File.Exists(location)) yield return File.ReadLines(location).FirstOrDefault()?.Trim();
        foreach (var root in new[] { "/usr/share/dotnet", "/usr/lib/dotnet", "/usr/lib64/dotnet", "/usr/local/share/dotnet",
                     "/opt/dotnet", "/var/snap/dotnet/common/dotnet" })
            yield return root;
        foreach (var mount in new[] { "/snap", "/var/lib/snapd/snap" })
        {
            if (!Directory.Exists(mount)) continue;
            yield return Path.Combine(mount, "dotnet-sdk/current");
            foreach (var prefix in new[] { "dotnet-runtime-", "aspnetcore-runtime-", "dotnet-sdk-" })
                foreach (var snap in Directory.EnumerateDirectories(mount, prefix + "*"))
                    if (int.TryParse(Path.GetFileName(snap).AsSpan(prefix.Length), out _))
                        yield return Path.Combine(snap, "current/usr/lib/dotnet");
        }
    }

    private static bool IsX64Installation(string directory)
    {
        if (!Directory.Exists(Path.Combine(directory, "host", "fxr"))) return false;
        try
        {
            using var stream = File.OpenRead(Path.Combine(directory, DotNetName));
            if (OperatingSystem.IsWindows())
            {
                using var pe = new PEReader(stream);
                return pe.PEHeaders.CoffHeader.Machine == Machine.Amd64;
            }
            Span<byte> header = stackalloc byte[20];
            stream.ReadExactly(header);
            return header[..4].SequenceEqual("\u007fELF"u8) && header[4] == 2 && header[5] == 1 &&
                   BinaryPrimitives.ReadUInt16LittleEndian(header[18..]) == 62;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException) { return false; }
    }
}
