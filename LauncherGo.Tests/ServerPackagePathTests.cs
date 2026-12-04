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

    [Fact]
    public async Task ConcurrentInstallOfLargeZipPublishesCompleteServerOnce()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-server-zip-");
        try
        {
            var preferences = new LauncherPreferences
            {
                WorkspaceRoot = root.FullName, ServerDirectory = root.CreateSubdirectory("servers").FullName,
                ProfileDirectory = Path.Combine(root.FullName, "profiles"), SaveDirectory = Path.Combine(root.FullName, "saves")
            };
            var service = new InstanceProfileService(new Preferences(preferences));
            var platform = OperatingSystem.IsLinux() ? "linux-x64" : "win-x64";
            var package = Path.Combine(preferences.ServerDirectory, $"vs_server_{platform}_1.22.7.zip");
            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                zip.CreateEntry("server/" + LauncherWorkspacePathHelper.ServerEntryFileName);
                for (var i = 0; i < 80; i++)
                {
                    using var writer = new StreamWriter(zip.CreateEntry($"server/assets/{i}.txt").Open());
                    writer.Write(i);
                }
            }
            var paths = await Task.WhenAll(Task.Run(() => service.EnsureVersionInstalled("1.22.7")),
                Task.Run(() => service.EnsureVersionInstalled("1.22.7")));
            Assert.Equal(paths[0], paths[1]);
            for (var i = 0; i < 80; i++) Assert.Equal(i.ToString(), File.ReadAllText(Path.Combine(paths[0], "assets", i + ".txt")));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task PendingCreationAllowsListingAndReleasesDirectoryOnCancellation()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-create-profile-");
        try
        {
            var preferences = new LauncherPreferences
            {
                WorkspaceRoot = root.FullName, ServerDirectory = root.CreateSubdirectory("servers").FullName,
                ProfileDirectory = Path.Combine(root.FullName, "profiles"), SaveDirectory = Path.Combine(root.FullName, "saves")
            };
            var install = Directory.CreateDirectory(LauncherWorkspacePathHelper.ServerInstallPath(preferences, "1.22.7")).FullName;
            var entry = LauncherWorkspacePathHelper.ResolveServerExecutablePath(install);
            File.WriteAllText(entry, "");
            File.WriteAllText(Path.ChangeExtension(entry, ".dll"), "");
            var picker = new WaitingPicker();
            var service = new InstanceProfileService(new Preferences(preferences), runtimePicker: picker);
            var target = Path.Combine(preferences.ProfileDirectory, "new");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var creating = service.CreateProfileAsync("first", "1.22.7", target, ServerEngine.Vanilla, "", timeout.Token);
            await picker.Entered.Task.WaitAsync(timeout.Token);
            Assert.Empty(await Task.Run(service.GetProfiles).WaitAsync(timeout.Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateProfileAsync("second", "1.22.7", target, ServerEngine.Vanilla, "", timeout.Token));
            timeout.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
            Assert.Empty(service.GetProfiles());
            Assert.False(Directory.Exists(target));
            picker.Release.TrySetResult(null);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.CreateProfileAsync("retry", "1.22.7", target, ServerEngine.Vanilla, ""));
            Assert.Equal(2, picker.Calls);
        }
        finally { root.Delete(true); }
    }

    private sealed class WaitingPicker : IGameRuntimePicker
    {
        public readonly TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource<string?> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls;
        public Task<string?> ChooseAsync(string executable, IReadOnlyList<string> versions, CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            Entered.TrySetResult();
            return Release.Task.WaitAsync(token);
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
