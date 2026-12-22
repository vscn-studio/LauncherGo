using System.Reflection;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Logging;
using LauncherGo.Services.Players;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ServerAdministrationTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("launchergo-administration-");
    private readonly IServerProcessService _servers = DispatchProxy.Create<IServerProcessService, ServerProxy>();
    private PlayerReviewService Review() => new(_servers, NullLogger<PlayerReviewService>.Instance, _root.FullName);
    public void Dispose() => _root.Delete(true);

    private InstanceProfile Profile(string id)
    {
        var root = Directory.CreateDirectory(Path.Combine(_root.FullName, id)).FullName;
        var p = new InstanceProfile { Id = id, Name = id, DirectoryPath = root,
            SaveDirectory = Directory.CreateDirectory(Path.Combine(root, "Saves")).FullName };
        Directory.CreateDirectory(Path.Combine(root, "Logs"));
        Directory.CreateDirectory(Path.Combine(root, "Playerdata"));
        File.WriteAllText(Path.Combine(root, "serverconfig.json"), "{}");
        return p;
    }

    private static void CreateWorld(string path)
    {
        using var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE playerdata(playerid INTEGER PRIMARY KEY, playeruid TEXT, data BLOB);
            INSERT INTO playerdata VALUES (1,'uid-a',X'0314'),(2,'uid-b',X'BEEF');
            CREATE TABLE chunks(id INTEGER PRIMARY KEY, data BLOB);
            INSERT INTO chunks VALUES (42,X'1234');
            """;
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void NumericPlayerNamesAreDistinctFromClientNumbersAndCounts()
    {
        var profile = Profile("numbers");
        File.WriteAllText(Path.Combine(profile.DirectoryPath, "Logs", "server-main.log"), """
            1.1.2025 09:00:00 [Server Notification] Client 7 uid uid-number attempting identification. Name: 1
            1.1.2025 09:00:01 [Server Notification] Client 1 uid uid-other attempting identification. Name: Other
            1.1.2025 09:00:02 [Server Audit] 1 joined.
            1.1.2025 09:00:03 [Server Audit] Other joined.
            1.1.2025 09:00:04 [Server Event] Client 1 disconnected.
            1.1.2025 09:00:05 [Server Event] Loaded 1 chunk
            1.1.2025 09:00:06 [Server Audit] Client 1 disconnected.
            """);
        using var review = Review();
        var players = review.Read([profile], default);
        var numeric = Assert.Single(players, p => p.Uid == "uid-number");
        var other = Assert.Single(players, p => p.Uid == "uid-other");
        Assert.Equal(TimeSpan.FromSeconds(4), numeric.GameTime);
        Assert.Equal(TimeSpan.FromSeconds(1), other.GameTime);
        var logs = review.ReadLogs(numeric, default);
        Assert.Contains(logs, e => e.RawMessage.Contains("[Server Audit] Client 1 disconnected."));
        Assert.DoesNotContain(logs, e => e.RawMessage.Contains("[Server Event] Client 1 disconnected.") || e.RawMessage.Contains("Loaded 1 chunk"));
    }

    [Fact]
    public async Task DeleteAcrossProfilesIsUidScopedAndArchivedHistoryStaysClearedAfterRestart()
    {
        var p = Profile("first");
        var q = Profile("second");
        var native = Path.Combine(p.DirectoryPath, "Playerdata", "playerdata.json");
        File.WriteAllText(native, """[{"PlayerUID":"uid-a","LastKnownPlayername":"Alex"},{"PlayerUID":"uid-b","LastKnownPlayername":"Alex","CustomPlayerData":{"keep":"value"}}]""");
        var whitelist = Path.Combine(q.DirectoryPath, "Playerdata", "playerswhitelisted.json");
        File.WriteAllText(whitelist, """[{"PlayerUID":"uid-a","PlayerName":"Alex"}]""");
        var local = Path.Combine(p.SaveDirectory, "world.vcdbs");
        var external = Path.Combine(_root.FullName, "external.vcdbs");
        CreateWorld(local);
        CreateWorld(external);
        File.WriteAllText(Path.Combine(p.DirectoryPath, "serverconfig.json"), JsonSerializer.Serialize(new { WorldConfig = new { SaveFileLocation = external } }));
        q.ActiveSaveFile = external;
        var backup = Path.Combine(Directory.CreateDirectory(Path.Combine(p.DirectoryPath, "Backups")).FullName, "world.vcdbs");
        File.Copy(local, backup);
        var beforeBackup = File.ReadAllBytes(backup);
        var archive = Directory.CreateDirectory(Path.Combine(p.DirectoryPath, "Logs", "Archive", "old")).FullName;
        var main = Path.Combine(archive, "server-main.log");
        var audit = Path.Combine(archive, "server-audit.log");
        File.WriteAllText(main, """
            1.1.2025 12:00:00 [Notification] Client 3 uid uid-a attempting identification. Name: Alex
            1.1.2025 12:02:00 [Debug] Client 3 loading chunks for first
            1.1.2025 12:10:00 [Notification] Client 3 uid uid-b attempting identification. Name: Alex
            1.1.2025 12:11:00 [Debug] Client 3 loading chunks for second
            """);
        File.WriteAllText(audit, """
            1.1.2025 12:01:00 [Audit] Alex joined.
            1.1.2025 12:06:00 [Audit] Client Alex disconnected.
            1.1.2025 12:12:00 [Audit] Alex joined.
            1.1.2025 12:15:00 [Audit] Client Alex disconnected.
            """);
        var beforeMain = File.ReadAllBytes(main);
        var beforeAudit = File.ReadAllBytes(audit);
        var launcher = Path.Combine(Directory.CreateDirectory(Path.Combine(_root.FullName, "logs")).FullName, "LauncherGo-test.log");
        File.WriteAllText(launcher, """
            [2025-01-01 12:00:02.000 INF] [main-1] [Server] Accepted PlayerUID=uid-a
            [2025-01-01 12:10:02.000 INF] [main-1] [Server] Accepted PlayerUID=uid-b
            """);
        var beforeLauncher = File.ReadAllBytes(launcher);
        using (var service = Review())
        {
            var review = service.Read([p,q], default);
            Assert.Equal(2, review.Count);
            var target = Assert.Single(review, r => r.Uid == "uid-a");
            Assert.Equal(TimeSpan.FromMinutes(5), target.GameTime);
            Assert.Equal((1,1), (target.Attempts, target.Joins));
            Assert.Equal(2, target.Instances.Count);
            var logs = service.ReadLogs(target, default);
            Assert.Equal(5, logs.Count);
            Assert.Contains(logs, e => e.Source == "LauncherGo" && e.Message.EndsWith("uid-a"));
            Assert.Contains(logs, e => e.Message.EndsWith("for first"));
            Assert.DoesNotContain(logs, e => e.Message.Contains("second") || e.Message.Contains("uid-b"));
            var process = (ServerProxy)_servers;
            process.Statuses = [new() { ProfileId = q.Id, IsRunning = true }];
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAsync(target, [p,q]));
            Assert.Equal(2, NativePlayerFiles.ReadSaveUids(local).Count());
            process.Statuses = [];
            await service.DeleteAsync(target, [p,q]);
        }
        Assert.Equal(beforeBackup, File.ReadAllBytes(backup));
        Assert.Equal(beforeMain, File.ReadAllBytes(main));
        Assert.Equal(beforeAudit, File.ReadAllBytes(audit));
        Assert.Equal(beforeLauncher, File.ReadAllBytes(launcher));
        Assert.Contains("CustomPlayerData", File.ReadAllText(native));
        Assert.Empty(NativePlayerFiles.ReadPlayers(whitelist));
        foreach (var path in new[] { local, external })
        {
            using var db = NativePlayerFiles.OpenSave(path);
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT playeruid || hex(data) FROM playerdata";
            Assert.Equal("uid-bBEEF", cmd.ExecuteScalar());
            Assert.Equal(["uid-b"], NativePlayerFiles.ReadSaveUids(path));
            cmd.CommandText = "SELECT hex(data) FROM chunks WHERE id=42";
            Assert.Equal("1234", cmd.ExecuteScalar());
        }
        using var reopened = Review();
        Assert.Equal("uid-b", Assert.Single(reopened.Read([p,q], default)).Uid);
        var future = DateTime.Now.AddMinutes(1).ToString("dd.MM.yyyy HH:mm:ss");
        File.WriteAllText(Path.Combine(p.DirectoryPath,"Logs","server-main.log"), $"{future} [Notification] Client 9 uid uid-a attempting identification. Name: NewName\n{future} [Audit] NewName joined.\n");
        var returned = Assert.Single(reopened.Read([p,q], default), r => r.Uid == "uid-a");
        Assert.Equal("NewName", returned.Name);
        Assert.Equal((1,1), (returned.Attempts, returned.Joins));
        Assert.Equal(2, reopened.ReadLogs(returned, default).Count);
    }

    [Fact]
    public async Task ReviewCountsFailuresOnceAndBlocksOnlyVerifiedUid()
    {
        var p = Profile("online");
        var log = """
            1.1.2025 09:00:01 [Notification] Client 7 uid uid-a attempting identification. Name: Alex
            1.1.2025 09:00:02 [Event] Alex fails to join (reason).
            1.1.2025 09:01:01 [Event] Alex fails to join (invalid password).
            1.1.2025 09:03:00 [Audit] Alex joined.
            1.1.2025 09:04:00 [Audit] Client Alex disconnected.
            """;
        File.WriteAllText(Path.Combine(p.DirectoryPath,"Logs","server-main.log"), log);
        File.WriteAllText(Path.Combine(p.DirectoryPath,"Logs","server-audit.log"), log);
        using var service = Review();
        var player = Assert.Single(service.Read([p], default));
        Assert.Equal((3,1), (player.Attempts, player.Joins));
        var proxy = (ServerProxy)_servers;
        proxy.Statuses = [new() { ProfileId = p.Id, IsRunning = true }];
        await service.SetBannedAsync(player, true);
        Assert.Equal([(p.Id,"/kick uid-a")], proxy.Commands);
        proxy.Emit(p.Id, "[Notification] Client 1 uid uid-b attempting identification. Name: Alex");
        proxy.Emit(p.Id, "[Audit] Alex joined.");
        Assert.Single(proxy.Commands);
        proxy.Emit(p.Id, "[Notification] Client 2 uid uid-a attempting identification. Name: Renamed");
        proxy.Emit(p.Id, "[Audit] Renamed joined.");
        Assert.Equal(2, proxy.Commands.Count);
        using var second = Review();
        Assert.True(Assert.Single(second.Read([p], default)).Banned);
        await service.SetBannedAsync(player, false);
        proxy.Emit(p.Id, "[Audit] Renamed joined.");
        Assert.Equal(2, proxy.Commands.Count);
    }

    [Fact]
    public async Task ClearingUnidentifiedHistorySurvivesALaterIdentification()
    {
        var p = Profile("later");
        var path = Path.Combine(p.DirectoryPath, "Logs", "server-main.log");
        File.WriteAllText(path, "1.1.2025 09:00:00 [Event] Alex fails to join (invalid password).\n");
        using var service = Review();
        var unknown = Assert.Single(service.Read([p], default));
        Assert.Null(unknown.Uid);
        await service.DeleteAsync(unknown, [p]);
        var next = DateTime.Now.AddMinutes(1).ToString("dd.MM.yyyy HH:mm:ss");
        File.AppendAllText(path, $"{next} [Notification] Client 4 uid later-a attempting identification. Name: Alex\n{next} [Audit] Alex joined.\n");
        var player = Assert.Single(service.Read([p], default));
        Assert.Equal("later-a", player.Uid);
        Assert.Equal((1,1), (player.Attempts, player.Joins));
        Assert.DoesNotContain(service.ReadLogs(player, default), e => e.Message.Contains("fails"));
    }

    [Fact]
    public async Task SchedulerSendsOnlyEnabledInstanceCommandsAndRecordsTheirActualTime()
    {
        var first = Profile("active");
        var second = Profile("disabled");
        var profiles = DispatchProxy.Create<IInstanceProfileService, ScheduleProxy>();
        ((ScheduleProxy)profiles).Profiles = [first, second];
        var settings = DispatchProxy.Create<IAutomationSettingsService, ScheduleProxy>();
        ((ScheduleProxy)settings).Profiles = [first, second];
        var process = (ServerProxy)_servers;
        process.Statuses = [new() { ProfileId = first.Id, IsRunning = true }, new() { ProfileId = second.Id, IsRunning = true }];
        var history = new AutomationHistory(settings);
        using var tail = new LogTailService();
        using var scheduler = new AutomationService(settings, profiles, new InstanceSaveService(profiles), tail, _servers, history);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (history.LastExecution(first) == null) await Task.Delay(20, timeout.Token);
        Assert.Equal([(first.Id, "/time")], process.Commands);
        Assert.Empty(history.Read(second));
        var executed = Assert.Single(history.Read(first));
        Assert.Equal(first.Id, executed.InstanceId);
        File.SetLastWriteTime(executed.FilePath, DateTime.Today.AddDays(-1));
        Assert.Equal(executed.Timestamp, new AutomationHistory(settings).LastExecution(first));
    }

    private sealed class ScheduleClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 21, 23, 55, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => _now;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _now.Ticks;
        public void Advance(int minutes) => _now = _now.AddMinutes(minutes);
    }

    private AutomationService PowerScheduler(ScheduleClock clock, LogTailService tail, params AutomationSettings[] rules)
    {
        var profiles = DispatchProxy.Create<IInstanceProfileService, ScheduleProxy>();
        ((ScheduleProxy)profiles).Profiles = rules.Select(r => Profile(r.TargetProfileId)).ToArray();
        var settings = DispatchProxy.Create<IAutomationSettingsService, ScheduleProxy>();
        ((ScheduleProxy)settings).Settings = rules;
        return new AutomationService(settings, profiles, new InstanceSaveService(profiles), tail, _servers, null, clock);
    }

    private static AutomationSettings IdleRule(string id) => new()
    {
        TargetProfileId = id, IdleShutdownEnabled = true, IdleShutdownMinutes = 3,
        BackupBeforeShutdown = false, ExportBeforeShutdown = false
    };

    private static ServerRuntimeStatus Running(string id, int players = 0, bool ready = true, int pid = 1) =>
        new() { ProfileId = id, IsRunning = true, IsReady = ready, OnlinePlayers = players, ProcessId = pid };

    [Fact]
    public async Task IdleShutdownTracksBriefVisitsPerInstanceEvenWithoutTimeWindows()
    {
        var clock = new ScheduleClock();
        using var tail = new LogTailService();
        using var scheduler = PowerScheduler(clock, tail, IdleRule("first"), IdleRule("second"));
        var servers = (ServerProxy)_servers;
        servers.Statuses = [Running("first"), Running("second")];
        await scheduler.ReloadAsync();
        await scheduler.TickAsync(default);
        clock.Advance(2);
        await scheduler.TickAsync(default);
        Assert.Empty(servers.Stops);
        servers.Publish(Running("first", 1));
        servers.Publish(Running("first"));
        await scheduler.ReloadAsync();
        clock.Advance(1);
        await scheduler.TickAsync(default);
        Assert.Equal(["second"], servers.Stops);
        clock.Advance(2);
        await scheduler.TickAsync(default);
        Assert.Equal(["second", "first"], servers.Stops);
        Assert.Contains(scheduler.GetRuntimeLogs(), line => line.Contains("连续 3 分钟无人在线"));
    }

    [Fact]
    public async Task IdleShutdownWaitsForReadinessAndResetsAfterRestartOrDisable()
    {
        var clock = new ScheduleClock();
        var rule = IdleRule("a");
        using var tail = new LogTailService();
        using var scheduler = PowerScheduler(clock, tail, rule);
        var servers = (ServerProxy)_servers;
        servers.Statuses = [Running("a", ready: false)];
        await scheduler.ReloadAsync();
        await scheduler.TickAsync(default);
        clock.Advance(4);
        servers.Statuses = [Running("a")];
        await scheduler.TickAsync(default);
        clock.Advance(3);
        servers.Statuses = [Running("a", pid: 2)];
        await scheduler.TickAsync(default);
        rule.IdleShutdownEnabled = false;
        await scheduler.ReloadAsync();
        clock.Advance(4);
        rule.IdleShutdownEnabled = true;
        await scheduler.ReloadAsync();
        await scheduler.TickAsync(default);
        Assert.Empty(servers.Stops);
        clock.Advance(3);
        await scheduler.TickAsync(default);
        Assert.Equal(["a"], servers.Stops);
    }

    [Fact]
    public async Task IdleShutdownRechecksPlayersBeforeStopping()
    {
        var clock = new ScheduleClock();
        using var tail = new LogTailService();
        using var scheduler = PowerScheduler(clock, tail, IdleRule("a"));
        var servers = (ServerProxy)_servers;
        servers.Statuses = [Running("a")];
        await scheduler.ReloadAsync();
        await scheduler.TickAsync(default);
        clock.Advance(3);
        servers.RefreshedStatus = Running("a", 1);
        await scheduler.TickAsync(default);
        Assert.Empty(servers.Stops);
        Assert.Contains(scheduler.GetRuntimeLogs(), line => line.Contains("已取消关服"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IdleShutdownSuppressesOnlyTheCurrentOvernightStartWindow(bool tickAtWindowEnd)
    {
        var clock = new ScheduleClock();
        var rule = IdleRule("a");
        rule.RestartSchedulerEnabled = true;
        rule.ActionWindows = [new() { StartTime = "23:00", EndTime = "06:00" }];
        using var tail = new LogTailService();
        using var scheduler = PowerScheduler(clock, tail, rule);
        var servers = (ServerProxy)_servers;
        servers.Statuses = [Running("a")];
        await scheduler.ReloadAsync();
        await scheduler.TickAsync(default);
        clock.Advance(3);
        await scheduler.TickAsync(default);
        Assert.Equal(["a"], servers.Stops);
        clock.Advance(3);
        await scheduler.TickAsync(default);
        Assert.Empty(servers.Starts);
        if (tickAtWindowEnd)
        {
            clock.Advance(6 * 60);
            await scheduler.TickAsync(default);
            Assert.DoesNotContain(scheduler.GetRuntimeLogs(), line => line.Contains("跳过关服"));
        }
        clock.Advance((tickAtWindowEnd ? 17 : 23) * 60);
        await scheduler.TickAsync(default);
        Assert.Equal(["a"], servers.Starts);
    }

    public class ScheduleProxy : DispatchProxy
    {
        public InstanceProfile[] Profiles = [];
        public AutomationSettings[]? Settings;
        protected override object? Invoke(MethodInfo? m, object?[]? args) => m!.Name switch
        {
            "GetProfiles" => Profiles,
            "GetProfileById" => Profiles.FirstOrDefault(p => p.Id == (string)args![0]!),
            "GetSettingsPath" => Path.Combine(((InstanceProfile)args![0]!).DirectoryPath, "tasks.json"),
            "LoadAllAsync" => Task.FromResult<IReadOnlyList<AutomationSettings>>(Settings ?? Profiles.Select((p, index) => new AutomationSettings {
                TargetProfileId = p.Id, CommandEnabled = index == 0,
                ScheduledCommands = [new() { Command = "/time", Schedule = new() { Type = BackupScheduleType.EveryNMinutes,
                    Interval = 1, AnchorDate = DateTime.Today.ToString("yyyy-MM-dd"), Time = "00:00" } }]
            }).ToArray()),
            _ => throw new NotSupportedException(m.Name)
        };
    }

    [Fact]
    public async Task DetachedHostEnforcesUidFromCurrentInstanceLogs()
    {
        var p = Profile("relay");
        var statePath = Path.Combine(_root.FullName, PlayerReviewState.FileName);
        File.WriteAllText(statePath, JsonSerializer.Serialize(new PlayerReviewState { Bans = { ["blocked"] = ["OldName"] } }));
        var now = DateTime.Now;
        string Line(string msg, string level = "Audit") => $"{now:dd.MM.yyyy HH:mm:ss} [{level}] {msg}\n";
        File.WriteAllText(Path.Combine(p.DirectoryPath, "Logs","server-main.log"),
            Line("Client 1 uid other attempting identification. Name: OldName", "Notification") +
            Line("Client 2 uid blocked attempting identification. Name: NewName", "Notification"));
        File.WriteAllText(Path.Combine(p.DirectoryPath, "Logs","server-audit.log"), Line("OldName joined.") + Line("NewName joined."));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var kicks = new List<string>();
        await RelayPlayerAccess.WatchAsync(statePath, p.DirectoryPath, now, (uid, _) =>
        {
            kicks.Add(uid);
            stop.Cancel();
            return Task.CompletedTask;
        }, stop.Token);
        Assert.Equal(["blocked"], kicks);
    }

    public class ServerProxy : DispatchProxy
    {
        public IReadOnlyList<ServerRuntimeStatus> Statuses = [];
        public ServerRuntimeStatus? RefreshedStatus;
        public readonly List<string> Stops = [];
        public readonly List<string> Starts = [];
        public readonly List<(string, string)> Commands = [];
        private EventHandler<ServerOutputLine>? _output;
        private event EventHandler<ServerRuntimeStatus>? StatusChanged;
        public void Publish(ServerRuntimeStatus status) => StatusChanged?.Invoke(this, status);
        public void Emit(string id, string line) => _output?.Invoke(this, new() { ProfileId = id, Line = line });
        protected override object? Invoke(MethodInfo? m, object?[]? args)
        {
            switch (m!.Name)
            {
                case "add_ProfileOutputReceived": _output += (EventHandler<ServerOutputLine>)args![0]!; return null;
                case "remove_ProfileOutputReceived": _output -= (EventHandler<ServerOutputLine>)args![0]!; return null;
                case "GetOnlinePlayers": return Array.Empty<ServerOnlinePlayerInfo>();
                case "add_StatusChanged": StatusChanged += (EventHandler<ServerRuntimeStatus>)args![0]!; return null;
                case "remove_StatusChanged": StatusChanged -= (EventHandler<ServerRuntimeStatus>)args![0]!; return null;
                case "GetCachedStatuses": return Statuses;
                case "GetOnlinePlayerNames": return Array.Empty<string>();
                case "GetCurrentStatuses": return Statuses;
                case "RefreshStatusesAsync": return Task.FromResult(Statuses);
                case "RefreshStatusAsync": return Task.FromResult(RefreshedStatus ?? Statuses.Single(s => s.ProfileId == (string)args![0]!));
                case "StartAsync": Starts.Add(((InstanceProfile)args![0]!).Id); return Task.CompletedTask;
                case "StopAsync":
                    var id = (string)args![0]!;
                    Stops.Add(id);
                    Statuses = Statuses.Where(s => s.ProfileId != id).ToArray();
                    Publish(new() { ProfileId = id });
                    return Task.CompletedTask;
                case "GetCurrentStatus": return Statuses.FirstOrDefault(s => s.ProfileId == args![0]?.ToString()) ?? new ServerRuntimeStatus();
                case "SendCommandAsync": Commands.Add(((string)args![0]!, (string)args[1]!)); return Task.CompletedTask;
                default: throw new NotSupportedException(m.Name);
            }
        }
    }
}
