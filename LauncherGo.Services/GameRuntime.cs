using System.Diagnostics;

namespace LauncherGo.Services;

internal sealed record GameRuntime(string DotNet, Version Version)
{
    internal static GameRuntime Resolve(string launcherDirectory)
    {
        var bundled = Path.Combine(launcherDirectory, "game-runtime");
        var roots = OperatingSystem.IsWindows() ? new[] { bundled, DotNetRuntimeRequirement.GetX64Root() } : LinuxRoots(bundled);
        foreach (var root in roots)
        {
            if (string.IsNullOrEmpty(root)) continue;
            var executable = Path.Combine(root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
            var version = DotNetRuntimeRequirement.FindCompatibleFramework(root, "Microsoft.NETCore.App", new Version(11, 0, 0));
            if (version != null && File.Exists(executable)) return new(executable, version);
        }
        throw new InvalidOperationException("启动游戏需要 x64 .NET 11 运行时，请运行 LauncherGo 安装程序或使用完整便携包。 / Install the x64 .NET 11 runtime or extract the complete portable package.");
    }

    private static IEnumerable<string?> LinuxRoots(string bundled)
    {
        yield return bundled;
        yield return Environment.GetEnvironmentVariable("DOTNET_ROOT_X64");
        yield return Environment.GetEnvironmentVariable("DOTNET_ROOT");
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var dotnet = new FileInfo(Path.Combine(dir, "dotnet"));
            if (dotnet.Exists) yield return Path.GetDirectoryName(dotnet.ResolveLinkTarget(true)?.FullName ?? dotnet.FullName);
        }
        yield return "/usr/share/dotnet";
        yield return "/usr/lib/dotnet";
    }

    internal void Configure(ProcessStartInfo start, string serverExecutable, params string[] arguments)
    {
        if (Path.GetFileName(serverExecutable).Equals(StratumInstallation.Executable, StringComparison.OrdinalIgnoreCase))
        {
            start.FileName = serverExecutable;
            var root = Path.GetDirectoryName(DotNet)!;
            start.Environment["DOTNET_ROOT_X64"] = root;
            start.Environment["DOTNET_ROOT"] = root;
            start.Environment["DOTNET_ROLL_FORWARD"] = "LatestMajor";
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            return;
        }
        var server = Path.ChangeExtension(serverExecutable, ".dll");
        if (!File.Exists(server)) throw new FileNotFoundException("Vintage Story server assembly is missing.", server);
        start.FileName = DotNet;
        start.ArgumentList.Add("exec");
        start.ArgumentList.Add("--fx-version");
        start.ArgumentList.Add(Version.ToString());
        start.ArgumentList.Add(server);
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
    }
}
