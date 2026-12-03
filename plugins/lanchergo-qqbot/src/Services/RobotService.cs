using System.Globalization;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

/// <summary>
///     VS2QQ 机器人服务默认实现
/// </summary>
internal sealed class RobotService : IAsyncDisposable
{
    private const int MaxConsoleLines = 3000;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly Vs2QQProcessService _processService;
    private readonly object _consoleGate = new();
    private readonly List<string> _consoleLines = [];
    private volatile RobotRuntimeStatus _status = new();
    private RobotSettings _lastLoadedSettings = new();

    private readonly LauncherGo.PluginSdk.ILauncherGoExtensionApi _api;
    private string SettingsPath => Path.Combine(_api.DataDirectory, "settings.json");

    public RobotService(LauncherGo.PluginSdk.ILauncherGoExtensionApi api)
    {
        _api = api;
        _processService = new Vs2QQProcessService(api);
        _status = _processService.CurrentStatus;
        _processService.OutputReceived += OnProcessOutputReceived;
        _processService.StatusChanged += OnProcessStatusChanged;
    }

    /// <inheritdoc />
    public async Task<RobotSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_api.DataDirectory);

        if (!File.Exists(SettingsPath))
        {
            var defaults = NormalizeSettings(await ReadLegacyWorkspaceAsync(cancellationToken));
            _lastLoadedSettings = defaults;
            return defaults;
        }

        var json = await File.ReadAllTextAsync(SettingsPath, cancellationToken).ConfigureAwait(false);
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("WebSocketUrl", out _))
        {
            var old = JsonSerializer.Deserialize<BotSettings>(json)!;
            return NormalizeSettings(new RobotSettings
            {
                OneBotWsUrl = old.WebSocketUrl, AccessToken = old.AccessToken, AutoStart = old.AutoStart,
                BoundGroupIds = old.GroupIds, SuperUsers = old.AdminIds, ReconnectIntervalSec = old.ReconnectIntervalSeconds,
                ProfileBindings = old.Bindings.Select(b => new RobotProfileBinding { ProfileId = b.ProfileId, GroupId = b.GroupId.ToString() }).ToList(),
                RelayGroupChatToServer = old.RelayGroupChatToServer, RelayChatMessages = old.RelayServerEvents,
                RelayPlayerEvents = old.RelayServerEvents, RelayServerNotifications = old.RelayServerEvents
            });
        }
        var settings = JsonSerializer.Deserialize<RobotSettings>(json) ?? throw new InvalidDataException("无效的 OneBot 配置文件。");
        _lastLoadedSettings = NormalizeSettings(settings);
        return _lastLoadedSettings;
    }

    /// <inheritdoc />
    public async Task SaveSettingsAsync(RobotSettings settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_api.DataDirectory);

        var normalized = NormalizeSettings(settings);
        var json = JsonSerializer.Serialize(normalized, JsonOptions);
        var file = SettingsPath;
        var temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, json, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, file, true);
        }
        finally { File.Delete(temporary); }
        _lastLoadedSettings = normalized;
    }

    /// <inheritdoc />
    public RobotRuntimeStatus GetCurrentStatus()
    {
        return _status with { IsConnected = _processService.IsConnected };
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetConsoleLines()
    {
        lock (_consoleGate)
        {
            return _consoleLines.ToList();
        }
    }

    /// <inheritdoc />
    public void ClearConsole()
    {
        lock (_consoleGate)
        {
            _consoleLines.Clear();
        }
    }

    /// <inheritdoc />
    public async Task StartAsync(RobotSettings settings, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeSettings(settings);
        await SaveSettingsAsync(normalized, cancellationToken).ConfigureAwait(false);

        var result = await _processService.StartAsync(normalized, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
            throw new InvalidOperationException(result.Message ?? "启动 VS2QQ 失败。", result.Exception);
    }

    /// <inheritdoc />
    public async Task StopAsync(TimeSpan gracefulTimeout, CancellationToken cancellationToken = default)
    {
        var result = await _processService.StopAsync(gracefulTimeout, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
            throw new InvalidOperationException(result.Message ?? "停止 VS2QQ 失败。", result.Exception);
    }

    private async Task<RobotSettings> ReadLegacyWorkspaceAsync(CancellationToken token)
    {
        string root = _api.GetService<ILauncherPreferencesService>().Load().WorkspaceRoot;
        var path = Path.Combine(root, "qqbot", "vs2qq-settings.json");
        if (!File.Exists(path)) return new RobotSettings();
        var legacy = JsonSerializer.Deserialize<RobotSettings>(await File.ReadAllTextAsync(path, token)) ?? new();
        if (string.IsNullOrWhiteSpace(legacy.DatabasePath)) legacy.DatabasePath = Path.Combine(root, "qqbot", "vs2qq.db");
        else if (!Path.IsPathRooted(legacy.DatabasePath)) legacy.DatabasePath = Path.Combine(root, legacy.DatabasePath);
        return legacy;
    }

    private RobotSettings NormalizeSettings(RobotSettings settings)
    {
        var wsUrl = string.IsNullOrWhiteSpace(settings.OneBotWsUrl)
            ? "ws://127.0.0.1:3001/"
            : settings.OneBotWsUrl.Trim();
        if (!wsUrl.StartsWith("ws://", StringComparison.OrdinalIgnoreCase) &&
            !wsUrl.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
        {
            wsUrl = "ws://127.0.0.1:3001/";
        }

        var dbPath = string.IsNullOrWhiteSpace(settings.DatabasePath)
            ? Path.Combine(_api.DataDirectory, "vs2qq.db")
            : Path.GetFullPath(settings.DatabasePath.Trim());
        var dbDirectory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrWhiteSpace(dbDirectory))
            Directory.CreateDirectory(dbDirectory);

        var reconnect = settings.ReconnectIntervalSec <= 0 ? 5 : settings.ReconnectIntervalSec;
        var defaultEncoding = string.IsNullOrWhiteSpace(settings.DefaultEncoding)
            ? "utf-8"
            : settings.DefaultEncoding.Trim();
        var fallbackEncoding = string.IsNullOrWhiteSpace(settings.FallbackEncoding)
            ? "gbk"
            : settings.FallbackEncoding.Trim();

        var profileBindings = NormalizeProfileBindings(settings.ProfileBindings);
        var customCommands = RobotCustomCommandRules.NormalizeMany(settings.CustomCommands);
        var teleportPoints = RobotTeleportPointRules.NormalizeMany(settings.TeleportPoints);
        // Older files also list instance-scoped IDs in the global lists. Persist them only
        // in their binding so removing the last binding revokes that group's or user's access.
        var boundGroupIds = (settings.BoundGroupIds ?? []).Where(id => id > 0)
            .Except(profileBindings.Select(b => ParsePositiveInt64(b.GroupId))).ToArray();
        var superUsers = (settings.SuperUsers ?? []).Where(id => id > 0)
            .Except(profileBindings.Select(b => ParsePositiveInt64(b.SuperUserId))).ToArray();
        return new RobotSettings
        {
            AutoStart = settings.AutoStart,
            OneBotWsUrl = wsUrl,
            AccessToken = settings.AccessToken?.Trim() ?? string.Empty,
            BoundGroupIds = boundGroupIds,
            ProfileBindings = profileBindings,
            CustomCommands = customCommands,
            TeleportPoints = teleportPoints,
            ReconnectIntervalSec = reconnect,
            DatabasePath = dbPath,
            DefaultEncoding = defaultEncoding,
            FallbackEncoding = fallbackEncoding,
            SuperUsers = superUsers,
            RelayChatMessages = settings.RelayChatMessages,
            RelayGroupChatToServer = settings.RelayGroupChatToServer,
            RelayPlayerEvents = settings.RelayPlayerEvents,
            RelayServerNotifications = settings.RelayServerNotifications,
            EnablePlayerBinding = settings.EnablePlayerBinding
        };
    }

    private static List<RobotProfileBinding> NormalizeProfileBindings(IEnumerable<RobotProfileBinding>? bindings)
    {
        var result = new List<RobotProfileBinding>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var binding in bindings ?? [])
        {
            var profileId = binding.ProfileId?.Trim() ?? string.Empty;
            var groupId = ParsePositiveInt64(binding.GroupId);
            var superUserId = ParsePositiveInt64(binding.SuperUserId);
            if (string.IsNullOrWhiteSpace(profileId) && groupId <= 0 && superUserId <= 0)
            {
                continue;
            }

            var normalizedGroupId = groupId > 0 ? groupId.ToString(CultureInfo.InvariantCulture) : string.Empty;
            var normalizedSuperUserId = superUserId > 0 ? superUserId.ToString(CultureInfo.InvariantCulture) : string.Empty;
            var key = $"{profileId}|{normalizedGroupId}|{normalizedSuperUserId}";
            if (!seen.Add(key))
            {
                continue;
            }

            result.Add(new RobotProfileBinding
            {
                ProfileId = profileId,
                GroupId = normalizedGroupId,
                SuperUserId = normalizedSuperUserId
            });
        }

        return result;
    }

    private static long ParsePositiveInt64(string? value)
    {
        return long.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : 0;
    }

    public async ValueTask DisposeAsync()
    {
        try { await StopAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); }
        finally
        {
            _processService.StatusChanged -= OnProcessStatusChanged;
            _processService.OutputReceived -= OnProcessOutputReceived;
        }
    }

    private void OnProcessOutputReceived(object? sender, string line)
    {
        _api.Log(line);
        lock (_consoleGate)
        {
            _consoleLines.Add(line);
            while (_consoleLines.Count > MaxConsoleLines)
                _consoleLines.RemoveAt(0);
        }
    }

    private void OnProcessStatusChanged(object? sender, RobotRuntimeStatus status)
    {
        _status = status;
        if (!status.IsRunning && !string.IsNullOrWhiteSpace(_lastLoadedSettings.OneBotWsUrl))
        {
            _status = new RobotRuntimeStatus
            {
                IsRunning = false,
                ProcessId = null,
                StartedAtUtc = null,
                OneBotWsUrl = _lastLoadedSettings.OneBotWsUrl
            };
        }
    }
}
