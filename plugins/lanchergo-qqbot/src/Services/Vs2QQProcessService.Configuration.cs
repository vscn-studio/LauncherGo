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
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Services;

internal sealed partial class Vs2QQProcessService
{
    private OperationResult<RobotSettings> NormalizeLaunchSettings(RobotSettings settings)
    {
        var wsUrl = (settings.OneBotWsUrl ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(wsUrl))
        {
            return OperationResult<RobotSettings>.Failed(L("请填写 OneBot WebSocket 地址。", "Enter the OneBot WebSocket address."));
        }

        if (!Uri.TryCreate(wsUrl, UriKind.Absolute, out var wsUri)
            || (wsUri.Scheme != "ws" && wsUri.Scheme != "wss"))
        {
            return OperationResult<RobotSettings>.Failed(L("OneBot WebSocket 地址必须以 ws:// 或 wss:// 开头。", "The OneBot WebSocket address must start with ws:// or wss://."));
        }

        var dbPath = string.IsNullOrWhiteSpace(settings.DatabasePath)
            ? Path.Combine(_api.DataDirectory, "vs2qq", "vs2qq.db")
            : settings.DatabasePath.Trim();
        if (!Path.IsPathRooted(dbPath))
        {
            dbPath = Path.Combine(_api.DataDirectory, dbPath);
        }
        dbPath = Path.GetFullPath(dbPath);

        var reconnectInterval = settings.ReconnectIntervalSec <= 0 ? 5 : settings.ReconnectIntervalSec;
        var defaultEncoding = string.IsNullOrWhiteSpace(settings.DefaultEncoding) ? "utf-8" : settings.DefaultEncoding.Trim();
        var fallbackEncoding = string.IsNullOrWhiteSpace(settings.FallbackEncoding) ? "gbk" : settings.FallbackEncoding.Trim();
        var normalizedSuperUsers = (settings.SuperUsers ?? [])
            .Where(x => x > 0)
            .Distinct()
            .ToList();
        var normalizedBoundGroupIds = (settings.BoundGroupIds ?? [])
            .Where(x => x > 0)
            .Distinct()
            .ToList();
        var normalizedProfileBindings = NormalizeProfileBindings(settings.ProfileBindings);
        var normalizedCustomCommands = RobotCustomCommandRules.NormalizeMany(settings.CustomCommands);
        var normalizedTeleportPoints = RobotTeleportPointRules.NormalizeMany(settings.TeleportPoints);
        var originalNews = settings.ModDbNews ?? new RobotModDbNewsSettings();
        var embeddings = settings.AiEmbeddings ?? new RobotAiEmbeddingsSettings();
        var normalizedNews = originalNews with
        {
            PublishTime = originalNews.PublishTime?.Trim() ?? "09:00",
            WindowStart = originalNews.WindowStart?.Trim() ?? "",
            WindowEnd = originalNews.WindowEnd?.Trim() ?? "",
            AiPrompt = string.IsNullOrWhiteSpace(originalNews.AiPrompt)
                ? RobotModDbNewsSettings.DefaultAiPrompt : originalNews.AiPrompt.Trim()
        };
        foreach (var groupId in normalizedProfileBindings
                     .Select(static binding => ParsePositiveInt64(binding.GroupId))
                     .Where(static id => id > 0))
        {
            if (!normalizedBoundGroupIds.Contains(groupId))
            {
                normalizedBoundGroupIds.Add(groupId);
            }
        }

        foreach (var superUserId in normalizedProfileBindings
                     .Select(static binding => ParsePositiveInt64(binding.SuperUserId))
                     .Where(static id => id > 0))
        {
            if (!normalizedSuperUsers.Contains(superUserId))
            {
                normalizedSuperUsers.Add(superUserId);
            }
        }

        var webhook = settings.Webhook ?? new RobotWebhookSettings();
        if (RobotWebhook.Validate(webhook, normalizedBoundGroupIds) is { } error)
            return OperationResult<RobotSettings>.Failed(error);
        if (normalizedNews.Enabled || normalizedNews.IntervalEnabled)
        {
            if (normalizedNews.GroupId <= 0 || !normalizedBoundGroupIds.Contains(normalizedNews.GroupId))
                return OperationResult<RobotSettings>.Failed(L("ModDB 推送群必须是已绑定的群。", "Choose a QQ group already linked to this bot."));
            if (normalizedNews.Enabled && !TimeOnly.TryParseExact(normalizedNews.PublishTime, "HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out _))
                return OperationResult<RobotSettings>.Failed(L("每日推送时间请使用 24 小时制 HH:mm。", "Enter the daily publish time in 24-hour HH:mm format."));
            if (normalizedNews.IntervalEnabled && (normalizedNews.IntervalMinutes is < 1 or > 1440 ||
                normalizedNews.IntervalCount is < 1 or > 100 ||
                !TimeOnly.TryParseExact(normalizedNews.WindowStart, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                !TimeOnly.TryParseExact(normalizedNews.WindowEnd, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
                return OperationResult<RobotSettings>.Failed(L("间隔推送须设置 1–1440 分钟、每次 1–100 个模组及 HH:mm 起止时间。",
                    "Use 1–1440 minutes, 1–100 mods per interval and HH:mm start and end times."));
            if (_profileId != null && !normalizedProfileBindings.Any(binding =>
                    binding.ProfileId.Equals(_profileId, StringComparison.OrdinalIgnoreCase) &&
                    ParsePositiveInt64(binding.GroupId) == normalizedNews.GroupId))
                return OperationResult<RobotSettings>.Failed(L("此实例机器人只能向绑定到该实例的群推送。", "This instance bot can only publish to one of its linked QQ groups."));
        }
        if (normalizedNews.UseAi)
        {
            if (normalizedNews.AiPrompt.Length > 4000)
                return OperationResult<RobotSettings>.Failed(L("AI 推送提示词不能超过 4000 个字符。", "The AI news prompt cannot exceed 4,000 characters."));
            if (settings.Ai is not { Enabled: true })
                return OperationResult<RobotSettings>.Failed(L("使用 AI 推送前，请先启用 AI 并配置 Chat Completions。", "Enable and configure AI before using it for ModDB news."));
            try { _ = GetAiEndpoint(settings.Ai); }
            catch (InvalidDataException ex) { return OperationResult<RobotSettings>.Failed(ex.Message); }
        }
        if (embeddings.Enabled)
        {
            try { _ = ModDbSemanticCatalog.GetEmbeddingEndpoint(embeddings.BaseUrl); }
            catch (InvalidDataException ex) { return OperationResult<RobotSettings>.Failed(ex.Message); }
            if (string.IsNullOrWhiteSpace(embeddings.Model) || embeddings.BatchSize is < 1 or > 200 ||
                embeddings.RefreshHours is < 1 or > 168 || embeddings.SearchResultCount is < 1 or > 5)
                return OperationResult<RobotSettings>.Failed(L("请填写嵌入模型，并将批次设为 1–200、同步间隔设为 1–168 小时、搜索结果数设为 1–5。",
                    "Set an embeddings model, batch size 1–200, refresh interval 1–168 hours and 1–5 search results."));
        }

        return OperationResult<RobotSettings>.Success(new RobotSettings
        {
            Ai = settings.Ai ?? new(),
            AiEmbeddings = embeddings with { BaseUrl = embeddings.BaseUrl?.Trim() ?? "", Model = embeddings.Model?.Trim() ?? "", ApiKey = embeddings.ApiKey?.Trim() ?? "" },
            ModDbNews = normalizedNews,
            Webhook = webhook with { },
            OneBotWsUrl = wsUrl,
            AccessToken = string.IsNullOrWhiteSpace(settings.AccessToken) ? null : settings.AccessToken.Trim(),
            BoundGroupIds = normalizedBoundGroupIds,
            ProfileBindings = normalizedProfileBindings,
            CustomCommands = normalizedCustomCommands,
            TeleportPoints = normalizedTeleportPoints,
            ReconnectIntervalSec = reconnectInterval,
            DatabasePath = dbPath,
            DefaultEncoding = defaultEncoding,
            FallbackEncoding = fallbackEncoding,
            SuperUsers = normalizedSuperUsers,
            RelayChatMessages = settings.RelayChatMessages,
            EnableNativeMarkdown = settings.EnableNativeMarkdown,
            RelayGroupChatToServer = settings.RelayGroupChatToServer,
            RelayPlayerEvents = settings.RelayPlayerEvents,
            RelayServerNotifications = settings.RelayServerNotifications,
            SendModArchiveOnServerStart = settings.SendModArchiveOnServerStart,
            EnablePlayerBinding = settings.EnablePlayerBinding
        });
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

    private sealed class Vs2QQRuntimeContext : IAsyncDisposable
    {
        private int _disposedFlag;

        public Vs2QQRuntimeContext(RobotSettings settings)
        {
            Settings = settings;
            BoundGroupIds = settings.BoundGroupIds?.Where(id => id > 0).ToHashSet() ?? [];
            CommandScope = new RobotCommandScope(settings.SuperUsers, BoundGroupIds, settings.ProfileBindings);
            CustomCommands = RobotCustomCommandRules.NormalizeMany(settings.CustomCommands)
                .ToDictionary(static command => command.Command, StringComparer.OrdinalIgnoreCase);
            TeleportPoints = RobotTeleportPointRules.NormalizeMany(settings.TeleportPoints)
                .ToDictionary(static point => point.Name, StringComparer.OrdinalIgnoreCase);
            ProfileBindings = BuildRuntimeProfileBindings(settings.ProfileBindings);
            GroupsByProfileId = BuildGroupsByProfileId(ProfileBindings);
            PlayerBindings = new RobotPlayerBindingStore(settings.DatabasePath);
        }

        public RobotSettings Settings { get; }

        public HashSet<long> BoundGroupIds { get; }

        public RobotCommandScope CommandScope { get; }

        public IReadOnlyDictionary<string, RobotCustomCommand> CustomCommands { get; }

        public IReadOnlyDictionary<string, RobotTeleportPoint> TeleportPoints { get; }

        public IReadOnlyList<Vs2QQProfileBinding> ProfileBindings { get; }

        public bool HasProfileBindings => ProfileBindings.Any(static binding => binding.GroupId > 0);

        private IReadOnlyDictionary<string, HashSet<long>> GroupsByProfileId { get; }

        public RobotPlayerBindingStore PlayerBindings { get; }

        public Vs2QQOneBotClient OneBot { get; set; } = null!;

        public ConcurrentBag<ServerBridgeSubscription> BridgeSubscriptions { get; } = [];
        public List<Task> BridgeConnectionTasks { get; } = [];
        public ModDbDailyNewsScheduler? NewsScheduler { get; set; }
        public Task? NewsTask { get; set; }
        public Microsoft.AspNetCore.Builder.WebApplication? Webhook { get; set; }

        public string GetPrimaryProfileIdForGroup(long groupId)
        {
            var profiles = CommandScope.GetProfileIdsForGroup(groupId);
            return profiles.Count == 1 ? profiles[0] : string.Empty;
        }

        private IReadOnlyList<long> GetBoundGroupIdsForProfile(string profileId)
        {
            return GroupsByProfileId.TryGetValue(profileId, out var groups)
                ? groups.ToList()
                : [];
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposedFlag, 1) == 1)
            {
                return;
            }

            await OneBot.DisposeAsync();
            PlayerBindings.Dispose();
        }

        private static IReadOnlyList<Vs2QQProfileBinding> BuildRuntimeProfileBindings(IEnumerable<RobotProfileBinding>? bindings)
        {
            var result = new List<Vs2QQProfileBinding>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var binding in bindings ?? [])
            {
                var profileId = binding.ProfileId?.Trim() ?? string.Empty;
                var groupId = ParsePositiveInt64(binding.GroupId);
                var superUserId = ParsePositiveInt64(binding.SuperUserId);
                if (string.IsNullOrWhiteSpace(profileId) ||
                    (groupId <= 0 && superUserId <= 0))
                {
                    continue;
                }

                var key = $"{profileId}|{groupId}|{superUserId}";
                if (!seen.Add(key))
                {
                    continue;
                }

                result.Add(new Vs2QQProfileBinding(profileId, groupId, superUserId));
            }

            return result;
        }

        private static IReadOnlyDictionary<string, HashSet<long>> BuildGroupsByProfileId(IEnumerable<Vs2QQProfileBinding> bindings)
        {
            var result = new Dictionary<string, HashSet<long>>(StringComparer.OrdinalIgnoreCase);
            foreach (var binding in bindings)
            {
                if (binding.GroupId <= 0)
                {
                    continue;
                }

                if (!result.TryGetValue(binding.ProfileId, out var groups))
                {
                    groups = [];
                    result[binding.ProfileId] = groups;
                }

                groups.Add(binding.GroupId);
            }

            return result;
        }
    }

    private readonly record struct Vs2QQProfileBinding(string ProfileId, long GroupId, long SuperUserId);

    private readonly record struct GroupMemberDisplayNameCacheEntry(string DisplayName, DateTimeOffset ExpiresAtUtc);
}
