using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.IO.Compression;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.Services;
using LauncherGo.Services.Extensions;
using LauncherGo.Services.Paths;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LauncherGo.Tests;

public sealed class RemoteControlTests
{
    public class Profiles : ServerAdministrationTests.ScheduleProxy
    {
        protected override object? Invoke(MethodInfo? m, object?[]? args)
        {
            if (m!.Name == "GetInstalledVersions") return new[] { "1.22.7" };
            if (m.Name == "UpdateProfile") return null;
            if (m.Name == "CreateProfileAsync")
            {
                var p = new InstanceProfile { Id = "created", Name = (string)args![0]!, Version = (string)args[1]! };
                Profiles = [.. Profiles, p]; return Task.FromResult(p);
            }
            return base.Invoke(m, args);
        }
    }

    [Fact]
    public void OldAgentResponsesAndStoredSettingsDefaultToBasicAccess()
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var host = JsonSerializer.Deserialize<RemoteHostInfo>("""{"protocol":1,"name":"old","allowManagement":true,"versions":[],"instances":[]}""", web)!;
        Assert.False(host.AllowHosting);
        Assert.False(host.SupportsHosting);
        var settings = JsonSerializer.Deserialize<RemoteAgentSettings>("""{"Enabled":true,"ListenAddress":"127.0.0.1","Port":18766,"AllowManagement":true}""")!;
        Assert.False(settings.AllowHosting);
        Assert.True(settings.AllowManagement);
    }

    public class HostingServers : ServerAdministrationTests.ServerProxy
    {
        protected override object? Invoke(MethodInfo? m, object?[]? args) => m!.Name == "RefreshStatusAsync"
            ? Task.FromResult(Statuses.FirstOrDefault(s => s.ProfileId == (string)args![0]!) ?? new ServerRuntimeStatus())
            : base.Invoke(m, args);
    }

    private sealed class Preferences(string root) : ILauncherPreferencesService
    {
        private LauncherPreferences _settings = new() { WorkspaceRoot = root, ServerDirectory = Path.Combine(root, "packages"),
            ProfileDirectory = Path.Combine(root, "profiles"), SaveDirectory = Path.Combine(root, "saves"),
            SaveCompression = new() { Enabled = true, DeleteSourceFiles = true, CompressionPath = Path.Combine(root, "compressed") } };
        public LauncherPreferences Load() => _settings;
        public void Save(LauncherPreferences preferences) => _settings = preferences;
    }

    public class Extensions : DispatchProxy
    {
        public bool Enabled = true;
        public ExtensionCatalogEntry? Installed;
        private readonly ExtensionCatalogEntry _entry = new() { Id = "catalog", Name = "Catalog entry", Version = "3.1" };
        protected override object? Invoke(MethodInfo? m, object?[]? args)
        {
            switch (m!.Name)
            {
                case "GetInstalled": return new[] { new ExtensionDescriptor("host-ext", "Host extension", "3.0", "", "", "", Enabled, Enabled, null) };
                case "GetOnlineCatalogAsync": return Task.FromResult(new ExtensionCatalogResult([_entry], false));
                case "SetEnabledAsync": Enabled = (bool)args![1]!; return Task.CompletedTask;
                case "InstallFromCatalogAsync": Installed = (ExtensionCatalogEntry)args![0]!; return Task.CompletedTask;
                case "GetLogs": return new[] { new ExtensionLogEntry(DateTimeOffset.UtcNow, "host-ext", "Info", "Host log") };
                default: throw new NotSupportedException(m.Name);
            }
        }
    }

    [Fact]
    public async Task FullHostingUsesHostServicesAndSeparateCredential()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-hosting-");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            var ct = timeout.Token;
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start(); var port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
            var workspace = root.CreateSubdirectory("host").FullName;
            var preferences = new Preferences(workspace);
            var frp = new FrpService(() => Path.Combine(workspace, "frp"), preferences.Load);
            var directory = root.CreateSubdirectory("game").FullName;
            File.WriteAllText(Path.Combine(directory, "serverconfig.json"), "{}");
            var profiles = new InstanceProfileService(preferences);
            var p = profiles.ImportProfile(directory, ServerEngine.Vanilla, "1.22.7", "");
            var versionPath = Directory.CreateDirectory(LauncherWorkspacePathHelper.ServerInstallPath(preferences.Load(), "1.22.8")).FullName;
            File.WriteAllText(LauncherWorkspacePathHelper.ResolveServerExecutablePath(versionPath), "");
            var schedules = new AutomationSettingsService(workspace);
            var servers = DispatchProxy.Create<IServerProcessService, HostingServers>();
            var extensions = DispatchProxy.Create<IExtensionManager, Extensions>();
            using var service = new ServiceCollection().AddLogging().AddLauncherGoServices()
                .AddSingleton<ILauncherPreferencesService>(preferences).AddSingleton<IFrpService>(frp)
                .AddSingleton<IEasyTierService>(new EasyTierService()).AddSingleton(extensions)
                .AddSingleton(profiles).AddSingleton<IInstanceProfileService>(profiles).AddSingleton(schedules).AddSingleton(servers).BuildServiceProvider();
            using var control = new ServiceCollection().AddLogging().AddLauncherGoServices().BuildServiceProvider();
            var host = service.GetRequiredService<IRemoteControlService>();
            var client = control.GetRequiredService<IRemoteControlService>();
            var settings = new RemoteAgentSettings(true, "127.0.0.1", port, false);
            await host.ConfigureAsync(workspace, settings, ct);
            var basic = new RemoteConnection(Guid.NewGuid(), "Remote", $"https://127.0.0.1:{port}", await host.PairingKeyAsync(workspace, false, ct));
            await host.ConfigureAsync(workspace, settings with { Enabled = false }, ct);
            await host.ConfigureAsync(workspace, settings with { AllowManagement = true, AllowHosting = true }, ct);
            var full = basic with { PairingKey = await host.PairingKeyAsync(workspace, false, ct) };
            Assert.NotEqual(basic.PairingKey, full.PairingKey);
            Assert.False((await client.InspectAsync(basic, ct)).AllowHosting);
            Assert.False((await client.InspectAsync(basic, ct)).AllowManagement);
            Assert.True((await client.InspectAsync(full, ct)).AllowHosting);
            async Task Status(HttpStatusCode expected, Func<Task> action) =>
                Assert.Equal(expected, (await Assert.ThrowsAsync<HttpRequestException>(action)).StatusCode);
            await Status(HttpStatusCode.Forbidden, () => client.Hosting(basic).EasyTierAsync(ct));
            await Status(HttpStatusCode.Forbidden, () => client.ExecuteAsync(basic, p.Id, new("command", "/list"), ct));
            await Status(HttpStatusCode.Forbidden, () => client.Hosting(basic).CreateFrpAsync("denied", "", ct));
            var api = client.Hosting(full);
            await api.CreateFrpAsync("Tunnel A", "", ct);
            var tunnel = Assert.Single(await api.FrpAsync(ct)).Profile;
            var config = await api.FrpConfigAsync(tunnel.Id, ct);
            var longConfig = "# " + new string('a', 30_000) + "\nserverPort = 8989\n";
            await api.SaveFrpConfigAsync(tunnel.Id, config with { Value = longConfig }, ct);
            await Status(HttpStatusCode.Conflict, () => api.SaveFrpConfigAsync(tunnel.Id, config, ct));
            Assert.Equal(longConfig, File.ReadAllText(frp.ResolvePath(tunnel.ConfigPath)));
            await api.UpdateFrpAsync(new(tunnel, "Tunnel B", true), ct);
            Assert.True(Assert.Single(frp.GetProfiles()).AutoStart);
            using var frpFile = new MemoryStream("serverAddr = 'example.test'\n"u8.ToArray());
            await api.ImportFrpAsync("public.toml", frpFile, ct);
            var imported = (await api.FrpAsync(ct)).Single(f => f.Profile.Name == "public").Profile;
            Assert.Equal(".toml", Path.GetExtension(imported.ConfigPath));
            Assert.Equal("serverAddr = 'example.test'\n", (await api.FrpConfigAsync(imported.Id, ct)).Value);
            var room = await api.EasyTierAsync(ct);
            await api.SaveEasyTierAsync(room.Settings with { Value = new(room.Settings.Value.Room with { GamePort = 43210 }, true) }, ct);
            Assert.Equal(43210, preferences.Load().EasyTier.GamePort);
            await Status(HttpStatusCode.Conflict, () => api.SaveEasyTierAsync(room.Settings, ct));
            Assert.Equal("host-ext", Assert.Single(await api.ExtensionsAsync(ct)).Id);
            await api.ExtensionActionAsync("host-ext", "disable", null, ct);
            Assert.False(((Extensions)extensions).Enabled);
            Assert.Equal("Host log", Assert.Single(await api.ExtensionLogsAsync("host-ext", ct)).Message);
            var available = Assert.Single((await api.ExtensionCatalogAsync(ct)).Entries);
            await Status(HttpStatusCode.Conflict, () => api.ExtensionActionAsync(available.Id, "install", "2.0", ct));
            await api.ExtensionActionAsync(available.Id, "install", available.Version, ct);
            Assert.Equal(available.Id, ((Extensions)extensions).Installed!.Id);

            await api.SetAutoStartAsync(p.Id, true, ct);
            Assert.True(await api.AutoStartAsync(p.Id, ct));
            var engine = await api.EngineOptionsAsync(p.Id, ct);
            var build = Assert.Single(engine.Builds);
            Assert.Equal("1.22.8", build.Version);
            await Status(HttpStatusCode.BadRequest, () => api.SaveEngineAsync(p.Id, engine.Settings with {
                Value = engine.Settings.Value with { Build = new(ServerEngine.Vanilla, "unknown", "") } }, ct));
            await api.SaveEngineAsync(p.Id, engine.Settings with { Value = new("New name", build, false) }, ct);
            await Status(HttpStatusCode.Conflict, () => api.SaveEngineAsync(p.Id, engine.Settings, ct));
            var changed = (await client.InspectAsync(full, ct)).Instances.Single();
            Assert.Equal(("New name", "1.22.8"), (changed.Name, changed.Version));

            var schedule = await api.ScheduleAsync(p.Id, ct);
            Assert.Equal(schedule.Revision, (await api.ScheduleAsync(p.Id, ct)).Revision);
            schedule.Value.BackupRetentionCount = 7;
            await api.SaveScheduleAsync(p.Id, schedule, ct);
            await Status(HttpStatusCode.Conflict, () => api.SaveScheduleAsync(p.Id, schedule, ct));
            var local = await schedules.LoadAsync(p, ct);
            Assert.Equal(7, local.BackupRetentionCount);
            Assert.Equal(schedule.Value.BackupSchedules[0].Id, local.BackupSchedules[0].Id);
            local.AutomationScriptsEnabled = true;
            local.AutomationScripts = [new() { Enabled = true, ScriptPath = "host-only.sh" }];
            await schedules.SaveAsync(p, local, ct);
            var edited = await api.ScheduleAsync(p.Id, ct);
            Assert.Empty(edited.Value.AutomationScripts);
            edited.Value.AutomationScripts = [new() { ScriptPath = "from-controller.sh" }];
            await api.SaveScheduleAsync(p.Id, edited, ct);
            local = await schedules.LoadAsync(p, ct);
            Assert.True(local.AutomationScriptsEnabled);
            Assert.Equal("host-only.sh", Assert.Single(local.AutomationScripts).ScriptPath);
            var game = await api.GameSettingsAsync(p.Id, ct);
            var changes = new RemoteGameChanges(game.Revision, new() { ["serverName"] = "changed remotely" }, new(), []);
            await api.SaveGameSettingsAsync(p.Id, changes, ct);
            await Status(HttpStatusCode.Conflict, () => api.SaveGameSettingsAsync(p.Id, changes, ct));
            Assert.Equal("changed remotely", (await api.GameSettingsAsync(p.Id, ct)).Value.Server["serverName"]!.GetValue<string>());
            await Status(HttpStatusCode.NotFound, () => api.SavesAsync("unregistered", ct));
            using var mod = new MemoryStream();
            using (var zip = new ZipArchive(mod, ZipArchiveMode.Create, true))
            using (var writer = new StreamWriter(zip.CreateEntry("modinfo.json").Open()))
                writer.Write("""{"modid":"kit","name":"Remote Kit","version":"1.1","type":"content"}""");
            mod.Position = 0;
            await api.ImportModAsync(p.Id, "my-kit.zip", mod, ct);
            Assert.Equal("kit", Assert.Single(await client.ModsAsync(full, p.Id, ct)).ModId);
            await api.ModActionAsync(p.Id, new("disable", "kit", "1.1"), ct);
            Assert.False(Assert.Single(await client.ModsAsync(full, p.Id, ct)).Enabled);

            var save = new byte[100_000];
            Random.Shared.NextBytes(save);
            await Status(HttpStatusCode.BadRequest, () => api.ImportSaveAsync(p.Id, "../escaped.vcdbs", new MemoryStream(save), ct));
            await api.ImportSaveAsync(p.Id, "world.vcdbs", new MemoryStream(save), ct);
            await Status(HttpStatusCode.Conflict, () => api.ImportSaveAsync(p.Id, "world.vcdbs", new MemoryStream(save), ct));
            Assert.True(Assert.Single((await api.SavesAsync(p.Id, ct)).Saves).Active);
            Assert.Equal("completed", await api.SaveActionAsync(p.Id, "backup", "", ct));
            var backup = Assert.Single((await api.SavesAsync(p.Id, ct)).Backups);
            Assert.EndsWith(".vcdbs.zst", backup.FileName);
            using var copy = new MemoryStream();
            await api.DownloadBackupAsync(p.Id, backup.FileName, copy, ct);
            Assert.Equal(backup.Size, copy.Length);
            await api.SaveActionAsync(p.Id, "restore", backup.FileName, ct);
            var restored = profiles.GetProfileById(p.Id)!.ActiveSaveFile;
            Assert.Equal(save, File.ReadAllBytes(restored));
            Assert.NotEqual("world.vcdbs", Path.GetFileName(restored));
            ((HostingServers)servers).Statuses = [new() { ProfileId = p.Id, IsRunning = true }];
            Assert.Equal("queued", await api.SaveActionAsync(p.Id, "backup", "", ct));
            Assert.StartsWith("/genbackup ", Assert.Single(((HostingServers)servers).Commands).Item2);
            await Status(HttpStatusCode.BadRequest, () => api.SaveActionAsync(p.Id, "restore", backup.FileName, ct));
            await Status(HttpStatusCode.BadRequest, () => api.UnregisterAsync(p.Id, ct));
            ((HostingServers)servers).Statuses = [];
            await api.UnregisterAsync(p.Id, ct);
            Assert.Empty((await client.InspectAsync(full, ct)).Instances);
            Assert.DoesNotContain(p.Id, preferences.Load().AutoStartServerProfileIds);
            Assert.True(File.Exists(restored));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new ServerProcessService(profiles).StartAsync(p, ct));
            await host.StopAsync();
            await host.ResumeAsync(workspace, ct);
            Assert.True((await client.InspectAsync(full, ct)).AllowHosting);
            await host.PairingKeyAsync(workspace, true, ct);
            await Status(HttpStatusCode.Unauthorized, () => client.InspectAsync(full, ct));
            await Status(HttpStatusCode.Unauthorized, () => client.InspectAsync(basic, ct));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task PairedAgentEnforcesIdentityAndAccessAndPersistsAcrossRestart()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-agent-");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var ct = timeout.Token;
            using var port = new TcpListener(IPAddress.Loopback, 0);
            port.Start(); var number = ((IPEndPoint)port.LocalEndpoint).Port; port.Stop();
            var p = new InstanceProfile { Id = "a", Name = "Remote A", Version = "1.22.7", DirectoryPath = root.CreateSubdirectory("world").FullName };
            File.WriteAllText(Path.Combine(p.DirectoryPath, "serverconfig.json"), "{}");
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(p.DirectoryPath, "Mods/kit")).FullName, "modinfo.json"),
                """{"modid":"kit","name":"Server kit","version":"2.1"}""");
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(p.DirectoryPath, "Logs")).FullName, "server-main.log"),
                "6.12.2026 10:00:00 [Notification] Remote log entry\n");
            var profiles = DispatchProxy.Create<IInstanceProfileService, Profiles>();
            ((Profiles)profiles).Profiles = [p];
            var servers = DispatchProxy.Create<IServerProcessService, ServerAdministrationTests.ServerProxy>();
            var runtime = (ServerAdministrationTests.ServerProxy)servers;
            runtime.Statuses = [new() { ProfileId = p.Id, IsRunning = true, OnlinePlayers = 3 }];
            using var host = new ServiceCollection().AddLogging().AddLauncherGoServices().AddSingleton(profiles).AddSingleton(servers).BuildServiceProvider();
            using var clientServices = new ServiceCollection().AddLogging().AddLauncherGoServices().BuildServiceProvider();
            var agent = host.GetRequiredService<IRemoteControlService>();
            var client = clientServices.GetRequiredService<IRemoteControlService>();
            var workspace = root.FullName;
            var clients = root.CreateSubdirectory("client").FullName;
            var settings = new RemoteAgentSettings(true, "127.0.0.1", number, false);
            Assert.False(agent.Settings(workspace).Enabled);
            await agent.ConfigureAsync(workspace, settings, ct);
            var key = await agent.PairingKeyAsync(workspace, false, ct);
            var c = new RemoteConnection(Guid.NewGuid(), "Home", $"https://127.0.0.1:{number}", key);
            await client.SaveConnectionAsync(clients, c, ct);
            Assert.Equal(c, Assert.Single(client.Connections(clients)));
            Assert.Empty(agent.Connections(workspace));
            var overview = await client.InspectAsync(c, ct);
            Assert.False(overview.AllowManagement);
            Assert.Equal(3, Assert.Single(overview.Instances).Players);
            Assert.Equal("1.22.7", Assert.Single(overview.Versions));
            Assert.Contains("Remote log entry", string.Join('\n', await client.LogsAsync(c, "a", ct)));
            Assert.Equal("kit", Assert.Single(await client.ModsAsync(c, "a", ct)).ModId);
            Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<HttpRequestException>(() => client.ExecuteAsync(c, "a", new("stop"), ct))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<HttpRequestException>(() => client.LogsAsync(c, "unregistered", ct))).StatusCode);
            var pieces = key.Split('.');
            var wrongPin = c with { PairingKey = $"LG1.{new string('0',64)}.{pieces[2]}" };
            Assert.Null((await Assert.ThrowsAsync<HttpRequestException>(() => client.InspectAsync(wrongPin, ct))).StatusCode);
            await Assert.ThrowsAsync<ArgumentException>(() => client.InspectAsync(c with { Endpoint = $"http://127.0.0.1:{number}" }, ct));
            var next = await agent.PairingKeyAsync(workspace, true, ct);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Assert.ThrowsAsync<HttpRequestException>(() => client.InspectAsync(c, ct))).StatusCode);
            c = c with { PairingKey = next };
            await client.SaveConnectionAsync(clients, c, ct);
            Assert.Equal(c, Assert.Single(client.Connections(clients)));
            await agent.StopAsync();
            await agent.ResumeAsync(workspace, ct);
            Assert.Equal("Remote A", Assert.Single((await client.InspectAsync(c, ct)).Instances).Name);
            await agent.ConfigureAsync(workspace, settings with { Enabled = false }, ct);
            await agent.ConfigureAsync(workspace, settings with { AllowManagement = true }, ct);
            await client.ExecuteAsync(c, "a", new("command","/list"), ct);
            await client.CreateAsync(c, new("New world","1.22.7"), ct);
            Assert.Equal(2, (await client.InspectAsync(c, ct)).Instances.Length);
            Assert.Equal(("a", "/list"), Assert.Single(runtime.Commands));
            Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<HttpRequestException>(() =>
                client.ExecuteAsync(c,"a",new("command","/list\n/stop"),ct))).StatusCode);
            Assert.Single(runtime.Commands);
            await agent.ConfigureAsync(workspace, settings with { Enabled = false }, ct);
            await agent.ResumeAsync(workspace, ct);
            Assert.False(agent.IsRunning);
            await client.ForgetAsync(clients,c.Id,ct);
            Assert.Empty(client.Connections(clients));
        }
        finally { root.Delete(true); }
    }
}
