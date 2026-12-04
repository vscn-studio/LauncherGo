using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    public sealed class RecordRepair
    {
        internal RecordRepair(RepairIssue issue, string backup, string keyColumn, byte[]? before, byte[] after, int revision)
        {
            Issue = issue; Backup = backup; KeyColumn = keyColumn; Before = before; After = after; Revision = revision;
        }
        public RepairIssue Issue { get; }
        public string Backup { get; }
        internal string KeyColumn { get; }
        internal byte[]? Before { get; }
        internal byte[] After { get; }
        internal int Revision { get; }
        public string Preview => $"{Issue.Table} [{Issue.Key}]   {Issue.Finding}\n{Fingerprint(Before)}\n→ {Fingerprint(After)}\n{Backup}";
        private static string Fingerprint(byte[]? data) => data == null ? "NULL" : $"{data.Length} B · SHA256 {Convert.ToHexString(SHA256.HashData(data))}";
    }

    public RecordRepair PreviewRecordRepair(RepairIssue issue, string backup, CancellationToken token)
        => Read(db =>
    {
        if (!LastScan().Issues.Contains(issue)) throw new InvalidOperationException("Scan this revision first.");
        var table = issue.Table;
        string key = table switch
        {
            "gamedata" => "savegameid", "playerdata" => "playeruid",
            "chunk" or "mapchunk" or "mapregion" or "stagechunk" or "stagemapchunk" or "stagemapregion" => "position",
            _ => throw new NotSupportedException(table)
        };
        using var other = SaveDatabase.Open(backup);
        SaveDatabase.CancelWith(other, token);
        var game = new SaveFormat(SaveDatabase.GameData(other));
        game.RequireSupported();
        if (table != "gamedata")
        {
            var current = new SaveFormat(SaveDatabase.GameData(db));
            if (current.Version != game.Version || RegistryIdentity(current.Game) != RegistryIdentity(game.Game) ||
                current.Game.Text(34) != game.Game.Text(34)) throw new InvalidDataException("The backup belongs to a different world or version.");
        }
        byte[]? Get(SqliteConnection connection)
        {
            using var cmd = connection.Command($"SELECT data FROM {table} WHERE {key}=$p0", issue.Key);
            return cmd.ExecuteScalar() as byte[];
        }
        var before = Get(db);
        var after = Get(other) ?? throw new InvalidDataException("The backup does not contain this record.");
        if (after.Length == 0 || before != null && before.AsSpan().SequenceEqual(after)) throw new InvalidDataException("No replacement data in this backup.");
        var wire = new WireMessage(after);
        _ = wire.Fields().Count();
        if (table == "playerdata" && wire.Text(1) != issue.Key) throw new InvalidDataException("The backup contains a mismatched player UID.");
        return new RecordRepair(issue, backup, key, before, after, _revision);
    }, token);

    public SaveResult RestoreRecord(RecordRepair plan, bool confirmed, CancellationToken token)
    {
        lock (_gate)
        {
            if (!confirmed || plan.Revision != _revision || !LastScan().Issues.Contains(plan.Issue))
                throw new InvalidOperationException("Confirm a current repair preview first.");
            var before = Current;
            Change("restore " + plan.Issue.Table + " " + plan.Issue.Key, db =>
            {
                using var cmd = db.Command($"UPDATE {plan.Issue.Table} SET data=$p0 WHERE {plan.KeyColumn}=$p1 AND data IS $p2",
                    plan.After, plan.Issue.Key, plan.Before);
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("The record changed after the scan.");
                return true;
            }, token);
            return CompareFiles(before, Current, token);
        }
    }
}
