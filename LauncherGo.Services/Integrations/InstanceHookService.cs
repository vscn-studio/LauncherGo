using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

public sealed class InstanceHookService(IServerProcessService servers, IInstanceProfileService profiles) : IInstanceHookService, IAsyncDisposable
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
    private DateTimeOffset _lastOverflow;

    private sealed record Delivery(InstanceHook Rule, string Event, string InstanceId, DateTimeOffset Timestamp, string? Player);

    public async Task OpenWorkspaceAsync(string workspace)
    {
        var file = Path.GetFullPath(Path.Combine(workspace, "integrations", "hooks.json"));
        await _workspaceChange.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_file == file) return;
            await CloseWorkspaceAsync().ConfigureAwait(false);
            var rules = File.Exists(file)
                ? JsonSerializer.Deserialize<List<InstanceHook>>(await File.ReadAllTextAsync(file).ConfigureAwait(false), Json) ?? throw new InvalidDataException("Invalid hook configuration.")
                : [];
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
        var file = _file ?? throw new InvalidOperationException("Open a workspace first.");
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
        if (string.IsNullOrWhiteSpace(rule.Name) || rule.Name.Any(char.IsControl)) throw new ArgumentException("请输入推送规则名称。");
        if (rule.Events == InstanceEventKind.None) throw new ArgumentException("请至少选择一个实例事件。");
        if (rule.Channel == PushChannel.Webhook)
        {
            if (!Uri.TryCreate(rule.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
                string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo)) throw new ArgumentException("请输入有效的 HTTP 或 HTTPS URL。");
        }
        else if (rule.Channel == PushChannel.Smtp)
        {
            if (string.IsNullOrWhiteSpace(rule.MailHost) || rule.MailPort is < 1 or > 65535) throw new ArgumentException("请输入 SMTP 主机和有效的端口。");
            _ = new MailAddress(rule.From);
            var recipients = new MailAddressCollection();
            recipients.Add(rule.To);
        }
        else throw new ArgumentException("未知推送方式。");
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
        var now = DateTimeOffset.UtcNow;
        foreach (var rule in _rules)
        {
            if (!rule.Enabled || !rule.Events.HasFlag(kind) || rule.ProfileId.Length != 0 &&
                !id.Equals(rule.ProfileId, StringComparison.OrdinalIgnoreCase)) continue;
            if (!_queue!.Writer.TryWrite(new(rule, name, id, now, player)) && now - _lastOverflow > TimeSpan.FromMinutes(1))
            {
                _log.Add("推送队列已满，部分事件未投递。", true);
                _lastOverflow = now;
            }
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
            var payload = new InstancePushEvent(item.Event, item.InstanceId, instance, item.Timestamp, item.Player);
            if (rule.Channel == PushChannel.Webhook)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, rule.Url) { Content = JsonContent.Create(payload, options: Json) };
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                label += $" · HTTP {(int)response.StatusCode}";
            }
            else
            {
                using var smtp = new SmtpClient(rule.MailHost, rule.MailPort) { EnableSsl = rule.StartTls };
                if (rule.Username.Length > 0) smtp.Credentials = new NetworkCredential(rule.Username, rule.Password);
                using var mail = new MailMessage(rule.From, rule.To, $"LauncherGo · {item.Event}", JsonSerializer.Serialize(payload, Json));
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
        lifetime.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await _workspaceChange.WaitAsync().ConfigureAwait(false);
        try { await CloseWorkspaceAsync().ConfigureAwait(false); }
        finally { _workspaceChange.Release(); }
    }
}
