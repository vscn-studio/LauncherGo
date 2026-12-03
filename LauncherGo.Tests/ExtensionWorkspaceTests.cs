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

    [Fact]
    public async Task InstallAndSwitchLoadOnlyTheWorkspaceCopy()
    {
        string source = Path.Combine(_temp.FullName, "source");
        string first = Path.Combine(_temp.FullName, "first");
        WriteExtension(source);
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
        await manager.RemoveAsync(Id);
        Assert.Empty(manager.GetInstalled());
        Assert.True(File.Exists(Path.Combine(manager.InstallDirectory, "data", Id, "started")));
    }

    [Fact]
    public async Task LegacyCopyPreservesStateAndDataAndRunsOnlyOnce()
    {
        WriteExtension(Path.Combine(Legacy, Id));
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
        Assert.True(File.Exists(Path.Combine(Legacy, Id, ExtensionManager.ManifestFileName)));
        await manager.RemoveAsync(Id);
        await Manager().OpenWorkspaceAsync(Path.Combine(_temp.FullName, "other"));
        await manager.ShutdownAsync();
        await manager.OpenWorkspaceAsync(workspace);
        Assert.Empty(manager.GetInstalled());
        Assert.False(Directory.Exists(Path.Combine(_temp.FullName, "other", "extensions", Id)));
    }

    private static void WriteExtension(string directory)
    {
        Directory.CreateDirectory(Path.Combine(directory, "bin"));
        var assembly = typeof(WorkspaceExtension).Assembly;
        var manifest = new ExtensionManifest { Id = Id, Name = "Workspace test", Version = "1.0",
            EntryAssembly = "bin/" + Path.GetFileName(assembly.Location), EntryType = typeof(WorkspaceExtension).FullName };
        File.Copy(assembly.Location, Path.Combine(directory, manifest.EntryAssembly));
        File.WriteAllText(Path.Combine(directory, ExtensionManager.ManifestFileName), JsonSerializer.Serialize(manifest));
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
