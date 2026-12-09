using System.Globalization;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

using LauncherGo.QQBot.Configuration;
using static LauncherGo.PluginSdk.ExtensionLayout;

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
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private volatile bool _retired;
    private readonly object _consoleGate = new();
    private readonly List<string> _consoleLines = [];
    private volatile RobotRuntimeStatus _status = new();
    private RobotSettings _lastLoadedSettings = new();

    private readonly LauncherGo.PluginSdk.ILauncherGoExtensionApi _api;
    private readonly string _directory;
    private readonly Func<CancellationToken, Task<RobotSettings>> _defaults;
    public string? ProfileId { get; }
    internal RobotSettings? ConnectedSettings => _processService.IsConnected ? _processService.RunningSettings : null;
    private string SettingsPath => Path.Combine(_directory, "settings.json");
    internal bool HasSettings => File.Exists(SettingsPath);

    public RobotService(LauncherGo.PluginSdk.ILauncherGoExtensionApi api,
        string? profileId = null, Func<CancellationToken, Task<RobotSettings>>? defaults = null,
        Func<string?, RobotSettings, long, bool>? yieldGroup = null, AiBuildService? aiBuildService = null)
    {
        _api = api;
        ProfileId = profileId;
        _directory = profileId == null ? api.DataDirectory : ProfileDirectory(api, profileId);
        _defaults = defaults ?? ReadLegacyWorkspaceAsync;
        _processService = new Vs2QQProcessService(api, _directory, profileId, yieldGroup, profileId == null
            ? id => !File.Exists(Path.Combine(ProfileDirectory(api, id), "settings.json"))
            : id => id.Equals(profileId, StringComparison.OrdinalIgnoreCase), aiBuildService ?? new AiBuildService(api.DataDirectory));
        _status = _processService.CurrentStatus;
        _processService.OutputReceived += OnProcessOutputReceived;
        _processService.StatusChanged += OnProcessStatusChanged;
    }

    internal static string ProfileDirectory(LauncherGo.PluginSdk.ILauncherGoExtensionApi api, string profileId) =>
        Path.Combine(api.DataDirectory, "instances", Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(profileId.ToUpperInvariant()))));

    /// <inheritdoc />
    public async Task<RobotSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(SettingsPath))
        {
            var defaults = NormalizeSettings(await _defaults(cancellationToken).ConfigureAwait(false));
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
        var settings = JsonSerializer.Deserialize<RobotSettings>(json) ?? throw new InvalidDataException(L("无效的 OneBot 配置文件。", "Invalid OneBot configuration file."));
        _lastLoadedSettings = NormalizeSettings(settings);
        return _lastLoadedSettings;
    }

    /// <inheritdoc />
    public async Task SaveSettingsAsync(RobotSettings settings, CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_retired, this);
            await WriteSettingsAsync(settings, cancellationToken).ConfigureAwait(false);
        }
        finally { _lifecycle.Release(); }
    }

    private async Task WriteSettingsAsync(RobotSettings settings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);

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
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_retired, this);
            var settings = await LoadSettingsAsync(cancellationToken).ConfigureAwait(false);
            if (!HasSettings && settings.Enabled) await WriteSettingsAsync(settings, cancellationToken).ConfigureAwait(false);
            await StartRuntimeAsync(settings, cancellationToken).ConfigureAwait(false);
        }
        finally { _lifecycle.Release(); }
    }

    private async Task StartRuntimeAsync(RobotSettings settings, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_retired, this);
        if (!settings.Enabled) throw new InvalidOperationException(L("请先启用这个实例的机器人。", "Enable the bot for this instance first."));
        if (ProfileId != null && _api.Instances.GetProfileById(ProfileId) == null)
            throw new InvalidOperationException(L("实例已移除。", "The instance has been removed."));
        var result = await _processService.StartAsync(settings, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
            throw new InvalidOperationException(result.Message ?? L("QQ 机器人启动失败。", "Could not start the QQ bot."), result.Exception);
    }

    public async Task ApplySettingsAsync(RobotSettings settings, bool wasEnabled)
    {
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_retired, this);
            await WriteSettingsAsync(settings, default).ConfigureAwait(false);
            bool running = _processService.CurrentStatus.IsRunning;
            if (running) await StopRuntimeAsync(TimeSpan.FromSeconds(5), default).ConfigureAwait(false);
            if (settings.Enabled && (running || !wasEnabled))
                await StartRuntimeAsync(NormalizeSettings(settings), default).ConfigureAwait(false);
        }
        finally { _lifecycle.Release(); }
    }

    /// <inheritdoc />
    public async Task StopAsync(TimeSpan gracefulTimeout, CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { await StopRuntimeAsync(gracefulTimeout, cancellationToken).ConfigureAwait(false); }
        finally { _lifecycle.Release(); }
    }

    private async Task StopRuntimeAsync(TimeSpan gracefulTimeout, CancellationToken cancellationToken)
    {
        var result = await _processService.StopAsync(gracefulTimeout, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
            throw new InvalidOperationException(result.Message ?? L("QQ 机器人停止失败。", "Could not stop the QQ bot."), result.Exception);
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
            ? Path.Combine(_directory, "vs2qq.db")
            : Path.GetFullPath(settings.DatabasePath.Trim());

        var reconnect = settings.ReconnectIntervalSec <= 0 ? 5 : settings.ReconnectIntervalSec;
        var defaultEncoding = string.IsNullOrWhiteSpace(settings.DefaultEncoding)
            ? "utf-8"
            : settings.DefaultEncoding.Trim();
        var fallbackEncoding = string.IsNullOrWhiteSpace(settings.FallbackEncoding)
            ? "gbk"
            : settings.FallbackEncoding.Trim();

        var profileBindings = NormalizeProfileBindings(settings.ProfileBindings);
        if (ProfileId != null)
        {
            profileBindings = profileBindings.Where(b => b.ProfileId.Equals(ProfileId, StringComparison.OrdinalIgnoreCase)).ToList();
            profileBindings.AddRange((settings.BoundGroupIds ?? []).Where(id => id > 0)
                .Select(id => new RobotProfileBinding { ProfileId = ProfileId, GroupId = id.ToString(CultureInfo.InvariantCulture) }));
            profileBindings.AddRange((settings.SuperUsers ?? []).Where(id => id > 0)
                .Select(id => new RobotProfileBinding { ProfileId = ProfileId, SuperUserId = id.ToString(CultureInfo.InvariantCulture) }));
            profileBindings = NormalizeProfileBindings(profileBindings);
        }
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
            Enabled = settings.Enabled,
            Ai = settings.Ai ?? new(),
            AiBuildEnabled = settings.AiBuildEnabled,
            Webhook = settings.Webhook is { } hook ? hook with { } : new(),
            ModDbNews = settings.ModDbNews is { } news ? new RobotModDbNewsSettings
            {
                Enabled = news.Enabled,
                GroupId = news.GroupId,
                PublishTime = news.PublishTime,
                UseAi = news.UseAi,
                AiPrompt = news.AiPrompt
            } : new(),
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
            SendModArchiveOnServerStart = settings.SendModArchiveOnServerStart,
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

    public async ValueTask DisposeAsync() => await RetireAsync().ConfigureAwait(false);

    internal async Task<bool> RetireAsync()
    {
        _retired = true;
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            bool running = _processService.CurrentStatus.IsRunning;
            await StopRuntimeAsync(Timeout.InfiniteTimeSpan, default).ConfigureAwait(false);
            return running;
        }
        finally
        {
            _processService.DetachServerStatusNotifications();
            _processService.StatusChanged -= OnProcessStatusChanged;
            _processService.OutputReceived -= OnProcessOutputReceived;
            _lifecycle.Release();
        }
    }

    private void OnProcessOutputReceived(object? sender, string line)
    {
        _api.Log(ProfileId == null ? line : $"{_api.Instances.GetProfileById(ProfileId)?.Name ?? ProfileId} · {line}");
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
