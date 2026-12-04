using System.Globalization;
using Microsoft.Data.Sqlite;
using VSCore;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    public SaveResult Players(CancellationToken token) => Read(db =>
    {
        var format = new SaveFormat(SaveDatabase.GameData(db));
        var result = new SaveResult("UUID", "Name", "Bytes");
        using var cmd = db.Command("SELECT playeruid,data FROM playerdata ORDER BY playeruid");
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            byte[] bytes = (byte[])reader[1];
            result.Add(reader.GetString(0), format.Supported ? PlayerDataParser.Parse(bytes, 0).CustomName : null, bytes.Length);
        }
        return result;
    }, token);

    private static byte[] PlayerBlob(SqliteConnection db, string uid)
    {
        using var command = db.Command("SELECT data FROM playerdata WHERE playeruid=$p0", uid);
        return command.ExecuteScalar() as byte[] ?? throw new KeyNotFoundException(uid);
    }

    private sealed record PlayerField(string Group, string Name, string Type, string Value, ChunkField? Field = null, ChunkField? EmptySlotParent = null);
    private sealed class Character(byte[] bytes, byte[] game)
    {
        private readonly WireMessage _wire = new(bytes);
        private readonly BlockRegistry _blocks = BlockRegistry.FromGamedata(game);
        private readonly ItemRegistry _items = ItemRegistry.FromGamedata(game);
        private readonly EntityRecord? _entity = PlayerDataParser.ParseEntityRecord(bytes);
        private readonly VSCore.PlayerData _player = PlayerDataParser.Parse(bytes, 0);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private bool HasPosition => _entity is { RawBytes.Length: >= 64, TypeName: "EntityPlayer" }
            && _entity.Version is { } v && (v.StartsWith("1.22.") || v.StartsWith("1.23."));
        private int PositionOffset => _entity!.RawBytes.Length - 64;

        internal IEnumerable<PlayerField> Fields()
        {
            yield return new("player", "UID", "text", _player.Uid ?? "");
            yield return new("player", "Name", "text", _player.CustomName ?? "");
            yield return new("player", "Deaths", "int", (_wire.Number(17) ?? 0).ToString(Inv));
            if (HasPosition)
            {
                var (x, y, z) = EntityPositionCodec.Read(_entity!.RawBytes, PositionOffset);
                yield return new("player", "Position", "X Y Z", FormattableString.Invariant($"{x:R} {y:R} {z:R}"));
            }
            if (_entity != null)
                foreach (var field in Describe("character", _entity.Fields)) yield return field;
            for (int i = 0; i < _player.Inventories.Count; i++)
            {
                var inv = _player.Inventories[i];
                string group = $"{i} · {inv.Name}";
                foreach (var field in Describe(group, ChunkDataParser.Flatten(inv.RootFields))) yield return field;
                // Vintage Story omits empty slots entirely. Derive them only from a fully parsed slots
                // tree and its declared capacity; preserve the original tree until a slot is filled.
                var slots = inv.RootFields.SingleOrDefault(f => f.Key == InventoryShape.Slots && f.Type == ChunkFieldType.Tree);
                if (slots is not { IsRawTree: false, HasTerminator: true } || !InventoryShape.IsSaneSlotCount(inv.SlotCount)) continue;
                var present = slots.Children.Select(f => f.Key).ToHashSet(StringComparer.Ordinal);
                for (int n = 0; n < inv.SlotCount; n++)
                {
                    string key = n.ToString(Inv);
                    if (present.Contains(key)) continue;
                    var empty = new ChunkField { Type = ChunkFieldType.ItemStack, Key = key, ItemStackIsNull = true };
                    yield return new(group, "slots." + key, "class id count", "0", empty, slots);
                }
            }
        }

        private IEnumerable<PlayerField> Describe(string group, IEnumerable<ChunkField> fields)
        {
            foreach (var f in fields.Where(f => !f.IsHeaderNoise && f.Type != ChunkFieldType.Opaque))
            {
                string value = f.ValueText;
                if (f.Type == ChunkFieldType.ItemStack)
                {
                    var code = f.ItemClass == 0 ? _blocks.CodeOf(f.ItemId) : _items.CodeOf(f.ItemId);
                    value = f.ItemStackIsNull ? "0" : $"{f.ItemClass} {f.ItemId} {f.StackSize}";
                    yield return new(group, f.DisplayPath, $"class id count · {code}", value, f);
                }
                else yield return new(group, f.DisplayPath, f.Type.ToString(), value, f);
            }
        }

        internal byte[] Set(string group, string path, string value)
        {
            if (group == "player" && path == "Position" && HasPosition)
            {
                var xyz = value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(x => double.Parse(x, Inv)).ToArray();
                if (xyz.Length != 3 || xyz.Any(x => !double.IsFinite(x))) throw new FormatException("X Y Z");
                // ServerWorldPlayerData reads this authoritative trailing EntityPos after EntityPlayer.FromBytes.
                var body = _entity!.RawBytes.ToArray();
                EntityPositionCodec.Write(body, PositionOffset, xyz[0], xyz[1], xyz[2]);
                return _wire.SetMessage(3, body);
            }
            var selected = Fields().Single(f => f.Group == group && f.Name == path);
            var field = selected.Field ?? throw new InvalidOperationException("Read-only field.");
            switch (field.Type)
            {
                case ChunkFieldType.Int32: ChunkDataEditor.SetInt(field, int.Parse(value, Inv)); break;
                case ChunkFieldType.Int64: ChunkDataEditor.SetInt(field, long.Parse(value, Inv)); break;
                case ChunkFieldType.Float:
                    float f = float.Parse(value, Inv);
                    if (!float.IsFinite(f)) throw new FormatException(value);
                    ChunkDataEditor.SetFloat(field, f); break;
                case ChunkFieldType.Double:
                    double d = double.Parse(value, Inv);
                    if (!double.IsFinite(d)) throw new FormatException(value);
                    ChunkDataEditor.SetDouble(field, d); break;
                case ChunkFieldType.String: ChunkDataEditor.SetString(field, value); break;
                case ChunkFieldType.Bool: ChunkDataEditor.SetBool(field, bool.Parse(value)); break;
                case ChunkFieldType.ItemStack:
                    if (value == "0")
                    {
                        if (selected.EmptySlotParent != null) return bytes;
                        field.Removed = true;
                    }
                    else
                    {
                        var stack = ParseCoordinates(value);
                        if (stack[0] is not (0 or 1) || (stack[0] == 0 ? _blocks.CodeOf(stack[1]) : _items.CodeOf(stack[1])) == null || stack[2] < 1)
                            throw new FormatException("class id count");
                        field.ItemStackIsNull = false;
                        field.HasTerminator = true;
                        field.ItemClass = stack[0]; field.ItemId = stack[1]; field.StackSize = stack[2];
                        selected.EmptySlotParent?.Children.Add(field);
                    }
                    field.Dirty = true;
                    break;
                default: throw new NotSupportedException(field.Type.ToString());
            }
            if (group == "character") return _wire.SetMessage(3, ChunkDataEditor.SerializeEntity(_entity!));
            var index = int.Parse(group.Split(' ')[0], Inv);
            return PlayerDataParser.ReplaceInventoryBody(bytes, index, ChunkDataEditor.SerializeFields(_player.Inventories[index].RootFields));
        }
    }

    public SaveResult Player(string uid, CancellationToken token) => Read(db =>
    {
        var game = SaveDatabase.GameData(db);
        new SaveFormat(game).RequireSupported();
        var result = new SaveResult("Group", "Field", "Type", "Value");
        foreach (var f in new Character(PlayerBlob(db, uid), game).Fields()) result.Add(f.Group, f.Name, f.Type, f.Value);
        return result;
    }, token);

    public void EditPlayer(string uid, string group, string field, string value, CancellationToken token) =>
        Change($"player {uid} {group}.{field}", db =>
        {
            var game = SaveDatabase.GameData(db);
            new SaveFormat(game).RequireSupported();
            var old = PlayerBlob(db, uid);
            _ = new WireMessage(old).Fields().Count();
            var data = new Character(old, game).Set(group, field, value);
            using var cmd = db.Command("UPDATE playerdata SET data=$p0 WHERE playeruid=$p1", data, uid);
            return cmd.ExecuteNonQuery();
        }, token);

    public void DeletePlayer(string uid, CancellationToken token) => Change("delete player " + uid, db =>
    {
        using var cmd = db.Command("DELETE FROM playerdata WHERE playeruid=$p0", uid);
        return cmd.ExecuteNonQuery();
    }, token);
}
