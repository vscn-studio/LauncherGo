using System.Text.Json;
using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ExtensionWorkspaceTests : IDisposable
{
    private readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory("LauncherGo-extensions-");
    private readonly ServiceProvider _services = new ServiceCollection().BuildServiceProvider();
    private const string Id = "workspace-test";
    private string Legacy => Path.Combine(_temp.FullName, "legacy", "extensions");
    private ExtensionManager Manager() => new(_services) { LegacyRoot = Legacy };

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

    private static void WriteExtension(string directory, string manifestName = "manifest.json", string? projectFile = null)
    {
        Directory.CreateDirectory(Path.Combine(directory, "bin"));
        var assembly = typeof(WorkspaceExtension).Assembly;
        var manifest = new ExtensionManifest { Id = Id, Name = "Workspace test", Version = "1.0",
            EntryAssembly = "bin/" + Path.GetFileName(assembly.Location), EntryType = typeof(WorkspaceExtension).FullName, ProjectFile = projectFile };
        File.Copy(assembly.Location, Path.Combine(directory, manifest.EntryAssembly));
        File.WriteAllText(Path.Combine(directory, manifestName), JsonSerializer.Serialize(manifest));
    }

    public void Dispose()
    {
        _services.Dispose();
        _temp.Delete(recursive: true);
    }

    public sealed class WorkspaceExtension : ILauncherGoExtension
    {
        public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("test", "Test")];
        public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token) =>
            File.WriteAllTextAsync(Path.Combine(api.DataDirectory, "started"), "", token);
        public Task StopAsync(CancellationToken token) => Task.CompletedTask;
        public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
            new StackPanel();
    }
}
