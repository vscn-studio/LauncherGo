using System.Diagnostics;

namespace LauncherGo.Services;

internal sealed record GameRuntime(string DotNet, Version Version)
{
    internal static GameRuntime Resolve(string? dotnetRoot = null)
    {
        dotnetRoot ??= DotNetRuntimeRequirement.GetSharedRoot();
        var executable = Path.Combine(dotnetRoot, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        var version = DotNetRuntimeRequirement.FindCompatibleFramework(dotnetRoot, "Microsoft.NETCore.App", new Version(11, 0, 0));
        if (version != null && File.Exists(executable)) return new(executable, version);
        throw new InvalidOperationException(ServiceMessages.Get("GameRuntimeInstallX64Runtime"));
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
        if (!File.Exists(server)) throw new FileNotFoundException(ServiceMessages.Get("GameRuntimeVintageStoryServerAssemblyIsMissing"), server);
        start.FileName = DotNet;
        start.ArgumentList.Add("exec");
        start.ArgumentList.Add("--fx-version");
        start.ArgumentList.Add(Version.ToString());
        start.ArgumentList.Add(server);
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
    }
}
