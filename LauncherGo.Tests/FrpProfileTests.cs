using LauncherGo.PluginSdk.Hosting;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class FrpProfileTests : IDisposable
{
    private readonly DirectoryInfo _workspace = Directory.CreateTempSubdirectory("launchergo frp tests ");
    private string Root => Path.Combine(_workspace.FullName, ".runtime", "frp");
    private readonly LauncherPreferences _legacy = new();
    private FrpService Service => new(() => Root, () => _legacy);

    [Fact]
    public async Task IndependentProfilesPersistAfterReopeningAndKeepOriginalFilesOnRemoval()
    {
        var a = WriteFile("east", "frpc.toml", "serverPort = 7010");
        var b = WriteFile("west", "frpc.toml", "serverPort = 7020");
        var first = Service.AddProfile("East", a);
        var second = Service.AddProfile("West", b);
        var created = Service.AddProfile("Local");
        Assert.NotEqual(first.Id, second.Id);
        var updated = first with { Name = "East 2", AutoStart = true };
        Service.UpdateProfile(first, updated);
        Assert.Equal([updated, second, created], Service.GetProfiles());
        Assert.Throws<IOException>(() => Service.UpdateProfile(first, first with { Name = "stale" }));

        Service.UpdateConfigFile(first.ConfigPath, "serverPort = 7010", "serverPort = 7011");
        Assert.Throws<IOException>(() => Service.UpdateConfigFile(first.ConfigPath, "serverPort = 7010", "serverPort = 7099"));
        foreach (var profile in Service.GetProfiles()) await Service.RemoveProfileAsync(profile.Id);

        // An old file still exists when the empty catalog is reopened.
        File.WriteAllText(Path.Combine(Root, "frpc.toml"), "serverPort = 7030");
        Assert.Empty(Service.GetProfiles());
        Assert.Equal("serverPort = 7011", File.ReadAllText(a));
        Assert.Equal("serverPort = 7020", File.ReadAllText(b));
        Assert.True(File.Exists(Service.ResolvePath(created.ConfigPath)));
    }

    [Fact]
    public void MigrationKeepsExternalConfigArgumentsWorkingDirectoryAndAutostart()
    {
        string exe = WriteFile("program files", "frpc.exe", "");
        string config = WriteFile("server one", "game.toml", "serverPort = 7200");
        _legacy.Frp.FrpCommand = $"\"{exe}\" --config=\"{config}\" --flag";
        _legacy.Frp.ThirdPartyFrpcLaunchMode = ThirdPartyFrpcLaunchMode.CommandOnly;
        _legacy.Frp.ThirdPartyFrpcCommand = "custom.exe -f example:1";
        _legacy.AutoStartFrpOnLaunch = true;
        var root = Root;
        var service = new FrpService(() => root, () => _legacy, () =>
        {
            _legacy.Frp = new();
            _legacy.AutoStartFrpOnLaunch = false;
        });
        var list = service.GetProfiles();
        Assert.Equal(2, list.Count);
        var first = list[0];
        Assert.True(first.AutoStart);
        Assert.Equal(config, first.ConfigPath);
        var info = FrpService.LaunchInfo(new FrpProfileStore(root, () => _legacy), first);
        Assert.Equal(exe, info.FileName);
        Assert.Equal($"--config=\"{config}\" --flag", info.Arguments);
        Assert.Equal(root, Path.TrimEndingDirectorySeparator(info.WorkingDirectory));
        Assert.Equal("", list[1].ConfigPath);
        Assert.Equal("example:1", list[1].Arguments.Split(' ')[1]);
        Assert.Equal(Path.Combine(_workspace.FullName, ".runtime", "third-party-frpc", "custom.exe"), service.ResolvePath(list[1].ExecutablePath));
        Assert.Equal(list, service.GetProfiles());
        root = Path.Combine(_workspace.FullName, "another workspace", ".runtime", "frp");
        Assert.Empty(service.GetProfiles());
    }

    [Fact]
    public void PreviouslyImportedClientCanStartWithItsLegacyDefaultFile()
    {
        WriteFile(Path.Combine(".runtime", "frp"), "frpc.exe", "");
        _legacy.AutoStartFrpOnLaunch = true;
        var profile = Assert.Single(Service.GetProfiles());
        Assert.True(profile.AutoStart);
        Assert.Contains("serverPort = 7000", File.ReadAllText(Service.ResolvePath(profile.ConfigPath)));
        Assert.Equal(Service.ResolvePath("frpc.exe"), FrpService.LaunchInfo(new FrpProfileStore(Root, () => _legacy), profile).FileName);
    }

    [Fact]
    public void UnconfiguredLegacyClientsDoNotBecomeProfiles()
    {
        WriteFile(Path.Combine(".runtime", "third-party-frpc"), "frpc.ini", "# frpc.ini\n# example");
        _legacy.Frp.FrpCommand = " ";
        _legacy.AutoStartThirdPartyFrpcOnLaunch = true;
        Assert.Empty(Service.GetProfiles());
        var other = new FrpService(() => Path.Combine(_workspace.FullName, "unused"), () => _legacy);
        _legacy.Frp.ThirdPartyFrpcLaunchMode = ThirdPartyFrpcLaunchMode.CommandOnly;
        _legacy.Frp.ThirdPartyFrpcCommand = FrpIntegrationSettings.DefaultThirdPartyFrpcCommand;
        Assert.Empty(other.GetProfiles());
    }

    [Fact]
    public async Task ConcurrentStartsAndSeparateControllersAddressOnlyTheRequestedProcess()
    {
        // Use a local waiting process so the ownership check also runs on machines without FRP installed.
        string executable = OperatingSystem.IsWindows() ? Path.Combine(Environment.SystemDirectory, "ping.exe") : "/bin/sleep";
        string arguments = OperatingSystem.IsWindows() ? "-n 30 127.0.0.1" : "30";
        FrpProfile Configure(string name)
        {
            var profile = Service.AddProfile(name);
            var next = profile with { ExecutablePath = executable, Arguments = arguments };
            Service.UpdateProfile(profile, next);
            return next;
        }
        var first = Configure("A");
        var second = Configure("B");
        try
        {
            var starts = await Task.WhenAll(Service.StartAsync(first.Id), Service.StartAsync(first.Id), Service.StartAsync(second.Id));
            Assert.NotEqual(starts[0], starts[1]);
            Assert.True(starts[2]);
            var pid = Service.GetCurrentStatus(second.Id).ProcessId;
            Assert.True(Service.GetCurrentStatus(first.Id).IsRunning);
            Assert.NotEqual(pid, Service.GetCurrentStatus(first.Id).ProcessId);
            await Service.RemoveProfileAsync(first.Id);
            Assert.False(Service.GetCurrentStatus(first.Id).IsRunning);
            Assert.True(Service.GetCurrentStatus(second.Id).IsRunning);
            Assert.Equal(pid, Service.GetCurrentStatus(second.Id).ProcessId);
        }
        finally
        {
            await Service.StopAsync(first.Id);
            await Service.StopAsync(second.Id);
        }
    }

    [Fact]
    public async Task UpdateHandoffKeepsTheManualTunnelAndDoesNotStartAStoppedProfile()
    {
        var old = Service;
        var manual = old.AddProfile("manual");
        var stopped = old.AddProfile("stopped");
        old.UpdateProfile(stopped, stopped with { AutoStart = true });
        old.UpdateProfile(manual, manual with
        {
            ExecutablePath = OperatingSystem.IsWindows() ? Path.Combine(Environment.SystemDirectory, "ping.exe") : "/bin/sleep",
            Arguments = OperatingSystem.IsWindows() ? "-n 60 127.0.0.1" : "60"
        });
        try
        {
            await old.StartAsync(manual.Id);
            int? pid = old.GetCurrentStatus(manual.Id).ProcessId;
            var handoff = LauncherRestartState.Capture(old, [manual.Id, stopped.Id], easyTier: true, mcp: true);
            await handoff.SaveAsync(_workspace.FullName);
            var replacement = Service;
            var saved = LauncherRestartState.Take(_workspace.FullName)!;
            Assert.True(saved.EasyTier && saved.Mcp);
            Assert.Null(LauncherRestartState.Take(_workspace.FullName));
            Assert.Equal(manual.Id, Assert.Single(LauncherRestartState.ProfilesToStart(replacement.GetProfiles(), saved)).Id);
            Assert.False(await replacement.StartAsync(manual.Id));
            Assert.Equal(pid, replacement.GetCurrentStatus(manual.Id).ProcessId);
            Assert.False(replacement.GetCurrentStatus(stopped.Id).IsRunning);
            Assert.Equal(stopped.Id, Assert.Single(LauncherRestartState.ProfilesToStart(replacement.GetProfiles(), null)).Id);
        }
        finally { await old.StopAsync(manual.Id); }
    }

    private string WriteFile(string directory, string name, string content)
    {
        var file = Path.Combine(Directory.CreateDirectory(Path.Combine(_workspace.FullName, directory)).FullName, name);
        File.WriteAllText(file, content);
        return file;
    }

    public void Dispose() => _workspace.Delete(recursive: true);
}
