using System.Text.Json;
using System.Text.RegularExpressions;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Logging;
using LauncherGo.Services.Paths;
using Microsoft.Extensions.Logging;
using State = LauncherGo.Services.Players.PlayerReviewState;

namespace LauncherGo.Services.Players;

internal sealed class PlayerReviewService : IPlayerReviewService, IDisposable
{
    private readonly IServerProcessService _servers;
    private readonly ILogger<PlayerReviewService> _logger;
    private readonly string? _workspace;
    private readonly object _stateGate = new(), _readGate = new();
    private readonly Dictionary<string, ReviewLogFile> _activityFiles = new(NativePlayerFiles.Paths);
    private readonly Dictionary<string, ScopedFile> _scopedFiles = new(NativePlayerFiles.Paths);
    private sealed record ScopedFile(string Scope, ReviewLogFile Log);
    private readonly Dictionary<(string Profile, string Name), string> _liveUids = [];
    private readonly Dictionary<(string Profile, string Client), string> _liveConnections = [];
    private readonly Dictionary<(string Profile, string Uid), DateTime> _lastKick = [];
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _monitor;
    private string? _loadedState;
    private State _state = new();

    public PlayerReviewService(IServerProcessService servers, ILogger<PlayerReviewService> logger)
        : this(servers, logger, null) { }

    internal PlayerReviewService(IServerProcessService servers, ILogger<PlayerReviewService> logger, string? workspace)
    {
        _servers = servers;
        _logger = logger;
        _workspace = workspace;
        servers.ProfileOutputReceived += OnOutput;
        servers.StatusChanged += OnServerStatusChanged;
        _monitor = MonitorAsync(_stop.Token);
    }

    private State StateForWorkspace()
    {
        var path = Path.Combine(_workspace ?? WorkspacePathHelper.WorkspaceRoot, State.FileName);
        if (_loadedState == path) return _state;
        _state = File.Exists(path) ? JsonSerializer.Deserialize<State>(File.ReadAllText(path)) ?? new() : new();
        _loadedState = path;
        _liveUids.Clear();
        _liveConnections.Clear();
        _lastKick.Clear();
        return _state;
    }

    private void SaveState(State next)
    {
        NativePlayerFiles.AtomicWrite(_loadedState!, JsonSerializer.Serialize(next));
        _state = next;
    }

    private State CopyState()
    {
        var state = StateForWorkspace();
        return new() { Bans = new(state.Bans), Cleared = new(state.Cleared) };
    }

    private static string Key(string? uid, string profileId, string name) =>
        uid != null ? "uid/" + uid : "name/" + profileId + "/" + name.ToUpperInvariant();

    private sealed class PlayerStats(string? uid, string name)
    {
        public string Name = name;
        public DateTime? First, Last;
        public int Attempts, Joins;
        public TimeSpan Time;
        public readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, InstanceProfile> Profiles = [];

        public void See(InstanceProfile profile, string alias, DateTime? first, DateTime? last)
        {
            Profiles[profile.Id] = profile;
            if (alias != uid || Names.Count == 0) Names.Add(alias);
            if (alias != uid && (Name == uid || Last == null || last >= Last)) Name = alias;
            if (First == null || first < First) First = first;
            if (Last == null || last > Last) Last = last;
        }

        public ReviewedPlayer Result(State state) => new(uid, Name, First, Last, Time, Attempts, Joins,
            uid != null && state.Bans.ContainsKey(uid), Profiles.Values.ToArray(), Names.ToArray());
    }

    private static IEnumerable<string> LogDirectories(InstanceProfile profile)
    {
        var root = WorkspacePathHelper.GetProfileLogsPath(profile.DirectoryPath);
        if (!Directory.Exists(root)) yield break;
        var archive = Path.Combine(root, "Archive");
        if (Directory.Exists(archive))
            foreach (var dir in Directory.EnumerateDirectories(archive)) yield return dir;
        yield return root;
    }

    private PlayerTimeline Timeline(InstanceProfile profile, string directory, NativePlayer[] native,
        CancellationToken token, HashSet<string>? seen = null)
    {
        var events = new List<PlayerActivity>();
        foreach (var file in Directory.EnumerateFiles(directory, "server-*.log"))
        {
            // These are the game's identification and connection event sinks.
            if (Path.GetFileName(file).ToLowerInvariant() is not ("server-main.log" or "server-audit.log" or "server-debug.log")) continue;
            seen?.Add(file);
            if (!_activityFiles.TryGetValue(file, out var cached)) _activityFiles[file] = cached = new();
            cached.Read(new(file, profile.Name, profile.Id), e => e.Timestamp is { } t && PlayerActivity.Parse(e.RawMessage, t) != null, token);
            events.AddRange(cached.Entries.Select(e => PlayerActivity.Parse(e.RawMessage, e.Timestamp!.Value)!));
        }
        return new(native, events);
    }

    public IReadOnlyList<ReviewedPlayer> Read(IReadOnlyList<InstanceProfile> profiles, CancellationToken token)
    {
        lock (_readGate)
        {
            State state;
            lock (_stateGate) state = StateForWorkspace();
            var result = new Dictionary<string, PlayerStats>();
            var files = new HashSet<string>(NativePlayerFiles.Paths);
            foreach (var profile in profiles)
            {
                token.ThrowIfCancellationRequested();
                var native = NativePlayerFiles.Profiles(profile).SelectMany(NativePlayerFiles.ReadPlayers).ToArray();
                PlayerStats Stats(string? uid, string name)
                {
                    var key = Key(uid, profile.Id, name);
                    if (!result.TryGetValue(key, out var stats)) result[key] = stats = new(uid, name);
                    return stats;
                }
                foreach (var p in native) Stats(p.Uid, p.Name).See(profile, p.Name, p.First, p.Last);
                foreach (var save in NativePlayerFiles.Saves(profile))
                    foreach (var uid in NativePlayerFiles.ReadSaveUids(save)) Stats(uid, uid).See(profile, uid, null, null);

                var counted = new HashSet<PlayerActivity>();
                foreach (var dir in LogDirectories(profile))
                {
                    var pending = new HashSet<string>();
                    var joined = new Dictionary<string, DateTime>();
                    foreach (var e in Timeline(profile, dir, native, token, files).Events)
                    {
                        if (e.Name.Length == 0) continue;
                        var key = Key(e.Uid, profile.Id, e.Name);
                        if (e.At <= state.Cleared.GetValueOrDefault(key) ||
                            !e.Identified && e.At <= state.Cleared.GetValueOrDefault(Key(null, profile.Id, e.Name)) || !counted.Add(e)) continue;
                        var stats = Stats(e.Uid, e.Name);
                        stats.See(profile, e.Name, e.At, e.At);
                        switch (e.Kind)
                        {
                            case JoinEvent.Identify:
                                stats.Attempts++;
                                pending.Add(key);
                                joined.Remove(key);
                                break;
                            case JoinEvent.Join:
                                if (joined.ContainsKey(key)) break;
                                if (!pending.Remove(key)) stats.Attempts++;
                                stats.Joins++;
                                joined[key] = e.At;
                                break;
                            case JoinEvent.Fail:
                                if (!pending.Remove(key)) stats.Attempts++;
                                break;
                            case JoinEvent.Leave:
                                pending.Remove(key);
                                if (joined.Remove(key, out var start)) stats.Time += e.At - start;
                                break;
                        }
                    }
                    if (dir == WorkspacePathHelper.GetProfileLogsPath(profile.DirectoryPath))
                    {
                        var online = _servers.GetOnlinePlayerNames(profile.Id);
                        foreach (var (key, start) in joined)
                            if (online.Contains(result[key].Name, StringComparer.OrdinalIgnoreCase) && DateTime.Now > start)
                                result[key].Time += DateTime.Now - start;
                    }
                }
            }
            foreach (var stale in _activityFiles.Keys.Except(files, NativePlayerFiles.Paths).ToArray()) _activityFiles.Remove(stale);
            foreach (var (uid, names) in state.Bans)
            {
                var key = Key(uid, "", "");
                if (!result.ContainsKey(key)) result[key] = new(uid, names.FirstOrDefault() ?? uid);
            }
            return result.Values.Select(p => p.Result(state)).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }

    public IReadOnlyList<LogEntry> ReadLogs(ReviewedPlayer player, CancellationToken token)
    {
        lock (_readGate)
        {
            var entries = new List<LogEntry>();
            var seenFiles = new HashSet<string>(NativePlayerFiles.Paths);
            void Accumulate(LogFileSource source, string scope, Func<LogEntry, bool> include)
            {
                token.ThrowIfCancellationRequested();
                if (!seenFiles.Add(source.Path)) return;
                if (!_scopedFiles.TryGetValue(source.Path, out var cached) || cached.Scope != scope)
                    _scopedFiles[source.Path] = cached = new(scope, new ReviewLogFile());
                cached.Log.Read(source, include, token);
                entries.AddRange(cached.Log.Entries);
            }
            foreach (var profile in player.Instances)
            {
                State state;
                lock (_stateGate) state = StateForWorkspace();
                DateTime NameCutoff(string name) => state.Cleared.GetValueOrDefault(Key(null, profile.Id, name));
                var cutoff = state.Cleared.GetValueOrDefault(Key(player.Uid, profile.Id, player.Name));
                var native = NativePlayerFiles.Profiles(profile).SelectMany(NativePlayerFiles.ReadPlayers).ToArray();
                foreach (var dir in LogDirectories(profile))
                {
                    var timeline = Timeline(profile, dir, native, token);
                    var include = timeline.Context(player.Uid, player.Names.DefaultIfEmpty(player.Name).ToArray(), cutoff, NameCutoff);
                    // A change to the identity timeline can resolve previously ambiguous entries.
                    var scope = JsonSerializer.Serialize(new { player.Uid, player.Names, player.Name, profile.Id, cutoff, NameCutoffs = player.Names.Select(NameCutoff),
                        Owners = native.Select(n => new { n.Uid, n.Name }),
                        Timeline = _activityFiles.Where(f => Path.GetDirectoryName(f.Key) == dir)
                            .Select(f => new { f.Key, f.Value.Revision }) });
                    foreach (var file in Directory.EnumerateFiles(dir, "server-*.log"))
                        Accumulate(new(file, profile.Name, profile.Id), scope, include);
                }
            }
            var launcherLogs = _workspace == null ? LauncherPathHelper.LogDirectory : Path.Combine(_workspace, "logs");
            if (player.Uid is { Length: > 0 } uid && Directory.Exists(launcherLogs))
            {
                DateTime cutoff;
                lock (_stateGate) cutoff = StateForWorkspace().Cleared.GetValueOrDefault(Key(uid, "", ""));
                var identity = new Regex("""\b(?i:PlayerUID|UID|Object)\s*[:=]\s*["']?""" + Regex.Escape(uid) + @"(?![\w-])",
                    RegexOptions.CultureInvariant);
                foreach (var file in Directory.EnumerateFiles(launcherLogs, "LauncherGo-*.log"))
                    Accumulate(new(file), uid + "/" + cutoff.Ticks, e => e.Timestamp > cutoff && identity.IsMatch(e.Message));
            }
            foreach (var stale in _scopedFiles.Keys.Except(seenFiles, NativePlayerFiles.Paths).ToArray()) _scopedFiles.Remove(stale);
            return entries.OrderBy(e => e.Timestamp).ThenBy(e => e.Offset).ToArray();
        }
    }

    public async Task SetBannedAsync(ReviewedPlayer player, bool banned)
    {
        if (player.Uid is not { } uid || !Regex.IsMatch(uid, @"\A[A-Za-z0-9_-]+\z"))
            throw new InvalidOperationException(ServiceMessages.Get("PlayerReviewAVerifiablePlayerUIDIsRequired"));
        lock (_stateGate)
        {
            var state = CopyState();
            if (banned) state.Bans[uid] = player.Names.Append(player.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            else state.Bans.Remove(uid);
            SaveState(state);
            foreach (var key in _lastKick.Keys.Where(k => k.Uid == uid).ToArray()) _lastKick.Remove(key);
        }
        if (banned)
            foreach (var status in _servers.GetCurrentStatuses().Where(s => s.IsRunning && s.ProfileId != null))
                await KickAsync(status.ProfileId!, uid).ConfigureAwait(false);
    }

    private void OnOutput(object? sender, ServerOutputLine line)
    {
        var e = PlayerActivity.Parse(line.Line, line.TimestampUtc.LocalDateTime);
        if (e == null) return;
        string? target;
        lock (_stateGate)
        {
            var bans = StateForWorkspace().Bans;
            var profile = line.ProfileId.ToUpperInvariant();
            var name = e.Name.ToUpperInvariant();
            var key = (profile, name);
            if (e.Client is { } client)
            {
                if (_liveConnections.Remove((profile, client), out var previousName))
                    _liveUids.Remove((profile, previousName));
                if (e.Kind == JoinEvent.Identify)
                {
                    ForgetPlayer(key);
                    _liveConnections[(profile, client)] = name;
                    _liveUids[key] = e.Uid!;
                }
            }
            else if (e.Kind is JoinEvent.Leave or JoinEvent.Fail)
                ForgetPlayer(key);
            if (e.Kind != JoinEvent.Join) return;
            target = _liveUids.GetValueOrDefault(key);
            if (target == null || !bans.ContainsKey(target)) return;
            _lastKick.Remove((line.ProfileId, target));
        }
        _ = KickAsync(line.ProfileId, target);
    }

    private void ForgetPlayer((string Profile, string Name) key)
    {
        if (!_liveUids.Remove(key)) return;
        foreach (var entry in _liveConnections.Where(pair => pair.Key.Profile == key.Profile && pair.Value == key.Name).ToArray())
            _liveConnections.Remove(entry.Key);
    }

    private void OnServerStatusChanged(object? sender, ServerRuntimeStatus status)
    {
        if (status.IsRunning || status.ProfileId is not { } id) return;
        lock (_stateGate)
        {
            var profile = id.ToUpperInvariant();
            foreach (var key in _liveUids.Keys.Where(key => key.Profile == profile).ToArray())
                ForgetPlayer(key);
            foreach (var key in _lastKick.Keys.Where(key => key.Profile.Equals(id, StringComparison.OrdinalIgnoreCase)).ToArray())
                _lastKick.Remove(key);
        }
    }

    private async Task KickAsync(string profileId, string uid)
    {
        lock (_stateGate)
        {
            if (!StateForWorkspace().Bans.ContainsKey(uid)) return;
            var key = (profileId, uid);
            if (DateTime.UtcNow - _lastKick.GetValueOrDefault(key) < TimeSpan.FromSeconds(4)) return;
            _lastKick[key] = DateTime.UtcNow;
        }
        try { await _servers.SendCommandAsync(profileId, "/kick " + uid, _stop.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
        catch (Exception ex) { _logger.LogWarning(ex, "Kick failed for {ProfileId}", profileId); }
    }

    private async Task MonitorAsync(CancellationToken token)
    {
        // Detached servers can report a roster without forwarding their stdout.
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                try
                {
                    State state;
                    lock (_stateGate) state = StateForWorkspace();
                    if (state.Bans.Count == 0) continue;
                    foreach (var online in _servers.GetOnlinePlayers())
                    {
                        if (state.Bans.ContainsKey(online.PlayerUid))
                            await KickAsync(online.ProfileId, online.PlayerUid).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "Player review monitor failed"); }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    public async Task DeleteAsync(ReviewedPlayer player, IReadOnlyList<InstanceProfile> profiles)
    {
        using var lease = await InstanceStartLock.AcquireAsync(profiles.Select(p => p.Id)).ConfigureAwait(false);
        var statuses = await _servers.RefreshStatusesAsync().ConfigureAwait(false);
        await Task.Run(() =>
        {
            lock (_readGate)
            {
                if (player.Uid is { } uid)
                {
                    var json = new HashSet<string>(NativePlayerFiles.Paths);
                    var saves = new HashSet<string>(NativePlayerFiles.Paths);
                    foreach (var p in profiles)
                    {
                        var records = NativePlayerFiles.Profiles(p).Where(f => NativePlayerFiles.ReadPlayers(f).Any(r => r.Uid == uid)).ToArray();
                        var worlds = NativePlayerFiles.Saves(p).Where(f => NativePlayerFiles.ReadSaveUids(f).Contains(uid, StringComparer.Ordinal)).ToArray();
                        if ((records.Length != 0 || worlds.Length != 0 || player.Instances.Any(i => i.Id == p.Id)) &&
                            statuses.Any(s => s.ProfileId == p.Id && s.IsRunning))
                            throw new InvalidOperationException(ServiceMessages.Format("PlayerReviewStopInstanceBeforeModifyingItsPlayerData", p.Name));
                        json.UnionWith(records);
                        saves.UnionWith(worlds);
                    }
                    // Each file change is atomic and repeatable. Advance review history only after all files succeed.
                    foreach (var file in saves)
                    {
                        using var connection = NativePlayerFiles.OpenSave(file, write: true);
                        using var cmd = connection.CreateCommand();
                        cmd.CommandText = "DELETE FROM playerdata WHERE playeruid COLLATE BINARY = $uid";
                        cmd.Parameters.AddWithValue("$uid", uid);
                        cmd.ExecuteNonQuery();
                    }
                    foreach (var file in json) NativePlayerFiles.DeleteFromProfile(file, uid);
                }
                lock (_stateGate)
                {
                    var state = CopyState();
                    var now = DateTime.Now;
                    if (player.Uid is { } id)
                    {
                        state.Bans.Remove(id);
                        state.Cleared[Key(id, "", "")] = now;
                    }
                    foreach (var p in player.Instances)
                        foreach (var name in player.Names)
                            state.Cleared[Key(null, p.Id, name)] = now;
                    SaveState(state);
                    _scopedFiles.Clear();
                }
            }
        }).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _servers.ProfileOutputReceived -= OnOutput;
        _servers.StatusChanged -= OnServerStatusChanged;
        _stop.Cancel();
        _monitor.GetAwaiter().GetResult();
        _stop.Dispose();
    }
}
