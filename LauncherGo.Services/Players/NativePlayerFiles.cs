using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Models;
using Microsoft.Data.Sqlite;

namespace LauncherGo.Services.Players;

internal sealed record NativePlayer(string Uid, string Name, DateTime? First, DateTime? Last);

internal static class NativePlayerFiles
{
    internal static readonly StringComparer Paths = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private static readonly JsonDocumentOptions GameJson = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    internal static IEnumerable<string> Profiles(InstanceProfile profile)
    {
        var root = Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), "Playerdata");
        foreach (var name in new[] { "playerdata.json", "playersbanned.json", "playerswhitelisted.json" })
        {
            var path = Path.Combine(root, name);
            if (File.Exists(path)) yield return path;
        }
    }

    internal static IEnumerable<string> Saves(InstanceProfile profile)
    {
        var root = WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath);
        var files = new HashSet<string>(Paths);
        foreach (var directory in new[] { Path.Combine(root, "Saves"), profile.SaveDirectory }.Where(s => !string.IsNullOrWhiteSpace(s)))
        {
            var full = Path.GetFullPath(directory, root);
            if (Directory.Exists(full)) files.UnionWith(Directory.EnumerateFiles(full, "*.vcdbs"));
        }
        void Include(string? path)
        {
            if (!string.IsNullOrWhiteSpace(path) && Path.GetExtension(path).Equals(".vcdbs", StringComparison.OrdinalIgnoreCase))
                files.Add(Path.GetFullPath(path, root));
        }
        Include(profile.ActiveSaveFile);
        var config = Path.Combine(root, "serverconfig.json");
        if (File.Exists(config)) Include(ReadNode(config)?["WorldConfig"]?["SaveFileLocation"]?.GetValue<string>());
        return files.Where(path => File.Exists(path) && !IsBackup(path));
    }

    private static bool IsBackup(string path)
    {
        var target = new FileInfo(path).ResolveLinkTarget(true)?.FullName ?? path;
        return target.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part =>
            part.Equals("Backups", StringComparison.OrdinalIgnoreCase) || part.Equals("LauncherGoManagedBackups", StringComparison.OrdinalIgnoreCase));
    }

    private static JsonNode? ReadNode(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return JsonNode.Parse(file, new JsonNodeOptions { PropertyNameCaseInsensitive = true }, GameJson);
    }

    private static JsonArray Records(string path) => ReadNode(path) as JsonArray ?? throw new InvalidDataException(ServiceMessages.Format("NativePlayerFilesInvalidPlayerProfileFormat", path));

    internal static IEnumerable<NativePlayer> ReadPlayers(string path)
    {
        static DateTime? Date(JsonNode? value) => DateTime.TryParse(value?.ToString(), CultureInfo.CurrentCulture,
            DateTimeStyles.AssumeUniversal, out var time) ? time : null;
        foreach (var item in Records(path).OfType<JsonObject>())
        {
            if (item["PlayerUID"]?.GetValue<string>() is not { Length: > 0 } uid) continue;
            yield return new(uid, (item["LastKnownPlayername"] ?? item["PlayerName"])?.ToString() ?? uid,
                Date(item["FirstJoinDate"]), Date(item["LastJoinDate"]));
        }
    }

    internal static SqliteConnection OpenSave(string path, bool write = false)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = write ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly, Pooling = false
        }.ToString());
        try { connection.Open(); return connection; }
        catch { connection.Dispose(); throw; }
    }

    internal static IEnumerable<string> ReadSaveUids(string path)
    {
        using var connection = OpenSave(path);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_schema WHERE type='table' AND name='playerdata'";
        if (command.ExecuteScalar() == null) yield break;
        command.CommandText = "SELECT DISTINCT playeruid FROM playerdata WHERE playeruid IS NOT NULL AND playeruid <> ''";
        using var reader = command.ExecuteReader();
        while (reader.Read()) yield return reader.GetString(0);
    }

    internal static void DeleteFromProfile(string path, string uid)
    {
        var records = Records(path);
        foreach (var item in records.OfType<JsonObject>().Where(p => p["PlayerUID"]?.ToString() == uid).ToArray())
            records.Remove(item);
        AtomicWrite(path, records.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    internal static void AtomicWrite(string path, string json)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temp, json); File.Move(temp, path, true); }
        finally { File.Delete(temp); }
    }
}
