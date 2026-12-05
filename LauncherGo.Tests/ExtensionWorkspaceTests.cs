using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LauncherGo.Tests;

[Collection("Launcher restart")]
public sealed class ExtensionWorkspaceTests : IDisposable
{
    private readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory("LauncherGo-extensions-");
    private readonly ServiceProvider _services = new ServiceCollection().BuildServiceProvider();
    private const string Id = "workspace-test";
    private string Legacy => Path.Combine(_temp.FullName, "legacy", "extensions");
    private ExtensionManager Manager() => new(_services) { LegacyRoot = Legacy };

    [Theory]
    [InlineData("Portable", true, true)]
    [InlineData("Portable", false, false)]
    [InlineData("Installer", true, false)]
    [InlineData(null, true, false)]
    public void OnlyAnOverlaidSharedRuntimePortableRetiresItsOldHostPolicy(string? packageKind, bool shared, bool shouldRetire)
    {
        string app = Directory.CreateDirectory(Path.Combine(_temp.FullName, "app")).FullName;
        string runtime = shared ? Directory.CreateDirectory(Path.Combine(_temp.FullName, "dotnet")).FullName : app;
        string localPolicy = Path.Combine(app, "hostpolicy.dll");
        string activePolicy = Path.Combine(runtime, "hostpolicy.dll");
        File.WriteAllText(localPolicy, "old");
        if (shared) File.WriteAllText(activePolicy, "active");
        if (packageKind != null) File.WriteAllText(Path.Combine(app, "launchergo-package-kind.txt"), packageKind + Environment.NewLine);

        ExtensionManager.RetireLegacyPortableHostPolicy(app, runtime);
        ExtensionManager.RetireLegacyPortableHostPolicy(app, runtime);

        Assert.Equal(!shouldRetire, File.Exists(localPolicy));
        Assert.Equal(shouldRetire, File.Exists(localPolicy + ".launchergo-old"));
        if (shouldRetire) Assert.Equal("old", File.ReadAllText(localPolicy + ".launchergo-old"));
        Assert.Equal(shared ? "active" : "old", File.ReadAllText(activePolicy));
    }

    [Theory]
    [InlineData("manifest.json")]
    [InlineData("launchergo-extension.json")]
    public async Task InstallAndSwitchLoadOnlyTheWorkspaceCopy(string manifestName)
    {
        string source = Path.Combine(_temp.FullName, "source");
        string first = Path.Combine(_temp.FullName, "first");
        WriteExtension(source, manifestName);
        var manager = Manager();
        await manager.OpenWorkspaceAsync(first);
        await manager.InstallFromDirectoryAsync(source);
        Directory.Delete(source, true);

        Assert.Equal(Path.Combine(first, "extensions"), manager.InstallDirectory);
        Assert.False(Assert.Single(manager.GetInstalled()).Enabled);
        await manager.SetEnabledAsync(Id, true);
        Assert.True(File.Exists(Path.Combine(manager.InstallDirectory, "data", Id, "started")));
        await manager.OpenWorkspaceAsync(Path.Combine(_temp.FullName, "second"));
        Assert.Empty(manager.GetInstalled());
        Assert.Empty(manager.GetPages());
        await manager.OpenWorkspaceAsync(first);
        var installed = Assert.Single(manager.GetInstalled());
        Assert.True(installed.IsRunning);
        Assert.Equal(source, installed.Source);
        await manager.RestartAsync(Id);
        Assert.Single(manager.GetPages());
        await manager.RemoveAsync(Id);
        Assert.Empty(manager.GetInstalled());
        Assert.True(File.Exists(Path.Combine(manager.InstallDirectory, "data", Id, "started")));
    }

    [Fact]
    public async Task GitAndCatalogInstallKeepTheirPackageFilesAndCheckTheCatalogId()
    {
        string repository = Directory.CreateDirectory(Path.Combine(_temp.FullName, "repository")).FullName;
        WriteExtension(repository);
        string package = Path.Combine(repository, "plugins", "chosen");
        WriteExtension(package);
        WriteExtension(Path.Combine(repository, "plugins", "other"));
        string icon = Path.Combine(package, "assets", "icon.png");
        Directory.CreateDirectory(Path.GetDirectoryName(icon)!);
        File.WriteAllBytes(icon, [1, 2, 3]);
        var manifest = Path.Combine(package, "manifest.json");
        var metadata = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(manifest))!;
        File.WriteAllText(manifest, JsonSerializer.Serialize(metadata with { Icon = "assets/icon.png" }));
        await Git("init", "--initial-branch=release");
        await Git("add", ".");
        await Git("-c", "user.name=Tests", "-c", "user.email=tests@localhost", "-c", "commit.gpgsign=false", "commit", "-m", "Catalog fixture");
        var manager = Manager();
        await manager.OpenWorkspaceAsync(Path.Combine(_temp.FullName, "workspace"));
        var entry = new ExtensionCatalogEntry { Id = Id, Name = "Test", Version = "1.0", Repository = repository,
            Branch = "release", Directory = "plugins/chosen" };
        await Assert.ThrowsAsync<InvalidDataException>(() => manager.InstallFromCatalogAsync(entry with { Id = "different-id" }));
        Assert.Empty(manager.GetInstalled());
        await manager.InstallFromCatalogAsync(entry);
        var installed = Assert.Single(manager.GetInstalled());
        Assert.False(installed.Enabled);
        string installedPackage = Directory.GetDirectories(Path.Combine(manager.InstallDirectory, Id), ".package-*").Single();
        Assert.Equal(Path.Combine(installedPackage, "assets", "icon.png"), installed.Icon?.LocalPath);
        Assert.False(Directory.Exists(Path.Combine(installedPackage, "plugins")));
        Assert.False(Directory.Exists(Path.Combine(installedPackage, ".git")));
        Assert.Empty(Directory.GetDirectories(manager.InstallDirectory, ".checkout-*"));
        Assert.Empty(Directory.GetDirectories(manager.InstallDirectory, ".staging-*"));
        await manager.SetEnabledAsync(Id, true);
        Assert.True(Assert.Single(manager.GetInstalled()).IsRunning);
        var settings = Path.Combine(manager.InstallDirectory, "data", Id, "settings.json");
        await File.WriteAllTextAsync(settings, "user settings");
        async Task Publish(string version, string? type)
        {
            File.WriteAllText(manifest, JsonSerializer.Serialize(metadata with { Version = version, EntryType = type }));
            await Git("add", ".");
            await Git("-c", "user.name=Tests", "-c", "user.email=tests@localhost", "-c", "commit.gpgsign=false", "commit", "-m", version);
        }
        await Publish("1.1", metadata.EntryType);
        await manager.InstallFromCatalogAsync(entry with { Version = "1.1" });
        installed = Assert.Single(manager.GetInstalled());
        Assert.Equal(("1.1", true), (installed.Version, installed.IsRunning));
        await Publish("1.2", "Missing.EntryType");
        await Assert.ThrowsAsync<InvalidDataException>(() => manager.InstallFromCatalogAsync(entry with { Version = "1.2" }));
        installed = Assert.Single(manager.GetInstalled());
        Assert.Equal(("1.1", true, true), (installed.Version, installed.IsRunning, installed.Enabled));
        Assert.Equal("user settings", await File.ReadAllTextAsync(settings));
        Assert.Empty(Directory.GetDirectories(manager.InstallDirectory, ".previous-*"));
        Assert.Empty(Directory.GetDirectories(manager.InstallDirectory, ".staging-*"));
        await manager.RemoveAsync(Id);
        await manager.InstallFromGitAsync(repository, "release");
        installedPackage = Directory.GetDirectories(Path.Combine(manager.InstallDirectory, Id), ".package-*").Single();
        Assert.True(File.Exists(Path.Combine(installedPackage, "manifest.json")));
        Assert.False(Directory.Exists(Path.Combine(installedPackage, ".git")));
        await manager.SetEnabledAsync(Id, true);
        Assert.True(Assert.Single(manager.GetInstalled()).IsRunning);
        await manager.RemoveAsync(Id);

        async Task Git(params string[] args)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = repository, RedirectStandardError = true,
                RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start)!;
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            Assert.True(process.ExitCode == 0, error);
        }
    }

    [Fact]
    public async Task OpeningWorkspaceRestoresLastWorkingExtensionAfterInterruptedUpdate()
    {
        var workspace = Path.Combine(_temp.FullName, "workspace");
        var extensions = Path.Combine(workspace, "extensions");
        var previous = Path.Combine(extensions, ".previous-" + Id);
        WriteExtension(previous);
        var interrupted = Path.Combine(extensions, Id);
        WriteExtension(interrupted);
        var manifest = Path.Combine(interrupted, "manifest.json");
        var candidate = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(manifest))!;
        File.WriteAllText(manifest, JsonSerializer.Serialize(candidate with { Version = "2.0", EntryType = "Missing.Type" }));
        File.WriteAllText(Path.Combine(extensions, "state.json"), JsonSerializer.Serialize(new
        {
            Enabled = new Dictionary<string, bool> { [Id] = true },
            Sources = new Dictionary<string, string> { [Id] = "catalog" }
        }));
        var manager = Manager();
        await manager.OpenWorkspaceAsync(workspace);
        try
        {
            var restored = Assert.Single(manager.GetInstalled());
            Assert.Equal(("1.0", "catalog", true, true), (restored.Version, restored.Source, restored.IsRunning, restored.Enabled));
            Assert.False(Directory.Exists(previous));
            Assert.Empty(Directory.GetDirectories(extensions, ".pending-delete-*"));
        }
        finally { await manager.ShutdownAsync(); }
    }

    [Fact]
    public async Task RootManifestTakesPriorityAndBuildOutputsAreNotDiscoveredAsExtensions()
    {
        string source = Path.Combine(_temp.FullName, "source");
        WriteExtension(source);
        File.WriteAllText(Path.Combine(source, "launchergo-extension.json"), "invalid legacy manifest");
        var manager = Manager();
        await manager.OpenWorkspaceAsync(Path.Combine(_temp.FullName, "active"));
        await manager.InstallFromDirectoryAsync(source);
        Assert.Equal(Id, Assert.Single(manager.GetInstalled()).Id);

        string parent = Path.Combine(_temp.FullName, "collection");
        WriteExtension(Path.Combine(parent, "src", "bin", "Release"));
        await Assert.ThrowsAsync<FileNotFoundException>(() => manager.InstallFromDirectoryAsync(parent));
        Assert.Single(manager.GetInstalled());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(null, false)]
    [InlineData("OldExtension.csproj", true)]
    public async Task LegacyPublishOnlyInstallationCanRestartAndUninstall(string? originalProject, bool assemblyInPublishDirectory)
    {
        string workspace = Path.Combine(_temp.FullName, "active");
        var installed = Path.Combine(workspace, "extensions", Id);
        string published = Path.Combine(installed, ".launchergo-publish");
        WriteExtension(published, "launchergo-extension.json", originalProject);
        if (!assemblyInPublishDirectory) Directory.Move(Path.Combine(published, "bin"), Path.Combine(installed, "bin"));
        var manager = Manager();
        await manager.OpenWorkspaceAsync(workspace);
        Assert.Equal(Id, Assert.Single(manager.GetInstalled()).Id);
        await manager.SetEnabledAsync(Id, true);
        await manager.RestartAsync(Id);
        Assert.True(Assert.Single(manager.GetInstalled()).IsRunning);
        await manager.RemoveAsync(Id);
        Assert.Empty(manager.GetInstalled());
        Assert.True(File.Exists(Path.Combine(manager.InstallDirectory, "data", Id, "started")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("root")]
    [InlineData("publish")]
    public async Task ReinstallKeepsNewAssemblyAndResourcesSeparateFromARetainedOldRuntime(string? legacyLayout)
    {
        string workspace = Path.Combine(_temp.FullName, "active");
        string source = Path.Combine(_temp.FullName, "source");
        WriteExtension(source);
        if (legacyLayout != null)
        {
            string legacy = Path.Combine(workspace, "extensions", Id);
            if (legacyLayout == "publish") legacy = Path.Combine(legacy, ".launchergo-publish");
            WriteExtension(legacy, projectFile: legacyLayout == "publish" ? "OldExtension.csproj" : null);
        }
        var manager = Manager();
        await manager.OpenWorkspaceAsync(workspace);
        if (legacyLayout == null) await manager.InstallFromDirectoryAsync(source);
        try
        {
            await manager.SetEnabledAsync(Id, true);
            string data = Path.Combine(manager.InstallDirectory, "data", Id);
            string oldPath = File.ReadAllText(Path.Combine(data, "started"));
            Assembly oldAssembly = AssemblyLoadContext.All.SelectMany(context => context.Assemblies)
                .Single(assembly => assembly.Location == oldPath);
            Assert.True(AssemblyLoadContext.GetLoadContext(oldAssembly)!.IsCollectible);
            await manager.RemoveAsync(Id);

            // A deferred uninstall directory must stay outside installed extension discovery.
            string pending = Path.Combine(manager.InstallDirectory, ".pending-delete-" + Id + "-" + Guid.NewGuid().ToString("N"));
            WriteExtension(pending);
            Assert.Empty(manager.GetInstalled());
            var manifest = Path.Combine(source, "manifest.json");
            var metadata = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(manifest))!;
            File.WriteAllText(manifest, JsonSerializer.Serialize(metadata with { Version = "2.0" }));
            File.WriteAllText(Path.Combine(source, "bin", "content.txt"), "new resources");
            await manager.InstallFromDirectoryAsync(source);
            await manager.SetEnabledAsync(Id, true);
            string newPath = File.ReadAllText(Path.Combine(data, "started"));
            Assert.NotEqual(oldPath, newPath);
            Assert.Equal("new resources", File.ReadAllText(Path.Combine(data, "content")));
            Assert.Equal("2.0", Assert.Single(manager.GetInstalled()).Version);
            await manager.RestartAsync(Id);
            Assert.Equal(newPath, File.ReadAllText(Path.Combine(data, "started")));
            await manager.ShutdownAsync();
            await manager.OpenWorkspaceAsync(workspace);
            Assert.Equal(newPath, File.ReadAllText(Path.Combine(data, "started")));
            Assert.False(Directory.Exists(pending));
            Assert.True(Assert.Single(manager.GetInstalled()).IsRunning);
            GC.KeepAlive(oldAssembly);
            oldAssembly = null!;
        }
        finally { await manager.ShutdownAsync(); }
    }

    [Fact]
    public async Task LegacyCopyPreservesStateAndDataAndRunsOnlyOnce()
    {
        WriteExtension(Path.Combine(Legacy, Id), "launchergo-extension.json");
        var data = Directory.CreateDirectory(Path.Combine(Legacy, "data", Id));
        File.WriteAllText(Path.Combine(data.FullName, "settings.json"), "{}");
        File.WriteAllText(Path.Combine(Legacy, "state.json"), JsonSerializer.Serialize(new
        {
            Enabled = new Dictionary<string, bool> { [Id] = true },
            Sources = new Dictionary<string, string> { [Id] = "original-source" }
        }));
        var manager = Manager();
        string workspace = Path.Combine(_temp.FullName, "active");
        await manager.OpenWorkspaceAsync(workspace);
        var installed = Assert.Single(manager.GetInstalled());
        Assert.True(installed.IsRunning);
        Assert.Equal("original-source", installed.Source);
        Assert.Equal("{}", File.ReadAllText(Path.Combine(manager.InstallDirectory, "data", Id, "settings.json")));
        Assert.True(File.Exists(Path.Combine(Legacy, Id, "launchergo-extension.json")));
        await manager.RemoveAsync(Id);
        await Manager().OpenWorkspaceAsync(Path.Combine(_temp.FullName, "other"));
        await manager.ShutdownAsync();
        await manager.OpenWorkspaceAsync(workspace);
        Assert.Empty(manager.GetInstalled());
        Assert.False(Directory.Exists(Path.Combine(_temp.FullName, "other", "extensions", Id)));
    }

    [Fact]
    public async Task RestartPersistsConnectionsBeforeDetachingHostsAndRecoversIfSavingFails()
    {
        string workspace = Path.Combine(_temp.FullName, "active");
        string directory = Path.Combine(workspace, "extensions");
        string[] ids = ["qqbot", "gateway", "servermap", Id];
        foreach (var id in ids) WriteExtension(Path.Combine(directory, id), id: id);
        var manager = Manager();
        await manager.OpenWorkspaceAsync(workspace);
        foreach (var id in ids) await manager.SetEnabledAsync(id, true);
        bool WasStopped(string id) => File.Exists(Path.Combine(directory, "data", id, "stopped"));
        await Assert.ThrowsAsync<IOException>(() => manager.PrepareForRestartAsync(_ => throw new IOException("Cannot save")));
        Assert.All(manager.GetInstalled(), extension => Assert.True(extension.IsRunning));
        Assert.All(ids.Except(["qqbot"]), id => Assert.False(WasStopped(id)));
        Assert.Equal("instance", File.ReadAllText(Path.Combine(directory, "data", "qqbot", "resumed")));

        Dictionary<string, string[]>? saved = null;
        await manager.PrepareForRestartAsync(state => { saved = state; return Task.CompletedTask; });
        Assert.Equal(["instance"], saved!["qqbot"]);
        Assert.True(WasStopped(Id));
        Assert.False(WasStopped("gateway"));
        Assert.False(WasStopped("servermap"));
        await manager.OpenWorkspaceAsync(workspace, connections: saved);
        await manager.ShutdownAsync();
        Assert.All(ids, id => Assert.True(WasStopped(id)));
    }

    private static void WriteExtension(string directory, string manifestName = "manifest.json", string? projectFile = null, string id = Id)
    {
        Directory.CreateDirectory(Path.Combine(directory, "bin"));
        var assembly = typeof(WorkspaceExtension).Assembly;
        var manifest = new ExtensionManifest { Id = id, Name = "Workspace test", Version = "1.0",
            EntryAssembly = "bin/" + Path.GetFileName(assembly.Location), EntryType = typeof(WorkspaceExtension).FullName, ProjectFile = projectFile };
        File.Copy(assembly.Location, Path.Combine(directory, manifest.EntryAssembly));
        File.WriteAllText(Path.Combine(directory, "bin", "content.txt"), "original resources");
        File.WriteAllText(Path.Combine(directory, manifestName), JsonSerializer.Serialize(manifest));
    }

    public void Dispose()
    {
        _services.Dispose();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        string git = Path.Combine(_temp.FullName, "repository", ".git");
        if (OperatingSystem.IsWindows() && Directory.Exists(git))
            foreach (var file in new DirectoryInfo(git).EnumerateFiles("*", SearchOption.AllDirectories))
                file.IsReadOnly = false;
        _temp.Delete(recursive: true);
    }

    public sealed class WorkspaceExtension : ILauncherGoExtension
    {
        private ILauncherGoExtensionApi? _api;
        public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("test", "Test")];
        public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
        {
            _api = api;
            if (api.ExtensionId == "qqbot" && AppContext.GetData("LauncherGo.ResumingServices") is IReadOnlyDictionary<string, string[]> state)
                await File.WriteAllTextAsync(Path.Combine(api.DataDirectory, "resumed"), state["qqbot"].Single(), token);
            string assembly = typeof(WorkspaceExtension).Assembly.Location;
            await File.WriteAllTextAsync(Path.Combine(api.DataDirectory, "started"), assembly, token);
            string content = await File.ReadAllTextAsync(Path.Combine(Path.GetDirectoryName(assembly)!, "content.txt"), token);
            await File.WriteAllTextAsync(Path.Combine(api.DataDirectory, "content"), content, token);
        }
        public Task StopAsync(CancellationToken token)
        {
            if (_api == null) return Task.CompletedTask;
            if (_api.ExtensionId == "qqbot" && AppContext.GetData("LauncherGo.RestartingServices") is IDictionary<string, string[]> state)
                state["qqbot"] = ["instance"];
            return File.WriteAllTextAsync(Path.Combine(_api.DataDirectory, "stopped"), "", token);
        }
        public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
            new StackPanel();
    }
}
