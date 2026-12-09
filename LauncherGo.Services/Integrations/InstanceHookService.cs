using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

public sealed class InstanceHookService(IServerProcessService servers, IInstanceProfileService profiles, IServerBridgeService? bridge = null) : IInstanceHookService, IAsyncDisposable
{
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false });
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private readonly object _gate = new();
    private readonly SemaphoreSlim _workspaceChange = new(1);
    private readonly IntegrationLog _log = new();
    private readonly Dictionary<string, ServerRuntimeStatus> _states = new(StringComparer.OrdinalIgnoreCase);
    private List<InstanceHook> _rules = [];
    private string? _file;
    private CancellationTokenSource? _lifetime;
    private Channel<Delivery>? _queue;
    private Task _worker = Task.CompletedTask;
    private Task _bridgeWorker = Task.CompletedTask;
    private readonly Dictionary<string, RegisteredEvent> _events = new(StringComparer.Ordinal);
    private static readonly InstanceHookEvent[] BridgeEvents =
    [
        new("player.died", "Player died", "玩家死亡"),
        new("chat", "Game chat", "游戏聊天"),
        new("server.notification", "Server notification", "服务器通知")
    ];
    private DateTimeOffset _lastOverflow;

    private sealed record Delivery(InstanceHook Rule, string Event, string InstanceId, DateTimeOffset Timestamp, string? Player, string? Message = null);

    private sealed class RegisteredEvent(InstanceHookService owner, InstanceHookEvent definition,
        Func<InstanceProfile, CancellationToken, Task<bool>> supports) : IDisposable
    {
        public InstanceHookEvent Definition { get; } = definition;
        public Func<InstanceProfile, CancellationToken, Task<bool>> Supports { get; } = supports;
        public void Dispose()
        {
            lock (owner._gate)
                if (ReferenceEquals(owner._events.GetValueOrDefault(Definition.Id), this)) owner._events.Remove(Definition.Id);
        }
    }

    public IDisposable RegisterEvent(InstanceHookEvent definition, Func<InstanceProfile, CancellationToken, Task<bool>> supports)
    {
        if (string.IsNullOrWhiteSpace(definition.Id) || definition.Id.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')) ||
            BridgeEvents.Any(item => item.Id == definition.Id) ||
            definition.Id is "server.started" or "server.stopped" or "player.joined" or "player.left" or "hook.test")
            throw new ArgumentException(ServiceMessages.Get("InstanceHookInvalidOrReservedEventID"), nameof(definition));
        var registration = new RegisteredEvent(this, definition, supports);
        lock (_gate) _events.Add(definition.Id, registration);
        return registration;
    }

    public async Task<IReadOnlyList<InstanceHookEvent>> GetAvailableEventsAsync(string profileId, CancellationToken cancellationToken = default)
    {
        RegisteredEvent[] registered;
        lock (_gate) registered = _events.Values.ToArray();
        var candidates = profiles.GetProfiles()
            .Where(p => profileId.Length == 0 || p.Id.Equals(profileId, StringComparison.OrdinalIgnoreCase)).ToArray();
        var available = new Dictionary<string, InstanceHookEvent>(StringComparer.Ordinal);
        foreach (var profile in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyCollection<string> enabledBridgeEvents = [];
            if (bridge != null && await bridge.GetServerBridgeModEnabledAsync(profile, cancellationToken).ConfigureAwait(false))
            {
                var settings = await bridge.LoadSettingsAsync(profile, cancellationToken).ConfigureAwait(false);
                if (settings.Enabled) enabledBridgeEvents = settings.EventTypes;
                foreach (var definition in BridgeEvents.Where(item => enabledBridgeEvents.Contains(item.Id, StringComparer.OrdinalIgnoreCase)))
                    available[definition.Id] = definition;
            }
            foreach (var item in registered)
            {
                if (available.ContainsKey(item.Definition.Id) || item.Definition.FromServerBridge &&
                    !enabledBridgeEvents.Contains(item.Definition.Id, StringComparer.OrdinalIgnoreCase)) continue;
                if (await item.Supports(profile, cancellationToken).ConfigureAwait(false))
                    available[item.Definition.Id] = item.Definition;
            }
        }
        return available.Values.ToArray();
    }

    public void PublishEvent(string eventId, string profileId, string? player = null, string? message = null)
    {
        if (string.IsNullOrWhiteSpace(profileId)) return;
        lock (_gate)
        {
            if (!_events.ContainsKey(eventId)) return;
            QueueEvent(InstanceEventKind.None, eventId, profileId, player, message, DateTimeOffset.UtcNow);
        }
    }

    public async Task OpenWorkspaceAsync(string workspace)
    {
        var file = Path.GetFullPath(Path.Combine(workspace, "integrations", "hooks.json"));
        await _workspaceChange.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_file == file) return;
            await CloseWorkspaceAsync().ConfigureAwait(false);
            var rules = File.Exists(file)
                ? JsonSerializer.Deserialize<List<InstanceHook>>(await File.ReadAllTextAsync(file).ConfigureAwait(false), Json) ?? throw new InvalidDataException(ServiceMessages.Get("InstanceHookInvalidHookConfiguration"))
                : [];
            foreach (var rule in rules) ValidateConditions(rule);
            var queue = Channel.CreateBounded<Delivery>(new BoundedChannelOptions(512) { SingleReader = true });
            lock (_gate)
            {
                _file = file;
                _rules = rules;
                _states.Clear();
                _log.Clear();
                _lastOverflow = default;
                _queue = queue;
                _lifetime = new();
                servers.StatusChanged += StatusChanged;
                foreach (var status in servers.GetCachedStatuses())
                    if (!string.IsNullOrEmpty(status.ProfileId)) _states[status.ProfileId] = status;
                _worker = ProcessQueueAsync(queue.Reader, _lifetime.Token);
                _bridgeWorker = WatchBridgeEventsAsync(_lifetime.Token);
            }
        }
        finally { _workspaceChange.Release(); }
    }

    public IReadOnlyList<InstanceHook> GetRules() { lock (_gate) return _rules.ToArray(); }
    public IReadOnlyList<string> GetLog() => _log.Snapshot();

    public void Save(InstanceHook rule)
    {
        Validate(rule);
        lock (_gate)
        {
            var next = _rules.ToList();
            int index = next.FindIndex(r => r.Id == rule.Id);
            if (index < 0) next.Add(rule);
            else next[index] = rule;
            Persist(next);
        }
    }

    public void Remove(Guid id)
    {
        lock (_gate) Persist(_rules.Where(r => r.Id != id).ToList());
    }

    private void Persist(List<InstanceHook> next)
    {
        var file = _file ?? throw new InvalidOperationException(ServiceMessages.Get("InstanceHookOpenAWorkspaceFirst"));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(next, Json));
            File.Move(temporary, file, true);
            _rules = next;
        }
        finally { File.Delete(temporary); }
    }

    private static void Validate(InstanceHook rule)
    {
        if (string.IsNullOrWhiteSpace(rule.Name) || rule.Name.Any(char.IsControl)) throw new ArgumentException(ServiceMessages.Get("InstanceHookEnterANameForTheHookRule"));
        if (rule.Events == InstanceEventKind.None && rule.AdditionalEvents.Count == 0) throw new ArgumentException(ServiceMessages.Get("InstanceHookSelectAtLeastOneInstanceEvent"));
        ValidateConditions(rule);
        if (rule.Channel == PushChannel.Webhook)
        {
            if (!Uri.TryCreate(rule.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
                string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo)) throw new ArgumentException(ServiceMessages.Get("InstanceHookEnterAValidHTTPOrHTTPSURL"));
            if (rule.Method is not ("POST" or "PUT" or "PATCH")) throw new ArgumentException(ServiceMessages.Get("InstanceHookSelectPOSTPUTOrPATCH"));
            if (rule.BearerToken.Any(char.IsControl)) throw new ArgumentException(ServiceMessages.Get("InstanceHookInvalidBearerToken"));
        }
        else if (rule.Channel == PushChannel.Smtp)
        {
            if (string.IsNullOrWhiteSpace(rule.MailHost) || rule.MailPort is < 1 or > 65535) throw new ArgumentException(ServiceMessages.Get("InstanceHookEnterAnSMTPHostAndAValid"));
            _ = new MailAddress(rule.From);
            var recipients = new MailAddressCollection();
            recipients.Add(rule.To);
        }
        else throw new ArgumentException(ServiceMessages.Get("InstanceHookUnknownDeliveryMethod"));
    }

    private static void ValidateConditions(InstanceHook rule)
    {
        if (rule.Conditions == null || rule.Conditions.Any(c => c == null || !Enum.IsDefined(c.Field) ||
            !Enum.IsDefined(c.Comparison) || string.IsNullOrWhiteSpace(c.Value)))
            throw new ArgumentException(ServiceMessages.Get("InstanceHookInvalidCondition"));
    }

    private void StatusChanged(object? sender, ServerRuntimeStatus status)
    {
        if (status.ProfileId is not { Length: > 0 } id) return;
        lock (_gate)
        {
            if (_queue == null) return;
            _states.TryGetValue(id, out var previous);
            _states[id] = status;
            var wasRunning = previous?.IsRunning == true;
            if (status.IsRunning != wasRunning)
                QueueEvent(status.IsRunning ? InstanceEventKind.ServerStarted : InstanceEventKind.ServerStopped, id);
            if (wasRunning && status.IsRunning)
            {
                foreach (var name in status.OnlinePlayerNames.Except(previous!.OnlinePlayerNames, StringComparer.OrdinalIgnoreCase))
                    QueueEvent(InstanceEventKind.PlayerJoined, id, name);
                foreach (var name in previous.OnlinePlayerNames.Except(status.OnlinePlayerNames, StringComparer.OrdinalIgnoreCase))
                    QueueEvent(InstanceEventKind.PlayerLeft, id, name);
            }
        }
    }

    private void QueueEvent(InstanceEventKind kind, string id, string? player = null)
    {
        var name = kind switch {
            InstanceEventKind.ServerStarted => "server.started", InstanceEventKind.ServerStopped => "server.stopped",
            InstanceEventKind.PlayerJoined => "player.joined", InstanceEventKind.PlayerLeft => "player.left",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        QueueEvent(kind, name, id, player, null, DateTimeOffset.UtcNow);
    }

    private void QueueEvent(InstanceEventKind kind, string name, string id, string? player, string? message, DateTimeOffset now)
    {
        if (_queue == null) return;
        foreach (var rule in _rules)
        {
            bool selected = kind == InstanceEventKind.None ? rule.AdditionalEvents.Contains(name, StringComparer.Ordinal) : rule.Events.HasFlag(kind);
            if (!rule.Enabled || !selected || rule.ProfileId.Length != 0 &&
                !id.Equals(rule.ProfileId, StringComparison.OrdinalIgnoreCase)) continue;
            if (!MatchesConditions(rule, name, id, player, message)) continue;
            if (!_queue.Writer.TryWrite(new(rule, name, id, now, player, message)) && now - _lastOverflow > TimeSpan.FromMinutes(1))
            {
                _log.Add("推送队列已满，部分事件未投递。", true);
                _lastOverflow = now;
            }
        }
    }

    private bool MatchesConditions(InstanceHook rule, string eventId, string instanceId, string? player, string? message) =>
        rule.Conditions.All(condition =>
        {
            var value = condition.Field switch
            {
                InstanceHookField.Player => player,
                InstanceHookField.Message => message,
                InstanceHookField.Event => eventId,
                InstanceHookField.InstanceId => instanceId,
                InstanceHookField.InstanceName => profiles.GetProfileById(instanceId)?.Name ?? instanceId,
                _ => null
            };
            if (value == null || string.IsNullOrWhiteSpace(condition.Value)) return false;
            var comparison = condition.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return condition.Comparison switch
            {
                InstanceHookComparison.Equals => value.Equals(condition.Value, comparison),
                InstanceHookComparison.NotEquals => !value.Equals(condition.Value, comparison),
                InstanceHookComparison.Contains => value.Contains(condition.Value, comparison),
                InstanceHookComparison.StartsWith => value.StartsWith(condition.Value, comparison),
                InstanceHookComparison.EndsWith => value.EndsWith(condition.Value, comparison),
                _ => false
            };
        });

    private async Task WatchBridgeEventsAsync(CancellationToken token)
    {
        if (bridge == null) return;
        var subscriptions = new Dictionary<string, (CancellationTokenSource Lifetime, Task Worker, string[] Events)>(StringComparer.OrdinalIgnoreCase);
        using var interval = new PeriodicTimer(TimeSpan.FromSeconds(2));
        try
        {
            while (await interval.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                Dictionary<string, string[]> active;
                lock (_gate)
                {
                    var supported = BridgeEvents.Concat(_events.Values.Select(item => item.Definition).Where(item => item.FromServerBridge))
                        .Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
                    active = _states.Where(pair => pair.Value.IsRunning)
                        .ToDictionary(pair => pair.Key, pair => _rules
                            .Where(rule => rule.Enabled && (rule.ProfileId.Length == 0 || rule.ProfileId.Equals(pair.Key, StringComparison.OrdinalIgnoreCase)))
                            .SelectMany(rule => rule.AdditionalEvents).Where(supported.Contains).Distinct().Order(StringComparer.Ordinal).ToArray(),
                            StringComparer.OrdinalIgnoreCase);
                }
                foreach (var (id, subscription) in subscriptions.ToArray())
                {
                    if (active.TryGetValue(id, out var events) && events.SequenceEqual(subscription.Events)) continue;
                    await CloseAsync(subscription).ConfigureAwait(false);
                    subscriptions.Remove(id);
                }
                foreach (var (id, events) in active.Where(pair => pair.Value.Length != 0))
                {
                    if (subscriptions.ContainsKey(id) || profiles.GetProfileById(id) is not { } profile) continue;
                    var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
                    subscriptions[id] = (lifetime, ListenAsync(profile, events, lifetime.Token), events);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            foreach (var subscription in subscriptions.Values) await CloseAsync(subscription).ConfigureAwait(false);
        }

        async Task ListenAsync(InstanceProfile profile, string[] events, CancellationToken lifetime)
        {
            while (!lifetime.IsCancellationRequested)
            {
                try
                {
                    using var readiness = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
                    await using var subscription = await bridge.SubscribeAsync(profile,
                        new ServerBridgeSubscriptionOptions { Events = events, StartFromLatest = true },
                        async evt =>
                        {
                            RegisteredEvent? registration;
                            lock (_gate) registration = _events.GetValueOrDefault(evt.Event);
                            if (registration != null && !await registration.Supports(profile, lifetime).ConfigureAwait(false)) return;
                            lock (_gate)
                            {
                                if (!BridgeEvents.Any(item => item.Id == evt.Event) &&
                                    (registration == null || !ReferenceEquals(_events.GetValueOrDefault(evt.Event), registration))) return;
                                QueueEvent(InstanceEventKind.None, evt.Event, profile.Id, evt.Data["name"]?.GetValue<string>(),
                                    (evt.Data["message"] ?? evt.Data["deathMessage"])?.GetValue<string>(), evt.TimestampUtc);
                            }
                        }, readiness.Token).ConfigureAwait(false);
                    await Task.Delay(Timeout.InfiniteTimeSpan, lifetime).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { return; }
                catch (Exception)
                {
                    try { await Task.Delay(TimeSpan.FromSeconds(3), lifetime).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { return; }
                }
            }
        }

        static async Task CloseAsync((CancellationTokenSource Lifetime, Task Worker, string[] Events) subscription)
        {
            await subscription.Lifetime.CancelAsync().ConfigureAwait(false);
            await subscription.Worker.ConfigureAwait(false);
            subscription.Lifetime.Dispose();
        }
    }

    private async Task ProcessQueueAsync(ChannelReader<Delivery> queue, CancellationToken token)
    {
        try
        {
            await foreach (var item in queue.ReadAllAsync(token).ConfigureAwait(false))
            {
                lock (_gate) { if (!_rules.Contains(item.Rule)) continue; }
                try { await SendAsync(item, token).ConfigureAwait(false); }
                catch (Exception) when (!token.IsCancellationRequested) { /* SendAsync records delivery failures. */ }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    public async Task TestAsync(Guid id, CancellationToken cancellationToken = default)
    {
        InstanceHook rule;
        CancellationTokenSource lifetime;
        lock (_gate)
        {
            rule = _rules.First(r => r.Id == id);
            lifetime = CancellationTokenSource.CreateLinkedTokenSource(_lifetime!.Token, cancellationToken);
        }
        using (lifetime) await SendAsync(new(rule, "hook.test", rule.ProfileId, DateTimeOffset.UtcNow, null), lifetime.Token).ConfigureAwait(false);
    }

    private async Task SendAsync(Delivery item, CancellationToken token)
    {
        var rule = item.Rule;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var label = $"{rule.Name} · {item.Event}";
        try
        {
            var instance = item.InstanceId.Length == 0 ? "" : profiles.GetProfileById(item.InstanceId)?.Name ?? item.InstanceId;
            var payload = new InstancePushEvent(item.Event, item.InstanceId, instance, item.Timestamp, item.Player, item.Message);
            if (rule.Channel == PushChannel.Webhook)
            {
                using var request = new HttpRequestMessage(new HttpMethod(rule.Method), rule.Url) { Content = JsonContent.Create(payload, options: Json) };
                if (rule.BearerToken.Length > 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", rule.BearerToken);
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                label += $" · HTTP {(int)response.StatusCode}";
            }
            else
            {
                using var smtp = new SmtpClient(rule.MailHost, rule.MailPort) { EnableSsl = rule.StartTls };
                if (rule.Username.Length > 0) smtp.Credentials = new NetworkCredential(rule.Username, rule.Password);
                using var mail = new MailMessage(rule.From, rule.To,
                    string.IsNullOrWhiteSpace(rule.Subject) ? $"LauncherGo · {item.Event}" : rule.Subject, JsonSerializer.Serialize(payload, Json));
                await smtp.SendMailAsync(mail, timeout.Token).ConfigureAwait(false);
            }
            _log.Add(label + " · OK");
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            var reason = ex switch
            {
                HttpRequestException { StatusCode: { } code } => $"HTTP {(int)code}",
                HttpRequestException http => http.HttpRequestError.ToString(),
                SmtpException smtp => $"SMTP {smtp.StatusCode}", OperationCanceledException => "timeout",
                _ => ex.GetType().Name
            };
            _log.Add($"{label} · {reason}", true);
            throw new InvalidOperationException($"{label} · {reason}", ex);
        }
    }

    private async Task CloseWorkspaceAsync()
    {
        CancellationTokenSource? lifetime;
        lock (_gate)
        {
            servers.StatusChanged -= StatusChanged;
            _queue?.Writer.TryComplete();
            _queue = null;
            lifetime = _lifetime;
            _lifetime = null;
            _rules = [];
            _file = null;
        }
        if (lifetime == null) return;
        await lifetime.CancelAsync().ConfigureAwait(false);
        await _worker.ConfigureAwait(false);
        await _bridgeWorker.ConfigureAwait(false);
        lifetime.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await _workspaceChange.WaitAsync().ConfigureAwait(false);
        try { await CloseWorkspaceAsync().ConfigureAwait(false); }
        finally { _workspaceChange.Release(); }
    }
}
