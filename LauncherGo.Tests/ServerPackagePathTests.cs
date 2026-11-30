using LauncherGo.Services;
using LauncherGo.Services.Paths;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerPackagePathTests
{
    [Theory]
    [InlineData("vs_server_win-x64_1.22.6.zip", "1.22.6")]
    [InlineData("vs_server_linux-x64_1.22.6.zip", "1.22.6")]
    [InlineData("vs_server_linux-x64_1.22.6.tar.gz", "1.22.6")]
    [InlineData("vs_server_macos-arm64_1.22.6.zip", "1.22.6")]
    public void TryExtractVersionFromPackageName_RecognizesSupportedServerPackages(
        string fileName,
        string expectedVersion)
    {
        Assert.Equal(
            expectedVersion,
            LauncherWorkspacePathHelper.TryExtractVersionFromPackageName(fileName));
    }

    [Theory]
    [InlineData("custom-server-1.22.6-win-x64.zip")]
    [InlineData("vs_server_linux-x64_1.22.6.tar.gz.zip")]
    [InlineData("vs_server_linux-x64_preview.zip")]
    public void TryExtractVersionFromPackageName_RejectsUnsupportedPackages(string fileName)
    {
        Assert.Null(LauncherWorkspacePathHelper.TryExtractVersionFromPackageName(fileName));
    }

    [Theory]
    [InlineData("vs_server_win-x64_1.22.6.zip")]
    [InlineData("vs_server_linux-x64_1.22.6.tar.gz")]
    public async Task ImportServerPackage_CopiesSupportedServerArchives(string fileName)
    {
        var root = Directory.CreateTempSubdirectory("launchergo-server-package-import-");
        try
        {
            var sourcePath = Path.Combine(root.FullName, "source", fileName);
            var targetDirectory = Path.Combine(root.FullName, "target");
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            await File.WriteAllTextAsync(sourcePath, "server package");

            var importedPath = await new ServerPackageService(null!).ImportServerPackageAsync(sourcePath, targetDirectory);

            Assert.Equal(Path.Combine(targetDirectory, fileName), importedPath);
            Assert.Equal("server package", await File.ReadAllTextAsync(importedPath));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("10597029", "10.1 MB")]
    [InlineData("1024", "1.0 KB")]
    [InlineData("61.4 MB", "61.4 MB")]
    public void FormatCatalogFileSize_FormatsRawBytesAndPreservesDisplayText(
        string value,
        string expected)
    {
        Assert.Equal(expected, ServerPackageService.FormatCatalogFileSize(value));
    }
}
