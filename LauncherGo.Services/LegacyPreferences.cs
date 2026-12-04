using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

internal static class LegacyPreferences
{
    private static readonly string[] OldKeys = ["Robot", "TcpGateway", "OpenServerQuery", "AutoStartRobotOnLaunch",
        "AutoStartGatewayOnLaunch", "AutoStartOpenApiOnLaunch", "AutoStartOpenServerQueryOnLaunch"];

    internal static bool NeedsUpgrade(string json) =>
        OldKeys.Any(key => json.Contains("\"" + key + "\"", StringComparison.OrdinalIgnoreCase));

    // Called inside the preferences file update. A retry may find one of the extension files already committed.
    internal static string? Upgrade(string path, string json)
    {
        if (!NeedsUpgrade(json)) return null;
        var options = new JsonNodeOptions { PropertyNameCaseInsensitive = true };
        if (JsonNode.Parse(json, options) is not JsonObject legacy || !OldKeys.Any(legacy.ContainsKey)) return null;
        var root = LauncherPathHelper.GetWorkspaceRootOrDefault((string?)legacy["WorkspaceRoot"]);
        WriteOnce(path + ".v2.bak", temp => File.Copy(path, temp));

        void Migrate(string id, string key, string autoStart, Action<JsonObject>? convert = null)
        {
            var target = Path.Combine(root, "extensions", "data", id, "settings.json");
            if (legacy[key] is not JsonObject settings || File.Exists(target)) return;
            settings["AutoStart"] = (bool?)legacy[autoStart] ?? false;
            convert?.Invoke(settings);
            WriteOnce(target, temp => File.WriteAllText(temp, settings.ToJsonString()));
        }

        Migrate("gateway", "TcpGateway", "AutoStartGatewayOnLaunch");
        Migrate("qqbot", "Robot", "AutoStartRobotOnLaunch", settings =>
        {
            foreach (var key in new[] { "BoundGroupIds", "SuperUsers" })
            {
                if (settings[key + "Text"] is not JsonValue text) continue;
                var ids = text.GetValue<string>().Split([',', ';', '，', '；', '\r', '\n', '\t', ' '], StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => long.TryParse(s, CultureInfo.InvariantCulture, out var id) ? id : 0).Where(id => id > 0).Distinct();
                settings[key] = JsonSerializer.SerializeToNode(ids);
                settings.Remove(key + "Text");
            }
            var database = (string?)settings["DatabasePath"];
            settings["DatabasePath"] = Path.GetFullPath(string.IsNullOrWhiteSpace(database) ? Path.Combine("qqbot", "vs2qq.db") : database, root);
        });
        foreach (var key in OldKeys) legacy.Remove(key);
        return legacy.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static void WriteOnce(string target, Action<string> write)
    {
        if (File.Exists(target)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            write(temp);
            try { File.Move(temp, target); }
            catch (IOException) when (File.Exists(target)) { }
        }
        finally { File.Delete(temp); }
    }
}
