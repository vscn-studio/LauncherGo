using LauncherGo.Shared;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Services;

/// <summary>
///     ServerAuth 服务默认实现
/// </summary>
public sealed class ServerAuthService : IServerAuthService
{
    private const string AuthModId = "launchergoauth";
    private const string LegacyAuthModId = "serverauth";
    private const string AuthModVersion = "1.1.3";
    private const string AuthModFolderName = "launchergoauth";
    private const string LegacyAuthModFolderName = "serverauth";
    private const string AuthModDllName = "serverauth.dll";
    private const string SettingsRelativePath = "ModConfig/serverauth.json";
    private const string StoreRelativePath = "ServerAuth/players.json";

    private static readonly JsonSerializerOptions JsonReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions JsonWriteOptions = new()
    {
        WriteIndented = true
    };

    private readonly IInstanceServerConfigService _serverConfigService;

    public ServerAuthService(IInstanceServerConfigService serverConfigService)
    {
        _serverConfigService = serverConfigService;
    }

    /// <inheritdoc />
    public async Task<ServerAuthSettings> LoadSettingsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settingsPath = GetSettingsPath(profile);
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);

        if (!File.Exists(settingsPath))
        {
            var defaults = NormalizeSettings(new ServerAuthSettings());
            await SaveSettingsAsync(profile, defaults, cancellationToken);
            return defaults;
        }

        try
        {
            var json = await File.ReadAllTextAsync(settingsPath, cancellationToken);
            var parsed = JsonSerializer.Deserialize<ServerAuthSettings>(json, JsonReadOptions) ?? new ServerAuthSettings();
            return NormalizeSettings(parsed);
        }
        catch
        {
            var defaults = NormalizeSettings(new ServerAuthSettings());
            await SaveSettingsAsync(profile, defaults, cancellationToken);
            return defaults;
        }
    }

    /// <inheritdoc />
    public async Task SaveSettingsAsync(
        InstanceProfile profile,
        ServerAuthSettings settings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeSettings(settings);
        var settingsPath = GetSettingsPath(profile);
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        var json = JsonSerializer.Serialize(normalized, JsonWriteOptions);
        await ServerConfigFileIO.WriteAllTextAtomicAsync(settingsPath, json, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<ServerAuthPlayerSummary>> GetPlayersAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = LoadStore(profile);
        var players = store.Players
            .Select(static player => new ServerAuthPlayerSummary
            {
                PlayerUid = player.PlayerUid,
                PlayerName = player.PlayerName,
                NormalizedPlayerName = player.NormalizedPlayerName,
                RegisteredIp = player.RegisteredIp,
                RegisteredAtUtc = player.RegisteredAtUtc,
                LastIp = player.LastIp,
                LastLoginAtUtc = player.LastLoginAtUtc,
                PasswordResetRequired = player.PasswordResetRequired,
                HasPassword = !string.IsNullOrWhiteSpace(player.PasswordHash),
                DiscourseExternalId = player.DiscourseExternalId,
                DiscourseUsername = player.DiscourseUsername,
                DiscourseEmail = player.DiscourseEmail,
                OAuth2Subject = player.OAuth2Subject,
                OAuth2Username = player.OAuth2Username,
                OAuth2DisplayName = player.OAuth2DisplayName,
                OAuth2Email = player.OAuth2Email
            })
            .OrderBy(static player => player.PlayerName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static player => player.PlayerUid, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Task.FromResult<IReadOnlyList<ServerAuthPlayerSummary>>(players);
    }

    /// <inheritdoc />
    public Task<bool> ClearPasswordAsync(
        InstanceProfile profile,
        string playerUidOrName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(playerUidOrName))
            return Task.FromResult(false);

        var store = LoadStore(profile);
        var player = FindPlayer(store, playerUidOrName);
        if (player is null)
            return Task.FromResult(false);

        player.PasswordHash = string.Empty;
        player.PasswordResetRequired = true;
        store.Sessions = store.Sessions
            .Where(session => !session.PlayerUid.Equals(player.PlayerUid, StringComparison.OrdinalIgnoreCase))
            .ToList();
        SaveStore(profile, store);
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task<bool> UnbindAccountsAsync(
        InstanceProfile profile,
        string playerUidOrName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(playerUidOrName))
            return Task.FromResult(false);

        var store = LoadStore(profile);
        var player = FindPlayer(store, playerUidOrName);
        if (player is null)
            return Task.FromResult(false);

        player.DiscourseExternalId = string.Empty;
        player.DiscourseUsername = string.Empty;
        player.DiscourseEmail = string.Empty;
        player.OAuth2Subject = string.Empty;
        player.OAuth2Username = string.Empty;
        player.OAuth2DisplayName = string.Empty;
        player.OAuth2Email = string.Empty;
        store.Sessions = store.Sessions
            .Where(session => !session.PlayerUid.Equals(player.PlayerUid, StringComparison.OrdinalIgnoreCase))
            .ToList();
        SaveStore(profile, store);
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public async Task EnsureAuthModDeployedAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default,
        bool enableMod = true)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        var package = new EmbeddedModPackage(ResolveEmbeddedAuthSourceRoot(), AuthModId, AuthModVersion, AuthModDllName, LegacyAuthModId);
        await package.DeployAsync(modsPath, cancellationToken).ConfigureAwait(false);
        await SetAuthModEnabledAsync(profile, enableMod, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> GetAuthModEnabledAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsAuthModPresent(profile))
            return false;

        return !await IsAuthModDisabledAsync(profile, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SetAuthModEnabledAsync(
        InstanceProfile profile,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var rawJson = await _serverConfigService.LoadRawJsonAsync(profile, cancellationToken);
            var root = JsonNode.Parse(rawJson) as JsonObject
                       ?? throw new InvalidOperationException(ServiceMessages.Get("InstanceModInvalidConfigurationFormat"));

            var disabledMods = GetOrCreateDisabledModsArray(root);
            var cleanupSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                AuthModId,
                LegacyAuthModId,
                $"{AuthModId}@{AuthModVersion}",
                $"{LegacyAuthModId}@{AuthModVersion}"
            };

            var remain = disabledMods
                .Where(static item => item is not null)
                .Select(static item => item!.GetValue<string>())
                .Where(item => !IsAuthModDisabledKey(item, cleanupSet))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!enabled)
            {
                remain.Add($"{AuthModId}@{AuthModVersion}");
            }

            disabledMods.Clear();
            foreach (var item in remain.Distinct(StringComparer.OrdinalIgnoreCase))
                disabledMods.Add(item);

            await _serverConfigService.SaveRawJsonAsync(
                profile,
                root.ToJsonString(JsonWriteOptions),
                cancellationToken);
        }
        catch
        {
            // 配置清理失败不阻断认证配置保存或模组部署。
        }
    }

    private static string ResolveEmbeddedAuthSourceRoot()
    {
        var primary = Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", AuthModFolderName);
        if (Directory.Exists(primary))
            return primary;

        var legacyPrimary = Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", LegacyAuthModFolderName);
        if (Directory.Exists(legacyPrimary))
            return legacyPrimary;

        var fallback = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "LauncherGo.Services",
                "EmbeddedMods",
                AuthModFolderName));
        if (Directory.Exists(fallback))
            return fallback;

        var legacyFallback = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "LauncherGo.Services",
                "EmbeddedMods",
                LegacyAuthModFolderName));
        if (Directory.Exists(legacyFallback))
            return legacyFallback;

        throw new InvalidOperationException(
            ServiceMessages.Format("ServerAuthRebuildTheLauncherToRestoreTheBundled", primary, legacyPrimary, fallback, legacyFallback));
    }

    private static bool IsAuthModPresent(InstanceProfile profile)
    {
        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        return EmbeddedModIdentity.IsInstalled(modsPath, AuthModId, LegacyAuthModId);
    }

    private async Task<bool> IsAuthModDisabledAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken)
    {
        try
        {
            var rawJson = await _serverConfigService.LoadRawJsonAsync(profile, cancellationToken);
            if (JsonNode.Parse(rawJson) is not JsonObject root)
                return false;
            if (root["WorldConfig"] is not JsonObject worldConfig)
                return false;
            if (worldConfig["DisabledMods"] is not JsonArray disabledMods)
                return false;

            return disabledMods
                .Where(static item => item is not null)
                .Select(static item => item!.GetValue<string>())
                .Any(item => IsAuthModDisabledKey(item));
        }
        catch
        {
            return false;
        }
    }

    private static JsonArray GetOrCreateDisabledModsArray(JsonObject root)
    {
        if (root["WorldConfig"] is not JsonObject worldConfig)
        {
            worldConfig = new JsonObject();
            root["WorldConfig"] = worldConfig;
        }

        if (worldConfig["DisabledMods"] is JsonArray disabledMods)
            return disabledMods;

        disabledMods = new JsonArray();
        worldConfig["DisabledMods"] = disabledMods;
        return disabledMods;
    }

    private static bool IsAuthModDisabledKey(
        string item,
        HashSet<string>? exactKeys = null)
    {
        return (exactKeys?.Contains(item) ?? false) ||
               item.Equals(AuthModId, StringComparison.OrdinalIgnoreCase) ||
               item.Equals(LegacyAuthModId, StringComparison.OrdinalIgnoreCase) ||
               item.StartsWith($"{AuthModId}@", StringComparison.OrdinalIgnoreCase) ||
               item.StartsWith($"{LegacyAuthModId}@", StringComparison.OrdinalIgnoreCase);
    }

    private static ServerAuthSettings NormalizeSettings(ServerAuthSettings settings)
    {
        var discourse = settings.Discourse ?? new ServerAuthDiscourseSettings();
        var oauth2 = settings.OAuth2 ?? new ServerAuthOAuth2Settings();
        return new ServerAuthSettings
        {
            Enabled = settings.Enabled,
            LoginTimeoutSeconds = Math.Clamp(settings.LoginTimeoutSeconds <= 0 ? 60 : settings.LoginTimeoutSeconds, 10, int.MaxValue),
            RememberSessionMinutes = Math.Clamp(settings.RememberSessionMinutes < 0 ? 30 : settings.RememberSessionMinutes, 0, int.MaxValue),
            Discourse = new ServerAuthDiscourseSettings
            {
                Enabled = discourse.Enabled,
                BaseUrl = NormalizeUrl(discourse.BaseUrl),
                SharedSecret = discourse.SharedSecret?.Trim() ?? string.Empty,
                PublicCallbackBaseUrl = NormalizeUrl(discourse.PublicCallbackBaseUrl, "http://127.0.0.1:18092/"),
                ListenPrefix = NormalizeUrl(discourse.ListenPrefix, "http://127.0.0.1:18092/")
            },
            OAuth2 = new ServerAuthOAuth2Settings
            {
                Enabled = oauth2.Enabled,
                DiscoveryUrl = NormalizeEndpoint(oauth2.DiscoveryUrl),
                AuthorizationEndpoint = NormalizeEndpoint(oauth2.AuthorizationEndpoint),
                TokenEndpoint = NormalizeEndpoint(oauth2.TokenEndpoint),
                UserInfoEndpoint = NormalizeEndpoint(oauth2.UserInfoEndpoint),
                ClientId = oauth2.ClientId?.Trim() ?? string.Empty,
                ClientSecret = oauth2.ClientSecret?.Trim() ?? string.Empty,
                Scope = string.IsNullOrWhiteSpace(oauth2.Scope) ? "openid profile email" : oauth2.Scope.Trim(),
                PublicCallbackBaseUrl = NormalizeOAuth2CallbackUrl(oauth2.PublicCallbackBaseUrl),
                ListenPrefix = NormalizeUrl(oauth2.ListenPrefix, "http://127.0.0.1:18092/"),
                UserIdClaim = string.IsNullOrWhiteSpace(oauth2.UserIdClaim) ? "sub" : oauth2.UserIdClaim.Trim(),
                UsernameClaim = string.IsNullOrWhiteSpace(oauth2.UsernameClaim) ? "preferred_username" : oauth2.UsernameClaim.Trim(),
                DisplayNameClaim = string.IsNullOrWhiteSpace(oauth2.DisplayNameClaim) ? "name" : oauth2.DisplayNameClaim.Trim(),
                EmailClaim = string.IsNullOrWhiteSpace(oauth2.EmailClaim) ? "email" : oauth2.EmailClaim.Trim()
            }
        };
    }

    private static string NormalizeEndpoint(string? value)
    {
        return value?.Trim() ?? string.Empty;
    }

    private static string NormalizeOAuth2CallbackUrl(string? value)
    {
        var candidate = value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(candidate))
            return "http://127.0.0.1:18092/";
        if (candidate.Contains("/serverauth/oauth2/callback", StringComparison.OrdinalIgnoreCase))
            return candidate.TrimEnd('/');

        return candidate.EndsWith('/') ? candidate : candidate + "/";
    }

    private static string NormalizeUrl(string? value, string fallback = "")
    {
        var candidate = value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(candidate))
            return fallback;

        return candidate.EndsWith('/') ? candidate : candidate + "/";
    }

    private static string GetSettingsPath(InstanceProfile profile)
    {
        return Path.Combine(profile.DirectoryPath, SettingsRelativePath);
    }

    private static string GetStorePath(InstanceProfile profile)
    {
        return Path.Combine(profile.DirectoryPath, StoreRelativePath);
    }

    private static PlayerStore LoadStore(InstanceProfile profile)
    {
        var storePath = GetStorePath(profile);
        if (!File.Exists(storePath))
            return new PlayerStore();

        try
        {
            var json = File.ReadAllText(storePath);
            return JsonSerializer.Deserialize<PlayerStore>(json, JsonReadOptions) ?? new PlayerStore();
        }
        catch
        {
            return new PlayerStore();
        }
    }

    private static void SaveStore(InstanceProfile profile, PlayerStore store)
    {
        var storePath = GetStorePath(profile);
        Directory.CreateDirectory(Path.GetDirectoryName(storePath)!);
        var tempPath = storePath + ".tmp";
        var json = JsonSerializer.Serialize(store, JsonWriteOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, storePath, true);
    }

    private static PlayerRecord? FindPlayer(PlayerStore store, string playerUidOrName)
    {
        var normalized = NormalizePlayerName(playerUidOrName);
        return store.Players.FirstOrDefault(player =>
            player.PlayerUid.Equals(playerUidOrName, StringComparison.OrdinalIgnoreCase) ||
            player.PlayerName.Equals(playerUidOrName, StringComparison.OrdinalIgnoreCase) ||
            player.NormalizedPlayerName.Equals(normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizePlayerName(string? value)
    {
        return value?.Trim().ToLowerInvariant() ?? string.Empty;
    }

    private sealed class PlayerStore
    {
        public List<PlayerRecord> Players { get; set; } = [];
        public List<SessionRecord> Sessions { get; set; } = [];
    }

    private sealed class PlayerRecord
    {
        public string PlayerUid { get; set; } = string.Empty;
        public string PlayerName { get; set; } = string.Empty;
        public string NormalizedPlayerName { get; set; } = string.Empty;
        public string RegisteredIp { get; set; } = string.Empty;
        public DateTimeOffset RegisteredAtUtc { get; set; }
        public string LastIp { get; set; } = string.Empty;
        public DateTimeOffset? LastLoginAtUtc { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public bool PasswordResetRequired { get; set; }
        public string DiscourseExternalId { get; set; } = string.Empty;
        public string DiscourseUsername { get; set; } = string.Empty;
        public string DiscourseEmail { get; set; } = string.Empty;
        public string OAuth2Subject { get; set; } = string.Empty;
        public string OAuth2Username { get; set; } = string.Empty;
        public string OAuth2DisplayName { get; set; } = string.Empty;
        public string OAuth2Email { get; set; } = string.Empty;
    }

    private sealed class SessionRecord
    {
        public string Method { get; set; } = string.Empty;
        public string PlayerUid { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public DateTimeOffset CreatedAtUtc { get; set; }
        public DateTimeOffset ExpiresAtUtc { get; set; }
    }
}

