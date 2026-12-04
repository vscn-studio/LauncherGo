using System.Globalization;
using Microsoft.Data.Sqlite;
using VSCore;

namespace LauncherGo.SaveEditor;

public sealed partial class SaveSession
{
    public SaveResult Overview(CancellationToken token) => Read(db =>
    {
        var result = new SaveResult("Field", "Value");
        result.Add("File", Source);
        result.Add("Bytes", new FileInfo(Current).Length);
        var tables = SaveDatabase.Tables(db);
        foreach (string name in tables)
        {
            using var count = db.Command($"SELECT count(*) FROM {SaveDatabase.Identifier(name)}");
            result.Add(name, count.ExecuteScalar());
        }
        if (!tables.Contains("gamedata")) return result;
        var game = SaveDatabase.GameData(db);
        var format = new SaveFormat(game);
        result.Add("LastSavedGameVersion", format.Version);
        if (!format.Supported) return result;
        foreach (var row in WorldFields(format).Rows) result.Add(row[0], row[1]);
        foreach (var entry in format.Game.Fields().Where(f => f is { Number: 11, Wire: 2 }))
        {
            var key = new WireMessage(format.Game.Payload(entry)).Text(1);
            if (key.Length > 0) result.Add("ModData", key);
        }
        var codes = BlockRegistry.FromGamedata(game).Codes.Concat(ItemRegistry.FromGamedata(game).Codes);
        foreach (var group in codes.Where(c => c.Contains(':')).GroupBy(c => c[..c.IndexOf(':')]).OrderBy(g => g.Key))
            result.Add("RegistryDomain", $"{group.Key} ({group.Count()})");
        return result;
    }, token);

    private static SaveResult WorldFields(SaveFormat format)
    {
        var game = format.Game;
        var result = new SaveResult("Field", "Value", "Type");
        result.Add("WorldName", game.Text(13), "text");
        result.Add("Seed", (int)(game.Number(7) ?? 0), "int32");
        result.Add("TotalGameSeconds", game.Number(12) ?? 0L, "int64");
        var spawn = new WireMessage(game.Message(40));
        result.Add("DefaultSpawn", string.Join(" ", Enumerable.Range(1, 3).Select(n => spawn.Number(n)?.ToString() ?? "—")), "X Y Z");
        result.Add("MapSize", $"{game.Number(1)} × {game.Number(2)} × {game.Number(3)}", "blocks");
        result.Add("WorldType", game.Text(30), "text");
        result.Add("PlayStyle", game.Text(29), "text");
        result.Add("CreatedGameVersion", game.Text(18), "text");
        result.Add("CreatedWorldGenVersion", game.Number(39), "int32");
        if (format.Is123) result.Add("SeedWorldgen", (int)(game.Number(41) ?? 0), "int32");
        return result;
    }

    public SaveResult World(CancellationToken token) => Read(db =>
    {
        var data = SaveDatabase.GameData(db);
        var format = new SaveFormat(data);
        format.RequireSupported();
        var result = WorldFields(format);
        var settings = WorldSettings.Parse(data);
        foreach (var s in settings.Settings) result.Add("config." + s.Name, s.Value, s.KindName);
        if (settings.Warning != null) result.Add("Warning", settings.Warning, "");
        return result;
    }, token);

    public void EditWorld(string name, string value, CancellationToken token) => Change(name, db =>
    {
        var old = SaveDatabase.GameData(db);
        var format = new SaveFormat(old);
        format.RequireSupported();
        byte[] changed;
        if (name == "TotalGameSeconds")
        {
            var seconds = long.Parse(value, CultureInfo.InvariantCulture);
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(value));
            changed = format.Game.SetNumber(12, seconds);
        }
        else if (name == "DefaultSpawn")
        {
            int[] xyz = ParseCoordinates(value);
            var game = format.Game;
            if (xyz.Where((v, i) => v < 0 || v >= game.Number(i + 1)).Any()) throw new ArgumentOutOfRangeException(nameof(value));
            byte[] spawn = game.Message(40);
            for (int i = 0; i < 3; i++) spawn = new WireMessage(spawn).SetNumber(i + 1, xyz[i]);
            changed = game.SetMessage(40, spawn);
        }
        else
        {
            var field = WorldSettings.Parse(old).Settings.SingleOrDefault(s => "config." + s.Name == name)
                ?? throw new ArgumentException("Choose a world configuration field, TotalGameSeconds or DefaultSpawn.");
            if (!WorldSettingEdit.TrySetValue(old, field, value, out changed, out _, out string? error))
                throw new InvalidDataException(error);
        }
        using var cmd = db.Command("UPDATE gamedata SET data=$p0 WHERE savegameid=(SELECT min(savegameid) FROM gamedata)", changed);
        return cmd.ExecuteNonQuery();
    }, token);

    public static int[] ParseCoordinates(string text, bool allowDimension = false)
    {
        var values = text.Split([' ', ',', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (values.Length != 3 && (!allowDimension || values.Length != 4))
            throw new FormatException(allowDimension ? "X Y Z [dimension]" : "X Y Z");
        return values.Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
    }
}
