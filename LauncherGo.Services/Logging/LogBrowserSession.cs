using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services.Logging;

internal sealed class LogBrowserSession(ILogTailService tail) : ILogBrowserSession
{
    private static readonly string[] ServerFiles = ["server-audit.log", "server-build.log", "server-chat.log",
        "server-debug.log", "server-main.log", "server-worldgen.log"];
    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private readonly Dictionary<string, LogFileCursor> _files = new(PathComparer);
    private readonly Dictionary<string, ArchiveHistory> _archives = new(PathComparer);

    private sealed class ArchiveHistory(string directory)
    {
        private DateTime? _updated;
        private List<DirectoryInfo> _remaining = [];
        private readonly Dictionary<string, string[]> _loaded = new(PathComparer);
        public bool HasEarlier => _remaining.Count > 0;
        public IEnumerable<string> Files => _loaded.Values.SelectMany(paths => paths);

        public void Refresh()
        {
            var updated = Directory.GetLastWriteTimeUtc(Path.Combine(directory, "Archive"));
            if (_updated == updated) return;
            var sessions = GameLogArchives.Sessions(directory).ToDictionary(d => d.FullName, PathComparer);
            foreach (var path in _loaded.Keys.Except(sessions.Keys, PathComparer).ToArray())
                _loaded.Remove(path);
            _remaining = sessions.Values.Where(d => !_loaded.ContainsKey(d.FullName))
                .OrderBy(d => d.Name, StringComparer.Ordinal).ToList();
            _updated = updated;
        }

        public void LoadNext(CancellationToken token)
        {
            while (HasEarlier)
            {
                token.ThrowIfCancellationRequested();
                var session = _remaining[^1];
                _remaining.RemoveAt(_remaining.Count - 1);
                var files = session.EnumerateFiles().Where(f => GameLogArchives.IsGameLog(f) && f.Length > 0)
                    .Select(f => f.FullName).ToArray();
                if (files.Length == 0) continue;
                _loaded.Add(session.FullName, files);
                break;
            }
        }
    }

    private int _followLatest;

    public void FollowLatest() => Interlocked.Exchange(ref _followLatest, 1);

    public LogReadResult Read(IReadOnlyList<InstanceProfile> profiles, bool loadEarlier, CancellationToken cancellationToken) =>
        ReadFiles(profiles, loadEarlier, cancellationToken, includeLauncher: true);

    public LogReadResult ReadInstance(InstanceProfile profile, bool loadEarlier, CancellationToken cancellationToken) =>
        ReadFiles([profile], loadEarlier, cancellationToken, includeLauncher: false);

    private LogReadResult ReadFiles(IReadOnlyList<InstanceProfile> profiles, bool loadEarlier, CancellationToken cancellationToken, bool includeLauncher)
    {
        if (Interlocked.Exchange(ref _followLatest, 0) != 0)
        {
            _archives.Clear();
            foreach (var cursor in _files.Values) cursor.FollowLatest();
        }
        var changes = new List<LogFileChange>();
        var errors = new List<string>();
        var seen = new HashSet<string>(PathComparer);
        var directories = new HashSet<string>(PathComparer);
        var hasArchives = false;
        var paging = false;

        void ReadFile(LogFileSource file)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!seen.Add(file.Path)) return;
            try
            {
                if (!_files.TryGetValue(file.Path, out var cursor)) _files[file.Path] = cursor = new();
                paging |= cursor.HasEarlier;
                if (cursor.Read(file, loadEarlier, cancellationToken) is { } change) changes.Add(change);
                paging |= cursor.HasEarlier;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(ex.Message);
            }
        }

        try
        {
            if (includeLauncher && Directory.Exists(LauncherPathHelper.LogDirectory))
                foreach (var path in Directory.EnumerateFiles(LauncherPathHelper.LogDirectory, "LauncherGo-*.log"))
                    ReadFile(new(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errors.Add(ex.Message);
            foreach (var path in _files.Keys.Where(p => Path.GetDirectoryName(p) == LauncherPathHelper.LogDirectory)) seen.Add(path);
        }
        foreach (var profile in profiles)
        {
            var directory = tail.GetLogDirectory(profile);
            paging = false;
            if (profile.Engine == ServerEngine.Stratum)
                ReadFile(new(Path.Combine(directory, "stratum-audit.log"), profile.ToString(), profile.Id));
            foreach (var name in ServerFiles) ReadFile(new(Path.Combine(directory, name), profile.ToString(), profile.Id));
            if (!directories.Add(directory)) continue;
            if (!_archives.TryGetValue(directory, out var history)) _archives[directory] = history = new(directory);
            try
            {
                history.Refresh();
                if (loadEarlier && !paging && !history.Files.Any(path => _files.GetValueOrDefault(path)?.HasEarlier == true))
                    history.LoadNext(cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(ex.Message);
            }
            hasArchives |= history.HasEarlier;
            foreach (var path in history.Files)
                ReadFile(new(path, profile.ToString(), profile.Id));
        }
        foreach (var path in _archives.Keys.Except(directories, PathComparer).ToArray()) _archives.Remove(path);
        foreach (var path in _files.Keys.Where(p => !seen.Contains(p)).ToArray())
        {
            _files.Remove(path);
            changes.Add(new(path, 0, []));
        }
        return new(changes, hasArchives || _files.Values.Any(c => c.HasEarlier), errors);
    }
}

internal sealed class LogFileCursor
{
    internal const int HistoryPageBytes = 128 * 1024;
    internal const int MaxLiveWindowBytes = 1024 * 1024;
    private long _start, _length = -1, _lastRecord;
    private long? _historyEnd;
    private bool _reloadLatest;
    private DateTime _written, _created;
    private LogFileSource? _source;
    private byte[] _anchor = [];
    public bool HasEarlier => _start > 0;

    internal void FollowLatest() => _reloadLatest = true;

    public LogFileChange? Read(LogFileSource file, bool earlier, CancellationToken token,
        bool fromBeginning = false, Func<LogEntry, bool>? include = null)
    {
        var info = new FileInfo(file.Path);
        if (!info.Exists)
        {
            if (_length < 0) return null;
            _length = -1;
            _start = 0;
            _historyEnd = null;
            return new(file.Path, 0, []);
        }
        var written = info.LastWriteTimeUtc;
        var created = info.CreationTimeUtc;
        bool sourceChanged = _source != file;
        bool timestampsChanged = written != _written || created != _created;
        if (!_reloadLatest && !sourceChanged && info.Length == _length && !timestampsChanged && !(earlier && HasEarlier)) return null;

        using var stream = new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var fileEnd = stream.Length;
        // Unix can report a new creation time on append. Check the previously read tail when the file grows.
        bool reset = _reloadLatest || _length < 0 || fileEnd < _length
            || (fileEnd == _length && timestampsChanged) || (OperatingSystem.IsWindows() && created != _created)
            || !AnchorMatches(stream);
        if (reset) _historyEnd = null;
        bool paging = !reset && earlier && HasEarlier;
        if (paging) _historyEnd ??= fileEnd;
        // Keep an earlier-history view stable until the reader resumes following.
        if (_historyEnd.HasValue && !paging && !sourceChanged) return null;
        var end = _historyEnd ?? fileEnd;
        bool trim = !fromBeginning && !_historyEnd.HasValue && end - _start > MaxLiveWindowBytes;
        var start = reset || trim ? (fromBeginning ? 0 : Math.Max(0, end - HistoryPageBytes))
            : paging ? Math.Max(0, _start - HistoryPageBytes) : sourceChanged ? _start : _lastRecord;
        var entries = new List<LogEntry>();
        var lastRecord = start;
        foreach (var entry in LogFileParser.Enumerate(stream, file, start, end, token))
        {
            lastRecord = entry.Offset;
            if (include == null || include(entry)) entries.Add(entry);
        }
        // Re-read just the last event on append: its final line or stack trace may span two polls.
        stream.Position = Math.Max(0, fileEnd - 64);
        var anchor = new byte[fileEnd - stream.Position];
        stream.ReadExactly(anchor);
        if (reset || trim || paging) _start = start;
        _lastRecord = lastRecord;
        _length = fileEnd;
        _source = file;
        _written = written;
        _created = created;
        _anchor = anchor;
        _reloadLatest = false;
        return new(file.Path, reset || trim || paging || sourceChanged ? 0 : start, entries);
    }

    private bool AnchorMatches(Stream stream)
    {
        stream.Position = _length - _anchor.Length;
        Span<byte> bytes = stackalloc byte[_anchor.Length];
        stream.ReadExactly(bytes);
        return bytes.SequenceEqual(_anchor);
    }
}
