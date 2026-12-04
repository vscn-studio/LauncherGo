using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace LauncherGo.SaveEditor;

internal static class SaveDatabase
{
    internal static SqliteConnection Open(string path, SqliteOpenMode mode = SqliteOpenMode.ReadOnly)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(path), Mode = mode, Pooling = false, DefaultTimeout = 4, ForeignKeys = true
        }.ToString());
        try
        {
            db.Open();
            using var setup = db.CreateCommand();
            setup.CommandText = "PRAGMA trusted_schema=OFF; PRAGMA temp_store=FILE;";
            setup.ExecuteNonQuery();
            return db;
        }
        catch { db.Dispose(); throw; }
    }

    internal static string Identifier(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

    internal static SqliteCommand Command(this SqliteConnection db, string sql, params object?[] values)
    {
        var command = db.CreateCommand();
        command.CommandText = sql;
        for (int i = 0; i < values.Length; i++) command.Parameters.AddWithValue("$p" + i, values[i] ?? DBNull.Value);
        return command;
    }

    internal static SaveResult Read(SqliteCommand command, CancellationToken token, int limit = 500)
    {
        using var reader = command.ExecuteReader();
        var result = new SaveResult(Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray());
        long bytesRead = 0;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            if (result.Rows.Count >= limit || bytesRead >= 16 * 1024 * 1024) { result.Truncated = true; break; }
            var row = new object?[reader.FieldCount];
            for (int i = 0; i < row.Length; i++)
            {
                row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                bytesRead += row[i] switch { byte[] data => data.Length, string s => s.Length * 2L, _ => 8 };
            }
            result.Rows.Add(row);
        }
        return result;
    }

    internal static void Snapshot(string source, string destination, CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destination))!);
        // Reserve a sibling with CreateNew. Publishing with Move refuses existing files, including the source.
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
        try
        {
            using (var src = Open(source))
            using (var dst = Open(temp, SqliteOpenMode.ReadWrite))
            {
                using var backup = raw.sqlite3_backup_init(dst.Handle, "main", src.Handle, "main");
                if (backup.IsInvalid) throw new IOException("SQLite could not open the backup.");
                int rc;
                var timeout = System.Diagnostics.Stopwatch.StartNew();
                do
                {
                    token.ThrowIfCancellationRequested();
                    rc = raw.sqlite3_backup_step(backup, 256);
                    if (rc is raw.SQLITE_BUSY or raw.SQLITE_LOCKED && timeout.Elapsed < TimeSpan.FromSeconds(5))
                    { Thread.Sleep(30); continue; }
                    if (rc != raw.SQLITE_OK && rc != raw.SQLITE_DONE) throw new IOException($"SQLite backup failed ({rc}).");
                    timeout.Restart();
                } while (rc != raw.SQLITE_DONE);
                backup.Dispose();
                using var finish = dst.Command("PRAGMA journal_mode=DELETE");
                finish.ExecuteScalar();
            }
            token.ThrowIfCancellationRequested();
            if (File.Exists(destination + "-wal") || File.Exists(destination + "-shm") || File.Exists(destination + "-journal"))
                throw new IOException("The destination has SQLite journal files. Choose a new filename.");
            File.Move(temp, destination);
        }
        finally { DeleteTemporary(temp); }
    }

    internal static void DeleteTemporary(string file)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" }) File.Delete(file + suffix);
    }

    internal static void CancelWith(SqliteConnection db, CancellationToken token) =>
        raw.sqlite3_progress_handler(db.Handle, 4000, _ => token.IsCancellationRequested ? 1 : 0, null);

    internal static string[] Tables(SqliteConnection db)
    {
        using var command = db.Command("SELECT name FROM sqlite_schema WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name");
        using var rows = command.ExecuteReader();
        var names = new List<string>();
        while (rows.Read()) names.Add(rows.GetString(0));
        return names.ToArray();
    }

    internal static byte[] GameData(SqliteConnection db)
    {
        using var command = db.Command("SELECT data FROM gamedata ORDER BY savegameid LIMIT 1");
        return command.ExecuteScalar() as byte[] ?? throw new InvalidDataException("The save contains no world record.");
    }
}
