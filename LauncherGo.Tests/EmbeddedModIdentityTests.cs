using LauncherGo.PluginSdk.Hosting;
using Xunit;

namespace LauncherGo.Tests;

public sealed class EmbeddedModIdentityTests
{
    [Theory]
    [InlineData("launchergoauth", "launchergoauth", "1.1.1", "serverauth.dll", "ServerAuth-1.1.1")]
    [InlineData("launchergoserverbridge", "launchergoserverbridge", "3.0.0", "serverbridge.dll", "LauncherGo Server Bridge-3.0.0")]
    public void BundledModFolderName_ComesFromValidatedMetadata(
        string sourceFolder, string modId, string version, string dllName, string expectedFolder)
    {
        var sourceRoot = Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", sourceFolder);

        var folderName = EmbeddedModIdentity.GetDeploymentFolderName(sourceRoot, modId, version, dllName);

        Assert.Equal(expectedFolder, folderName);
    }
}
