using System.Net;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Services;

/// <summary>
///     Local-only transport for the in-server server bridge. The protocol deliberately has no remote endpoint.
/// </summary>
public sealed class ServerBridgeService : IServerBridgeService
{
    private const string ModId = "serverbridge";
    private const string LegacyModId = "launchergoserverbridge";
    private const string CommandBridgeId = "launchergocommandbridge";
    private static readonly string[] BridgeIds = [ModId, LegacyModId, CommandBridgeId];
    private const string ModVersion = "3.0.0";
    private const string ModFolderName = "serverbridge";
    private const string ModDllName = "serverbridge.dll";
    private const string SettingsRelativePath = "ModConfig/serverbridge.json";
    private const int DefaultPort = 19090;
    private const int MinimumPort = 1024;
    private const int MaximumPort = 65535;
    private const int MinimumTimeoutMilliseconds = 500;
    private const int MaximumTimeoutMilliseconds = 30000;
    private const int MinimumCommandLength = 256;
    private const int MaximumCommandLength = 16384;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    // TCP uses one JSON document per line; persisted configuration remains indented for operators.
    private static readonly JsonSerializerOptions WireJsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IInstanceServerConfigService _serverConfigService;
    private readonly ServerBridgeStateStore? _stateStore;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _deployments = new(StringComparer.OrdinalIgnoreCase);

    public ServerBridgeService(IInstanceServerConfigService serverConfigService, ServerBridgeStateStore? stateStore = null)
    {
        _serverConfigService = serverConfigService;
        _stateStore = stateStore;
    }

    public async Task<ServerBridgeSettings> LoadSettingsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetSettingsPath(profile);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var source = File.Exists(path) ? path : new[] { LegacyModId, CommandBridgeId }
            .Select(id => Path.Combine(Path.GetDirectoryName(path)!, id + ".json")).FirstOrDefault(File.Exists);
        if (source == null)
        {
            var defaults = NormalizeSettings(profile, new ServerBridgeSettings());
            await SaveSettingsAsync(profile, defaults, cancellationToken).ConfigureAwait(false);
            return defaults;
        }

        try
        {
            var json = await File.ReadAllTextAsync(source, cancellationToken).ConfigureAwait(false);
            var settings = JsonSerializer.Deserialize<ServerBridgeSettings>(json, JsonOptions)
                           ?? new ServerBridgeSettings();
            if (Path.GetFileNameWithoutExtension(source) == CommandBridgeId &&
                JsonNode.Parse(json, new JsonNodeOptions { PropertyNameCaseInsensitive = true })?["commandTimeoutMilliseconds"] is JsonValue timeout &&
                timeout.TryGetValue<int>(out var milliseconds))
                settings = settings with { QueryTimeoutMilliseconds = milliseconds };
            var normalized = NormalizeSettings(profile, settings);
            if (source != path ||
                !string.Equals(settings.AccessToken, normalized.AccessToken, StringComparison.Ordinal) ||
                settings.Port != normalized.Port ||
                settings.QueryTimeoutMilliseconds != normalized.QueryTimeoutMilliseconds ||
                settings.MaxCommandLength != normalized.MaxCommandLength ||
                settings.IncludeExtendedPlayerInfo != normalized.IncludeExtendedPlayerInfo ||
                settings.IncludeWorldDetails != normalized.IncludeWorldDetails ||
                settings.IncludePerformanceInfo != normalized.IncludePerformanceInfo ||
                settings.IncludeSensitiveFields != normalized.IncludeSensitiveFields ||
                !(settings.EventTypes ?? []).SequenceEqual(normalized.EventTypes, StringComparer.OrdinalIgnoreCase))
            {
                await SaveSettingsAsync(profile, normalized, cancellationToken).ConfigureAwait(false);
            }

            return normalized;
        }
        catch (JsonException)
        {
            var defaults = NormalizeSettings(profile, new ServerBridgeSettings());
            await SaveSettingsAsync(profile, defaults, cancellationToken).ConfigureAwait(false);
            return defaults;
        }
    }

    public async Task SaveSettingsAsync(
        InstanceProfile profile,
        ServerBridgeSettings settings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetSettingsPath(profile);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(NormalizeSettings(profile, settings), JsonOptions);
        await ServerConfigFileIO.WriteAllTextAtomicAsync(path, json, cancellationToken).ConfigureAwait(false);
    }

    public async Task EnsureServerBridgeModDeployedAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default,
        bool enableMod = true)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var modsPath = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        var gate = _deployments.GetOrAdd(modsPath, static _ => new SemaphoreSlim(1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(modsPath);
            var source = ResolveEmbeddedSourceRoot();
            var folder = Path.Combine(modsPath,
                EmbeddedModIdentity.GetDeploymentFolderName(source, ModId, ModVersion, ModDllName));
            var backup = Path.Combine(Path.GetDirectoryName(modsPath)!, "Backups", ModId, Guid.NewGuid().ToString("N"));
            var files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
            var destination = FindMatchingPackage(source, folder, files);
            if (destination == null)
            {
                EmbeddedModIdentity.EnsureDestinationAvailable(folder, ModId, ModDllName);
                destination = folder + ".zip";
                DeployArchive(source, files, destination, backup, cancellationToken);
            }
            MoveOtherInstalledCopies(modsPath, destination, folder, backup);

            var settings = await LoadSettingsAsync(profile, cancellationToken).ConfigureAwait(false);
            if (enableMod && !settings.Enabled)
                await SaveSettingsAsync(profile, settings with { Enabled = true }, cancellationToken).ConfigureAwait(false);
            await SetServerBridgeModEnabledAsync(profile, enableMod, cancellationToken).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }

    public bool IsServerBridgeModInstalled(InstanceProfile profile) =>
        EmbeddedModIdentity.IsInstalled(WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath), ModId);

    public async Task<ServerBridgeDeployment> InspectDeploymentAsync(InstanceProfile profile, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var mods = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
        var source = ResolveEmbeddedSourceRoot();
        var folder = Path.Combine(mods, EmbeddedModIdentity.GetDeploymentFolderName(source, ModId, ModVersion, ModDllName));
        if (!Directory.Exists(folder) && !File.Exists(folder + ".zip"))
            return EmbeddedModIdentity.IsInstalled(mods, BridgeIds) ? ServerBridgeDeployment.Repair : ServerBridgeDeployment.Install;
        var destination = FindMatchingPackage(source, folder, Directory.GetFiles(source, "*", SearchOption.AllDirectories));
        if (destination == null || OtherInstalledCopies(mods, destination, folder).Any())
            return ServerBridgeDeployment.Repair;
        var path = GetSettingsPath(profile);
        if (!File.Exists(path)) return ServerBridgeDeployment.Repair;
        try
        {
            var settings = JsonSerializer.Deserialize<ServerBridgeSettings>(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false), JsonOptions);
            if (settings == null || !IsValidToken(settings.AccessToken)) return ServerBridgeDeployment.Repair;
            return settings.Enabled && !await IsModDisabledAsync(profile, cancellationToken).ConfigureAwait(false)
                ? ServerBridgeDeployment.Ready : ServerBridgeDeployment.Enable;
        }
        catch (JsonException) { return ServerBridgeDeployment.Repair; }
    }

    public async Task<bool> GetServerBridgeModEnabledAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsServerBridgeModInstalled(profile))
            return false;

        return !await IsModDisabledAsync(profile, cancellationToken);
    }

    public async Task SetServerBridgeModEnabledAsync(
        InstanceProfile profile,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rawJson = await _serverConfigService.LoadRawJsonAsync(profile, cancellationToken).ConfigureAwait(false);
        var root = JsonNode.Parse(rawJson) as JsonObject
                   ?? throw new InvalidOperationException(ServiceMessages.Get("InstanceModInvalidConfigurationFormat"));
        const string disabledEntry = ModId + "@" + ModVersion;
        var disabledMods = root["WorldConfig"]?["DisabledMods"] as JsonArray;
        var bridgeEntries = disabledMods?.OfType<JsonValue>()
            .Where(static item => item.TryGetValue<string>(out var value) && IsModDisabledKey(value)).ToArray() ?? [];
        if (enabled && bridgeEntries.Length == 0 ||
            !enabled && bridgeEntries.Length == 1 && bridgeEntries[0].GetValue<string>() == disabledEntry)
            return;
        disabledMods ??= GetOrCreateDisabledModsArray(root);
        foreach (var item in bridgeEntries)
            disabledMods.Remove(item);
        if (!enabled)
            disabledMods.Add(disabledEntry);

        await _serverConfigService.SaveRawJsonAsync(profile, root.ToJsonString(JsonOptions), cancellationToken).ConfigureAwait(false);
    }

    public async Task<ServerBridgeRuntimeStatus> GetRuntimeStatusAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        var settings = await LoadSettingsAsync(profile, cancellationToken);
        if (!settings.Enabled)
        {
            return new ServerBridgeRuntimeStatus
            {
                State = ServerBridgeRuntimeState.Disabled,
                Message = "服务器桥接未启用。",
                Port = settings.Port
            };
        }

        if (!await GetServerBridgeModEnabledAsync(profile, cancellationToken))
        {
            return new ServerBridgeRuntimeStatus
            {
                State = ServerBridgeRuntimeState.NotDeployed,
                Message = "服务器桥接模组未部署或已禁用。",
                Port = settings.Port
            };
        }

        try
        {
            var response = await SendRequestAsync(settings, new ServerBridgeRequest
            {
                Version = 2,
                Type = "ping",
                Token = settings.AccessToken
            }, cancellationToken);
            return response.Success
                ? new ServerBridgeRuntimeStatus
                {
                    State = ServerBridgeRuntimeState.Ready,
                    Message = "服务器桥接已就绪。",
                    Port = settings.Port,
                    Version = response.BridgeVersion ?? string.Empty
                }
                : new ServerBridgeRuntimeStatus
                {
                    State = ServerBridgeRuntimeState.Unavailable,
                    Message = response.Error ?? "服务器桥接拒绝了连接。",
                    Port = settings.Port
                };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or SocketException or TimeoutException or OperationCanceledException)
        {
            return new ServerBridgeRuntimeStatus
            {
                State = ServerBridgeRuntimeState.Unavailable,
                Message = "服务器桥接当前不可达：" + ex.Message,
                Port = settings.Port
            };
        }
    }

    public async Task SendCommandAsync(
        InstanceProfile profile,
        string command,
        CancellationToken cancellationToken = default)
    {
        var settings = await LoadSettingsAsync(profile, cancellationToken);
        if (!settings.Enabled)
            throw new InvalidOperationException(ServiceMessages.Get("ServerBridgeServerBridgeIsDisabled"));

        var normalized = NormalizeCommand(command, settings.MaxCommandLength);
        var response = await SendRequestAsync(settings, new ServerBridgeRequest
        {
            Version = 2,
            Type = "command",
            Token = settings.AccessToken,
            Id = Guid.NewGuid().ToString("N"),
            Command = normalized
        }, cancellationToken);
        if (!response.Success)
            throw new InvalidOperationException(response.Error ?? ServiceMessages.Get("ServerBridgeServerBridgeDidNotAcceptTheCommand"));
    }

    public async Task ExecuteCommandAsync(InstanceProfile profile, string command, CancellationToken cancellationToken = default)
        => await SendCommandAsync(profile, command, cancellationToken).ConfigureAwait(false);

    public async Task<ServerBridgeQueryResult> QueryAsync(
        InstanceProfile profile,
        string method,
        JsonObject? arguments = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(method))
            throw new ArgumentException(ServiceMessages.Get("ServerBridgeEnterAQueryMethod"), nameof(method));
        var settings = await LoadSettingsAsync(profile, cancellationToken).ConfigureAwait(false);
        if (!settings.Enabled)
            return new ServerBridgeQueryResult { Success = false, ErrorCode = "bridge-disabled", Error = "服务器桥接未启用。" };
        var response = await SendRequestAsync(settings, new ServerBridgeRequest
        {
            Version = 2,
            Type = "query",
            Id = Guid.NewGuid().ToString("N"),
            Token = settings.AccessToken,
            Method = method.Trim(),
            Arguments = arguments
        }, cancellationToken).ConfigureAwait(false);
        if (response.Success && response.Data is not null)
            _stateStore?.SetState(profile.Id, method, response.Data);
        return new ServerBridgeQueryResult
        {
            Success = response.Success,
            Data = response.Data,
            ErrorCode = response.ErrorCode,
            Error = response.Error,
            RequestId = response.Id,
            BridgeVersion = response.BridgeVersion
        };
    }

    public async Task<ServerBridgeSubscription> SubscribeAsync(
        InstanceProfile profile,
        ServerBridgeSubscriptionOptions options,
        Func<ServerBridgeEvent, Task> handler,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (options is null) throw new ArgumentNullException(nameof(options));
        if ((options.Events?.Count ?? 0) > 64) throw new ArgumentException(ServiceMessages.Get("ServerBridgeYouCanSubscribeToAtMostEvents"), nameof(options));
        if (options.MaxQueueSize is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(options.MaxQueueSize));
        var settings = await LoadSettingsAsync(profile, cancellationToken).ConfigureAwait(false);
        if (!settings.Enabled)
            throw new InvalidOperationException(ServiceMessages.Get("ServerBridgeServerBridgeIsDisabled"));
        var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lastSequence = options.Since;
        var initializeCursor = options.StartFromLatest;
        var runTask = Task.Run(async () =>
        {
            while (!linked.IsCancellationRequested)
            {
                try
                {
                    settings = await LoadSettingsAsync(profile, linked.Token).ConfigureAwait(false);
                    if (!settings.Enabled) throw new InvalidOperationException(ServiceMessages.Get("ServerBridgeServerBridgeIsDisabled"));
                    using var client = new TcpClient(AddressFamily.InterNetwork);
                    using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(linked.Token);
                    connectCts.CancelAfter(TimeSpan.FromMilliseconds(settings.QueryTimeoutMilliseconds));
                    await client.ConnectAsync(IPAddress.Loopback, settings.Port, connectCts.Token).ConfigureAwait(false);
                    await using var stream = client.GetStream();
                    using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
                    using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                    await writer.WriteLineAsync(JsonSerializer.Serialize(new ServerBridgeRequest
                    {
                        Version = 2, Type = "subscribe", Id = Guid.NewGuid().ToString("N"), Token = settings.AccessToken,
                        Events = options.Events?.ToArray() ?? [], Since = initializeCursor ? long.MaxValue : lastSequence, MaxQueueSize = options.MaxQueueSize
                    }, WireJsonOptions).AsMemory(), linked.Token).ConfigureAwait(false);
                    var ack = JsonSerializer.Deserialize<ServerBridgeResponse>(await reader.ReadLineAsync(linked.Token) ?? string.Empty, WireJsonOptions);
                    if (ack is null || !ack.Success) throw new InvalidOperationException(ack?.Error ?? ServiceMessages.Get("ServerBridgeServerBridgeRejectedTheSubscription"));
                    var currentSequence = ack.Data?["currentSequence"]?.GetValue<long?>();
                    var oldestSequence = ack.Data?["oldestSequence"]?.GetValue<long?>();
                    if (options.StartFromLatest && (currentSequence is null || currentSequence < 0))
                        throw new InvalidOperationException(ServiceMessages.Get("ServerBridgeServerBridgeDidNotReturnAValid"));
                    if (initializeCursor)
                    {
                        lastSequence = currentSequence!.Value;
                        initializeCursor = false;
                    }
                    else if (currentSequence is not null && currentSequence < lastSequence)
                    {
                        lastSequence = options.StartFromLatest ? currentSequence.Value : 0;
                        await QueryAsync(profile, "server.status", cancellationToken: linked.Token).ConfigureAwait(false);
                        await QueryAsync(profile, "players.list", cancellationToken: linked.Token).ConfigureAwait(false);
                    }
                    else if (oldestSequence is not null && lastSequence > 0 && oldestSequence > lastSequence + 1)
                    {
                        await QueryAsync(profile, "server.status", cancellationToken: linked.Token).ConfigureAwait(false);
                        await QueryAsync(profile, "players.list", cancellationToken: linked.Token).ConfigureAwait(false);
                    }
                    ready.TrySetResult();
                    while (!linked.IsCancellationRequested)
                    {
                        var line = await reader.ReadLineAsync(linked.Token).ConfigureAwait(false);
                        if (string.IsNullOrWhiteSpace(line)) throw new IOException(ServiceMessages.Get("ServerBridgeTheServerBridgeSubscriptionWasDisconnected"));
                        var evt = JsonSerializer.Deserialize<WireServerBridgeEvent>(line, WireJsonOptions);
                        if (evt is null || !string.Equals(evt.Type, "event", StringComparison.OrdinalIgnoreCase)) continue;
                        if (lastSequence > 0 && evt.Sequence > lastSequence + 1)
                        {
                            await QueryAsync(profile, "server.status", cancellationToken: linked.Token).ConfigureAwait(false);
                            await QueryAsync(profile, "players.list", cancellationToken: linked.Token).ConfigureAwait(false);
                        }
                        if (evt.Sequence <= lastSequence) continue;
                        lastSequence = evt.Sequence;
                        var bridgeEvent = new ServerBridgeEvent { Sequence = evt.Sequence, Event = evt.Event, TimestampUtc = evt.TimestampUtc, Data = evt.Data ?? new() };
                        _stateStore?.AddEvent(profile.Id, bridgeEvent);
                        linked.Token.ThrowIfCancellationRequested();
                        await handler(bridgeEvent).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException) when (linked.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    if (!ready.Task.IsCompleted) ready.TrySetException(ex);
                    try { await Task.Delay(TimeSpan.FromSeconds(2), linked.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }, CancellationToken.None);

        try
        {
            await ready.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            linked.Cancel();
            try { await runTask.ConfigureAwait(false); } catch { }
            linked.Dispose();
            throw;
        }

        return new ServerBridgeSubscription(async () =>
        {
            linked.Cancel();
            try { await runTask.ConfigureAwait(false); } catch { }
            linked.Dispose();
        });
    }

    public async Task RotateAccessTokenAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default)
    {
        var settings = await LoadSettingsAsync(profile, cancellationToken);
        if (!settings.Enabled)
            throw new InvalidOperationException(ServiceMessages.Get("ServerBridgeEnableServerBridgeBeforeRotatingItsAccess"));

        var replacementToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var replacementSettings = new ServerBridgeSettings
        {
            Enabled = settings.Enabled,
            Port = settings.Port,
            AccessToken = replacementToken,
            QueryTimeoutMilliseconds = settings.QueryTimeoutMilliseconds,
            MaxCommandLength = settings.MaxCommandLength,
            AllowRelayFallback = settings.AllowRelayFallback,
            IncludeExtendedPlayerInfo = settings.IncludeExtendedPlayerInfo,
            IncludeWorldDetails = settings.IncludeWorldDetails,
            IncludePerformanceInfo = settings.IncludePerformanceInfo,
            IncludeSensitiveFields = settings.IncludeSensitiveFields,
            EventTypes = settings.EventTypes
        };

        var response = await SendRequestAsync(settings, new ServerBridgeRequest
        {
            Version = 2,
            Type = "rotate-token",
            Token = settings.AccessToken,
            NewToken = replacementToken
        }, cancellationToken);
        if (!response.Success)
        {
            if (response.Error?.Contains("Unsupported server bridge request", StringComparison.OrdinalIgnoreCase) == true)
            {
                throw new InvalidOperationException(
                    ServiceMessages.Get("ServerBridgeDeployTheUpdatedServerBridgeAndRestart"));
            }

            throw new InvalidOperationException(
                response.Error ?? ServiceMessages.Get("ServerBridgeServerBridgeRejectedTokenRotationTheLocal"));
        }

        try
        {
            await SaveSettingsAsync(profile, replacementSettings, cancellationToken);
        }
        catch (Exception saveException)
        {
            try
            {
                await SendRequestAsync(replacementSettings, new ServerBridgeRequest
                {
                    Version = 2,
                    Type = "rotate-token",
                    Token = replacementToken,
                    NewToken = settings.AccessToken
                }, CancellationToken.None);
            }
            catch
            {
                // The primary failure below explains that manual recovery may be required.
            }

            throw new InvalidOperationException(
                ServiceMessages.Get("ServerBridgeCouldNotSaveTheNewLocalToken"),
                saveException);
        }
    }

    private static async Task<ServerBridgeResponse> SendRequestAsync(
        ServerBridgeSettings settings,
        ServerBridgeRequest request,
        CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(settings.QueryTimeoutMilliseconds));
        using var client = new TcpClient(AddressFamily.InterNetwork);
        await client.ConnectAsync(IPAddress.Loopback, settings.Port, timeoutCts.Token);
        await using var stream = client.GetStream();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)
        {
            AutoFlush = true
        };
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        await writer.WriteLineAsync(JsonSerializer.Serialize(request, WireJsonOptions).AsMemory(), timeoutCts.Token);
        var responseJson = await reader.ReadLineAsync(timeoutCts.Token);
        if (string.IsNullOrWhiteSpace(responseJson))
            throw new IOException(ServiceMessages.Get("ServerBridgeServerBridgeDidNotRespond"));
        return JsonSerializer.Deserialize<ServerBridgeResponse>(responseJson, WireJsonOptions)
               ?? throw new IOException(ServiceMessages.Get("ServerBridgeServerBridgeReturnedAnInvalidResponse"));
    }

    private static ServerBridgeSettings NormalizeSettings(InstanceProfile profile, ServerBridgeSettings settings)
    {
        return new ServerBridgeSettings
        {
            Enabled = settings.Enabled,
            Port = settings.Port is >= MinimumPort and <= MaximumPort
                ? settings.Port
                : GetDefaultPort(profile.Id),
            AccessToken = IsValidToken(settings.AccessToken)
                ? settings.AccessToken.Trim().ToLowerInvariant()
                : Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant(),
            QueryTimeoutMilliseconds = Math.Clamp(
                settings.QueryTimeoutMilliseconds <= 0 ? 5000 : settings.QueryTimeoutMilliseconds,
                MinimumTimeoutMilliseconds,
                MaximumTimeoutMilliseconds),
            MaxCommandLength = Math.Clamp(
                settings.MaxCommandLength <= 0 ? 4096 : settings.MaxCommandLength,
                MinimumCommandLength,
                MaximumCommandLength),
            AllowRelayFallback = settings.AllowRelayFallback,
            IncludeExtendedPlayerInfo = settings.IncludeExtendedPlayerInfo,
            IncludeWorldDetails = settings.IncludeWorldDetails,
            IncludePerformanceInfo = settings.IncludePerformanceInfo,
            IncludeSensitiveFields = settings.IncludeSensitiveFields,
            EventTypes = (settings.EventTypes ?? []).Where(static x => !string.IsNullOrWhiteSpace(x)).Select(static x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(64).ToArray()
        };
    }

    private static bool IsValidToken(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length != 64)
            return false;
        return value.Trim().All(Uri.IsHexDigit);
    }

    private static int GetDefaultPort(string profileId)
    {
        var source = string.IsNullOrWhiteSpace(profileId) ? Guid.NewGuid().ToString("N") : profileId.Trim();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        var offset = (hash[0] << 8 | hash[1]) % 20000;
        return Math.Clamp(DefaultPort + offset, MinimumPort, MaximumPort);
    }

    private static string NormalizeCommand(string? command, int maxLength)
    {
        var normalized = command?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized))
            throw new InvalidOperationException(ServiceMessages.Get("ServerBridgeEnterACommand"));
        if (normalized.Length > maxLength)
            throw new InvalidOperationException(ServiceMessages.Format("ServerBridgeTheCommandMustContainAtMostCharacters", maxLength));
        return normalized.StartsWith('/') ? normalized : "/" + normalized;
    }

    private static string? FindMatchingPackage(string source, string folder, string[] files)
    {
        var zip = folder + ".zip";
        if (File.Exists(zip) && ArchiveMatches(source, zip, files)) return zip;
        return PackageMatches(source, folder, files) ? folder : null;
    }

    private static bool ArchiveMatches(string source, string path, string[] files)
    {
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return false;
        try
        {
            using var archive = ZipFile.OpenRead(path);
            if (archive.Entries.Count != files.Length) return false;
            foreach (var file in files)
            {
                var name = Path.GetRelativePath(source, file).Replace(Path.DirectorySeparatorChar, '/');
                var entry = archive.GetEntry(name);
                using var original = File.OpenRead(file);
                if (entry == null || entry.Length != original.Length) return false;
                using var packed = entry.Open();
                if (!SHA256.HashData(original).AsSpan().SequenceEqual(SHA256.HashData(packed))) return false;
            }
            return true;
        }
        catch (InvalidDataException) { return false; }
    }

    private static void DeployArchive(string source, string[] files, string destination, string backup, CancellationToken token)
    {
        // Publish a standard game mod ZIP on the same volume. Renaming a directory
        // containing a freshly copied DLL can block for tens of seconds on Windows.
        var staging = Path.Combine(Path.GetDirectoryName(destination)!, ".serverbridge-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            token.ThrowIfCancellationRequested();
            ZipFile.CreateFromDirectory(source, staging, CompressionLevel.Fastest, includeBaseDirectory: false);
            if (!ArchiveMatches(source, staging, files))
                throw new IOException(ServiceMessages.Format("ServerBridgeServerBridgePackageVerificationFailed", Path.GetFileName(destination)));
            token.ThrowIfCancellationRequested();
            if (File.Exists(destination))
            {
                try
                {
                    if (!BridgeIds.Contains(ReadArchiveModId(destination, bundledName: true), StringComparer.OrdinalIgnoreCase))
                        throw new IOException(ServiceMessages.Format("InstanceModTheTargetModNameAlreadyExists", Path.GetFileName(destination)));
                }
                catch (InvalidDataException) { /* Keep the unreadable archive in the backup. */ }
                Directory.CreateDirectory(backup);
                File.Replace(staging, destination, Path.Combine(backup, Path.GetFileName(destination)));
            }
            else File.Move(staging, destination);
        }
        finally
        {
            File.Delete(staging);
        }
    }

    private static bool SameFile(string source, string target)
    {
        if (!File.Exists(target)) return false;
        using var left = File.OpenRead(source);
        using var right = File.OpenRead(target);
        return left.Length == right.Length && SHA256.HashData(left).AsSpan().SequenceEqual(SHA256.HashData(right));
    }

    private static bool PackageMatches(string source, string destination, string[] files) =>
        Directory.Exists(destination) && !File.GetAttributes(destination).HasFlag(FileAttributes.ReparsePoint) &&
        Directory.EnumerateFiles(destination, "*", SearchOption.AllDirectories).Count() == files.Length &&
        files.All(file => SameFile(file, Path.Combine(destination, Path.GetRelativePath(source, file))));

    private static string ResolveEmbeddedSourceRoot()
    {
        var primary = Path.Combine(AppContext.BaseDirectory, "EmbeddedMods", ModFolderName);
        if (Directory.Exists(primary))
            return primary;

        var fallback = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "LauncherGo.Services",
            "EmbeddedMods",
            ModFolderName));
        if (Directory.Exists(fallback))
            return fallback;

        throw new InvalidOperationException(ServiceMessages.Format("ServerBridgeBundledServerBridgeModNotFoundSearched", primary, fallback));
    }

    private static void MoveOtherInstalledCopies(string modsPath, string destination, string folder, string backup)
    {
        foreach (var path in OtherInstalledCopies(modsPath, destination, folder))
        {
            Directory.CreateDirectory(backup);
            var target = Path.Combine(backup, Path.GetFileName(path));
            if (Directory.Exists(path)) Directory.Move(path, target); else File.Move(path, target);
        }
    }

    private static IEnumerable<string> OtherInstalledCopies(string modsPath, string destination, string folder)
    {
        var destinationFull = Path.GetFullPath(destination);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        foreach (var path in Directory.EnumerateFileSystemEntries(modsPath, "*", SearchOption.TopDirectoryOnly))
        {
            var fullPath = Path.GetFullPath(path);
            if (fullPath.Equals(destinationFull, comparison) ||
                !string.Equals(Path.GetDirectoryName(fullPath), Path.GetFullPath(modsPath), comparison))
                continue;

            string? modId = null;
            bool bundledArchive = fullPath.Equals(folder + ".zip", comparison);
            try
            {
                if (Directory.Exists(path))
                {
                    var info = Path.Combine(path, "modinfo.json");
                    if (File.Exists(info)) modId = ReadModId(File.ReadAllText(info));
                    if (modId == null && fullPath.Equals(folder, comparison) && File.Exists(Path.Combine(path, ModDllName)))
                        modId = ModId;
                }
                else if (Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    modId = ReadArchiveModId(path, bundledArchive);
                }
            }
            catch (InvalidDataException) { if (bundledArchive) modId = ModId; }
            if (!BridgeIds.Contains(modId, StringComparer.OrdinalIgnoreCase)) continue;
            yield return fullPath;
        }
    }

    private static string? ReadArchiveModId(string path, bool bundledName)
    {
        using var archive = ZipFile.OpenRead(path);
        var entry = archive.GetEntry("modinfo.json") ?? archive.Entries.FirstOrDefault(item =>
            item.Name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase));
        if (entry != null)
        {
            using var reader = new StreamReader(entry.Open());
            if (ReadModId(reader.ReadToEnd()) is { } id) return id;
        }
        return bundledName && archive.GetEntry(ModDllName) != null ? ModId : null;
    }

    private static string? ReadModId(string json)
    {
        try
        {
            var node = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions
                { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }) as JsonObject;
            return node?.FirstOrDefault(pair => pair.Key.Equals("modid", StringComparison.OrdinalIgnoreCase)).Value?.GetValue<string>();
        }
        catch { return null; }
    }

    private async Task<bool> IsModDisabledAsync(InstanceProfile profile, CancellationToken cancellationToken)
    {
        try
        {
            var rawJson = await _serverConfigService.LoadRawJsonAsync(profile, cancellationToken);
            var root = JsonNode.Parse(rawJson) as JsonObject;
            if (root?["WorldConfig"] is not JsonObject worldConfig ||
                worldConfig["DisabledMods"] is not JsonArray disabledMods)
            {
                return false;
            }

            return disabledMods
                .OfType<JsonValue>()
                .Any(static item => item.TryGetValue<string>(out var value) && IsModDisabledKey(value));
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

    private static bool IsModDisabledKey(string item) =>
        BridgeIds.Contains(item.Split('@', 2)[0], StringComparer.OrdinalIgnoreCase);

    private static string GetSettingsPath(InstanceProfile profile) =>
        Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), SettingsRelativePath);

    private sealed class ServerBridgeRequest
    {
        public int Version { get; init; }
        public string Type { get; init; } = string.Empty;
        public string Token { get; init; } = string.Empty;
        public string NewToken { get; init; } = string.Empty;
        public string Id { get; init; } = string.Empty;
        public string Command { get; init; } = string.Empty;
        public string Method { get; init; } = string.Empty;
        public JsonObject? Arguments { get; init; }
        public string[] Events { get; init; } = [];
        public long Since { get; init; }
        public int MaxQueueSize { get; init; }
    }

    private sealed class ServerBridgeResponse
    {
        public bool Success { get; init; }
        public string? Error { get; init; }
        public string? BridgeVersion { get; init; }
        public int Version { get; init; }
        public string? Id { get; init; }
        public string? ErrorCode { get; init; }
        public JsonObject? Data { get; init; }
    }

    private sealed class WireServerBridgeEvent
    {
        public int Version { get; init; }
        public string Type { get; init; } = string.Empty;
        public long Sequence { get; init; }
        public string Event { get; init; } = string.Empty;
        public DateTimeOffset TimestampUtc { get; init; }
        public JsonObject? Data { get; init; }
    }
}
