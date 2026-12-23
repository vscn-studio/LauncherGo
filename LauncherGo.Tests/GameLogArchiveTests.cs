using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class GameLogArchiveTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("launchergo-archive-");
    private readonly DateTime _now = new(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);

    public void Dispose() => _root.Delete(true);

    private string Write(string session, string name, int age)
    {
        var dir = Directory.CreateDirectory(Path.Combine(_root.FullName, "Logs", "Archive", session));
        var path = Path.Combine(dir.FullName, name);
        File.WriteAllText(path, $"1.12.2026 12:00:00 [Notification] {session}\n");
        File.SetLastWriteTimeUtc(path, _now.AddDays(-age));
        return path;
    }

    [Fact]
    public async Task RetentionIsPerInstanceAndSurvivesGameConfigRewrite()
    {
        var config = new InstanceServerConfigService();
        var path = Path.Combine(_root.FullName, "serverconfig.json");
        File.WriteAllText(path, "{}");
        var profile = new InstanceProfile { DirectoryPath = _root.FullName, ActiveSaveFile = Path.Combine(_root.FullName, "world.vcdbs") };
        var settings = await config.LoadServerSettingsAsync(profile);
        Assert.Equal(0, settings.LogArchiveRetentionDays);
        foreach (var days in new[] { 365, int.MaxValue, 0 })
        {
            settings.LogArchiveRetentionDays = days;
            await config.SaveSettingsAsync(profile, settings, await config.LoadWorldSettingsAsync(profile), []);
            File.WriteAllText(path, "{}");
            Assert.Equal(days, (await config.LoadServerSettingsAsync(profile)).LogArchiveRetentionDays);
            Assert.Equal(0, GameLogArchives.ReadDays(Path.Combine(_root.FullName, "other")));
        }
    }

    [Fact]
    public async Task OnlyExpiredGameSessionsAreRemoved()
    {
        var expired = Write("2026-12-01_00_00_00", "server-main.log", 7);
        var old = Write("2026-12-02_00_00_00", "server-main.log", 19);
        var recent = Write("2026-12-02_00_00_00", "server-main-2.log", 6);
        var custom = Write("manual", "server-audit.log", 30);
        var other = Write("2026-12-03_00_00_00", "notes.txt", 18);
        var live = Path.Combine(_root.FullName, "Logs", "server-main.log");
        File.WriteAllText(live, "active");
        File.SetLastWriteTimeUtc(live, _now.AddDays(-90));

        foreach (var days in new[] { 0, int.MaxValue, 7 })
        {
            await GameLogArchives.SaveDaysAsync(_root.FullName, days, default);
            GameLogArchives.Prune(_root.FullName, _now);
            Assert.Equal(days != 7, Directory.Exists(Path.GetDirectoryName(expired)));
            Assert.All(new[] { old, recent, custom, other, live }, path => Assert.True(File.Exists(path), path));
        }
    }

    [Fact]
    public void FinishPagingCurrentLogBeforeLoadingAnArchive()
    {
        var archived = Write("2026-12-10_00_00_00", "server-main.log", 12);
        var current = Path.Combine(_root.FullName, "Logs", "server-main.log");
        File.WriteAllLines(current, Enumerable.Repeat("1.12.2026 12:00:00 [Notification] message", 4000));
        using var tail = new LogTailService();
        var browser = new LogBrowserSession(tail);
        var profile = new InstanceProfile { DirectoryPath = _root.FullName };
        LogReadResult Read(bool earlier) => browser.ReadInstance(profile, earlier, default);
        Assert.True(Read(false).HasEarlier);
        var page = Read(true);
        Assert.Equal(4000, Assert.Single(page.Changes).Entries.Count);
        Assert.True(page.HasEarlier);
        Assert.Equal(archived, Assert.Single(Read(true).Changes).FilePath);
    }

    [Fact]
    public void EarlierLoadsArchivesOnDemandAndFollowReleasesThem()
    {
        Write("2026-12-01_00_00_00", "server-main.log", 20);
        Write("2026-12-10_00_00_00", "server-main-2.log", 12);
        using var tail = new LogTailService();
        var browser = new LogBrowserSession(tail);
        var profile = new InstanceProfile { DirectoryPath = _root.FullName };
        LogReadResult Read(bool earlier) => browser.ReadInstance(profile, earlier, default);
        var initial = Read(false);
        Assert.True(initial.HasEarlier);
        Assert.Empty(initial.Changes);
        var first = Read(true);
        Assert.Equal("2026-12-10_00_00_00", Assert.Single(Assert.Single(first.Changes).Entries).Message);
        Assert.True(first.HasEarlier);
        Assert.Empty(Read(false).Changes);
        var second = Read(true);
        Assert.Equal("2026-12-01_00_00_00", Assert.Single(Assert.Single(second.Changes).Entries).Message);
        Assert.False(second.HasEarlier);
        browser.FollowLatest();
        var resumed = Read(false);
        Assert.Equal(2, resumed.Changes.Count);
        Assert.All(resumed.Changes, change => Assert.Empty(change.Entries));
        Assert.True(resumed.HasEarlier);
    }
}
