using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    public SaveResult Compare(string other, CancellationToken token)
    {
        lock (_gate) return CompareFiles(Current, other, token);
    }

    public static SaveResult CompareFiles(string before, string after, CancellationToken token)
    {
        using var db = SaveDatabase.Open(before);
        SaveDatabase.CancelWith(db, token);
        if (!File.Exists(after)) throw new FileNotFoundException(null, after);
        // ATTACH inherits the read-only connection flags. Pass the native filename unchanged.
        using var attach = db.Command("ATTACH DATABASE $p0 AS other", Path.GetFullPath(after));
        attach.ExecuteNonQuery();
        using var transaction = db.BeginTransaction(deferred: true);
        var result = new SaveResult("Table", "Key", "Field", "Before", "After");
        var schemas = new Dictionary<(string Table, string Name, string Kind), string?[]>();
        for (int side = 0; side < 2; side++)
        {
            using var cmd = db.Command($"SELECT tbl_name,name,type,sql FROM {(side == 0 ? "main" : "other")}.sqlite_schema WHERE name NOT LIKE 'sqlite_%'");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var key = (reader.GetString(0), reader.GetString(1), reader.GetString(2));
                if (!schemas.TryGetValue(key, out var pair)) schemas[key] = pair = new string?[2];
                pair[side] = reader.IsDBNull(3) ? "" : reader.GetString(3);
            }
        }
        foreach (var (key, pair) in schemas)
        {
            if (pair[0] != pair[1]) result.Add(key.Table, key.Name, "schema", pair[0], pair[1]);
            if (key.Kind != "table" || pair.Any(v => v == null)) continue;
            var table = SaveDatabase.Identifier(key.Table);
            using var counts = db.Command($"SELECT (SELECT count(*) FROM main.{table}), (SELECT count(*) FROM other.{table})");
            using (var count = counts.ExecuteReader())
            { count.Read(); result.Add(key.Table, "", "count", count.GetInt64(0), count.GetInt64(1)); }
            var fields = Columns(db, key.Table);
            using var rc = db.Command("SELECT name FROM pragma_table_info($p0,'other')", key.Table);
            using var r = rc.ExecuteReader();
            var right = new HashSet<string>();
            while (r.Read()) right.Add(r.GetString(0));
            r.Close();
            var shared = fields.Where(c => right.Contains(c.Name)).ToArray();
            var pk = shared.Where(c => c.Key > 0).OrderBy(c => c.Key).Select(c => c.Name).ToArray();
            if (key.Table == "playerdata" && right.Contains("playeruid")) pk = ["playeruid"];
            if (pk.Length == 0) pk = ["rowid"];
            var keys = pk.Select(SaveDatabase.Identifier).ToArray();
            var on = string.Join(" AND ", keys.Select(k => $"a.{k} IS b.{k}"));
            var identity = string.Join(" || ' / ' || ", keys.Select(k => $"coalesce(a.{k},b.{k})"));
            var columns = shared.Where(c => !pk.Contains(c.Name)).Select(c => c.Name).ToArray();
            var quoted = columns.Select(SaveDatabase.Identifier).ToArray();
            var values = string.Concat(quoted.Select(c => $",a.{c},b.{c}"));
            var different = string.Concat(quoted.Select(c => $" OR a.{c} IS NOT b.{c}"));
            using var cmp = db.Command($"""
                SELECT {identity},a.{keys[0]} IS NULL,b.{keys[0]} IS NULL{values}
                FROM main.{table} a FULL OUTER JOIN other.{table} b ON {on}
                WHERE a.{keys[0]} IS NULL OR b.{keys[0]} IS NULL{different}
                """);
            using var rows = cmp.ExecuteReader();
            long changed = 0;
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                changed++;
                if (result.Rows.Count > 2000) { result.Truncated = true; continue; }
                if (rows.GetBoolean(1) || rows.GetBoolean(2)) result.Add(key.Table, rows[0], "record", rows.GetBoolean(1) ? null : "present", rows.GetBoolean(2) ? null : "present");
                for (int i = 0; i < columns.Length; i++)
                {
                    object a = rows[3 + i * 2], b = rows[4 + i * 2];
                    if (a is byte[] av && b is byte[] bv && av.AsSpan().SequenceEqual(bv) || Equals(a, b)) continue;
                    object? Summary(object v) => v switch { byte[] data => $"{data.Length} B · SHA256 {Convert.ToHexString(SHA256.HashData(data))}", DBNull => null, _ => v };
                    result.Add(key.Table, rows[0], columns[i], Summary(a), Summary(b));
                    if (key.Table == "gamedata" && a is byte[] oldWorld && b is byte[] newWorld)
                        CompareWorld(oldWorld, newWorld, result);
                }
            }
            result.Add(key.Table, "", "changed records", null, changed);
        }
        return result;
    }

    private static void CompareWorld(byte[] a, byte[] b, SaveResult result)
    {
        Dictionary<string, string> Values(byte[] data)
        {
            var format = new SaveFormat(data);
            if (!format.Supported) return [];
            var fields = WorldFields(format).Rows.ToDictionary(row => (string)row[0]!, row => SaveResult.Display(row[1]));
            foreach (var s in VSCore.WorldSettings.Parse(data).Settings) fields["config." + s.Name] = s.Value;
            foreach (var f in format.Game.Fields().Where(f => f.Number == 11 && f.Wire == 2))
            {
                var entry = new WireMessage(format.Game.Payload(f));
                fields["mod." + entry.Text(1)] = Convert.ToHexString(SHA256.HashData(entry.Message(2)));
            }
            return fields;
        }
        var left = Values(a); var right = Values(b);
        foreach (var key in left.Keys.Union(right.Keys))
            if (left.GetValueOrDefault(key) != right.GetValueOrDefault(key))
                result.Add("gamedata", "", key, left.GetValueOrDefault(key), right.GetValueOrDefault(key));
    }
}
