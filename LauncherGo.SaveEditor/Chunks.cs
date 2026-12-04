using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using VSCore;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    internal const long ColumnMask = (1L << 54) - 1;
    private const long DimensionMask = (31L << 22) | (992L << 44);

    private static long ChunkKey(int x, int y, int z, int dimension = 0)
    {
        if ((uint)x > ChunkPosHelper.ChunkMask || (uint)z > ChunkPosHelper.ChunkMask ||
            (uint)y > ChunkPosHelper.YMask || (uint)dimension > 1023)
            throw new ArgumentOutOfRangeException("X Y Z [dimension]");
        return (long)ChunkPosHelper.ToIndex(x, y, z) | ((long)(dimension & 31) << 22) | ((long)(dimension & 992) << 44);
    }

    private static long ChunkKey(int[] coordinates) => coordinates.Length is 3 or 4
        ? ChunkKey(coordinates[0], coordinates[1], coordinates[2], coordinates.Length == 4 ? coordinates[3] : 0)
        : throw new FormatException("X Y Z [dimension]");

    public SaveResult Chunks(int[]? from, int[]? to, CancellationToken token, long offset = 0) => Read(db =>
    {
        if (from != null) _ = ChunkKey(from);
        if (to != null) _ = ChunkKey(to);
        int? dimension = from is { Length: 4 } ? from[3] : null;
        if (to is { Length: 4 })
        {
            if (dimension.HasValue && dimension != to[3]) throw new ArgumentException("Choose a single dimension for the range.");
            dimension = to[3];
        }
        using var command = db.Command("""
            SELECT position, position & 4194303 AS X, (position >> 54) & 511 AS Y,
              (position >> 27) & 4194303 AS Z, ((position >> 22) & 31) + ((position >> 44) & 992) AS Dimension,
              length(data) AS Bytes FROM chunk
            WHERE X BETWEEN $p0 AND $p1 AND Y BETWEEN $p2 AND $p3 AND Z BETWEEN $p4 AND $p5
              AND ($p6 IS NULL OR Dimension=$p6)
            ORDER BY position LIMIT 501 OFFSET $p7
            """, from?[0] ?? 0, to?[0] ?? 4194303, from?[1] ?? 0, to?[1] ?? 511, from?[2] ?? 0, to?[2] ?? 4194303,
            dimension, Math.Max(0, offset));
        return SaveDatabase.Read(command, token);
    }, token);

    public SaveResult Chunk(int[] xyz, CancellationToken token) => Read(db =>
    {
        byte[] game = SaveDatabase.GameData(db);
        new SaveFormat(game).RequireSupported();
        long key = ChunkKey(xyz);
        using var command = db.Command("SELECT data FROM chunk WHERE position=$p0", key);
        byte[] bytes = command.ExecuteScalar() as byte[] ?? throw new KeyNotFoundException(string.Join(' ', xyz));
        var chunk = ChunkDataParser.Parse(bytes, BlockRegistry.FromGamedata(game), key);
        var result = new SaveResult("Kind", "Code", "Value");
        foreach (var item in chunk.BlockCounts) result.Add("Block", item.Key, item.Value);
        foreach (var e in chunk.Entities) result.Add("Entity", e.Species, e.FieldsSummary);
        foreach (var e in chunk.BlockEntities) result.Add("BlockEntity", e.TypeName, string.Join("\n", e.Fields));
        // Vintage Story looks up its two-dimensional map records by X and Z, across dimensions.
        long mapColumn = ChunkKey(xyz[0], 0, xyz[2]);
        long region = ChunkKey(xyz[0] / 16, 0, xyz[2] / 16);
        using var map = db.Command("SELECT EXISTS(SELECT 1 FROM mapchunk WHERE position=$p0), EXISTS(SELECT 1 FROM mapregion WHERE position=$p1)", mapColumn, region);
        using var r = map.ExecuteReader(); r.Read();
        result.Add("mapchunk", mapColumn, r.GetInt32(0));
        result.Add("mapregion", region, r.GetInt32(1));
        return result;
    }, token);

    public void DeleteChunk(int[] xyz, bool regenerateColumn, CancellationToken token)
        => Change((regenerateColumn ? "regenerate column " : "delete chunk ") + string.Join(' ', xyz), db =>
        {
            new SaveFormat(SaveDatabase.GameData(db)).RequireSupported();
            long key = ChunkKey(xyz);
            var tables = SaveDatabase.Tables(db);
            int total = 0;
            foreach (var name in new[] { "chunk", "stagechunk", "mapchunk", "stagemapchunk" }.Where(tables.Contains))
            {
                if (name.Contains("mapchunk") && (!regenerateColumn || (key & DimensionMask) != 0)) continue;
                var predicate = regenerateColumn ? $"(position & {ColumnMask})=$p0" : "position=$p0";
                using var cmd = db.Command($"DELETE FROM {name} WHERE {predicate}", regenerateColumn ? key & ColumnMask : key);
                total += cmd.ExecuteNonQuery();
            }
            if (total == 0) throw new KeyNotFoundException(string.Join(' ', xyz));
            return total;
        }, token);

    public sealed record RecordPackage(int Schema, string Kind, string Key, string GameVersion, string Registry, byte[] Data);
    private static string RegistryIdentity(WireMessage game)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var item in game.Fields().Where(f => f is { Number: 11, Wire: 2 }))
        {
            var entry = new WireMessage(game.Payload(item));
            if (entry.Text(1) is "BlockIDs" or "ItemIDs") hash.AppendData(entry.Message(2));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    public byte[] ExportRecord(string kind, string id, CancellationToken token) => Read(db =>
    {
        var format = new SaveFormat(SaveDatabase.GameData(db));
        byte[] data;
        if (kind == "player") data = PlayerBlob(db, id);
        else if (kind == "chunk")
        {
            int[] xyz = ParseCoordinates(id, allowDimension: true);
            using var cmd = db.Command("SELECT data FROM chunk WHERE position=$p0", ChunkKey(xyz));
            data = cmd.ExecuteScalar() as byte[] ?? throw new KeyNotFoundException(id);
        }
        else throw new ArgumentException(nameof(kind));
        return JsonSerializer.SerializeToUtf8Bytes(new RecordPackage(1, kind, id, format.Version, RegistryIdentity(format.Game), data));
    }, token);

    public void ImportRecord(string kind, byte[] json, CancellationToken token) => Change("import " + kind, db =>
    {
        var pkg = JsonSerializer.Deserialize<RecordPackage>(json) ?? throw new InvalidDataException();
        var format = new SaveFormat(SaveDatabase.GameData(db));
        format.RequireSupported();
        if (pkg.Schema != 1 || pkg.Kind != kind || pkg.GameVersion != format.Version || pkg.Registry != RegistryIdentity(format.Game))
            throw new InvalidDataException("Game version or block/item mappings differ.");
        var wire = new WireMessage(pkg.Data);
        if (!wire.Fields().Any() || !wire.Fields().All(f => f.Number > 0)) throw new InvalidDataException();
        if (kind == "player")
        {
            if (wire.Text(1) != pkg.Key || string.IsNullOrWhiteSpace(pkg.Key)) throw new InvalidDataException("Player UID mismatch.");
            using var existing = db.Command("UPDATE playerdata SET data=$p0 WHERE playeruid=$p1", pkg.Data, pkg.Key);
            if (existing.ExecuteNonQuery() > 0) return 1;
            using var insert = db.Command("INSERT INTO playerdata(playeruid,data) VALUES($p0,$p1)", pkg.Key, pkg.Data);
            return insert.ExecuteNonQuery();
        }
        if (kind != "chunk") throw new ArgumentException(nameof(kind));
        var xyz = ParseCoordinates(pkg.Key, allowDimension: true);
        using var chunk = db.Command("INSERT INTO chunk(position,data) VALUES($p0,$p1) ON CONFLICT(position) DO UPDATE SET data=excluded.data",
            ChunkKey(xyz), pkg.Data);
        return chunk.ExecuteNonQuery();
    }, token);
}
