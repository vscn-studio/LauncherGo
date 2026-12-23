using LauncherGo.PluginSdk.Hosting;
using Xunit;

namespace LauncherGo.Tests;

public sealed class EmbeddedModIdentityTests
{
    [Fact]
    public void BundledAuthAssemblyMatchesDeploymentVersion()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", "launchergoauth");
        using var info = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "modinfo.json")));
        var assembly = System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(folder, "serverauth.dll"));
        Assert.Equal(info.RootElement.GetProperty("version").GetString(), assembly.Version?.ToString(3));
    }

    [Theory]
    [InlineData("launchergoauth", "launchergoauth", "1.1.3", "serverauth.dll", "ServerAuth-1.1.3")]
    [InlineData("serverbridge", "serverbridge", "3.0.0", "serverbridge.dll", "Server Bridge-3.0.0")]
    public void BundledModFolderName_ComesFromValidatedMetadata(
        string sourceFolder, string modId, string version, string dllName, string expectedFolder)
    {
        var sourceRoot = Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", sourceFolder);

        var folderName = EmbeddedModIdentity.GetDeploymentFolderName(sourceRoot, modId, version, dllName);

        Assert.Equal(expectedFolder, folderName);
    }
}
