using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using VSCore;

namespace LauncherGo.SaveEditor;

public sealed record MapMarker(string Name, int X, int Y, int Z);
public sealed record MapAnalysis(byte[] Png, SaveResult Matches, int Scanned, int Reused, int OriginX, int OriginZ, int Scale, long MatchesFound);
public enum MapLayer { Surface, Slice, Blocks, Entities, Items, Distribution }

public sealed partial class SaveSession
{
    private sealed record MapObject(string Kind, string Code, double X, double Y, double Z, int Count);
    private sealed record ChunkTile(byte[] Height, ushort[] Top, Dictionary<ushort, int> Counts, List<MapObject> Objects);

    private SqliteConnection OpenCache()
    {
        Directory.CreateDirectory(BackupDirectory);
        var db = SaveDatabase.Open(Path.Combine(BackupDirectory, "map-v1.sqlite"), SqliteOpenMode.ReadWriteCreate);
        using var cmd = db.Command("""
            CREATE TABLE IF NOT EXISTS tiles(pos INTEGER PRIMARY KEY,hash BLOB,tile BLOB,cells BLOB);
            CREATE TABLE IF NOT EXISTS markers(name TEXT PRIMARY KEY,x INTEGER,y INTEGER,z INTEGER)
            """);
        cmd.ExecuteNonQuery();
        return db;
    }

    public void SetMarker(MapMarker marker, bool remove)
    {
        if (string.IsNullOrWhiteSpace(marker.Name)) throw new ArgumentException("Marker name required.");
        lock (_gate)
        {
            using var db = OpenCache();
            using var cmd = remove ? db.Command("DELETE FROM markers WHERE name=$p0", marker.Name) :
                db.Command("INSERT OR REPLACE INTO markers VALUES($p0,$p1,$p2,$p3)", marker.Name, marker.X, marker.Y, marker.Z);
            cmd.ExecuteNonQuery();
        }
    }

    public SaveResult Markers(CancellationToken token)
    {
        lock (_gate)
        {
            using var db = OpenCache();
            using var cmd = db.Command("SELECT name,X,Y,Z FROM markers ORDER BY name");
            return SaveDatabase.Read(cmd, token);
        }
    }

    public MapAnalysis Analyze(MapLayer layer, int yLevel, string filter, CancellationToken token, IProgress<int>? progress = null, long offset = 0)
        => Read(db =>
    {
        using var snapshot = db.BeginTransaction(deferred: true);
        var game = SaveDatabase.GameData(db);
        var format = new SaveFormat(game);
        format.RequireSupported();
        var blocks = BlockRegistry.FromGamedata(game);
        var items = ItemRegistry.FromGamedata(game);
        var registry = RegistryIdentity(format.Game);
        string overworld = $"(position & {DimensionMask})=0";
        using var bounds = db.Command($"SELECT min(position & 4194303),max(position & 4194303),min((position >> 27)&4194303),max((position >> 27)&4194303),count(*) FROM chunk WHERE {overworld}");
        int minX, minZ, spanX, spanZ, total;
        using (var r = bounds.ExecuteReader())
        {
            r.Read(); total = r.GetInt32(4);
            if (total == 0) throw new InvalidDataException("No generated chunks in the overworld.");
            minX = r.GetInt32(0) * 32; minZ = r.GetInt32(2) * 32;
            spanX = r.GetInt32(1) * 32 - minX + 32; spanZ = r.GetInt32(3) * 32 - minZ + 32;
        }
        int scale = Math.Max(1, (Math.Max(spanX, spanZ) + 1023) / 1024);
        int w = (spanX + scale - 1) / scale, h = (spanZ + scale - 1) / scale;
        int[] heights = Enumerable.Repeat(int.MinValue, w * h).ToArray();
        byte[] rgba = new byte[w * h * 4];
        var totals = new Dictionary<ushort, long>();
        var density = layer == MapLayer.Distribution && filter.Length > 0 ? new long[w * h] : null;
        var result = new SaveResult("Kind", "Code", "X", "Y", "Z", "Count");
        long hits = 0;
        bool Match(string code) => code.Contains(filter, StringComparison.OrdinalIgnoreCase);
        var colors = new Dictionary<ushort, int>();
        int Color(ushort id)
        {
            if (id == 0) return 0x202431;
            if (!colors.TryGetValue(id, out var rgb)) colors[id] = rgb = MaterialColor(blocks.CodeOf(id) ?? "#" + id);
            return rgb;
        }
        void Pixel(int x, int z, int height, int rgb)
        {
            if (x < minX || z < minZ || x >= minX + spanX || z >= minZ + spanZ) return;
            int p = (z - minZ) / scale * w + (x - minX) / scale;
            if (height < heights[p]) return;
            heights[p] = height;
            rgba[p * 4] = (byte)(rgb >> 16); rgba[p * 4 + 1] = (byte)(rgb >> 8);
            rgba[p * 4 + 2] = (byte)rgb; rgba[p * 4 + 3] = 255;
        }
        void Hit(string kind, string code, double x, double y, double z, long count)
        {
            if (hits++ >= offset)
            {
                if (result.Rows.Count < 2000) result.Add(kind, code, x, y, z, count);
                else result.Truncated = true;
            }
            Pixel((int)x, (int)z, int.MaxValue - 1, 0xFFAD39);
        }
        using var cache = OpenCache();
        using var cacheBatch = cache.BeginTransaction();
        using var compressed = new ZstdSharp.Compressor(1);
        using var decompress = new ZstdSharp.Decompressor();
        using var command = db.Command($"SELECT position,data FROM chunk WHERE {overworld} ORDER BY position");
        using var reader = command.ExecuteReader();
        int scanned = 0, reused = 0;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            long key = reader.GetInt64(0);
            var (cx, cy, cz) = ChunkPosHelper.DecodeIndex((ulong)key);
            int ox = cx * 32, oy = cy * 32, oz = cz * 32;
            byte[] data = (byte[])reader[1];
            var digest = SHA256.HashData(data);
            using var cached = cache.Command("SELECT tile FROM tiles WHERE pos=$p0 AND hash=$p1", key, digest);
            byte[]? tileBytes = cached.ExecuteScalar() as byte[];
            ChunkTile tile;
            ushort[]? cells = null;
            if (tileBytes != null && JsonSerializer.Deserialize<CachedTile>(tileBytes) is { } stored && stored.Registry == registry)
            { tile = stored.Tile; reused++; }
            else
            {
                cells = ChunkBlockDecoder.DecodeChunkBlocksMergedOnePass(data);
                tile = BuildTile(data, cells, key, ox, oy, oz, blocks, items);
                var packed = compressed.Wrap(MemoryMarshal.AsBytes(cells.AsSpan())).ToArray();
                using var store = cache.Command("INSERT OR REPLACE INTO tiles VALUES($p0,$p1,$p2,$p3)",
                    key, digest, JsonSerializer.SerializeToUtf8Bytes(new CachedTile(registry, tile)), packed);
                store.ExecuteNonQuery();
            }
            bool slice = layer == MapLayer.Slice;
            bool search = layer == MapLayer.Blocks && filter.Length > 0 && tile.Counts.Keys.Any(id => Match(blocks.CodeOf(id) ?? "#" + id));
            if ((slice && yLevel >= oy && yLevel < oy + 32 || search) && cells == null)
            {
                using var get = cache.Command("SELECT cells FROM tiles WHERE pos=$p0", key);
                byte[] packed = (byte[])get.ExecuteScalar()!;
                cells = MemoryMarshal.Cast<byte, ushort>(decompress.Unwrap(packed, 65536)).ToArray();
            }
            for (int i = 0; i < 1024; i++)
            {
                int x = ox + i % 32, z = oz + i / 32;
                if (slice && yLevel >= oy && yLevel < oy + 32)
                {
                    ushort id = cells![i + (yLevel - oy) * 1024];
                    Pixel(x, z, yLevel, Color(id));
                    totals[id] = totals.GetValueOrDefault(id) + 1;
                }
                else if (!slice && tile.Height[i] != 255)
                    Pixel(x, z, oy + tile.Height[i], Color(tile.Top[i]));
            }
            if (search)
            {
                var ids = tile.Counts.Keys.Where(id => Match(blocks.CodeOf(id) ?? "#" + id)).ToHashSet();
                for (int i = 0; i < cells!.Length; i++)
                    if (ids.Contains(cells[i]))
                    {
                        var (x, y, z) = ChunkPosHelper.Unpack(i);
                        Hit("Block", blocks.CodeOf(cells[i]) ?? "#" + cells[i], ox + x, oy + y, oz + z, 1);
                    }
            }
            foreach (var o in tile.Objects)
                if (((layer == MapLayer.Entities && o.Kind != "Item") || (layer == MapLayer.Items && o.Kind == "Item")) && Match(o.Code))
                    Hit(o.Kind, o.Code, o.X, o.Y, o.Z, o.Count);
            if (!slice)
                foreach (var (id, count) in tile.Counts) totals[id] = totals.GetValueOrDefault(id) + count;
            if (density != null)
            {
                long count = tile.Counts.Where(kv => Match(blocks.CodeOf(kv.Key) ?? "#" + kv.Key)).Sum(kv => kv.Value);
                if (count > 0)
                    for (int z = (oz - minZ) / scale; z <= (oz + 31 - minZ) / scale; z++)
                        for (int x = (ox - minX) / scale; x <= (ox + 31 - minX) / scale; x++) density[z * w + x] += count;
            }
            if (++scanned % 32 == 0) progress?.Report(scanned * 100 / total);
        }
        cacheBatch.Commit();
        if (density != null && density.Max() is > 0 and var peak)
            for (int i = 0; i < density.Length; i++)
                if (density[i] > 0)
                {
                    double intensity = Math.Log(1 + density[i]) / Math.Log(1 + peak);
                    Pixel(minX + i % w * scale, minZ + i / w * scale, int.MaxValue - 1,
                        (255 << 16) | ((int)(220 - 155 * intensity) << 8) | 50);
                }
        if (layer is MapLayer.Surface or MapLayer.Slice or MapLayer.Distribution)
            foreach (var (id, count) in totals.OrderByDescending(kv => kv.Value))
            {
                string code = blocks.CodeOf(id) ?? "#" + id;
                if (Match(code)) result.Add("Block", code, null, null, null, count);
            }
        foreach (var row in Markers(token).Rows)
        {
            int x = Convert.ToInt32(row[1]), z = Convert.ToInt32(row[3]);
            for (int d = -3; d <= 3; d++) { Pixel(x + d * scale, z, int.MaxValue, 0xFF4488); Pixel(x, z + d * scale, int.MaxValue, 0xFF4488); }
        }
        progress?.Report(100);
        return new MapAnalysis(PngEncoder.Encode(w, h, rgba), result, scanned, reused, minX, minZ, scale, hits);
    }, token);

    private sealed record CachedTile(string Registry, ChunkTile Tile);

    private static ChunkTile BuildTile(byte[] data, ushort[] cells, long key, int ox, int oy, int oz, BlockRegistry blocks, ItemRegistry items)
    {
        var height = Enumerable.Repeat((byte)255, 1024).ToArray();
        var top = new ushort[1024];
        var counts = new Dictionary<ushort, int>();
        for (int i = 0; i < cells.Length; i++)
        {
            ushort id = cells[i];
            counts[id] = counts.GetValueOrDefault(id) + 1;
            if (id == 0) continue;
            height[i % 1024] = (byte)(i / 1024); top[i % 1024] = id;
        }
        var objects = new List<MapObject>();
        var wire = new WireMessage(data);
        foreach (var f in wire.Fields().Where(f => f.Wire == 2 && f.Number is 6 or 8))
        {
            var payload = wire.Payload(f);
            double x = ox, y = oy, z = oz;
            List<InventoryInfo> inventories;
            if (f.Number == 6)
            {
                var e = ChunkDataParser.ParseEntity(payload);
                var coords = EntityPositionCodec.Locate(payload, ox, oy, oz);
                bool exact = coords.Count > 0 && EntityPositionCodec.AllAgree(coords);
                if (exact) (x, y, z) = (coords[0].X, coords[0].Y, coords[0].Z);
                objects.Add(new(exact ? "Entity" : "Entity (chunk origin)", e.Species ?? "?", x, y, z, 1));
                inventories = InventoryParser.ParseEntity(payload, new EntityInfo { Species = e.Species, Position = key }, blocks, items);
            }
            else
            {
                var e = ChunkDataParser.ParseBlockEntity(payload);
                var fields = e.Fields;
                x = fields.FirstOrDefault(a => a.Key == "posx")?.IntValue ?? ox;
                y = fields.FirstOrDefault(a => a.Key == "posy")?.IntValue ?? oy;
                z = fields.FirstOrDefault(a => a.Key == "posz")?.IntValue ?? oz;
                objects.Add(new("BlockEntity", e.TypeName ?? "?", x, y, z, 1));
                inventories = InventoryParser.ParseBlockEntity(payload, new BlockEntityInfo { Type = e.TypeName, Position = key }, blocks, items);
            }
            foreach (var inv in inventories)
                foreach (var item in inv.Items) objects.Add(new("Item", item.DisplayCode, x, y, z, item.Count));
        }
        return new(height, top, counts, objects);
    }

    private static int MaterialColor(string code)
    {
        if (code.Contains("air")) return 0x202431;
        if (code.Contains("water")) return 0x467BA2;
        if (code.Contains("snow") || code.Contains("ice")) return 0xD3DFE4;
        if (code.Contains("sand") || code.Contains("gravel")) return 0xBEAA83;
        if (code.Contains("grass") || code.Contains("leaves") || code.Contains("forest")) return 0x688A50;
        if (code.Contains("soil") || code.Contains("log")) return 0x866748;
        if (code.Contains("rock")) return 0x8A8586;
        uint hash = 2166136261;
        foreach (char c in code) hash = (hash ^ c) * 16777619;
        return (int)(hash & 0x7F7F7F) | 0x404040;
    }
}
