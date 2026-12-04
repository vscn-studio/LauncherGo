using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    private readonly Func<bool> _inUse;
    private readonly List<(string File, string Action)> _versions = [];
    private readonly object _gate = new();
    private int _cursor;
    private int _revision;
    public string Source { get; }
    public string BackupDirectory { get; }
    public bool Editing => _versions.Count != 0;
    public bool CanUndo => Editing && _cursor > 0;
    public bool CanRedo => Editing && _cursor + 1 < _versions.Count;
    internal string Current => Editing ? _versions[_cursor].File : Source;

    public SaveSession(string source, string instanceDirectory, Func<bool> inUse)
    {
        Source = Path.GetFullPath(source);
        if (!File.Exists(Source)) throw new FileNotFoundException(null, Source);
        var identity = OperatingSystem.IsWindows() ? Source.ToUpperInvariant() : Source;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..16];
        BackupDirectory = Path.Combine(Path.GetFullPath(instanceDirectory), "Backups", "SaveEditor", hash);
        _inUse = inUse;
    }

    private string NewVersion(string kind) => Path.Combine(BackupDirectory,
        $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{kind}-{Guid.NewGuid():N}.vcdbs");

    public string BeginEdit(CancellationToken token = default)
    {
        lock (_gate)
        {
            if (Editing) return Current;
            RequireOffline();
            string file = Backup(token, "original");
            _versions.Add((file, "original"));
            _revision++;
            return file;
        }
    }

    private void RequireOffline()
    {
        if (_inUse()) throw new InvalidOperationException("Stop the server using this save before editing.");
    }

    private void RequireEdit()
    {
        if (!Editing) throw new InvalidOperationException("Open an editing copy first.");
        RequireOffline();
    }

    public string Backup(CancellationToken token = default, string kind = "manual")
    {
        lock (_gate)
        {
            string file = NewVersion(kind == "original" ? "original" : "manual");
            if (kind == "original") OriginalSnapshot(Current, file, token);
            else SaveDatabase.Snapshot(Current, file, token);
            return file;
        }
    }

    public void Publish(string destination, CancellationToken token = default)
    {
        lock (_gate) { RequireEdit(); SaveDatabase.Snapshot(Current, destination, token); }
    }

    public void ExportBackup(string path, string destination, CancellationToken token) =>
        SaveDatabase.Snapshot(path, destination, token);

    public string ImportBackup(string path, CancellationToken token)
    {
        lock (_gate)
        {
            CheckHealthy(path, token);
            string file = NewVersion("import");
            SaveDatabase.Snapshot(path, file, token);
            return file;
        }
    }

    public string[] Backups() => Directory.Exists(BackupDirectory)
        ? Directory.GetFiles(BackupDirectory, "*.vcdbs").OrderDescending().ToArray() : [];

    public SaveResult VerifyBackup(string path, CancellationToken token)
    {
        CheckHealthy(path, token);
        return SaveResult.Message("ok");
    }

    private static void CheckHealthy(string path, CancellationToken token)
    {
        using var db = SaveDatabase.Open(path);
        SaveDatabase.CancelWith(db, token);
        using var check = db.Command("PRAGMA integrity_check");
        var result = check.ExecuteScalar() as string;
        if (result != "ok") throw new InvalidDataException(result);
        if (!SaveDatabase.Tables(db).Contains("gamedata")) throw new InvalidDataException("Missing gamedata table.");
    }

    public void Restore(string path, CancellationToken token)
    {
        lock (_gate)
        {
            RequireEdit();
            CheckHealthy(path, token);
            var next = NewVersion("restore");
            SaveDatabase.Snapshot(path, next, token);
            Advance(next, "restore " + Path.GetFileName(path));
        }
    }

    public void Undo() { lock (_gate) { RequireEdit(); if (CanUndo) { _cursor--; _revision++; } } }
    public void Redo() { lock (_gate) { RequireEdit(); if (CanRedo) { _cursor++; _revision++; } } }

    public SaveResult History()
    {
        lock (_gate)
        {
            var result = new SaveResult("Version", "Operation", "File", "Current");
            for (int i = 0; i < _versions.Count; i++)
                result.Add(i, _versions[i].Action, Path.GetFileName(_versions[i].File), i == _cursor);
            return result;
        }
    }

    private void Advance(string next, string action)
    {
        _versions.RemoveRange(_cursor + 1, _versions.Count - _cursor - 1);
        _versions.Add((next, action));
        _cursor = _versions.Count - 1;
        _revision++;
    }

    private T Read<T>(Func<SqliteConnection, T> action, CancellationToken token)
    {
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            using var db = SaveDatabase.Open(Current);
            SaveDatabase.CancelWith(db, token);
            return action(db);
        }
    }

    private T Change<T>(string label, Func<SqliteConnection, T> action, CancellationToken token)
    {
        lock (_gate)
        {
            RequireEdit();
            var next = NewVersion("edit");
            var temp = next + ".pending";
            try
            {
                SaveDatabase.Snapshot(Current, temp, token);
                T result;
                using (var db = SaveDatabase.Open(temp, SqliteOpenMode.ReadWrite))
                {
                    SaveDatabase.CancelWith(db, token);
                    using var transaction = db.BeginTransaction();
                    result = action(db);
                    token.ThrowIfCancellationRequested();
                    RequireOffline();
                    transaction.Commit();
                }
                File.Move(temp, next);
                Advance(next, label);
                return result;
            }
            finally { SaveDatabase.DeleteTemporary(temp); }
        }
    }
}
