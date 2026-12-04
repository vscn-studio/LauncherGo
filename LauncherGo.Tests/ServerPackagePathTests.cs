using System.Formats.Tar;
using System.IO.Compression;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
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

    [Fact]
    public void EnsureVersionInstalled_ExtractsTheNativePackageAndReusesTheInstallation()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-server-install-");
        try
        {
            var preferences = new LauncherPreferences
            {
                WorkspaceRoot = root.FullName,
                ServerDirectory = root.CreateSubdirectory("servers").FullName,
                ProfileDirectory = Path.Combine(root.FullName, "profiles"),
                SaveDirectory = Path.Combine(root.FullName, "saves")
            };
            var service = new InstanceProfileService(new Preferences(preferences));
            var source = root.CreateSubdirectory("vintagestory");
            var linux = OperatingSystem.IsLinux();
            var entryName = linux ? "VintagestoryServer.dll" : "VintagestoryServer.exe";
            File.WriteAllText(Path.Combine(source.FullName, entryName), "server");

            var nativeArchive = Path.Combine(preferences.ServerDirectory, linux
                ? "vs_server_linux-x64_1.22.7.tar.gz" : "vs_server_win-x64_1.22.7.zip");
            if (linux)
            {
                using var archive = File.Create(nativeArchive);
                using var gzip = new GZipStream(archive, CompressionMode.Compress);
                TarFile.CreateFromDirectory(source.FullName, gzip, includeBaseDirectory: true);
            }
            else
            {
                ZipFile.CreateFromDirectory(source.FullName, nativeArchive, CompressionLevel.Fastest, includeBaseDirectory: true);
            }
            var otherArchive = linux ? "vs_server_win-x64_1.23.0.zip" : "vs_server_linux-x64_1.23.0.tar.gz";
            File.WriteAllText(Path.Combine(preferences.ServerDirectory, otherArchive), "");

            Assert.Equal("1.22.7", Assert.Single(service.GetInstalledVersions()));
            var installed = service.EnsureVersionInstalled("1.22.7");
            Assert.Equal("server", File.ReadAllText(Path.Combine(installed, entryName)));
            File.Delete(nativeArchive);
            Assert.Equal("1.22.7", Assert.Single(service.GetInstalledVersions()));
            Assert.Equal(installed, service.EnsureVersionInstalled("1.22.7"));
        }
        finally { root.Delete(recursive: true); }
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

    private sealed class Preferences(LauncherPreferences value) : ILauncherPreferencesService
    {
        public LauncherPreferences Load() => value;
        public void Save(LauncherPreferences preferences) => throw new NotSupportedException();
    }
}
