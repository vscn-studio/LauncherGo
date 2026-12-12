using System.IO.Compression;
using System.Net;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ModVersionHistoryTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("launchergo-mod-history-");
    private readonly ModVersionHistory _history = new();
    private readonly DateTimeOffset _first = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private InstanceProfile Profile => new() { Id = "survival", DirectoryPath = _root.FullName };
    private string Db => ModVersionHistory.DatabasePath(_root.FullName);
    public void Dispose() => _root.Delete(true);
    private void Start(int hour) => ModVersionHistory.RecordLaunch(_root.FullName, _first.AddHours(hour), default);

    private string Folder(string name, string json)
    {
        string path = Path.Combine(_root.CreateSubdirectory("Mods/" + name).FullName, "modinfo.json");
        File.WriteAllText(path, json);
        return path;
    }

    private static byte[] Package(string json, string entry = "nested/modinfo.json")
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(zip.CreateEntry(entry).Open())) writer.Write(json);
        return buffer.ToArray();
    }

    [Fact]
    public void LiveAndEmptyInventoriesAreReadableBeforeFirstLaunch()
    {
        Assert.Empty(_history.List(Profile));
        Assert.Empty(_history.Read(Profile, 0, default));
        Assert.False(File.Exists(Db));
        Start(0);
        var empty = Assert.Single(_history.List(Profile));
        Assert.Empty(_history.Read(Profile, empty.Id, default));
        Folder("example", """{"ModID":"kit","Version":"1.0",}""");
        Assert.Equal("1.0", Assert.Single(_history.Read(Profile, 0, default)).Version);
        Assert.Empty(_history.Read(Profile, empty.Id, default));
        Assert.Throws<ArgumentException>(() => _history.Read(Profile, empty.Id + 1, default));
        var other = _root.CreateSubdirectory("other");
        Assert.Throws<ArgumentException>(() => _history.Read(new() { DirectoryPath = other.FullName }, empty.Id, default));
    }

    [Fact]
    public async Task InstallingAReleaseValidatesIdentityAndVersionAndRetriesWithoutDuplicates()
    {
        var service = new InstanceModService(new InstanceServerConfigService());
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        var package = Package("""{"modid":"other","version":"1.0"}""");
        app.MapGet("/package.zip", () => Results.Bytes(package));
        await app.StartAsync();
        var release = new ModRelease("kit.zip", "v1.0", app.Urls.Single() + "/package.zip", "");
        Task<ModEntry> Install() => service.InstallModAsync(Profile, "kit", release);

        await Assert.ThrowsAsync<InvalidOperationException>(Install);
        package = Package("""{"modid":"kit","version":"2.0"}""");
        await Assert.ThrowsAsync<InvalidDataException>(Install);
        var mods = new DirectoryInfo(Path.Combine(_root.FullName, "Mods"));
        Assert.Empty(mods.EnumerateFileSystemInfos());
        await Assert.ThrowsAsync<InvalidDataException>(() => service.InstallModAsync(Profile, "kit", release with { FileName = "../escape.zip" }));
        package = Package("""{"modid":"kit","version":"1.0"}""");
        File.WriteAllText(Path.Combine(mods.FullName, "kit.zip"), "unrelated file");
        await Assert.ThrowsAsync<InvalidOperationException>(Install);
        Assert.Equal("unrelated file", File.ReadAllText(Path.Combine(mods.FullName, "kit.zip")));
        File.Delete(Path.Combine(mods.FullName, "kit.zip"));

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Install()));
        Assert.All(results, m => Assert.Equal(("kit", "1.0"), (m.ModId, m.Version)));
        var installed = Assert.Single(await service.GetModsAsync(Profile));
        Assert.Equal("kit.zip", Path.GetFileName(installed.FilePath));
        Assert.Single(mods.EnumerateFileSystemInfos());
        package = Package("""{"modid":"kit","version":"2.0"}""");
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.InstallModAsync(Profile, "kit", release with { Version = "2.0" }));
        Assert.Equal("1.0", Assert.Single(await service.GetModsAsync(Profile)).Version);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.InstallModAsync(Profile, "kit", release, cancellation.Token));
        Assert.Single(mods.EnumerateFileSystemInfos());
    }

    [Fact]
    public void MatchingStartsLeaveDatabaseUntouchedAndReturningVersionsReuseTheirManifest()
    {
        var mods = _root.CreateSubdirectory("Mods");
        var zip = Path.Combine(mods.FullName, "custom-name.zip");
        File.WriteAllBytes(zip, Package("""{"ModID":"kit","Name":"Toolkit","Version":"1.0",}""", "nested/MODINFO.json"));
        Start(0);
        var stamp = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(Db, stamp);
        var bytes = File.ReadAllBytes(Db);
        File.Move(zip, Path.Combine(mods.FullName, "new-name.zip"));
        var renamed = Path.Combine(mods.FullName, "new-name.zip");
        File.WriteAllBytes(renamed, Package("""{"modid":"KIT","name":"Renamed","version":"1.0"}"""));
        File.WriteAllText(Path.Combine(mods.FullName, "readme.txt"), "unrelated");
        File.WriteAllText(Path.Combine(mods.FullName, ".launchergoupdate-staging.zip"), "in progress");
        Start(1);
        Assert.Equal(stamp, File.GetLastWriteTimeUtc(Db));
        Assert.Equal(bytes, File.ReadAllBytes(Db));
        Assert.Single(_history.List(Profile));

        File.Delete(renamed);
        var manifest = Folder("unpacked", """{"modid":"kit","version":"2.0"}""");
        Start(2);
        File.WriteAllText(manifest, """{"modid":"kit","version":"1.0"}""");
        Start(3);
        var periods = _history.List(Profile);
        Assert.Equal(new[] { 3, 2, 0 }.Select(h => _first.AddHours(h)), periods.Select(p => p.StartedAtUtc));
        Assert.Null(periods[0].UntilUtc);
        Assert.Equal(_first.AddHours(3), periods[1].UntilUtc);
        Assert.Equal(_first.AddHours(2), periods[2].UntilUtc);
        Assert.Equal(["1.0", "2.0", "1.0"], periods.Select(p => Assert.Single(_history.Read(Profile, p.Id, default)).Version));
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Db, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        db.Open();
        using var query = db.CreateCommand();
        query.CommandText = "SELECT COUNT(*) FROM manifests";
        Assert.Equal(2L, query.ExecuteScalar());
    }

    [Fact]
    public void AnUnreadablePackageDoesNotTurnIntoASpuriousVersionChange()
    {
        var path = Path.Combine(_root.CreateSubdirectory("Mods").FullName, "one.zip");
        File.WriteAllBytes(path, Package("""{"modid":"one","version":"1"}"""));
        Start(0);
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.ThrowsAny<IOException>(() => Start(1));
        Start(2);
        var period = Assert.Single(_history.List(Profile));
        Assert.Equal("1", Assert.Single(_history.Read(Profile, period.Id, default)).Version);
    }

    [Fact]
    public async Task SimultaneousFirstStartsOnlyCreateOnePeriod()
    {
        Folder("one", """{"modid":"one","version":"1.0"}""");
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Start(0))));
        Assert.Single(_history.List(Profile));
    }

    [Fact]
    public void DiffDistinguishesCopiesUnidentifiedFilesAdditionsAndRemovals()
    {
        var manifest = Folder("original", """{"modid":"kit","version":"1"}""");
        Folder("second", """{"modid":"KIT","version":"1"}""");
        Folder("legacy", """{"name":"unidentified"}""");
        Folder("stable", """{"modid":"stable"}""");
        Start(0);
        var before = _history.Read(Profile, Assert.Single(_history.List(Profile)).Id, default);
        File.WriteAllText(manifest, """{"modid":"kit","version":"2"}""");
        Directory.Delete(Path.Combine(_root.FullName, "Mods", "legacy"), true);
        File.WriteAllBytes(Path.Combine(_root.FullName, "Mods", "legacy.zip"), [1, 2, 3]);
        var changes = ModVersionDifference.Compare(before, _history.Read(Profile, 0, default));
        var changed = Assert.Single(changes, c => c.Change == "changed");
        Assert.Equal(["1", "1"], changed.Before);
        Assert.Equal(["1", "2"], changed.After);
        Assert.Equal("legacy", Assert.Single(changes, c => c.Change == "removed").Mod.Name);
        Assert.Equal("legacy.zip", Assert.Single(changes, c => c.Change == "added").Mod.Name);
        Assert.Equal("unknown", Assert.Single(changes, c => c.Change == "unchanged").After.Single());
    }

    [Fact]
    public void HistoricalReleaseMatchingPreservesBuildsAndAmbiguousFiles()
    {
        static ModRelease Release(string file, string version) => new(file, version, "", "");
        ModRelease[] releases = [Release("new.zip", "1.2.0"), Release("a.zip", "1.2"), Release("b.zip", "1.2"), Release("v.zip", "v1.2")];
        Assert.Equal("v.zip", Assert.Single(ModRelease.ForVersion(releases, "V1.2")).FileName);
        Assert.Equal(["a.zip", "b.zip"], ModRelease.ForVersion(releases, "1.2").Select(r => r.FileName));
        Assert.Equal("new.zip", Assert.Single(ModRelease.ForVersion(releases, "v1.2.0")).FileName);
        Assert.Empty(ModRelease.ForVersion(releases, "1.2.0+build.2"));
        Assert.Empty(ModRelease.ForVersion(releases, null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LocalRollbackChecksIdAndVersionAndKeepsTheOriginalInstallPath(bool unpacked)
    {
        const string newer = """{"modid":"privatekit","version":"2.0"}""";
        File.WriteAllText(Path.Combine(_root.FullName, "serverconfig.json"), "{}");
        var mods = _root.CreateSubdirectory("Mods");
        if (unpacked) Folder("custom", newer);
        else File.WriteAllBytes(Path.Combine(mods.FullName, "custom.zip"), Package(newer));
        var service = new InstanceModService(new InstanceServerConfigService());
        var installed = Assert.Single(await service.GetModsAsync(Profile));
        var zip = Path.Combine(_root.FullName, "private-kit-older.zip");
        Task<ModEntry> Replace() => service.ReplaceModFromZipAsync(Profile, installed, zip, "1.0");
        File.WriteAllBytes(zip, Package("""{"modid":"other","version":"1.0"}"""));
        await Assert.ThrowsAsync<InvalidOperationException>(Replace);
        File.WriteAllBytes(zip, Package("""{"modid":"privatekit","version":"1.0+otherbuild"}"""));
        await Assert.ThrowsAsync<InvalidDataException>(Replace);
        Assert.Equal("2.0", Assert.Single(_history.Read(Profile, 0, default)).Version);
        File.WriteAllBytes(zip, Package("""{"modid":"privatekit","version":"1.0"}"""));
        var restored = await Replace();
        Assert.Equal(installed.FilePath, restored.FilePath);
        Assert.Equal("1.0", Assert.Single(await service.GetModsAsync(Profile)).Version);
        Assert.True(File.Exists(zip));
        Assert.Single(mods.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task UpdateUsesSelectedReleaseNameAndRestoresOriginalOnFailure()
    {
        var mods = _root.CreateSubdirectory("Mods");
        var original = Package("""{"modid":"kit","version":"1.0"}""");
        var oldPath = Path.Combine(mods.FullName, "kit-1.0.zip");
        File.WriteAllBytes(oldPath, original);
        var service = new InstanceModService(new InstanceServerConfigService());
        var selected = Assert.Single(await service.GetModsAsync(Profile));
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        var update = Package("""{"modid":"kit","version":"2.0"}""");
        app.MapGet("/package.zip", () => Results.Bytes(update, fileDownloadName: "download.zip"));
        await app.StartAsync();
        var release = new ModRelease("Kit 2.0 server.zip", "2.0", app.Urls.Single() + "/package.zip", "");
        var destination = Path.Combine(mods.FullName, release.FileName);
        Task<ModEntry> Update() => service.UpdateModAsync(Profile, selected, release);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            service.UpdateModAsync(Profile, selected, release with { FileName = "../escape.zip" }));
        File.WriteAllText(destination, "unrelated");
        await Assert.ThrowsAsync<InvalidOperationException>(Update);
        Assert.Equal("unrelated", File.ReadAllText(destination));
        Assert.Equal(original, File.ReadAllBytes(oldPath));
        File.Delete(destination);

        // The missing server config causes saving the enabled state to fail after the move.
        await Assert.ThrowsAsync<FileNotFoundException>(Update);
        Assert.Equal(original, File.ReadAllBytes(oldPath));
        Assert.Single(mods.EnumerateFileSystemInfos());

        File.WriteAllText(Path.Combine(_root.FullName, "serverconfig.json"), "{}");
        var updated = await Update();
        Assert.Equal(destination, updated.FilePath);
        Assert.Equal(destination, Assert.Single(await service.GetModsAsync(Profile)).FilePath);
        Assert.Equal(update, File.ReadAllBytes(destination));
        Assert.Single(mods.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData(false, null, "older version.zip")]
    [InlineData(false, "Kit 1.0.zip", "Kit 1.0.zip")]
    [InlineData(false, "custom.zip", "custom.zip")]
    [InlineData(true, null, "custom-folder")]
    public async Task OnlineRollbackUsesDownloadNameAndPreservesDisabledState(bool unpacked, string? suggested, string expected)
    {
        const string newer = """{"modid":"kit","version":"2.0"}""";
        var mods = _root.CreateSubdirectory("Mods");
        if (unpacked) Folder("custom-folder", newer);
        else File.WriteAllBytes(Path.Combine(mods.FullName, "custom.zip"), Package(newer));
        File.WriteAllText(Path.Combine(_root.FullName, "serverconfig.json"), """{"WorldConfig":{"DisabledMods":["kit@2.0"]}}""");
        var service = new InstanceModService(new InstanceServerConfigService());
        var selected = Assert.Single(await service.GetModsAsync(Profile));
        Assert.True(selected.IsDisabled);
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        var older = Package("""{"modid":"kit","version":"1.0"}""");
        app.MapGet("/older version.zip", () => Results.Bytes(older, fileDownloadName: suggested));
        await app.StartAsync();
        var url = app.Urls.Single() + "/older%20version.zip?download=1";
        var installed = await service.UpdateModAsync(Profile, selected, url, expectedVersion: "v1.0");
        Assert.Equal("1.0", installed.Version);
        Assert.Equal(Path.Combine(mods.FullName, expected), installed.FilePath);
        Assert.Equal(unpacked, Directory.Exists(installed.FilePath));
        Assert.True(Assert.Single(await service.GetModsAsync(Profile)).IsDisabled);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateModAsync(Profile, selected, url, expectedVersion: "1.0"));
        Assert.Equal("1.0", Assert.Single(_history.Read(Profile, 0, default)).Version);
        Assert.Single(mods.EnumerateFileSystemInfos());
    }
}
