using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

public sealed partial class InstanceServerConfigService(ILauncherPreferencesService? preferences = null) : IInstanceServerConfigService
{
    private static readonly JsonSerializerOptions JsonWriteOptions = new()
    {
        WriteIndented = true
    };

    public async Task<int> LoadPortAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
        ReadInt((await LoadRootAsync(profile, cancellationToken).ConfigureAwait(false))["Port"], 42420);

    public async Task<ServerCommonSettings> LoadServerSettingsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        var root = await LoadRootAsync(profile, cancellationToken);
        return new ServerCommonSettings
        {
            ServerName = ReadString(root["ServerName"], "Vintage Story Server"),
            ServerDescription = ReadNullableString(root["ServerDescription"]),
            ServerUrl = ReadNullableString(root["ServerUrl"]),
            Ip = ReadNullableString(root["Ip"]),
            Port = ReadInt(root["Port"], 42420),
            MaxClients = ReadInt(root["MaxClients"], 16),
            MaxClientsInQueue = ReadInt(root["MaxClientsInQueue"], 0),
            Password = ReadNullableString(root["Password"]),
            AdvertiseServer = ReadBool(root["AdvertiseServer"], false),
            WhitelistMode = ReadInt(root["WhitelistMode"], 0),
            Upnp = ReadBool(root["Upnp"], false),
            AllowPvP = ReadBool(root["AllowPvP"], true),
            AllowFireSpread = ReadBool(root["AllowFireSpread"], true),
            AllowFallingBlocks = ReadBool(root["AllowFallingBlocks"], true),
            PassTimeWhenEmpty = ReadBool(root["PassTimeWhenEmpty"], false),
            WarnClientsAfterAfkSeconds = ReadInt(root["WarnClientsAfterAfkSeconds"], 0),
            KickClientsAfterAfkSeconds = ReadInt(root["KickClientsAfterAfkSeconds"], 0),
            ClientConnectionTimeout = ReadInt(root["ClientConnectionTimeout"], 150),
            MaxChunkRadius = ReadInt(root["MaxChunkRadius"], 12),
            DieBelowDiskSpaceMb = ReadInt(root["DieBelowDiskSpaceMb"], 400),
            LogArchiveRetentionDays = Logging.GameLogArchives.ReadDays(profile.DirectoryPath),
            CorruptionProtection = ReadBool(root["CorruptionProtection"], true),
            RegenerateCorruptChunks = ReadBool(root["RegenerateCorruptChunks"], false),
            StartupCommands = ReadString(root["StartupCommands"], string.Empty),
            VerifyPlayerAuth = ReadBool(root["VerifyPlayerAuth"], true),
            ServerLanguage = ReadString(root["ServerLanguage"], ResolveDefaultServerLanguage()),
            DefaultRoleCode = StratumConfiguration.ReadDefaultRole(profile, ReadString(root["DefaultRoleCode"], "suplayer")),
            WelcomeMessage = ReadString(root["WelcomeMessage"], string.Empty)
        };
    }

    public async Task<WorldSettings> LoadWorldSettingsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        var root = await LoadRootAsync(profile, cancellationToken);
        var worldConfig = GetOrCreateObject(root, "WorldConfig");
        var worldRules = GetOrCreateObject(worldConfig, "WorldConfiguration");

        var mapSizeY = ReadNullableInt(worldConfig["MapSizeY"]) ?? ReadNullableInt(worldRules["worldHeight"]);
        return new WorldSettings
        {
            Seed = ReadString(worldConfig["Seed"], "123456789"),
            WorldName = ReadString(worldConfig["WorldName"], "A new world"),
            SaveFileLocation = ReadString(worldConfig["SaveFileLocation"], ResolveCurrentSaveFilePath(profile)),
            PlayStyle = ReadString(worldRules["playstyle"],
                ReadString(worldConfig["PlayStyle"], "surviveandbuild")),
            WorldType = ReadString(worldRules["worldtype"],
                ReadString(worldConfig["WorldType"], "standard")),
            WorldHeight = mapSizeY ?? 256
        };
    }

    public async Task<IReadOnlyList<WorldRuleValue>> LoadWorldRulesAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default) =>
        (await LoadWorldOptionsAsync(profile, cancellationToken)).Rules;

    public async Task SaveSettingsAsync(
        InstanceProfile profile,
        ServerCommonSettings serverSettings,
        WorldSettings worldSettings,
        IReadOnlyList<WorldRuleValue> rules,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(serverSettings.LogArchiveRetentionDays);
        var root = await LoadRootAsync(profile, cancellationToken);

        root["ServerName"] = string.IsNullOrWhiteSpace(serverSettings.ServerName)
            ? "Vintage Story Server"
            : serverSettings.ServerName.Trim();
        root["ServerDescription"] = string.IsNullOrWhiteSpace(serverSettings.ServerDescription)
            ? null
            : serverSettings.ServerDescription.Trim();
        root["ServerUrl"] = string.IsNullOrWhiteSpace(serverSettings.ServerUrl)
            ? null
            : serverSettings.ServerUrl.Trim();
        root["Ip"] = string.IsNullOrWhiteSpace(serverSettings.Ip) ? null : serverSettings.Ip.Trim();
        root["Port"] = Math.Clamp(serverSettings.Port, 1, 65535);
        root["MaxClients"] = Math.Max(1, serverSettings.MaxClients);
        root["MaxClientsInQueue"] = Math.Max(0, serverSettings.MaxClientsInQueue);
        root["Password"] = string.IsNullOrWhiteSpace(serverSettings.Password) ? null : serverSettings.Password;
        root["AdvertiseServer"] = serverSettings.AdvertiseServer;
        root["WhitelistMode"] = Math.Clamp(serverSettings.WhitelistMode, 0, 2);
        root["Upnp"] = serverSettings.Upnp;
        root["AllowPvP"] = serverSettings.AllowPvP;
        root["AllowFireSpread"] = serverSettings.AllowFireSpread;
        root["AllowFallingBlocks"] = serverSettings.AllowFallingBlocks;
        root["PassTimeWhenEmpty"] = serverSettings.PassTimeWhenEmpty;
        root["WarnClientsAfterAfkSeconds"] = Math.Max(0, serverSettings.WarnClientsAfterAfkSeconds);
        root["KickClientsAfterAfkSeconds"] = Math.Max(0, serverSettings.KickClientsAfterAfkSeconds);
        root["ClientConnectionTimeout"] = Math.Max(1, serverSettings.ClientConnectionTimeout);
        root["MaxChunkRadius"] = Math.Max(1, serverSettings.MaxChunkRadius);
        root["DieBelowDiskSpaceMb"] = Math.Max(-1, serverSettings.DieBelowDiskSpaceMb);
        root["CorruptionProtection"] = serverSettings.CorruptionProtection;
        root["RegenerateCorruptChunks"] = serverSettings.RegenerateCorruptChunks;
        root["StartupCommands"] = string.IsNullOrWhiteSpace(serverSettings.StartupCommands)
            ? string.Empty
            : serverSettings.StartupCommands.Trim();
        root["VerifyPlayerAuth"] = serverSettings.VerifyPlayerAuth;
        root["ServerLanguage"] = string.IsNullOrWhiteSpace(serverSettings.ServerLanguage)
            ? ResolveDefaultServerLanguage()
            : serverSettings.ServerLanguage.Trim();
        root["DefaultRoleCode"] = string.IsNullOrWhiteSpace(serverSettings.DefaultRoleCode)
            ? "suplayer"
            : serverSettings.DefaultRoleCode.Trim();
        root["WelcomeMessage"] = string.IsNullOrWhiteSpace(serverSettings.WelcomeMessage)
            ? string.Empty
            : serverSettings.WelcomeMessage;
        root["ModPaths"] ??= BuildDefaultModPaths(profile);

        var worldConfig = GetOrCreateObject(root, "WorldConfig");
        worldConfig["WorldName"] = string.IsNullOrWhiteSpace(worldSettings.WorldName) ? "A new world" : worldSettings.WorldName.Trim();
        var saveFile = string.IsNullOrWhiteSpace(worldSettings.SaveFileLocation)
            ? ResolveCurrentSaveFilePath(profile)
            : Path.GetFullPath(worldSettings.SaveFileLocation.Trim(), profile.DirectoryPath);
        worldConfig["SaveFileLocation"] = saveFile;
        bool generated = new FileInfo(saveFile) is { Exists: true, Length: > 0 };
        var worldRules = GetOrCreateObject(worldConfig, "WorldConfiguration");
        if (!generated)
        {
            worldConfig["Seed"] = string.IsNullOrWhiteSpace(worldSettings.Seed) ? "123456789" : worldSettings.Seed.Trim();
            worldConfig["PlayStyle"] = string.IsNullOrWhiteSpace(worldSettings.PlayStyle) ? "surviveandbuild" : worldSettings.PlayStyle.Trim();
            worldConfig["WorldType"] = string.IsNullOrWhiteSpace(worldSettings.WorldType) ? "standard" : worldSettings.WorldType.Trim();
            worldConfig["MapSizeY"] = Math.Clamp(worldSettings.WorldHeight ?? 256, 64, 2048);
            if (worldSettings.AppliedPreset?.Defaults is { } defaults)
                foreach (var (key, value) in defaults) worldRules[key] = value?.DeepClone();
            worldRules.Remove("playstyle");
            worldRules.Remove("worldtype");
            if (worldSettings.WorldHeight.HasValue)
                worldRules["worldHeight"] = Math.Clamp(worldSettings.WorldHeight.Value, 64, 2048);
        }

        foreach (var rule in rules)
        {
            if (rule.Value == null || generated && rule.Definition.OnlyDuringWorldCreate) continue;
            var normalizedValue = rule.Value.Trim();

            if (rule.Definition.Key.Equals("worldWidth", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(normalizedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var worldWidth))
            {
                root["MapSizeX"] = worldWidth;
                worldRules[rule.Definition.Key] = worldWidth;
                continue;
            }

            if (rule.Definition.Key.Equals("worldLength", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(normalizedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var worldLength))
            {
                root["MapSizeZ"] = worldLength;
                worldRules[rule.Definition.Key] = worldLength;
                continue;
            }

            worldRules[rule.Definition.Key] = rule.Definition.Type switch
            {
                WorldRuleType.Boolean when bool.TryParse(normalizedValue, out var value) => JsonValue.Create(value),
                WorldRuleType.Number when long.TryParse(normalizedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) => JsonValue.Create(value),
                WorldRuleType.Decimal when decimal.TryParse(normalizedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) => JsonValue.Create(value),
                WorldRuleType.Text or WorldRuleType.Choice => JsonValue.Create(rule.Value),
                _ => throw new InvalidDataException(ServiceMessages.Format("InstanceServerConfigInvalidValueFor", rule.Definition.Key, rule.Value))
            };
        }

        await SaveRootAsync(profile, root, cancellationToken);
        await Logging.GameLogArchives.SaveDaysAsync(profile.DirectoryPath, serverSettings.LogArchiveRetentionDays, cancellationToken);
    }

    public async Task<string> LoadRawJsonAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        var root = await LoadRootAsync(profile, cancellationToken);
        StratumConfiguration.MirrorAuthoritativeRoles(profile, root);
        return root.ToJsonString(JsonWriteOptions);
    }

    public Task SaveRawJsonAsync(
        InstanceProfile profile,
        string json,
        CancellationToken cancellationToken = default) => SaveJsonAsync(profile, json, false, cancellationToken);

    private async Task SaveJsonAsync(InstanceProfile profile, string json, bool importing, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException(ServiceMessages.Get("InstanceServerConfigTheJSONDocumentIsEmpty"));
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(ServiceMessages.Format("InstanceServerConfigJSONSyntaxError", ex.Message), ex);
        }

        if (node is not JsonObject root)
        {
            throw new InvalidOperationException(ServiceMessages.Get("InstanceServerConfigExpectedAJSONObjectAtTheRoot"));
        }

        var flatWorld = importing && root["WorldConfig"] is not JsonObject && !root.ContainsKey("ServerName") &&
            !root.ContainsKey("Port") && !root.ContainsKey("ModPaths");
        if (flatWorld)
        {
            // The game also exports world settings as a flat object (the
            // worldConfigAttributes format). Merge that form into the
            // profile's existing serverconfig instead of discarding server
            // settings such as ports, passwords and mod paths.
            var currentRoot = await LoadRootAsync(profile, cancellationToken);
            root = MergeFlatWorldConfig(currentRoot, root);
            root["ModPaths"] ??= BuildDefaultModPaths(profile);
            GetOrCreateObject(root, "WorldConfig")["SaveFileLocation"] = ResolveCurrentSaveFilePath(profile);
        }
        else if (importing)
            NormalizeImportedConfigPaths(profile, root);
        await SaveRootAsync(profile, root, cancellationToken, rejectRoleEdits: !flatWorld);
    }

    public async Task ImportRawJsonAsync(
        InstanceProfile profile,
        string jsonFilePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jsonFilePath))
        {
            throw new InvalidOperationException(ServiceMessages.Get("InstanceServerConfigSelectAConfigurationFileToImport"));
        }

        var fullPath = Path.GetFullPath(jsonFilePath.Trim());
        if (!File.Exists(fullPath))
        {
            throw new InvalidOperationException(ServiceMessages.Format("InstanceServerConfigConfigurationFileToImportNotFound", fullPath));
        }

        if (!Path.GetExtension(fullPath).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(ServiceMessages.Get("InstanceServerConfigSelectAJSONConfigurationFile"));
        }

        var rawJson = await File.ReadAllTextAsync(fullPath, cancellationToken);
        await SaveJsonAsync(profile, rawJson, true, cancellationToken);
    }

    private async Task<JsonObject> LoadRootAsync(InstanceProfile profile, CancellationToken cancellationToken)
    {
        var configPath = LauncherWorkspacePathHelper.ProfileConfigPath(profile);

        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException(ServiceMessages.Format("InstanceServerConfigConfigurationFileNotFound", configPath), configPath);
        }

        try
        {
            await using var stream = new FileStream(configPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var node = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
            return node as JsonObject
                   ?? throw new InvalidDataException(ServiceMessages.Format("InstanceServerConfigExpectedAJSONObjectAtTheRoot2", configPath));
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(ServiceMessages.Format("InstanceServerConfigCouldNotParseTheConfigurationTheOriginal", configPath), ex);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new IOException(ServiceMessages.Format("InstanceServerConfigCouldNotReadConfigurationFile", configPath, ex.Message), ex);
        }
    }

    private static async Task SaveRootAsync(InstanceProfile profile, JsonObject root, CancellationToken cancellationToken, bool rejectRoleEdits = false)
    {
        StratumConfiguration.MirrorAuthoritativeRoles(profile, root, rejectRoleEdits);
        var configPath = LauncherWorkspacePathHelper.ProfileConfigPath(profile);
        await ServerConfigFileIO.WriteAllTextAtomicAsync(
            configPath,
            root.ToJsonString(JsonWriteOptions),
            cancellationToken);
    }

    private static void NormalizeImportedConfigPaths(InstanceProfile profile, JsonObject root)
    {
        root["ModPaths"] = BuildDefaultModPaths(profile);
        var worldConfig = GetOrCreateObject(root, "WorldConfig");
        worldConfig["SaveFileLocation"] = ResolveCurrentSaveFilePath(profile);
    }

    private static JsonObject MergeFlatWorldConfig(JsonObject currentRoot, JsonObject imported)
    {
        var worldConfig = GetOrCreateObject(currentRoot, "WorldConfig");
        var worldRules = GetOrCreateObject(worldConfig, "WorldConfiguration");

        // Some tools wrap the flat attributes in WorldConfiguration without
        // including the rest of serverconfig.json. Accept that form too.
        var source = imported["WorldConfiguration"] as JsonObject ?? imported;
        foreach (var property in source)
        {
            if (property.Value is null)
            {
                worldRules[property.Key] = null;
                continue;
            }

            // World configuration exports use lower-case attribute names,
            // while serverconfig.json stores these metadata fields under
            // WorldConfig with PascalCase names.
            if (property.Key.Equals("playstyle", StringComparison.OrdinalIgnoreCase))
            {
                worldConfig["PlayStyle"] = property.Value.DeepClone();
                worldRules.Remove(property.Key);
                continue;
            }

            if (property.Key.Equals("worldtype", StringComparison.OrdinalIgnoreCase))
            {
                worldConfig["WorldType"] = property.Value.DeepClone();
                worldRules.Remove(property.Key);
                continue;
            }

            switch (property.Key)
            {
                case "Seed":
                case "WorldName":
                case "PlayStyle":
                case "WorldType":
                case "SaveFileLocation":
                case "MapSizeY":
                    worldConfig[property.Key] = property.Value.DeepClone();
                    break;
                case "worldWidth":
                    var width = CloneIntegerValue(property.Value);
                    SetRootMapSize(currentRoot, "MapSizeX", width);
                    worldRules[property.Key] = width.DeepClone();
                    break;
                case "worldLength":
                    var length = CloneIntegerValue(property.Value);
                    SetRootMapSize(currentRoot, "MapSizeZ", length);
                    worldRules[property.Key] = length.DeepClone();
                    break;
                case "worldHeight":
                    var height = CloneIntegerValue(property.Value);
                    worldConfig["MapSizeY"] = height.DeepClone();
                    worldRules[property.Key] = height;
                    break;
                default:
                    worldRules[property.Key] = property.Value.DeepClone();
                    break;
            }
        }

        return currentRoot;
    }

    private static void SetRootMapSize(JsonObject root, string key, JsonNode value)
    {
        root[key] = value.DeepClone();
    }

    private static JsonNode CloneIntegerValue(JsonNode value)
    {
        return int.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? JsonValue.Create(parsed)!
            : value.DeepClone();
    }

    private static JsonArray BuildDefaultModPaths(InstanceProfile profile)
    {
        var modPaths = new JsonArray { "Mods" };
        var profileModsPath = LauncherWorkspacePathHelper.NormalizePath(Path.Combine(profile.DirectoryPath, "Mods"));
        if (!string.IsNullOrWhiteSpace(profileModsPath))
        {
            modPaths.Add(profileModsPath);
        }

        return modPaths;
    }

    private static string ResolveCurrentSaveFilePath(InstanceProfile profile)
    {
        var activeSaveFile = LauncherWorkspacePathHelper.NormalizePath(profile.ActiveSaveFile);
        var saveRoot = LauncherWorkspacePathHelper.NormalizePath(profile.SaveDirectory);
        if (!string.IsNullOrWhiteSpace(activeSaveFile) &&
            LauncherWorkspacePathHelper.IsSameOrChildPath(activeSaveFile, saveRoot))
        {
            return activeSaveFile;
        }

        if (!string.IsNullOrWhiteSpace(saveRoot))
        {
            return Path.Combine(saveRoot, "default.vcdbs");
        }

        return Path.Combine(profile.DirectoryPath, "Saves", "default.vcdbs");
    }

    private static JsonObject GetOrCreateObject(JsonObject root, string propertyName)
    {
        if (root[propertyName] is JsonObject obj)
        {
            return obj;
        }

        var created = new JsonObject();
        root[propertyName] = created;
        return created;
    }

    private static string ReadString(JsonNode? node, string defaultValue)
    {
        return node?.GetValue<string>() ?? defaultValue;
    }

    private static string? ReadNullableString(JsonNode? node)
    {
        return node is null ? null : node.GetValue<string?>();
    }

    private static int ReadInt(JsonNode? node, int defaultValue)
    {
        if (node is null)
        {
            return defaultValue;
        }

        if (node.GetValueKind() == JsonValueKind.Number &&
            node is JsonValue numericValue &&
            numericValue.TryGetValue<int>(out var value))
        {
            return value;
        }

        if (node.GetValueKind() == JsonValueKind.String &&
            int.TryParse(node.GetValue<string>(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            return value;
        }

        return defaultValue;
    }

    private static int? ReadNullableInt(JsonNode? node)
    {
        if (node is null)
        {
            return null;
        }

        if (node.GetValueKind() == JsonValueKind.Number &&
            node is JsonValue numericValue &&
            numericValue.TryGetValue<int>(out var numeric))
        {
            return numeric;
        }

        if (node.GetValueKind() == JsonValueKind.String &&
            int.TryParse(node.GetValue<string>(), NumberStyles.Integer, CultureInfo.InvariantCulture, out numeric))
        {
            return numeric;
        }

        return null;
    }

    private static bool ReadBool(JsonNode? node, bool defaultValue)
    {
        if (node is null)
        {
            return defaultValue;
        }

        if (node.GetValueKind() == JsonValueKind.True || node.GetValueKind() == JsonValueKind.False)
        {
            return node.GetValue<bool>();
        }

        if (node.GetValueKind() == JsonValueKind.String &&
            bool.TryParse(node.GetValue<string>(), out var parsed))
        {
            return parsed;
        }

        return defaultValue;
    }

    private static string? ReadFlexibleString(JsonNode? node)
    {
        if (node is null)
        {
            return null;
        }

        return node.GetValueKind() switch
        {
            JsonValueKind.String => node.GetValue<string>(),
            JsonValueKind.True => bool.TrueString.ToLowerInvariant(),
            JsonValueKind.False => bool.FalseString.ToLowerInvariant(),
            JsonValueKind.Number => node.ToString(),
            _ => node.ToJsonString()
        };
    }

    private static string? ReadRuleFallbackValue(string key, JsonObject root, JsonObject worldConfig)
    {
        return key switch
        {
            "worldWidth" => ReadFlexibleString(root["MapSizeX"]) ?? ReadFlexibleString(worldConfig["MapSizeX"]),
            "worldLength" => ReadFlexibleString(root["MapSizeZ"]) ?? ReadFlexibleString(worldConfig["MapSizeZ"]),
            "colorAccurateWorldmap" => ReadFlexibleString(worldConfig["colorAccurateWorldmap"]),
            _ => null
        };
    }

    private static string ResolveDefaultServerLanguage()
    {
        return CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-cn" : "en";
    }
}
