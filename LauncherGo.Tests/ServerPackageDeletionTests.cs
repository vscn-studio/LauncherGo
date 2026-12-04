using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerPackageDeletionTests
{
    [Fact]
    public async Task DeleteServerPackage_DeletesOnlySelectedArchive()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-package-deletion-");
        try
        {
            const string selected = "vs_server_win-x64_1.22.6.zip";
            var selectedPath = Path.Combine(root.FullName, selected);
            var otherPath = Path.Combine(root.FullName, "vs_server_win-x64_1.22.5.zip");
            var installedPath = Path.Combine(root.FullName, "installed", "1.22.6",
                OperatingSystem.IsLinux() ? "VintagestoryServer.dll" : "VintagestoryServer.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(installedPath)!);
            await File.WriteAllTextAsync(selectedPath, "selected archive");
            await File.WriteAllTextAsync(otherPath, "other archive");
            await File.WriteAllTextAsync(installedPath, "installed server");
            var service = new ServerPackageService(null!);

            await service.DeleteServerPackageAsync(root.FullName, selected);

            Assert.False(File.Exists(selectedPath));
            Assert.Equal("other archive", await File.ReadAllTextAsync(otherPath));
            Assert.Equal("installed server", await File.ReadAllTextAsync(installedPath));
            Assert.Equal(Path.GetDirectoryName(installedPath), service.GetInstalledVanillaDirectories(root.FullName)["1.22.6"]);
            await service.DeleteServerPackageAsync(root.FullName, selected);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task DeleteServerPackage_DeletesLinuxTarGzPackage()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-linux-package-");
        try
        {
            const string fileName = "vs_server_linux-x64_1.22.6.tar.gz";
            var packagePath = Path.Combine(root.FullName, fileName);
            await File.WriteAllTextAsync(packagePath, "linux package");

            await new ServerPackageService(null!).DeleteServerPackageAsync(root.FullName, fileName);

            Assert.False(File.Exists(packagePath));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("../vs_server_win-x64_1.22.6.zip")]
    [InlineData("..\\vs_server_win-x64_1.22.6.zip")]
    [InlineData("serverconfig.json")]
    [InlineData("C:\\vs_server_win-x64_1.22.6.zip")]
    public async Task DeleteServerPackage_RejectsPathsAndUnrelatedFiles(string fileName)
    {
        var service = new ServerPackageService(null!);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.DeleteServerPackageAsync(Path.GetTempPath(), fileName));
    }
}
