using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.IO.Compression;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Gateway.Services;
using LauncherGo.Gateway.Configuration;
using LauncherGo.MvlModpack;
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
            .AddSingleton<IInstanceModService, InstanceModService>()
            .AddSingleton(System.Reflection.DispatchProxy.Create<IServerProcessService, ServerAdministrationTests.ServerProxy>())
            .AddSingleton<IInstanceHookService, InstanceHookService>()
            .AddLogging().BuildServiceProvider();
    }

    private ExtensionManager.ExtensionApi Api(string id) =>
        new(_provider, id, _root.CreateSubdirectory(id).FullName, (_, _) => { });

    [Fact]
    public void MvlVersionKeepsLeadingZerosAndAdvancesForChangesInTheSameMinute()
    {
        var now = new DateTime(2026, 1, 2, 0, 24, 50);
        Assert.Equal("2026.0102.0024", ModpackManifest.NextVersion(now, null));
        Assert.Equal("2026.0102.0025", ModpackManifest.NextVersion(now, "2026.0102.0024"));
        Assert.Equal("2027.0101.0000", ModpackManifest.NextVersion(new DateTime(2026, 12, 31, 23, 59, 0), "2026.1231.2359"));
    }

    [Fact]
    public async Task MvlPreservesLegacyVersionAndPublishesCustomDetailsAcrossRestarts()
    {
        var api = Api("mvlmodpack");
        var instance = _root.CreateSubdirectory("Vintage");
        File.WriteAllText(Path.Combine(instance.FullName, "serverconfig.json"), "{}");
        var profile = api.Instances.ImportProfile(instance.FullName, ServerEngine.Vanilla, "1.22.1", "");
        var mod = instance.CreateSubdirectory("Mods/test");
        File.WriteAllText(Path.Combine(mod.FullName, "modinfo.json"), """{"modid":"test","version":"1.0","name":"Test"}""");

        var publisher = new ModpackPublisher(api, profile.Id);
        var originalId = publisher.DefaultModpackId;
        var original = JsonSerializer.SerializeToUtf8Bytes(new
        {
            gameVersion = "1.22.1", modpackId = originalId, modpackName = "Vintage",
            mods = new[] { new { modId = "test", version = "1.0", name = "Test" } }, modpackVersion = ""
        });
        const string oldVersion = "2026.0102.0024";
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var directory = Directory.CreateDirectory(Path.Combine(api.DataDirectory, originalId));
        File.WriteAllText(Path.Combine(directory.FullName, "settings.json"), JsonSerializer.Serialize(new
        {
            Settings = new { Enabled = true, Port = port, Host = "127.0.0.1" },
            Fingerprint = Convert.ToHexString(SHA256.HashData(original)), Version = oldVersion
        }));

        using var client = new HttpClient(new HttpClientHandler { UseProxy = false });
        try
        {
            await publisher.StartAsync(default);
            var url = publisher.Settings.ManifestUrl;
            var legacy = JsonNode.Parse(await client.GetStringAsync(url))!;
            Assert.Equal(originalId, (string?)legacy["modpackId"]);
            Assert.Equal(oldVersion, (string?)legacy["modpackVersion"]);

            var custom = publisher.Settings with
            {
                ModpackId = " MyPack2 ", ModpackName = "四季服", ModpackIcon = "https://example.org/icon.png",
                ModpackSummary = "生存服", ModpackDescription = "四季轮转\r\n欢迎加入！",
                ModpackAuthors = ["Alice Smith", "小李"], ModpackTags = ["探索", "建造"], ModpackWebsite = "https://example.org"
            };
            await publisher.ConfigureAsync(custom);
            var text = await client.GetStringAsync(url);
            var pack = JsonNode.Parse(text)!;
            Assert.Equal("mypack2", (string?)pack["modpackId"]);
            Assert.Equal(custom.ModpackName, (string?)pack["modpackName"]);
            Assert.Equal(custom.ModpackIcon, (string?)pack["modpackIcon"]);
            Assert.Equal(custom.ModpackSummary, (string?)pack["modpackSummary"]);
            Assert.Equal("四季轮转\n欢迎加入！", (string?)pack["modpackDescription"]);
            Assert.Equal(custom.ModpackAuthors, pack["modpackAuthors"]!.Deserialize<string[]>());
            Assert.Equal(custom.ModpackTags, pack["modpackTags"]!.Deserialize<string[]>());
            Assert.Equal(custom.ModpackWebsite, (string?)pack["modpackWebsite"]);
            Assert.NotEqual(oldVersion, (string?)pack["modpackVersion"]);

            await publisher.StopAsync();
            publisher = new ModpackPublisher(api, profile.Id);
            await publisher.StartAsync(default);
            Assert.Equal(text, await client.GetStringAsync(url));
            await Assert.ThrowsAsync<InvalidDataException>(() => publisher.ConfigureAsync(custom with { ModpackId = "1pack" }));
            await Assert.ThrowsAsync<InvalidDataException>(() => publisher.ConfigureAsync(custom with { ModpackIcon = "file:///icon.png" }));
            await Assert.ThrowsAsync<InvalidDataException>(() => publisher.ConfigureAsync(custom with { ModpackWebsite = "https://user@example.org" }));
            Assert.Equal(text, await client.GetStringAsync(url));

            await publisher.ConfigureAsync(custom with { ModpackDescription = "新的介绍" });
            var edited = JsonNode.Parse(await client.GetStringAsync(url))!;
            Assert.NotEqual((string?)pack["modpackVersion"], (string?)edited["modpackVersion"]);
            Assert.Equal("新的介绍", (string?)edited["modpackDescription"]);

            await publisher.ConfigureAsync(custom with { ModpackId = "0012" });
            Assert.Equal("0012", (string?)JsonNode.Parse(await client.GetStringAsync(url))!["modpackId"]);
            await publisher.ConfigureAsync(new ModpackSettings(true, port) { ModpackId = " ", ModpackName = "", ModpackIcon = "" });
            var reset = JsonNode.Parse(await client.GetStringAsync(url))!;
            Assert.Equal(originalId, (string?)reset["modpackId"]);
            Assert.Equal("Vintage", (string?)reset["modpackName"]);
            Assert.False(reset.AsObject().ContainsKey("modpackIcon"));
        }
        finally { await publisher.StopAsync(); }
    }

    [Fact]
    public async Task MvlPublishesOnlyTheManifestAndKeepsItsIdentityAcrossRestartsAndPortChanges()
    {
        var api = Api("mvlmodpack");
        var instance = _root.CreateSubdirectory("测试服");
        File.WriteAllText(Path.Combine(instance.FullName, "serverconfig.json"), """{"WorldConfig":{"DisabledMods":["disabled@1.2.3"]}}""");
        var profile = api.Instances.ImportProfile(instance.FullName, ServerEngine.Vanilla, "v1.22.1", "");
        void WriteMod(string folder, string id, string side = "Universal", string version = "1.2.3")
        {
            var path = instance.CreateSubdirectory("Mods/" + folder);
            File.WriteAllText(Path.Combine(path.FullName, "modinfo.json"), JsonSerializer.Serialize(new { modid = id, name = "模组", version, side }));
        }
        WriteMod("server", "serverbridge", "server");
        WriteMod("disabled", "disabled");
        WriteMod("invalid", "bad-id");
        WriteMod("missing", "missing", version: "unknown");

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var settings = new ModpackSettings(true, ((IPEndPoint)listener.LocalEndpoint).Port);
        listener.Stop();
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false });
        var extension = new MvlModpackExtension();
        try
        {
            await extension.StartAsync(api, default);
            var publisher = extension.ForProfile(profile.Id);
            Assert.False(publisher.IsRunning);
            await publisher.ConfigureAsync(settings);
            var url = settings.ManifestUrl;
            Assert.Equal("mvl://modpack/v1/import?url=" + Uri.EscapeDataString(url), settings.ImportUrl);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(new Uri(new Uri(url), "/"))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(new Uri(new Uri(url), "/Mods/test.zip"))).StatusCode);
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PostAsync(url, null)).StatusCode);

            WriteMod("test", "Test2");
            WriteMod("duplicate", "test2");
            WriteMod("client", "client", "Client", "1.0.0-pre.1");
            await publisher.ReadAsync(default, force: true);
            var response = await client.GetAsync(url);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            var text = await response.Content.ReadAsStringAsync();
            var pack = JsonNode.Parse(text)!;
            Assert.Equal("测试服", (string?)pack["modpackName"]);
            Assert.Equal("1.22.1", (string?)pack["gameVersion"]);
            Assert.Matches(@"^mvl[a-z0-9]+$", (string?)pack["modpackId"]);
            Assert.Matches(@"^\d{4}\.\d{4}\.\d{4}$", (string?)pack["modpackVersion"]);
            var mods = pack["mods"]!.AsArray();
            Assert.Equal(new[] { "client", "test2" }, mods.Select(mod => (string?)mod!["modId"]));
            Assert.Equal("1.0.0-pre.1", (string?)mods[0]!["version"]);
            Assert.Equal("模组", (string?)mods[0]!["name"]);
            Assert.All(mods, mod => Assert.Equal(3, mod!.AsObject().Count));

            listener.Start();
            var moved = settings with { Port = ((IPEndPoint)listener.LocalEndpoint).Port };
            await Assert.ThrowsAnyAsync<IOException>(() => publisher.ConfigureAsync(moved));
            Assert.Equal(text, await client.GetStringAsync(url));
            listener.Stop();
            await publisher.ConfigureAsync(moved);
            await extension.StopAsync(default);
            await extension.StartAsync(api, default);
            publisher = extension.ForProfile(profile.Id);
            Assert.Equal(text, await client.GetStringAsync(moved.ManifestUrl));
            WriteMod("client", "client", "Client", "1.0.0");
            await publisher.ReadAsync(default, force: true);
            var updated = JsonNode.Parse(await client.GetStringAsync(moved.ManifestUrl))!;
            Assert.Equal((string?)pack["modpackId"], (string?)updated["modpackId"]);
            Assert.NotEqual((string?)pack["modpackVersion"], (string?)updated["modpackVersion"]);
            Assert.Equal("1.0.0", (string?)updated["mods"]![0]!["version"]);
            await publisher.ConfigureAsync(moved with { Enabled = false });
            using var released = new TcpListener(IPAddress.Loopback, moved.Port);
            released.Start();
        }
        finally { await extension.StopAsync(default); }
    }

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
