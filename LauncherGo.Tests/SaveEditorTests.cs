using System.Security.Cryptography;
using System.Text;
using LauncherGo.SaveEditor;
using Microsoft.Data.Sqlite;
using VSCore.Format;
using Xunit;

namespace LauncherGo.Tests;

public sealed class SaveEditorTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("LauncherGo-editor-");
    private static readonly CancellationToken Token = CancellationToken.None;
    private string Source => Path.Combine(_root.FullName, "地图 #1.vcdbs");
    private SaveSession Session(Func<bool>? active = null) => new(Source, _root.FullName, active ?? (() => false));

    public SaveEditorTests()
    {
        using var db = Open(Source);
        using var command = db.CreateCommand();
        command.CommandText = """
            CREATE TABLE gamedata(savegameid INTEGER PRIMARY KEY,data BLOB);
            CREATE TABLE playerdata(playeruid TEXT PRIMARY KEY,data BLOB);
            CREATE TABLE chunk(position INTEGER PRIMARY KEY,data BLOB);
            CREATE TABLE mapchunk(position INTEGER PRIMARY KEY,data BLOB);
            CREATE TABLE mapregion(position INTEGER PRIMARY KEY,data BLOB);
            INSERT INTO gamedata VALUES(1,$game);
            INSERT INTO playerdata VALUES('uid',$player);
            INSERT INTO chunk VALUES(0,X'0801');
            INSERT INTO mapchunk VALUES(0,X'0801');
            """;
        using var game = new MemoryStream();
        PbWriter.Message(game, 21, "1.23.0-pre.2"u8);
        PbWriter.Int(game, 12, 60);
        PbWriter.Message(game, 145, [255, 17, 0, 99]);
        command.Parameters.AddWithValue("$game", game.ToArray());
        command.Parameters.AddWithValue("$player", PbWriter.TextBytes(1, "different"));
        command.ExecuteNonQuery();
    }

    private static SqliteConnection Open(string path)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        db.Open();
        return db;
    }
    private static string Digest(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    [Fact]
    public void EditsAreIndependentTransactionalReversibleAndPreserveUnknownFields()
    {
        var save = Session();
        var original = Digest(Source);
        Assert.ThrowsAny<Exception>(() => save.Sql("UPDATE gamedata SET data=NULL", Token));
        Assert.False(Directory.Exists(save.BackupDirectory));
        string backup = save.BeginEdit();
        save.EditWorld("TotalGameSeconds", "40000", Token);
        byte[] data = (byte[])save.Sql("SELECT data FROM gamedata", Token).Rows.Single()[0]!;
        Assert.Equal(new byte[] { 255, 17, 0, 99 }, PbReader.FindField(data, 145).ToArray());
        Assert.ThrowsAny<Exception>(() => save.Sql("DELETE FROM chunk; SELECT * FROM missing_table", Token));
        Assert.Single(save.Sql("SELECT * FROM chunk", Token).Rows);
        Assert.Equal(2, save.History().Rows.Count);
        save.Undo();
        Assert.Equal(60L, save.World(Token).Rows.Single(x => Equals(x[0], "TotalGameSeconds"))[1]);
        save.Redo();
        Assert.Throws<IOException>(() => save.Publish(Source));
        var dest = Path.Combine(_root.FullName, "edited.vcdbs");
        save.Publish(dest);
        var diff = SaveSession.CompareFiles(backup, dest, Token);
        Assert.Contains(diff.Rows, r => Equals(r[2], "TotalGameSeconds") && Equals(r[3], "60") && Equals(r[4], "40000"));
        Assert.Equal(original, Digest(Source));
    }

    [Fact]
    public void OnlineAndSqlGuardsApplyToEveryWorkingCopyRevision()
    {
        bool online = true;
        var save = Session(() => online);
        Assert.Throws<InvalidOperationException>(() => save.BeginEdit());
        online = false;
        save.BeginEdit();
        foreach (var sql in new[] { "ATTACH DATABASE ':memory:' AS other", "VACUUM INTO 'unexpected.vcdbs'",
                     "PRAGMA writable_schema=ON", "COMMIT", "SELECT load_extension('missing')" })
            Assert.ThrowsAny<Exception>(() => save.Sql(sql, Token));
        Assert.Single(save.History().Rows);
        online = true;
        Assert.Throws<InvalidOperationException>(() => save.DeleteChunk([0,0,0], false, Token));
        Assert.Throws<InvalidOperationException>(() => save.Restore(Source, Token));
        Assert.Single(save.Chunks(null, null, Token).Rows);
    }

    [Fact]
    public void RepairRequiresCurrentScanSelectionAndExplicitConfirmation()
    {
        var save = Session();
        save.BeginEdit();
        var issue = Assert.Single(save.Scan(Token).Issues, x => x.Action == "sync-uid");
        Assert.Contains("sync-uid", save.PreviewRepair(issue));
        Assert.Throws<InvalidOperationException>(() => save.ApplyRepair(issue, false, Token));
        save.EditWorld("TotalGameSeconds", "61", Token);
        Assert.Throws<InvalidOperationException>(() => save.ApplyRepair(issue, true, Token));
        issue = Assert.Single(save.Scan(Token).Issues, x => x.Action == "sync-uid");
        Assert.Contains(save.ApplyRepair(issue, true, Token).Rows, row => Equals(row[0], "playerdata") && Equals(row[2], "data"));
        Assert.DoesNotContain(save.Scan(Token).Issues, x => x.Action == "sync-uid");
    }

    [Fact]
    public void BackupIncludesWalAndScheduledBackupsRunOncePerDay()
    {
        using var writer = Open(Source);
        using var command = writer.CreateCommand();
        command.CommandText = "PRAGMA journal_mode=WAL; PRAGMA wal_autocheckpoint=0; INSERT INTO chunk VALUES(1,X'0802')";
        command.ExecuteNonQuery();
        var save = Session();
        save.SetBackupTime("09:30");
        var log = new List<string>();
        var day = new DateTime(2026, 12, 1, 9, 30, 0);
        foreach (var now in new[] { day.AddMinutes(-1), day, day.AddHours(2) })
            SaveSession.RunScheduledBackups(_root.FullName, now, Token, log.Add);
        var backup = Assert.Single(save.Backups());
        Assert.Equal(backup, Assert.Single(log));
        Assert.Equal(2, new SaveSession(backup, _root.FullName, () => false).Chunks(null, null, Token).Rows.Count);
        save.BeginEdit();
        save.DeleteChunk([1,0,0], false, Token);
        save.Restore(backup, Token);
        Assert.Equal(2, save.Chunks(null, null, Token).Rows.Count);
    }

    [Fact]
    public void UnknownVersionAllowsRawBrowsingButRejectsTypedWrites()
    {
        var save = Session();
        save.BeginEdit();
        var unknown = PbWriter.TextBytes(21, "1.30.0");
        save.Sql($"UPDATE gamedata SET data=X'{Convert.ToHexString(unknown)}'", Token);
        Assert.Throws<NotSupportedException>(() => save.EditWorld("TotalGameSeconds", "1", Token));
        Assert.Single(save.Browse("gamedata", "", 0, Token).Rows);
        Assert.Equal("1.30.0", save.Overview(Token).Rows.Single(r => Equals(r[0], "LastSavedGameVersion"))[1]);
    }

    [Fact]
    public void ChunkActionsUseTheSelectedDimensionAndRangesCanBePaged()
    {
        var save = Session();
        save.BeginEdit();
        const long other = (1L << 22) | (32L << 44);
        long above = other | (1L << 54);
        save.Sql($"INSERT INTO chunk VALUES({other},X'0802'),({above},X'0803')", Token);
        var selected = save.Chunks([0, 0, 0, 33], [0, 0, 0], Token);
        Assert.Equal(other, Assert.Single(selected.Rows)[0]);
        Assert.Contains(save.Execute(ConsoleMode.Save, "chunk inspect 0 0 0 33", Token).Rows,
            row => Equals(row[0], "mapchunk") && Equals(row[2], 1));
        Assert.DoesNotContain(save.Scan(Token).Issues, i => i.Finding.Contains("mapchunk"));
        var record = save.ExportRecord("chunk", "0 0 0 33", Token);
        save.DeleteChunk([0, 0, 0, 33], true, Token);
        Assert.Equal(0L, Assert.Single(save.Chunks(null, null, Token).Rows)[0]);
        Assert.Single(save.Browse("mapchunk", "", 0, Token).Rows);
        save.ImportRecord("chunk", record, Token);
        Assert.Equal(new byte[] { 8, 2 }, save.Sql($"SELECT data FROM chunk WHERE position={other}", Token).Rows[0][0]);
        Assert.Equal(new byte[] { 8, 1 }, save.Sql("SELECT data FROM chunk WHERE position=0", Token).Rows[0][0]);
        save.Sql("WITH RECURSIVE nums(n) AS (VALUES(1) UNION ALL SELECT n+1 FROM nums WHERE n<503) INSERT INTO chunk SELECT n,X'0801' FROM nums", Token);
        var first = save.Chunks([1, 0, 0], [503, 0, 0], Token);
        var last = save.Chunks([1, 0, 0], [503, 0, 0], Token, first.Rows.Count);
        Assert.True(first.Truncated);
        Assert.Equal(new long[] { 501, 502, 503 }, last.Rows.Select(r => (long)r[0]!));
    }

    [Fact]
    public void BrowserAndCommandsRetainBlobTypesAndRespectCoordinates()
    {
        var save = Session();
        var row = Assert.Single(save.Browse("playerdata", "uid", 0, Token).Rows);
        Assert.IsType<byte[]>(row[1]);
        var result = save.Execute(ConsoleMode.Save, "chunk inspect 0 0 0;", Token);
        Assert.Contains(result.Rows, r => Equals(r[0], "mapchunk"));
        Assert.Throws<ArgumentOutOfRangeException>(() => save.Chunk([-1,0,0], Token));
        Assert.Throws<FormatException>(() => save.Execute(ConsoleMode.Save, "player info \"unfinished", Token));
        using var output = new MemoryStream();
        save.Browse("playerdata", "", 0, Token).Export(output, "sql", "playerdata");
        Assert.Contains("X'", Encoding.UTF8.GetString(output.ToArray()));
    }

    public void Dispose() => _root.Delete(true);

    [Fact]
    public void TableExportIncludesEveryFilteredPageAndBinaryData()
    {
        var save = Session();
        save.BeginEdit();
        save.Sql("WITH RECURSIVE nums(n) AS (VALUES(1) UNION ALL SELECT n+1 FROM nums WHERE n<100) INSERT INTO chunk SELECT n,X'0801' FROM nums", Token);
        Assert.Equal(50, save.Browse("chunk", "", 0, Token).Rows.Count);
        using var file = new MemoryStream();
        save.ExportTable("chunk", "", "json", file, Token);
        using var data = System.Text.Json.JsonDocument.Parse(file.ToArray());
        var rows = data.RootElement.GetProperty("rows");
        Assert.Equal(101, rows.GetArrayLength());
        Assert.Equal("CAE=", rows[100][1].GetString());
    }

    [Fact]
    public void ConsoleBatchesRespectQuotesAndReportSqlCharacterPosition()
    {
        var save = Session();
        Assert.Contains(save.Execute(ConsoleMode.Save, "save stats; save world;", Token).Rows,
            r => Equals(r[0], "save world") && r.Contains("TotalGameSeconds"));
        const string query = "SELECT '世界', FROM chunk";
        var error = Assert.Throws<FormatException>(() => save.Sql(query, Token));
        Assert.Contains($"[{query.IndexOf("FROM", StringComparison.Ordinal) + 1}]", error.Message);
        Assert.Contains(save.DescribeTable("playerdata", Token).Rows, r => Equals(r[0], "Index"));
    }

    [Fact]
    public void PlayerInventoryFillsOmittedSlotsAndRoundTripsEquipment()
    {
        var save = Session();
        save.BeginEdit();
        using var item = new MemoryStream();
        PbWriter.Int(item, 1, 35);
        PbWriter.Message(item, 2, "game:sample"u8);
        using var entries = new MemoryStream();
        PbWriter.Message(entries, 1, item.ToArray());
        using var pair = new MemoryStream();
        PbWriter.Message(pair, 1, "ItemIDs"u8);
        PbWriter.Message(pair, 2, entries.ToArray());
        using var game = new MemoryStream();
        PbWriter.Message(game, 21, "1.22.7"u8);
        PbWriter.Message(game, 11, pair.ToArray());
        using var inventory = new MemoryStream();
        PbWriter.Message(inventory, 1, "character-uid"u8);
        PbWriter.Message(inventory, 2, Convert.FromHexString("010671736c6f7473020000000605736c6f74730000"));
        using var character = new MemoryStream();
        PbWriter.Message(character, 1, "uid"u8);
        PbWriter.Message(character, 2, inventory.ToArray());
        PbWriter.Message(character, 95, [0xFF, 0x7F]);
        save.Sql($"UPDATE gamedata SET data=X'{Convert.ToHexString(game.ToArray())}'; UPDATE playerdata SET data=X'{Convert.ToHexString(character.ToArray())}'", Token);
        const string group = "0 · character-uid";
        object? Value() => save.Player("uid", Token).Rows.Single(r => Equals(r[0], group) && Equals(r[1], "slots.1"))[3];
        Assert.Equal("0", Value());
        save.EditPlayer("uid", group, "slots.1", "1 35 8", Token);
        Assert.Equal("1 35 8", Value());
        save.EditPlayer("uid", group, "slots.1", "0", Token);
        Assert.Equal("0", Value());
        Assert.Equal(character.ToArray(), save.Browse("playerdata", "uid", 0, Token).Rows[0][1]);
    }

    [Fact]
    public void SelectiveRepairRestoresOneMalformedBlobOnlyAfterMatchingBackupPreview()
    {
        var save = Session();
        var original = save.BeginEdit();
        save.Sql("UPDATE chunk SET data=X'8000' WHERE position=0", Token);
        var issue = Assert.Single(save.Scan(Token).Issues, i => i.Table == "chunk");
        var plan = save.PreviewRecordRepair(issue, original, Token);
        Assert.Contains("SHA256", plan.Preview);
        Assert.Throws<InvalidOperationException>(() => save.RestoreRecord(plan, false, Token));
        Assert.Contains(save.RestoreRecord(plan, true, Token).Rows, r => Equals(r[0], "chunk") && Equals(r[2], "data"));
        Assert.DoesNotContain(save.Scan(Token).Issues, i => i.Table == "chunk");
        Assert.Throws<InvalidOperationException>(() => save.RestoreRecord(plan, true, Token));
    }
}
