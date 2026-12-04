using System.Diagnostics;
using Microsoft.Data.Sqlite;
using VSCore;

namespace LauncherGo.SaveEditor;

public sealed record RepairIssue(string Table, string Key, string Finding, string? Action = null);
public sealed class RepairReport
{
    internal int Revision { get; init; }
    private readonly List<RepairIssue> _issues = [];
    public IReadOnlyList<RepairIssue> Issues => _issues.AsReadOnly();
    internal void Add(RepairIssue issue) => _issues.Add(issue);
    public SaveResult Table()
    {
        var result = new SaveResult("Table", "Key", "Finding", "Action");
        foreach (var i in Issues) result.Add(i.Table, i.Key, i.Finding, i.Action);
        if (Issues.Count == 0) result.Add("SQLite / VCDBS", "", "ok", null);
        return result;
    }
}

public sealed partial class SaveSession
{
    private RepairReport? _scan;
    public RepairReport Scan(CancellationToken token)
    {
        lock (_gate)
        {
            _scan = null;
            var report = new RepairReport { Revision = _revision };
            try
            {
                Read(db =>
                {
                    using var transaction = db.BeginTransaction(deferred: true);
                    using (var quick = db.Command("PRAGMA integrity_check"))
                    using (var rows = quick.ExecuteReader())
                        while (rows.Read())
                            if (rows.GetString(0) != "ok") report.Add(new("SQLite", "", rows.GetString(0), "recover"));
                    var tables = SaveDatabase.Tables(db);
                    var format = new SaveFormat(SaveDatabase.GameData(db));
                    if (!format.Supported) report.Add(new("gamedata", "", "Unsupported codec " + format.Version));
                    var registry = format.Supported ? BlockRegistry.FromGamedata(SaveDatabase.GameData(db)) : null;
                    foreach (var name in tables.Where(t => t is "gamedata" or "playerdata" or "chunk" or "mapchunk" or "mapregion" or "stagechunk" or "stagemapchunk" or "stagemapregion"))
                    {
                        var key = name switch { "gamedata" => "savegameid", "playerdata" => "playeruid", _ => "position" };
                        using var command = db.Command($"SELECT {key},data FROM {name}");
                        using var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            token.ThrowIfCancellationRequested();
                            var id = SaveResult.Display(reader[0]);
                            try
                            {
                                if (reader[1] is not byte[] { Length: > 0 } bytes) throw new InvalidDataException("Empty data.");
                                var wire = new WireMessage(bytes);
                                if (name == "playerdata" && format.Supported && wire.Text(1) != id)
                                    report.Add(new(name, id, "Player UID differs from the record key.", "sync-uid"));
                                foreach (var f in wire.Fields())
                                {
                                    if (name is "chunk" or "stagechunk" && registry != null && f.Wire == 2 && f.Number is 1 or 16)
                                    {
                                        var layer = wire.Payload(f);
                                        if (layer.Length < 4) throw new InvalidDataException("Truncated block layer.");
                                        if (BitConverter.ToInt32(layer) == 0) continue;
                                        var palette = ChunkBlockDecoder.DecodePaletteOfField(bytes, f.Number);
                                        if (palette.Length == 0) throw new InvalidDataException("Invalid block palette.");
                                        var offset = checked(4 + Math.Abs(BitConverter.ToInt32(layer)));
                                        if (offset >= layer.Length || ChunkBlockDecoder.ZstdDecompress(layer, offset, layer.Length - offset).Length == 0)
                                            throw new InvalidDataException("Unreadable compressed block planes.");
                                        if (palette.Any(p => p != 0 && !registry.HasId(p))) report.Add(new(name, id, "Unmapped block ID."));
                                    }
                                }
                                if (name == "gamedata" && format.Supported && VSCore.WorldSettings.Parse(bytes).Warning is { } warning)
                                    report.Add(new(name, id, warning));
                            }
                            catch (Exception ex) when (ex is InvalidDataException or OverflowException)
                            { report.Add(new(name, id, ex.Message)); }
                        }
                    }
                    if (tables.Contains("chunk") && tables.Contains("mapchunk"))
                    {
                        using var missing = db.Command($"SELECT DISTINCT (c.position & {ColumnMask}) FROM chunk c WHERE (c.position & {DimensionMask})=0 AND NOT EXISTS (SELECT 1 FROM mapchunk m WHERE m.position=(c.position & {ColumnMask}))");
                        using var rows = missing.ExecuteReader();
                        while (rows.Read()) report.Add(new("chunk", rows.GetInt64(0).ToString(), "Missing mapchunk for column."));
                        rows.Close();
                        using var orphan = db.Command($"SELECT position FROM mapchunk EXCEPT SELECT (position & {ColumnMask}) FROM chunk WHERE (position & {DimensionMask})=0");
                        using var maps = orphan.ExecuteReader();
                        while (maps.Read()) report.Add(new("mapchunk", maps.GetInt64(0).ToString(), "No generated chunk in this map column."));
                    }
                    using var fk = db.Command("PRAGMA foreign_key_check");
                    using var references = fk.ExecuteReader();
                    while (references.Read()) report.Add(new(SaveResult.Display(references[0]), SaveResult.Display(references[1]), "Broken reference to " + references[2]));
                    return true;
                }, token);
            }
            catch (Exception ex) when (ex is InvalidDataException or SqliteException && !token.IsCancellationRequested)
            { report.Add(new("SQLite", "", ex.Message, "recover")); }
            // REINDEX is non-destructive and can repair stale indexes on a structurally readable database.
            if (report.Issues.Any(i => i.Finding.Contains("index", StringComparison.OrdinalIgnoreCase)))
                report.Add(new("SQLite", "", "Rebuild indexes on a new copy.", "reindex"));
            _scan = report;
            return report;
        }
    }

    public RepairReport LastScan() => _scan is { } scan && scan.Revision == _revision ? scan :
        throw new InvalidOperationException("Scan this revision first.");

    public string PreviewRepair(RepairIssue issue)
    {
        if (!LastScan().Issues.Contains(issue) || issue.Action == null) throw new InvalidOperationException("Select a repairable finding.");
        return $"{issue.Table} {issue.Key}\n{issue.Finding}\n→ {issue.Action}\n{Current}";
    }

    public SaveResult ApplyRepair(RepairIssue issue, bool confirmed, CancellationToken token)
    {
        lock (_gate)
        {
            if (!confirmed) throw new InvalidOperationException("Confirm the repair preview first.");
            _ = PreviewRepair(issue);
            RequireEdit();
            var before = Current;
            if (issue.Action == "recover") RecoverDatabase(token);
            else if (issue.Action == "sync-uid")
                Change("sync player UID " + issue.Key, db =>
                {
                    new SaveFormat(SaveDatabase.GameData(db)).RequireSupported();
                    var blob = PlayerBlob(db, issue.Key);
                    var changed = new WireMessage(blob).SetMessage(1, System.Text.Encoding.UTF8.GetBytes(issue.Key));
                    using var command = db.Command("UPDATE playerdata SET data=$p0 WHERE playeruid=$p1", changed, issue.Key);
                    return command.ExecuteNonQuery();
                }, token);
            else if (issue.Action == "reindex")
                Change("REINDEX", db => { using var cmd = db.Command("REINDEX"); return cmd.ExecuteNonQuery(); }, token);
            else throw new InvalidOperationException();
            try { return CompareFiles(before, Current, token); }
            catch (SqliteException ex) { return SaveResult.Message($"Recovered: {Current}\n{ex.Message}"); }
        }
    }

    private void RecoverDatabase(CancellationToken token)
    {
        var next = NewVersion("recovered");
        string temp = next + ".pending";
        try
        {
            // sqlite3 .recover reads raw pages including records inaccessible to SELECT. Both processes
            // use argument lists and shell safe mode. Recovered SQL never runs on the user's source.
            using var source = Cli("-batch", "-safe", "-readonly", Current, ".recover --ignore-freelist");
            using var target = Cli("-batch", "-bail", "-safe", temp);
            using var cancel = token.Register(() => { Kill(source); Kill(target); });
            var left = source.StandardError.ReadToEndAsync();
            var right = target.StandardError.ReadToEndAsync();
            var output = target.StandardOutput.BaseStream.CopyToAsync(Stream.Null, token);
            source.StandardInput.Close();
            try { source.StandardOutput.BaseStream.CopyTo(target.StandardInput.BaseStream); }
            finally { target.StandardInput.Close(); }
            source.WaitForExit(); target.WaitForExit(); output.GetAwaiter().GetResult();
            token.ThrowIfCancellationRequested();
            if (source.ExitCode != 0 || target.ExitCode != 0)
                throw new IOException(left.GetAwaiter().GetResult() + "\n" + right.GetAwaiter().GetResult());
            CheckHealthy(temp, token);
            File.Move(temp, next); Advance(next, "SQLite .recover");
        }
        finally { SaveDatabase.DeleteTemporary(temp); }
    }

    private static void Kill(Process p) { try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } }
    private static Process Cli(params string[] args)
    {
        var psi = new ProcessStartInfo("sqlite3") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        try { return Process.Start(psi) ?? throw new IOException("SQLite CLI did not start."); }
        catch (System.ComponentModel.Win32Exception ex) { throw new IOException("Install SQLite CLI with .recover support and add sqlite3 to PATH.", ex); }
    }
}
