using System.Diagnostics;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class GameRuntimeTests : IDisposable
{
    private readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("LauncherGo game runtime ");
    private string Server => Path.Combine(scratch.FullName, "VintagestoryServer.dll");
    private string Config => Path.ChangeExtension(Server, ".runtimeconfig.json");
    private string Cache => Path.Combine(scratch.FullName, "cache");

    public GameRuntimeTests() => File.WriteAllText(Server, "");
    public void Dispose() => scratch.Delete(true);

    private string Install(string root, string name, string version)
    {
        var path = scratch.CreateSubdirectory(Path.Combine(root, "shared", name, version));
        File.WriteAllText(Path.Combine(path.FullName, name + ".deps.json"), "{}");
        return Path.Combine(scratch.FullName, root);
    }

    private sealed class Picker(string? answer) : IGameRuntimePicker
    {
        internal IReadOnlyList<string> Offered { get; private set; } = [];
        public Task<string?> ChooseAsync(string server, IReadOnlyList<string> versions, CancellationToken token)
        {
            Offered = versions;
            return Task.FromResult(answer);
        }
    }

    [Fact]
    public async Task GameHostResolvesAllDeclaredFrameworksAcrossInstallations()
    {
        var launcher = Install("launcher", "Microsoft.NETCore.App", "11.0.0");
        var incomplete = Install("core-only", "Microsoft.NETCore.App", "10.0.8");
        var game = Install("game .NET 测试", "Microsoft.NETCore.App", "10.0.8");
        Install("game .NET 测试", "Microsoft.AspNetCore.App", "10.0.8");
        var json = """{"runtimeOptions":{"frameworks":[{"name":"Microsoft.NETCore.App","version":"10.0.0"},{"name":"Microsoft.AspNetCore.App","version":"10.0.0"}]}}""";
        File.WriteAllText(Config, json);
        var runtime = await GameRuntime.ResolveAsync(Server, null, default, [launcher, incomplete, game], Cache);
        Assert.Equal(game, runtime.Root);
        var start = new ProcessStartInfo();
        runtime.Configure(start, Server, "--dataPath", scratch.FullName);
        Assert.Equal(new[] { "exec", Server, "--dataPath", scratch.FullName }, start.ArgumentList);
        Assert.Equal(Path.Combine(game, GameRuntimeInstallations.DotNetName), start.FileName);
        Assert.Equal(game, start.Environment["DOTNET_ROOT_X64"]);
        Assert.Equal(json, File.ReadAllText(Config));
    }

    [Fact]
    public async Task ExistingConfigControlsMajorRollForwardAndNeverOpensPicker()
    {
        var root = Install("launcher", "Microsoft.NETCore.App", "11.0.0");
        var picker = new Picker("11.0.0");
        File.WriteAllText(Config, """{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}""");
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => GameRuntime.ResolveAsync(Server, picker, default, [root], Cache));
        Assert.Contains("Microsoft.NETCore.App 10.0.0", error.Message);
        File.WriteAllText(Config, """{"runtimeOptions":{"rollForward":"Major","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}""");
        Assert.Equal(root, (await GameRuntime.ResolveAsync(Server, picker, default, [root], Cache)).Root);
        Assert.Empty(picker.Offered);
    }

    [Fact]
    public async Task MissingConfigUsesOnlyConfirmedVersionAcrossRepeatedLaunches()
    {
        var launcher = Install("launcher", "Microsoft.NETCore.App", "11.0.0");
        var game = Install("game", "Microsoft.NETCore.App", "10.0.15");
        var picker = new Picker("10.0.15");
        var runtime = await GameRuntime.ResolveAsync(Server, picker, default, [launcher, game], Cache);
        Assert.Equal(new[] { "11.0.0", "10.0.15" }, picker.Offered);
        Assert.Equal(game, runtime.Root);
        using var config = JsonDocument.Parse(File.ReadAllText(runtime.FallbackConfig!));
        var options = config.RootElement.GetProperty("runtimeOptions");
        Assert.Equal("10.0.15", options.GetProperty("framework").GetProperty("version").GetString());
        Assert.Equal("Disable", options.GetProperty("rollForward").GetString());
        foreach (var launch in new[] { runtime, new GameRuntime(runtime.Root, runtime.FallbackConfig) })
        {
            var start = new ProcessStartInfo();
            launch.Configure(start, Server, "--dataPath", scratch.FullName);
            Assert.Equal(new[] { "exec", "--runtimeconfig", runtime.FallbackConfig, Server, "--dataPath", scratch.FullName }, start.ArgumentList);
        }
        Assert.False(File.Exists(Config));
    }

    [Fact]
    public async Task CancelLeavesTheInstallationAndCacheUntouched()
    {
        var root = Install("game", "Microsoft.NETCore.App", "10.0.15");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GameRuntime.ResolveAsync(Server, new Picker(null), default, [root], Cache));
        Assert.False(File.Exists(Config));
        Assert.False(Directory.Exists(Cache));
    }

    [Theory]
    [InlineData("exec", true)]
    [InlineData("exec --fx-version 11.0.0", true)]
    [InlineData("exec --runtimeconfig \"/a b/game.json\"", true)]
    [InlineData("exec --runtimeconfig", false)]
    public void ProcessDiscoveryRecognizesTheGameCommandLine(string options, bool expected) =>
        Assert.Equal(expected, SingleServerProcessController.GameAssemblyArgumentPattern().IsMatch(
            $"dotnet {options} \"/game files/VintagestoryServer.dll\" --dataPath world"));
}
