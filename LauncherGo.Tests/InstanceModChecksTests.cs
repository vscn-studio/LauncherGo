using System.Text.Json;
using System.Threading.Channels;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Ui.Configuration;
using Xunit;

namespace LauncherGo.Tests;

public sealed class InstanceModChecksTests : IDisposable
{
    private readonly string _workspace = Directory.CreateTempSubdirectory("launchergo-mod-checks-").FullName;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    public void Dispose() => Directory.Delete(_workspace, true);

    [Fact]
    public async Task ScanFillsSixSlotsAndReportsEachResultWithoutWaitingForSlowMods()
    {
        var updates = new ControlledUpdates();
        var checks = Open(updates);
        var mods = Enumerable.Range(0, 8).Select(i => Mod("m" + i))
            .Concat([Mod("M0", path: "unpacked"), Mod("m0", "2.0"), Mod("missing-version", "unknown"), Mod("")]).ToArray();
        var scan = checks.StartAsync(mods);
        var first = new List<Request>();
        for (int i = 0; i < 6; i++) first.Add(await updates.Next());
        Assert.False(updates.Requests.Reader.TryPeek(out _));
        Assert.Equal(10, checks.Total);
        Assert.Same(scan, checks.StartAsync(mods));

        first[0].Succeed("3.0");
        var seventh = await updates.Next();
        Assert.Equal(2, checks.Completed);
        Assert.Equal(2, checks.Available);
        Assert.Equal("3.0", checks.Find(mods[8])!.Result!.LatestVersion);
        Assert.False(scan.IsCompleted);

        foreach (var request in first.Skip(1).Append(seventh)) request.Succeed();
        (await updates.Next()).Succeed();
        (await updates.Next()).Succeed();
        await scan.WaitAsync(Timeout);
        Assert.Equal(9, updates.Calls);
        Assert.Equal(10, checks.Completed);
        Assert.Equal(0, checks.Failed);
        Assert.Equal(2, checks.Available);

        var reopened = Open(updates);
        await reopened.LoadAsync();
        var cached = await reopened.ReleasesAsync(Mod("m0", path: "renamed.zip"), default);
        Assert.Equal("Changes in 3.0", Assert.Single(cached.Releases).Changelog);
        Assert.Equal(["1.22.7"], cached.Releases[0].GameVersions);
        Assert.Equal("Latest", reopened.Find(mods[9])!.Status);
        Assert.Null(reopened.Find(Mod("m0", "3.0")));
        foreach (var other in new[] { Open(updates, profile: "other"), Open(updates, Path.Combine(_workspace, "other")) })
        {
            await other.LoadAsync();
            Assert.Null(other.Find(mods[0]));
        }
        Assert.Equal(9, updates.Calls);
    }

    [Fact]
    public async Task CancellingSavesCompletedWorkAndKeepsEarlierResultsForUnfinishedMods()
    {
        var updates = new ControlledUpdates();
        var checks = Open(updates);
        var a = Mod("a");
        var b = Mod("b");
        var c = Mod("c");
        var scan = checks.StartAsync([a, b]);
        (await updates.Next()).Succeed();
        (await updates.Next()).Succeed("2.0");
        await scan.WaitAsync(Timeout);

        var firstResult = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        checks.Changed += entry => { if (entry?.ModId == "a") firstResult.TrySetResult(); };
        scan = checks.StartAsync([a, b, c]);
        (await updates.Next()).Succeed("3.0");
        await updates.Next();
        await updates.Next();
        await firstResult.Task.WaitAsync(Timeout);
        await checks.DrainAsync().WaitAsync(Timeout);
        await scan;
        Assert.True(checks.WasCancelled);
        Assert.Equal((1, 3, 0), (checks.Completed, checks.Total, checks.Failed));

        var reopened = Open(updates);
        await reopened.LoadAsync();
        Assert.Equal("3.0", reopened.Find(a)!.Result!.LatestVersion);
        Assert.Equal("2.0", reopened.Find(b)!.Result!.LatestVersion);
        Assert.Null(reopened.Find(c));

        scan = reopened.StartAsync([Mod("a", "3.0")]);
        (await updates.Next()).Succeed();
        await scan.WaitAsync(Timeout);
        var afterUpgrade = Open(updates);
        await afterUpgrade.LoadAsync();
        Assert.Null(afterUpgrade.Find(a));
        Assert.Null(afterUpgrade.Find(b));
        Assert.Equal("Latest", afterUpgrade.Find(Mod("a", "3.0"))!.Status);
    }

    [Fact]
    public async Task FailedRecheckKeepsPreviousReleaseDetailsAndReportsTheFailure()
    {
        var updates = new ControlledUpdates();
        var checks = Open(updates);
        var mod = Mod("example");
        var lookup = checks.ReleasesAsync(mod, default);
        (await updates.Next()).Succeed("2.0");
        await lookup.WaitAsync(Timeout);
        var scan = checks.StartAsync([mod, Mod("unlisted")]);
        (await updates.Next()).Reply.SetException(new HttpRequestException("offline"));
        (await updates.Next()).Reply.SetException(new HttpRequestException("404"));
        await scan.WaitAsync(Timeout);
        Assert.Equal(2, checks.Failed);
        Assert.Equal(1, checks.Available);
        var reopened = Open(updates);
        await reopened.LoadAsync();
        Assert.Equal("Failed", reopened.Find(mod)!.Status);
        Assert.Equal("offline", reopened.Find(mod)!.Error);
        Assert.Null(reopened.Find(Mod("unlisted"))!.Result);
        var result = await reopened.ReleasesAsync(mod, default).WaitAsync(Timeout);
        Assert.True(result.IsUpdateAvailable);
        Assert.Equal("Changes in 2.0", result.Releases[0].Changelog);
        Assert.Equal(3, updates.Calls);
    }

    [Fact]
    public async Task LegacyChecksStayWithOriginalWorkspaceAndFetchMissingReleaseDetailsOnce()
    {
        var updates = new ControlledUpdates();
        var old = new LauncherPreferences { WorkspaceRoot = _workspace };
        var mod = Mod("example");
        old.ModUpdateChecks["legacy"] = new ModUpdateCheckCacheEntry
        {
            ProfileId = "profile", ModId = mod.ModId, CurrentVersion = mod.Version, Status = "Available",
            Result = Result(mod, "2.0"), CheckedAtUtc = DateTimeOffset.UtcNow.AddDays(-1)
        };
        var path = Path.Combine(_workspace, "old-preferences.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(old));
        var moved = LauncherPreferencesService.ReadPreferences(path);
        moved.WorkspaceRoot = Path.Combine(_workspace, "new");
        var elsewhere = Open(updates, moved.WorkspaceRoot, preferences: () => moved);
        await elsewhere.LoadAsync();
        Assert.Null(elsewhere.Find(mod));

        var checks = Open(updates, preferences: () => moved);
        await checks.LoadAsync();
        Assert.Equal("2.0", checks.Find(mod)!.Result!.LatestVersion);
        Assert.False(checks.Find(mod)!.HasReleaseDetails);
        Assert.Equal(0, updates.Calls);
        var lookup = checks.ReleasesAsync(mod, default);
        (await updates.Next()).Succeed("3.0");
        await lookup.WaitAsync(Timeout);
        Assert.Equal("3.0", (await Open(updates).ReleasesAsync(mod, default).WaitAsync(Timeout)).LatestVersion);
        Assert.Equal(1, updates.Calls);
    }

    [Fact]
    public async Task ConcurrentSessionsMergeDifferentModsAndKeepTheNewerLookup()
    {
        var updates = new ControlledUpdates();
        var slow = Open(updates);
        var fast = Open(updates);
        var mod = Mod("a");
        var older = slow.ReleasesAsync(mod, default);
        var pending = await updates.Next();
        var newer = fast.StartAsync([mod, Mod("b")]);
        (await updates.Next()).Succeed("3.0");
        (await updates.Next()).Succeed("4.0");
        await newer.WaitAsync(Timeout);
        pending.Succeed("2.0");
        await older.WaitAsync(Timeout);
        var reopened = Open(updates);
        await reopened.LoadAsync();
        Assert.Equal("3.0", reopened.Find(mod)!.Result!.LatestVersion);
        Assert.Equal("4.0", reopened.Find(Mod("b"))!.Result!.LatestVersion);
    }

    [Fact]
    public async Task UnwritableCacheStillReturnsReleaseInformationAndCanBeRetried()
    {
        var updates = new ControlledUpdates();
        var checks = Open(updates);
        var mod = Mod("example");
        var blocked = Path.Combine(_workspace, ".runtime");
        await File.WriteAllTextAsync(blocked, "");
        var lookup = checks.ReleasesAsync(mod, default);
        (await updates.Next()).Succeed("2.0");
        Assert.Equal("2.0", (await lookup.WaitAsync(Timeout)).LatestVersion);
        Assert.False(string.IsNullOrEmpty(checks.StorageError));
        File.Delete(blocked);
        var scan = checks.StartAsync([mod]);
        (await updates.Next()).Succeed("3.0");
        await scan.WaitAsync(Timeout);
        Assert.Null(checks.StorageError);
        Assert.Equal("3.0", (await Open(updates).ReleasesAsync(mod, default).WaitAsync(Timeout)).LatestVersion);
    }

    private InstanceModChecks Open(IModUpdateService updates, string? workspace = null, string profile = "profile",
        Func<LauncherPreferences>? preferences = null) =>
        new(workspace ?? _workspace, profile, updates, preferences ?? (() => new() { WorkspaceRoot = _workspace }));

    private static ModEntry Mod(string id, string version = "1.0", string? path = null) => new()
    {
        Name = id, ModId = id, Version = version, FilePath = path ?? id + ".zip", Side = "Universal", Status = "Valid"
    };

    private static ModUpdateCheckResult Result(ModEntry mod, string latest) => new()
    {
        ModId = mod.ModId, CurrentVersion = mod.Version, LatestVersion = latest, IsUpdateAvailable = latest != mod.Version,
        Releases = [new ModRelease("release.zip", latest, "https://example.test/release.zip", "2026-12-05")
            { Changelog = "Changes in " + latest, GameVersions = ["1.22.7"] }]
    };

    private sealed record Request(ModEntry Mod)
    {
        public TaskCompletionSource<ModUpdateCheckResult> Reply { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Succeed(string? latest = null) => Reply.SetResult(Result(Mod, latest ?? Mod.Version));
    }

    private sealed class ControlledUpdates : IModUpdateService
    {
        public int Calls;
        public Channel<Request> Requests { get; } = Channel.CreateUnbounded<Request>();
        public Task<Request> Next() => Requests.Reader.ReadAsync().AsTask().WaitAsync(Timeout);
        public Task<ModUpdateCheckResult> CheckAsync(ModEntry mod, CancellationToken cancellationToken = default)
        {
            var request = new Request(mod);
            Interlocked.Increment(ref Calls);
            Requests.Writer.TryWrite(request);
            return request.Reply.Task.WaitAsync(cancellationToken);
        }
    }
}
