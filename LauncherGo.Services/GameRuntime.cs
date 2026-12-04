using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

internal sealed record GameRuntime(string Root, string? FallbackConfig = null)
{
    internal static async Task<GameRuntime> ResolveAsync(string executable, IGameRuntimePicker? picker,
        CancellationToken token, IReadOnlyList<string>? roots = null, string? configCache = null)
    {
        token.ThrowIfCancellationRequested();
        roots ??= GameRuntimeInstallations.FindRoots();
        configCache ??= Path.Combine(LauncherPathHelper.AppRoot, ".runtime", "game-configs");
        var config = Path.ChangeExtension(executable, ".runtimeconfig.json");
        if (!File.Exists(config) && !File.Exists(Path.ChangeExtension(executable, ".dll")) &&
            GameBundle.ReadRuntimeConfig(executable) is { } embedded)
            config = CacheConfig(configCache, embedded);

        if (File.Exists(config))
            return new GameRuntime(GameFrameworkResolver.FindRoot(config, executable, roots));

        var installed = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var root in roots)
        {
            var shared = Path.Combine(root, "shared", "Microsoft.NETCore.App");
            if (!Directory.Exists(shared)) continue;
            foreach (var directory in Directory.EnumerateDirectories(shared))
            {
                var name = Path.GetFileName(directory);
                if (Version.TryParse(name.Split('-')[0], out _) && File.Exists(Path.Combine(directory, "Microsoft.NETCore.App.deps.json")))
                    installed.TryAdd(name, root);
            }
        }
        if (installed.Count == 0) throw new InvalidOperationException(ServiceMessages.Get("GameRuntimeNoVersions"));
        if (picker == null) throw new InvalidOperationException(ServiceMessages.Format("GameRuntimeSelectInLauncher", executable));
        var versions = installed.Keys.OrderByDescending(v => Version.Parse(v.Split('-')[0]))
            .ThenBy(v => v.Contains('-')).ThenByDescending(v => v, StringComparer.Ordinal).ToArray();
        var choice = await picker.ChooseAsync(executable, versions, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        if (choice == null) throw new OperationCanceledException(ServiceMessages.Get("GameRuntimeSelectionCancelled"));
        if (!installed.TryGetValue(choice, out var selectedRoot))
            throw new InvalidOperationException(ServiceMessages.Get("GameRuntimeNoVersions"));

        var json = JsonSerializer.Serialize(new { runtimeOptions = new {
            framework = new { name = "Microsoft.NETCore.App", version = choice }, rollForward = "Disable" } });
        return new GameRuntime(selectedRoot, CacheConfig(configCache, json));
    }

    private static string CacheConfig(string directory, string json)
    {
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        var path = Path.Combine(directory, digest + ".runtimeconfig.json");
        ServerConfigFileIO.UpdateTextFile(path, _ => json);
        return path;
    }

    internal void Configure(ProcessStartInfo start, string executable, params string[] arguments)
    {
        start.Environment["DOTNET_ROOT_X64"] = Root;
        start.Environment["DOTNET_ROOT"] = Root;
        var assembly = Path.ChangeExtension(executable, ".dll");
        if (FallbackConfig == null && (Path.GetFileName(executable) == StratumInstallation.Executable || !File.Exists(assembly)))
        {
            // Single-file apphosts load their own bundled runtimeconfig and assemblies.
            if (executable == assembly || !File.Exists(executable))
                throw new FileNotFoundException(ServiceMessages.Get("GameRuntimeVintageStoryServerAssemblyIsMissing"), assembly);
            start.FileName = executable;
        }
        else
        {
            if (!File.Exists(assembly)) throw new FileNotFoundException(ServiceMessages.Get("GameRuntimeVintageStoryServerAssemblyIsMissing"), assembly);
            start.FileName = Path.Combine(Root, GameRuntimeInstallations.DotNetName);
            start.ArgumentList.Add("exec");
            if (FallbackConfig != null && !File.Exists(Path.ChangeExtension(executable, ".runtimeconfig.json")))
            {
                start.ArgumentList.Add("--runtimeconfig");
                start.ArgumentList.Add(FallbackConfig);
            }
            start.ArgumentList.Add(assembly);
        }
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
    }
}
