using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    // SQLitePCLRaw exposes prepare_v3 but not the parser error offset from the same bundled library.
    [DllImport("e_sqlite3", EntryPoint = "sqlite3_error_offset", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ErrorOffset(IntPtr db);
    public string[] Tables(CancellationToken token) => Read(SaveDatabase.Tables, token);

    public SaveResult Schema(CancellationToken token, string? table = null) => Read(db =>
    {
        using var cmd = db.Command("SELECT type,name,tbl_name,sql FROM sqlite_schema WHERE $p0 IS NULL OR tbl_name=$p0 ORDER BY tbl_name,type", table);
        return SaveDatabase.Read(cmd, token);
    }, token);

    public SaveResult Stats(CancellationToken token) => Read(db =>
    {
        var result = new SaveResult("Table", "Records", "Columns", "Data bytes");
        foreach (var table in SaveDatabase.Tables(db))
        {
            using var count = db.Command($"SELECT count(*) FROM {SaveDatabase.Identifier(table)}");
            var columns = Columns(db, table);
            using var bytes = db.Command($"SELECT coalesce(sum(length(data)),0) FROM {SaveDatabase.Identifier(table)}");
            result.Add(table, count.ExecuteScalar(), columns.Count, columns.Any(c => c.Name == "data") ? bytes.ExecuteScalar() : null);
        }
        return result;
    }, token);

    public SaveResult DescribeTable(string table, CancellationToken token) => Read(db =>
    {
        var result = new SaveResult("Kind", "Name", "Type", "Value");
        using var columns = db.Command("SELECT name,type,pk,\"notnull\",dflt_value FROM pragma_table_xinfo($p0)", table);
        using (var r = columns.ExecuteReader())
            while (r.Read()) result.Add("Column", r.GetString(0), r.GetString(1),
                string.Join(" ", new[] { r.GetInt32(2) > 0 ? $"PRIMARY KEY ({r.GetInt32(2)})" : "", r.GetBoolean(3) ? "NOT NULL" : "", r.IsDBNull(4) ? "" : "DEFAULT " + r[4] }.Where(s => s.Length > 0)));
        using var indexes = db.Command("""
            SELECT i.name,i.origin,i."unique",group_concat(x.name, ', ') FROM pragma_index_list($p0) i
            LEFT JOIN pragma_index_info(i.name) x GROUP BY i.name,i.origin,i."unique"
            """, table);
        using (var r = indexes.ExecuteReader())
            while (r.Read()) result.Add("Index", r[0], r.GetBoolean(2) ? "UNIQUE" : r[1], r[3]);
        using var ddl = db.Command("SELECT name,type,sql FROM sqlite_schema WHERE tbl_name=$p0 AND sql IS NOT NULL", table);
        using var definitions = ddl.ExecuteReader();
        while (definitions.Read()) result.Add("SQL", definitions[0], definitions[1], definitions[2]);
        return result;
    }, token);

    public SaveResult Browse(string table, string search, int offset, CancellationToken token) => Read(db =>
    {
        using var cmd = FilteredTable(db, table, search, Math.Max(0, offset), 51);
        return SaveDatabase.Read(cmd, token, 50);
    }, token);

    public void ExportTable(string table, string search, string format, Stream output, CancellationToken token) => Read(db =>
    {
        using var cmd = FilteredTable(db, table, search, 0, -1);
        using var reader = cmd.ExecuteReader();
        IEnumerable<object?[]> Rows()
        {
            while (reader.Read())
            {
                token.ThrowIfCancellationRequested();
                var row = new object?[reader.FieldCount];
                for (int i = 0; i < row.Length; i++) row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                yield return row;
            }
        }
        var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
        SaveResult.Export(output, format, table, columns, Rows(), false);
        return true;
    }, token);

    private static SqliteCommand FilteredTable(SqliteConnection db, string table, string search, int offset, int limit)
    {
        if (!SaveDatabase.Tables(db).Contains(table)) throw new ArgumentException("Unknown table.");
        var columns = Columns(db, table);
        var names = columns.Select(x => SaveDatabase.Identifier(x.Name)).ToArray();
        var predicate = string.Join(" OR ", names.Select(n => $"(typeof({n}) <> 'blob' AND instr(lower(CAST({n} AS TEXT)),lower($p0))>0)"));
        var order = Order(columns);
        return db.Command($"SELECT * FROM {SaveDatabase.Identifier(table)} WHERE $p0='' OR {predicate} ORDER BY {order} LIMIT $p2 OFFSET $p1",
            search, offset, limit);
    }

    internal sealed record Column(string Name, int Key);
    internal static List<Column> Columns(SqliteConnection db, string table)
    {
        using var cmd = db.Command("SELECT name,pk FROM pragma_table_info($p0) ORDER BY cid", table);
        using var rows = cmd.ExecuteReader();
        var columns = new List<Column>();
        while (rows.Read()) columns.Add(new(rows.GetString(0), rows.GetInt32(1)));
        return columns;
    }

    private static string Order(List<Column> columns)
    {
        var keys = columns.Where(x => x.Key > 0).OrderBy(x => x.Key).Select(x => SaveDatabase.Identifier(x.Name)).ToArray();
        return keys.Length == 0 ? "rowid" : string.Join(",", keys);
    }

    public void EditCell(string table, string column, object?[] original, string text, CancellationToken token, byte[]? replacement = null) =>
        Change($"UPDATE {table}.{column}", db =>
        {
            var fields = Columns(db, table);
            int index = fields.FindIndex(x => x.Name == column);
            if (index < 0 || original.Length != fields.Count || fields[index].Key != 0 || fields.All(x => x.Key == 0))
                throw new InvalidOperationException("Choose a non-key field in a table with a primary key.");
            object? value = original[index] switch
            {
                long => long.Parse(text, CultureInfo.InvariantCulture),
                double => double.Parse(text, CultureInfo.InvariantCulture),
                byte[] => replacement ?? Convert.FromHexString(text),
                null when text == "NULL" => null,
                _ => text
            };
            var match = fields.Select((c, i) => $"{SaveDatabase.Identifier(c.Name)} IS $p{i}");
            using var cmd = db.Command($"UPDATE {SaveDatabase.Identifier(table)} SET {SaveDatabase.Identifier(column)}=$p{fields.Count} WHERE {string.Join(" AND ", match)}",
                [.. original, value]);
            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("The record changed. Refresh it first.");
            return true;
        }, token);

    public SaveResult Sql(string sql, CancellationToken token)
    {
        // Prepare and step on a physically read-only connection first. SQLite parses every statement.
        // A script requiring write access is restarted atomically on a private snapshot.
        try { return Read(db => RunSql(db, sql, false, token), token); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == raw.SQLITE_AUTH && Editing)
        { return Change("SQL " + sql[..Math.Min(sql.Length, 120)], db => RunSql(db, sql, true, token), token); }
    }

    private static SaveResult RunSql(SqliteConnection db, string sql, bool write, CancellationToken token)
    {
        raw.sqlite3_limit(db.Handle, raw.SQLITE_LIMIT_ATTACHED, 0);
        raw.sqlite3_limit(db.Handle, raw.SQLITE_LIMIT_LENGTH, 64 * 1024 * 1024);
        raw.sqlite3_limit(db.Handle, raw.SQLITE_LIMIT_SQL_LENGTH, 1024 * 1024);
        strdelegate_authorizer guard = (_, op, arg1, arg2, database, _) =>
        {
            var ok = op switch
            {
                raw.SQLITE_SELECT or raw.SQLITE_READ or raw.SQLITE_RECURSIVE => true,
                raw.SQLITE_FUNCTION => arg2?.ToLowerInvariant() is not ("load_extension" or "readfile" or "writefile" or "fts3_tokenizer"),
                raw.SQLITE_PRAGMA => arg1?.ToLowerInvariant() is "table_info" or "table_xinfo" or "index_info" or "index_list" or "foreign_key_list" or "integrity_check" or "quick_check" or "database_list",
                raw.SQLITE_UPDATE or raw.SQLITE_DELETE or raw.SQLITE_INSERT or raw.SQLITE_CREATE_TABLE or raw.SQLITE_DROP_TABLE
                    or raw.SQLITE_CREATE_INDEX or raw.SQLITE_DROP_INDEX => write && database == "main",
                raw.SQLITE_ALTER_TABLE => write && arg1 == "main",
                _ => false
            };
            return ok ? raw.SQLITE_OK : raw.SQLITE_DENY;
        };
        SqliteException.ThrowExceptionForRC(raw.sqlite3_set_authorizer(db.Handle, guard, null), db.Handle);
        try
        {
            string remaining = sql;
            var result = SaveResult.Message("ok");
            while (!string.IsNullOrWhiteSpace(remaining))
            {
                token.ThrowIfCancellationRequested();
                var rc = raw.sqlite3_prepare_v3(db.Handle, remaining, 0, out var statement, out string tail);
                using (statement)
                {
                    // Preserve SQLite's parse error and the offset of this statement in a batch.
                    try { SqliteException.ThrowExceptionForRC(rc, db.Handle); }
                    catch (SqliteException ex) when (ex.SqliteErrorCode != raw.SQLITE_AUTH)
                    {
                        int offset = ErrorOffset(db.Handle!.DangerousGetHandle());
                        var utf8 = Encoding.UTF8.GetBytes(remaining);
                        int chars = Encoding.UTF8.GetCharCount(utf8, 0, Math.Clamp(offset, 0, utf8.Length));
                        throw new FormatException($"SQL [{sql.Length - remaining.Length + chars + 1}] {ex.Message}", ex);
                    }
                    if (!statement.IsInvalid)
                    {
                        var count = raw.sqlite3_column_count(statement);
                        result = new SaveResult(Enumerable.Range(0, count).Select(i => raw.sqlite3_column_name(statement, i).utf8_to_string()).ToArray());
                        int size = 0;
                        while ((rc = raw.sqlite3_step(statement)) == raw.SQLITE_ROW)
                        {
                            token.ThrowIfCancellationRequested();
                            if (result.Rows.Count >= 500 || size >= 16 * 1024 * 1024)
                            {
                                result.Truncated = true;
                                if (raw.sqlite3_stmt_readonly(statement) != 0) break;
                                continue;
                            }
                            var row = new object?[count];
                            for (int i = 0; i < count; i++)
                            {
                                row[i] = raw.sqlite3_column_type(statement, i) switch
                                {
                                    raw.SQLITE_INTEGER => raw.sqlite3_column_int64(statement, i),
                                    raw.SQLITE_FLOAT => raw.sqlite3_column_double(statement, i),
                                    raw.SQLITE_TEXT => raw.sqlite3_column_text(statement, i).utf8_to_string(),
                                    raw.SQLITE_BLOB => raw.sqlite3_column_blob(statement, i).ToArray(),
                                    _ => null
                                };
                                size += raw.sqlite3_column_bytes(statement, i);
                            }
                            result.Add(row);
                        }
                        if (rc != raw.SQLITE_ROW && rc != raw.SQLITE_DONE) SqliteException.ThrowExceptionForRC(rc, db.Handle);
                        if (count == 0) { result = new SaveResult("Affected rows"); result.Add(raw.sqlite3_changes(db.Handle)); }
                    }
                }
                if (tail.Length >= remaining.Length) break;
                remaining = tail;
            }
            return result;
        }
        finally { raw.sqlite3_set_authorizer(db.Handle, (strdelegate_authorizer?)null, null); }
    }
}
