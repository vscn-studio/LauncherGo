using System.Security.Cryptography;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Microsoft.Data.Sqlite;

namespace LauncherGo.Services;

internal sealed class ModVersionHistory : IModVersionHistory
{
    internal static string DatabasePath(string dataPath) =>
        Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(dataPath), ".launchergo", "mod-history.sqlite3");

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
        try { connection.Open(); return connection; }
        catch { connection.Dispose(); throw; }
    }

    internal static ModVersionItem[] ReadCurrent(string dataPath, CancellationToken token)
    {
        string mods = WorkspacePathHelper.GetProfileModsPath(dataPath);
        try
        {
            return InstanceModService.ReadInstalledVersions(mods, token)
                .OrderBy(m => m.Key, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Version, StringComparer.Ordinal).ToArray();
        }
        catch (DirectoryNotFoundException) when (!Directory.Exists(mods)) { return []; }
    }

    internal static void TryRecordLaunch(string dataPath, DateTimeOffset started, CancellationToken token)
    {
        try { RecordLaunch(dataPath, started, token); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var warning = $"[{DateTimeOffset.Now:O}] Mod history for {dataPath}: {ex.Message}";
            try
            {
                var logs = Paths.LauncherPathHelper.LogDirectory;
                Directory.CreateDirectory(logs);
                File.AppendAllText(Path.Combine(logs, $"LauncherGo.ServerHost-{DateTime.Now:yyyyMMdd}.log"), warning + Environment.NewLine);
            }
            catch (Exception logError) when (logError is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(warning); }
        }
    }

    private static bool HasPeriods(SqliteConnection db)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM sqlite_schema WHERE type = 'table' AND name = 'periods'";
        return cmd.ExecuteScalar() != null;
    }

    private const string LatestHash = "SELECT hash FROM periods ORDER BY id DESC LIMIT 1";

    // Store one manifest for each distinct multiset of IDs and versions, and one start time per change.
    // Filename, display name, timestamps and enablement do not change a declared version.
    internal static void RecordLaunch(string dataPath, DateTimeOffset started, CancellationToken token)
    {
        var items = ReadCurrent(dataPath, token);
        var identity = JsonSerializer.SerializeToUtf8Bytes(items.Select(m => new[] { m.Key.ToUpperInvariant(), m.Version }));
        var hash = Convert.ToHexString(SHA256.HashData(identity));
        string path = DatabasePath(dataPath);
        if (File.Exists(path))
        {
            using var reader = Open(path, SqliteOpenMode.ReadOnly);
            using var latest = reader.CreateCommand();
            latest.CommandText = LatestHash;
            if (HasPeriods(reader) && hash.Equals(latest.ExecuteScalar())) return;
        }
        token.ThrowIfCancellationRequested();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var db = Open(path, SqliteOpenMode.ReadWriteCreate);
        using var transaction = db.BeginTransaction(deferred: false);
        using var cmd = db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS manifests (hash TEXT PRIMARY KEY, mods TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS periods (id INTEGER PRIMARY KEY, started INTEGER NOT NULL, hash TEXT NOT NULL REFERENCES manifests(hash));
            """;
        cmd.ExecuteNonQuery();
        cmd.CommandText = LatestHash;
        if (!hash.Equals(cmd.ExecuteScalar()))
        {
            cmd.CommandText = """
                INSERT OR IGNORE INTO manifests(hash, mods) VALUES ($hash, $mods);
                INSERT INTO periods(started, hash) VALUES ($started, $hash);
                """;
            cmd.Parameters.AddWithValue("$hash", hash);
            cmd.Parameters.AddWithValue("$mods", JsonSerializer.Serialize(items));
            cmd.Parameters.AddWithValue("$started", started.UtcTicks);
            cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public IReadOnlyList<ModVersionPeriod> List(InstanceProfile profile)
    {
        var path = DatabasePath(profile.DirectoryPath);
        if (!File.Exists(path)) return [];
        using var db = Open(path, SqliteOpenMode.ReadOnly);
        if (!HasPeriods(db)) return [];
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id, started FROM periods ORDER BY id DESC";
        using var rows = cmd.ExecuteReader();
        var periods = new List<ModVersionPeriod>();
        DateTimeOffset? until = null;
        while (rows.Read())
        {
            var start = new DateTimeOffset(rows.GetInt64(1), TimeSpan.Zero);
            periods.Add(new(rows.GetInt64(0), start, until));
            until = start;
        }
        return periods;
    }

    public IReadOnlyList<ModVersionItem> Read(InstanceProfile profile, long id, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (id == 0) return ReadCurrent(profile.DirectoryPath, token);
        string path = DatabasePath(profile.DirectoryPath);
        if (id > 0 && File.Exists(path))
        {
            using var db = Open(path, SqliteOpenMode.ReadOnly);
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT mods FROM periods JOIN manifests USING(hash) WHERE id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            if (HasPeriods(db) && cmd.ExecuteScalar() is string json)
                return JsonSerializer.Deserialize<ModVersionItem[]>(json) ?? throw new InvalidDataException("Invalid mod version manifest.");
        }
        throw new ArgumentException($"Unknown mod snapshot ID: {id}");
    }
}
