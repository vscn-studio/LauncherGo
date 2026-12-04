using System.Text.Json;
using System.IO.Compression;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Gateway.Services;
using LauncherGo.Gateway.Configuration;
using LauncherGo.ServerMap;
using LauncherGo.ServerMap.Services;
using LauncherGo.Services;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ExtensionConfigurationTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("launchergo-extension-settings-");
    private readonly ServiceProvider _provider;

    public ExtensionConfigurationTests()
    {
        _provider = new ServiceCollection()
            .AddSingleton<ILauncherPreferencesService>(new Preferences(_root.FullName))
            .AddSingleton<IInstanceProfileService, InstanceProfileService>()
            .AddSingleton<IInstanceServerConfigService, InstanceServerConfigService>()
            .AddSingleton(System.Reflection.DispatchProxy.Create<IServerProcessService, ServerAdministrationTests.ServerProxy>())
            .AddSingleton<IInstanceHookService, InstanceHookService>()
            .AddLogging().BuildServiceProvider();
    }

    private ExtensionManager.ExtensionApi Api(string id) =>
        new(_provider, id, _root.CreateSubdirectory(id).FullName, (_, _) => { });

    [Fact]
    public async Task GatewayDeploysAndRepairsRedirectZipWithoutRenamingAnInstalledArchive()
    {
        var profile = new InstanceProfile { DirectoryPath = _root.CreateSubdirectory("instance").FullName };
        File.WriteAllText(Path.Combine(profile.DirectoryPath, "serverconfig.json"), "{}");
        var gateway = new GatewayRedirectModService(Api("gateway"));
        var settings = new TcpGatewaySettings { RedirectTicketSecret = "test", Backends = [new() { Id = "alpha", ProfileId = profile.Id }] };
        await gateway.DeployAsync(settings, [profile]);
        var mods = Path.Combine(profile.DirectoryPath, "Mods");
        var zip = Path.Combine(mods, "custom-name.zip");
        File.Move(Path.Combine(mods, "launchergoredirect.zip"), zip);
        using (var damaged = ZipFile.Open(zip, ZipArchiveMode.Update))
            damaged.GetEntry("launchergoredirect.dll")!.Delete();
        await gateway.DeployAsync(settings, [profile]);
        using var repaired = ZipFile.OpenRead(zip);
        Assert.NotNull(repaired.GetEntry("launchergoredirect.dll"));
        Assert.NotNull(repaired.GetEntry("modinfo.json"));
        Assert.Single(Directory.EnumerateFileSystemEntries(mods));
        var stamp = File.GetLastWriteTimeUtc(zip);
        await gateway.DeployAsync(settings, [profile]);
        Assert.Equal(stamp, File.GetLastWriteTimeUtc(zip));
    }

    [Fact]
    public async Task GatewayMigratesStableIdsAndKeepsSigningKeyAcrossRestart()
    {
        var api = Api("gateway");
        await File.WriteAllTextAsync(Path.Combine(api.DataDirectory, "settings.json"), """
            {"ListenAddress":"127.0.0.1","ListenPort":14520,"Backends":[{"Id":"alpha","Name":"Alpha","Host":"127.0.0.1","Port":14521,"State":"Draining"}]}
            """);
        var first = new GatewayService(api);
        await first.InitializeAsync(default);
        var draft = first.Draft();
        var key = draft.RedirectTicketSecret;
        Assert.False(string.IsNullOrEmpty(key));
        var backend = Assert.Single(draft.Backends);
        Assert.Equal("alpha", backend.Id);
        Assert.Equal("Draining", backend.RoutingState.ToString());
        backend.Name = "Renamed";
        await first.SaveAsync(draft);

        var second = new GatewayService(api);
        await second.InitializeAsync(default);
        var loaded = second.Draft();
        Assert.Equal(key, loaded.RedirectTicketSecret);
        Assert.Equal("alpha", Assert.Single(loaded.Backends).Id);
        Assert.Equal("Renamed", loaded.Backends[0].Name);
        Assert.Equal(14520, loaded.ListenPort);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MapMigratesSelectedProfileOnceAndKeepsOtherModSettings(bool? enable3D)
    {
        var api = Api("servermap");
        var profilePath = _root.CreateSubdirectory("instance").FullName;
        await File.WriteAllTextAsync(Path.Combine(profilePath, "serverconfig.json"), "{}");
        var profile = api.Instances.ImportProfile(profilePath);
        var modPath = Path.Combine(Directory.CreateDirectory(Path.Combine(profilePath, "ModConfig")).FullName, "servermap.json");
        var existing = new JsonObject { ["MySetting"] = "keep" };
        if (enable3D.HasValue) existing["Enable3D"] = enable3D.Value;
        await File.WriteAllTextAsync(modPath, existing.ToJsonString());
        await File.WriteAllTextAsync(Path.Combine(api.DataDirectory, "settings.json"), JsonSerializer.Serialize(new
        {
            Profiles = new Dictionary<string, object> { [profile.Id] = new { Enabled = true, ListenPort = 15000, RefreshSeconds = 13 } }
        }));
        var extension = new ServerMapExtension();
        await extension.StartAsync(api, default);
        await extension.StopAsync(default);
        var configPath = Path.Combine(profilePath, "ServerMap", "launchergo-map.json");
        var settings = JsonNode.Parse(await File.ReadAllTextAsync(configPath))!;
        var mod = JsonNode.Parse(await File.ReadAllTextAsync(modPath))!;
        Assert.Equal(15000, (int)settings["ListenPort"]!);
        Assert.Equal(13, (int)settings["RefreshSeconds"]!);
        Assert.Equal("keep", (string?)mod["MySetting"]);
        Assert.Equal(enable3D ?? false, (bool?)mod["Enable3D"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)settings["BackendToken"]));
        Assert.Equal((string?)settings["BackendToken"], (string?)mod["Token"]);
        settings["ListenPort"] = 15001;
        await File.WriteAllTextAsync(configPath, settings.ToJsonString());
        await extension.StartAsync(api, default);
        await extension.StopAsync(default);
        Assert.Equal(15001, (int)JsonNode.Parse(await File.ReadAllTextAsync(configPath))!["ListenPort"]!);
    }

    [Fact]
    public void MapDeploymentChecksTheConfirmedTargetAndBacksUpReplacedFiles()
    {
        var source = Path.Combine(AppContext.BaseDirectory, "servermap.zip");
        var target = Path.Combine(_root.CreateSubdirectory("Mods").FullName, "servermap.zip");
        var backups = Path.Combine(_root.FullName, "Backups");
        var preview = ServerMapService.InspectMapMod(source, target);
        Assert.Equal("0.4.4", preview.SourceVersion);
        Assert.False(File.Exists(target));
        File.WriteAllText(target, "previous mod");
        Assert.Throws<IOException>(() => ServerMapService.DeployConfirmedMapMod(source, target, backups, preview));
        Assert.Equal("previous mod", File.ReadAllText(target));
        var result = ServerMapService.DeployConfirmedMapMod(source, target, backups, ServerMapService.InspectMapMod(source, target));
        Assert.Equal("previous mod", File.ReadAllText(Path.Combine(result.BackupPath!, "servermap.zip")));
        Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(target));
        Assert.Equal(0, ServerMapService.DeployConfirmedMapMod(source, target, backups, ServerMapService.InspectMapMod(source, target)).FilesChanged);
    }

    [Fact]
    public void MapRepairsCustomNamedZipInPlaceAndMigratesLegacyDirectory()
    {
        var source = Path.Combine(AppContext.BaseDirectory, "servermap.zip");
        var mods = _root.CreateSubdirectory("Mods").FullName;
        var target = Path.Combine(mods, "servermap.zip");
        var custom = Path.Combine(mods, "custom-map.zip");
        var backups = Path.Combine(_root.FullName, "Backups");
        File.Copy(source, custom);
        using (var damaged = ZipFile.Open(custom, ZipArchiveMode.Update))
            damaged.GetEntry("ServerMap.dll")!.Delete();
        var preview = ServerMapService.InspectMapMod(source, target);
        Assert.Equal(custom, preview.TargetPath);
        ServerMapService.DeployConfirmedMapMod(source, target, backups, preview);
        Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(custom));
        Assert.False(File.Exists(target));

        var folder = Path.Combine(mods, "old-map");
        ZipFile.ExtractToDirectory(custom, folder);
        File.Delete(custom);
        var asset = Path.Combine(folder, "extra.txt");
        File.WriteAllText(asset, "before");
        preview = ServerMapService.InspectMapMod(source, target);
        File.WriteAllText(asset, "keep this edit");
        Assert.Throws<IOException>(() => ServerMapService.DeployConfirmedMapMod(source, target, backups, preview));
        Assert.True(File.Exists(asset));
        var fresh = ServerMapService.InspectMapMod(source, target);
        var result = ServerMapService.DeployConfirmedMapMod(source, target, backups, fresh);
        Assert.Equal("keep this edit", File.ReadAllText(Path.Combine(result.BackupPath!, "old-map", "extra.txt")));
        Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(target));
        Assert.Equal(target, Assert.Single(Directory.GetFileSystemEntries(mods)));
    }

    public void Dispose()
    {
        _provider.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _root.Delete(true);
    }

    private sealed class Preferences(string root) : ILauncherPreferencesService
    {
        public LauncherPreferences Load() => new()
        {
            WorkspaceRoot = root, ServerDirectory = Path.Combine(root, "servers"),
            ProfileDirectory = Path.Combine(root, "profiles"), SaveDirectory = Path.Combine(root, "saves")
        };

        public void Save(LauncherPreferences preferences) => throw new NotSupportedException();
    }
}
