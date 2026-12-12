using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;

using LauncherGo.QQBot.Configuration;
using LauncherGo.PluginSdk.Hosting;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal sealed partial class Vs2QQProcessService
{
    private const int TemporalGearId = 1899;
    private const string TemporalGearCode = "game:gear-temporal";
    private static int _encodingProviderRegistered;

    private const int MaxOneBotMessageLength = 1800;
    private static readonly TimeSpan RecentRelaySignatureWindow = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan GroupMemberDisplayNameCacheDuration = TimeSpan.FromMinutes(10);
    private static readonly Regex CqImageRegex = new(@"\[CQ:image,[^\]]+\]", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex CqAtRegex = new(@"\[CQ:at,(?<params>[^\]]+)\]", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex CqAtQqParameterRegex = new(@"(?:^|,)qq=(?<qq>[^,]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex CqCodeRegex = new(@"\[CQ:[^\]]+\]", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex HtmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex MultiWhitespaceRegex = new(@"\s{2,}", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex QqIdentifierRegex = new(@"^[1-9]\d{4,11}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex QqNumberMentionRegex = new(@"(?<![\p{L}\p{N}_])@[1-9]\d{4,11}(?!\d)", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex TimePartRegex = new(@"(?<time>\d{2}:\d{2}:\d{2})", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex ModReleaseRequestRegex = new(@"^(?<modid>[A-Za-z0-9][A-Za-z0-9._-]{0,127})@(?<version>v?\d+(?:\.\d+){1,5}(?:[-+][0-9A-Za-z.-]+)?)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex GroupRelayEchoRegex = new(@"^\[(?:群聊|group)\s+\d{1,2}:\d{2}:\d{2}\]", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex ServerRelayEchoRegex = new(@"^\[(?:服务器|server)\s+\d{1,2}:\d{2}:\d{2}\]", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly SemaphoreSlim _runtimeGate = new(1, 1);
    private readonly IServerProcessService _serverProcessService;
    private readonly IServerTransport _serverTransport;
    private readonly IInstanceProfileService _instanceProfileService;
    private readonly IInstanceSaveService _instanceSaveService;
    private readonly ModDbSemanticCatalog _semanticCatalog;
    private readonly IInstanceServerConfigService _instanceServerConfigService;
    private readonly IInstanceModService _instanceModService;
    private readonly IModFileArchiveService _modFileArchiveService;
    private readonly IModListExportService _modListExportService;
    private readonly ILauncherPreferencesService _launcherPreferencesService;
    private readonly IServerBridgeService? _serverBridgeService;
    private readonly LauncherGo.PluginSdk.ILauncherGoExtensionApi _api;
    private readonly Func<string, bool> _acceptsProfile;
    private readonly string _connectionDirectory;
    private readonly string? _profileId;
    private readonly Func<string?, RobotSettings, long, bool>? _yieldGroup;
    private readonly HashSet<(long Self, long Group, long User, long Message)> _recentMessages = [];
    private readonly Queue<(long Self, long Group, long User, long Message)> _messageOrder = new();
    private readonly Dictionary<string, (bool Running, bool Ready)> _serverStartStates = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _runCts;
    private Task? _runTask;
    private Vs2QQRuntimeContext? _runtime;

    public event EventHandler<string>? OutputReceived;

    public event EventHandler<RobotRuntimeStatus>? StatusChanged;

    public bool IsConnected => _runtime?.OneBot.IsConnected == true;
    internal RobotSettings? RunningSettings => Volatile.Read(ref _runtime)?.Settings;

    public RobotRuntimeStatus CurrentStatus { get; private set; } = new();

    public Vs2QQProcessService(LauncherGo.PluginSdk.ILauncherGoExtensionApi api, string connectionDirectory,
        string? profileId, Func<string?, RobotSettings, long, bool>? yieldGroup, Func<string, bool> acceptsProfile)
    {
        _api = api;
        _connectionDirectory = connectionDirectory;
        _semanticCatalog = new ModDbSemanticCatalog(connectionDirectory, EmitOutput);
        _profileId = profileId;
        _yieldGroup = yieldGroup;
        _acceptsProfile = acceptsProfile;
        _serverProcessService = api.Servers;
        _serverTransport = api.ServerTransport;
        _instanceProfileService = api.Instances;
        _instanceSaveService = api.Saves;
        _instanceServerConfigService = api.Configurations;
        _instanceModService = api.Mods;
        _modFileArchiveService = api.GetService<IModFileArchiveService>();
        _modListExportService = api.GetService<IModListExportService>();
        _launcherPreferencesService = api.GetService<ILauncherPreferencesService>();
        _serverBridgeService = api.ServerBridge;
        foreach (var status in _serverProcessService.GetCurrentStatuses())
            if (!string.IsNullOrWhiteSpace(status.ProfileId)) _serverStartStates[status.ProfileId] = (status.IsRunning, status.IsReady);
        _serverProcessService.StatusChanged += OnServerStatusChanged;
        if (Interlocked.Exchange(ref _encodingProviderRegistered, 1) == 0)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }
    }

    public async Task<OperationResult> StartAsync(RobotSettings settings, CancellationToken cancellationToken = default)
    {
        await _runtimeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        FileStream? ownership = null;
        try
        {
            if (_runtime is not null && CurrentStatus.IsRunning)
            {
                return OperationResult.Failed(L("QQ 机器人已在运行。", "The QQ bot is already running."));
            }

            var normalizeResult = NormalizeLaunchSettings(settings);
            if (!normalizeResult.IsSuccess || normalizeResult.Value is null)
            {
                return OperationResult.Failed(normalizeResult.Message ?? L("QQ 机器人配置无效。", "Invalid QQ bot settings."));
            }

            var normalized = normalizeResult.Value;
            var bridgeProfiles = normalized.ProfileBindings.Select(b => b.ProfileId).Where(id => id.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(GetScopedProfile).OfType<InstanceProfile>().ToArray();
            try { ownership = BackgroundHostFiles.AcquireHost(_connectionDirectory); }
            catch (IOException ex)
            {
                return OperationResult.Failed(L("此 QQ 连接正在被其他启动器使用，或无法锁定连接目录。", "This QQ connection is in use or its directory could not be locked."), ex);
            }
            var runtime = new Vs2QQRuntimeContext(normalized);
            var oneBot = new Vs2QQOneBotClient(
                normalized.OneBotWsUrl,
                normalized.AccessToken,
                normalized.ReconnectIntervalSec,
                normalized.EnableNativeMarkdown,
                EmitOutput,
                (eventPayload, token) => HandleOneBotEventAsync(runtime, eventPayload, token),
                connected =>
                {
                    var eventId = connected ? "qqbot.connected" : "qqbot.disconnected";
                    foreach (var id in normalized.ProfileBindings.Select(binding => binding.ProfileId).Distinct(StringComparer.OrdinalIgnoreCase))
                        if (_acceptsProfile(id)) _api.Webhooks.PublishEvent(eventId, id);
                });
            runtime.OneBot = oneBot;
            if (normalized.Webhook.Enabled)
            {
                try
                {
                    runtime.Webhook = await RobotWebhook.StartAsync(normalized.Webhook, (text, token) =>
                        oneBot.SendGroupMsgAsync(normalized.Webhook.GroupId, RobotOneBotMessageBuilder.BuildTextMessage(text), token),
                        cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    await runtime.DisposeAsync().ConfigureAwait(false);
                    return OperationResult.Failed(L("启动入站 Webhook 失败。", "Could not start the incoming webhook.") + " " + ex.Message, ex);
                }
            }
            _runCts = new CancellationTokenSource();
            var runToken = _runCts.Token;
            if (_serverBridgeService is not null)
            {
                foreach (var profile in bridgeProfiles)
                {
                    runtime.BridgeConnectionTasks.Add(Task.Run(
                        () => MaintainBridgeSubscriptionAsync(runtime, profile, runToken),
                        CancellationToken.None));
                }
            }

            _runtime = runtime;
            var lease = ownership;
            var newsScheduler = CreateModDbDailyNewsScheduler(runtime);
            runtime.NewsScheduler = newsScheduler;
            if (normalized.ModDbNews.Enabled || normalized.ModDbNews.IntervalEnabled)
            {
                var news = normalized.ModDbNews;
                runtime.NewsTask = Task.Run(() => RunModDbNewsAsync(newsScheduler, news, runToken), CancellationToken.None);
            }
            if (normalized.AiEmbeddings.Enabled)
                _semanticCatalog.Start(normalized.AiEmbeddings);
            _runTask = Task.Run(() => RunRuntimeAsync(runtime, runToken, lease), CancellationToken.None);
            ownership = null;

            CurrentStatus = new RobotRuntimeStatus
            {
                IsRunning = true,
                ProcessId = Environment.ProcessId,
                StartedAtUtc = DateTimeOffset.UtcNow,
                OneBotWsUrl = normalized.OneBotWsUrl
            };
            StatusChanged?.Invoke(this, CurrentStatus);
            EmitOutput(L("[system] QQ 机器人已启动。", "[system] QQ bot started."));
            EmitOutput(string.Format(L("[system] QQ 机器人数据库：{0}", "[system] QQ bot database: {0}"), normalized.DatabasePath));

            return OperationResult.Success(L("QQ 机器人已启动。", "QQ bot started."));
        }
        catch (Exception ex)
        {
            return OperationResult.Failed(L("QQ 机器人启动失败。", "Could not start the QQ bot."), ex);
        }
        finally
        {
            ownership?.Dispose();
            _runtimeGate.Release();
        }
    }

    private InstanceProfile? GetScopedProfile(string id) =>
        _acceptsProfile(id) ? _instanceProfileService.GetProfileById(id) : null;

    private InstanceProfile[] GetScopedProfiles() =>
        _instanceProfileService.GetProfiles().Where(profile => _acceptsProfile(profile.Id)).ToArray();

    public async Task<OperationResult> StopAsync(TimeSpan gracefulTimeout, CancellationToken cancellationToken = default)
    {
        Task? runTask;

        await _runtimeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_runtime is null || _runTask is null || !CurrentStatus.IsRunning)
            {
                return OperationResult.Success(L("QQ 机器人未运行。", "The QQ bot is stopped."));
            }

            runTask = _runTask;
            _runCts?.Cancel();
        }
        finally
        {
            _runtimeGate.Release();
        }

        try
        {
            await runTask.WaitAsync(gracefulTimeout, cancellationToken).ConfigureAwait(false);
            return OperationResult.Success(L("QQ 机器人已停止。", "QQ bot stopped."));
        }
        catch (TimeoutException) { return OperationResult.Failed(L("等待 QQ 机器人停止超时。", "Timed out waiting for the QQ bot to stop.")); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return OperationResult.Failed(L("QQ 机器人停止失败。", "Could not stop the QQ bot."), ex);
        }
    }

    private async Task RunRuntimeAsync(Vs2QQRuntimeContext runtime, CancellationToken cancellationToken, FileStream lease)
    {
        try
        {
            await runtime.OneBot.RunForeverAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal cancellation.
        }
        catch (Exception ex)
        {
            EmitOutput(string.Format(L("[system] QQ 机器人运行异常。{0}", "[system] QQ bot error. {0}"), ex.Message));
        }
        finally
        {
            await FinalizeRuntimeAsync(runtime, lease).ConfigureAwait(false);
        }
    }

    private async Task FinalizeRuntimeAsync(Vs2QQRuntimeContext runtime, FileStream lease)
    {
        try
        {
            _runCts!.Cancel();
            if (runtime.Webhook is { } webhook)
            {
                try { await webhook.StopAsync().ConfigureAwait(false); }
                finally { await webhook.DisposeAsync().ConfigureAwait(false); }
            }
            try { await Task.WhenAll(runtime.BridgeConnectionTasks).ConfigureAwait(false); } catch { }
            if (runtime.NewsTask is { } newsTask)
            {
                try { await newsTask.ConfigureAwait(false); }
                catch (OperationCanceledException) when (_runCts!.IsCancellationRequested) { }
                catch (Exception ex) { EmitOutput("[warn] ModDB daily publisher stopped. " + ex.Message); }
            }
            await _semanticCatalog.StopAsync().ConfigureAwait(false);
            foreach (var subscription in runtime.BridgeSubscriptions)
            {
                try { await subscription.DisposeAsync().ConfigureAwait(false); } catch { }
            }
            await runtime.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            await _runtimeGate.WaitAsync().ConfigureAwait(false);
            try
            {
                lease.Dispose();
                _runCts!.Dispose();
                _runCts = null;
                _runTask = null;
                _runtime = null;
                CurrentStatus = new RobotRuntimeStatus { OneBotWsUrl = runtime.Settings.OneBotWsUrl };
                StatusChanged?.Invoke(this, CurrentStatus);
                EmitOutput(L("[system] QQ 机器人已停止。", "[system] QQ bot stopped."));
            }
            finally { _runtimeGate.Release(); }
        }
    }

    internal string GetAiEmbeddingsStatus() => _semanticCatalog.GetStatus();

    private async Task HandleOneBotEventAsync(Vs2QQRuntimeContext runtime, JsonObject eventPayload, CancellationToken cancellationToken)
    {
        if (!string.Equals(GetString(eventPayload, "post_type"), "message", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var userId = GetInt64(eventPayload, "user_id");
        var selfId = GetInt64(eventPayload, "self_id", -1);
        if (userId > 0 && userId == selfId)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (_profileId != null && _instanceProfileService is not System.Collections.Specialized.INotifyCollectionChanged &&
            _instanceProfileService.GetProfileById(_profileId) == null)
        {
            // Older hosts do not announce instance removal. Retire this socket on its next message.
            _runCts!.Cancel();
            return;
        }
        long group = GetInt64(eventPayload, "group_id");
        if (group > 0 && _yieldGroup?.Invoke(_profileId, runtime.Settings, group) == true) return;
        if (long.TryParse(GetString(eventPayload, "message_id"), out var messageId) && messageId != 0)
        {
            var key = (selfId, group, userId, messageId);
            lock (_recentMessages)
            {
                if (!_recentMessages.Add(key)) return;
                _messageOrder.Enqueue(key);
                if (_messageOrder.Count > 2048) _recentMessages.Remove(_messageOrder.Dequeue());
            }
        }
        var rawMessage = (await ExtractPlainTextAsync(runtime, eventPayload, cancellationToken)).Trim();
        if (string.IsNullOrWhiteSpace(rawMessage))
        {
            return;
        }

        if (rawMessage.StartsWith('/'))
        {
            try
            {
                await HandleCommandAsync(runtime, eventPayload, rawMessage, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                EmitOutput(string.Format(L("[warn] 命令处理失败。{0}", "[warn] Command failed. {0}"), ex.Message));
                try
                {
                    await ReplyAsync(runtime, eventPayload, string.Format(L("命令执行失败。{0}", "Command failed. {0}"), ex.Message), cancellationToken);
                }
                catch (Exception replyEx)
                {
                    EmitOutput(string.Format(L("[warn] 命令失败后无法发送回复。{0}", "[warn] Could not send a reply after the command failed. {0}"), replyEx.Message));
                }
            }
            return;
        }

        if (IsGroupMessage(eventPayload) && (runtime.Settings.Ai is { Enabled: true } || runtime.Settings.AiEmbeddings.Enabled) &&
            runtime.CommandScope.IsGroupBound(group) && TryGetMentionPrompt(eventPayload, rawMessage, selfId, out var aiPrompt))
        {
            await HandleGroupAiAsync(runtime, eventPayload, aiPrompt, cancellationToken);
            return;
        }

        if (IsGroupMessage(eventPayload) && TryParseModReleaseRequest(rawMessage, out var modId, out var version))
        {
            await HandleModReleaseRequestAsync(runtime, eventPayload, modId, version, cancellationToken);
            return;
        }

        if (TryBuildOutboundGroupMessage(runtime, eventPayload, rawMessage, out var outboundMessage))
        {
            var groupId = GetInt64(eventPayload, "group_id");
            if (groupId > 0)
            {
                await SendToGameServerAsync(runtime, groupId, outboundMessage, cancellationToken);
            }
            return;
        }

    }

    internal static bool TryParseModReleaseRequest(string message, out string modId, out string version)
    {
        var match = ModReleaseRequestRegex.Match(message.Trim());
        modId = match.Success ? match.Groups["modid"].Value : string.Empty;
        version = match.Success ? match.Groups["version"].Value : string.Empty;
        return match.Success;
    }

    private async Task HandleCommandAsync(
        Vs2QQRuntimeContext runtime,
        JsonObject eventPayload,
        string rawCommand,
        CancellationToken cancellationToken)
    {
        var firstSpace = rawCommand.IndexOf(' ');
        var command = (firstSpace >= 0 ? rawCommand[..firstSpace] : rawCommand).Trim().ToLowerInvariant();
        var args = firstSpace >= 0 ? rawCommand[(firstSpace + 1)..].Trim() : string.Empty;

        switch (command)
        {
            case "/help":
                await ReplyAsync(runtime, eventPayload, BuildHelpText(runtime), cancellationToken);
                return;
            case "/send":
                await HandleSendCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/server":
                await HandleServerCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/bind":
                await HandleBindCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/myinfo":
                await HandleMyInfoCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/tp":
                await HandleTeleportCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/ai":
                await HandleAiCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/moddb":
                await HandleModDbCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/modslist":
                await HandleModsListCommandAsync(runtime, eventPayload, args, cancellationToken);
                return;
            case "/modfile":
                await HandleModFileCommandAsync(
                    runtime,
                    eventPayload,
                    args,
                    ModFileArchiveScope.UniversalOnly,
                    cancellationToken);
                return;
            case "/modfileall":
                await HandleModFileCommandAsync(
                    runtime,
                    eventPayload,
                    args,
                    ModFileArchiveScope.All,
                    cancellationToken);
                return;
            default:
                if (runtime.CustomCommands.TryGetValue(command, out var customCommand))
                {
                    await ReplyAsync(
                        runtime,
                        eventPayload,
                        RobotOneBotMessageBuilder.BuildCustomMessage(customCommand),
                        cancellationToken);
                    return;
                }

                await ReplyAsync(runtime, eventPayload, "Unknown command. Use /help.", cancellationToken);
                return;
        }
    }
}
