using static LauncherGo.PluginSdk.ExtensionLayout;
using System.Security.Cryptography;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Gateway.Configuration;
using LauncherGo.PluginSdk;

namespace LauncherGo.Gateway.Services;

internal sealed class GatewayService(ILauncherGoExtensionApi api)
{
    private readonly ExtensionSettingsFile<TcpGatewaySettings> _file = new(api.DataDirectory, () => new());
    private TcpGatewaySettings _settings = new();
    public TcpGatewayService Host { get; } = new(Path.Combine(api.DataDirectory, "runtime"));
    public GatewayRedirectModService Redirect { get; } = new(api);
    public int Revision { get; private set; }
    public string ListenAddress => $"{_settings.ListenHost}:{_settings.ListenPort}";
    public bool Supports(string profileId) => _settings.Backends.Any(b => b.ProfileId.Equals(profileId, StringComparison.OrdinalIgnoreCase));
    public TcpGatewaySettings Draft() => JsonSerializer.Deserialize<TcpGatewaySettings>(JsonSerializer.Serialize(_settings))!;

    public async Task InitializeAsync(CancellationToken token)
    {
        string path = Path.Combine(api.DataDirectory, "settings.json");
        if (File.Exists(path))
        {
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path, token));
            if (document.RootElement.TryGetProperty("ListenAddress", out _))
            {
                var old = document.Deserialize<GatewaySettings>()!;
                _settings = new TcpGatewaySettings
                {
                    ListenHost = old.ListenAddress, ListenPort = old.ListenPort, MaxConnections = old.MaxConnections,
                    MaxConnectionsPerIp = old.MaxConnectionsPerIp, ConnectTimeoutSec = old.ConnectTimeoutSeconds,
                    HealthCheckIntervalSec = old.HealthCheckIntervalSeconds, AllowListText = old.AllowListText,
                    BlockListText = old.BlockListText, AutoStart = old.AutoStart,
                    Backends = old.Backends.Select(b => new TcpGatewayBackend { Id = b.Id, Name = b.Name, Host = b.Host,
                        Port = b.Port, Weight = b.Weight, ProfileId = b.ProfileId,
                        RoutingState = Enum.TryParse<TcpGatewayBackendRoutingState>(b.State, true, out var state) ? state : TcpGatewayBackendRoutingState.Online }).ToList()
                };
            }
            else _settings = await _file.LoadAsync(token);
        }
        else
        {
            var root = api.GetService<ILauncherPreferencesService>().Load().WorkspaceRoot;
            var legacy = Path.Combine(root, ".runtime", "tcp-gateway", "gateway-config.json");
            _settings = File.Exists(legacy) ? TcpGatewayHostRunner.LoadSettings(legacy) : new TcpGatewaySettings
                { Backends = [new() { Name = L("默认服务器", "Default server"), Host = "127.0.0.1", Port = 42420 }] };
        }
        if (string.IsNullOrWhiteSpace(_settings.RedirectTicketSecret))
            _settings.RedirectTicketSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await _file.SaveAsync(_settings, token);
        if (_settings.AutoStart && !(await Host.RefreshStatusAsync(token)).IsRunning) await StartAsync(token);
    }

    public async Task StartAsync(CancellationToken token = default)
    {
        await Host.StartAsync(_settings, token);
        Publish("gateway.started");
        api.Log(L("已启动 TCP 网关 · ", "TCP gateway started · ") + ListenAddress);
    }

    public async Task StopAsync(CancellationToken token = default)
    {
        bool running = (await Host.RefreshStatusAsync(token)).IsRunning;
        await Host.StopAsync(TimeSpan.FromSeconds(5), token);
        if (running) Publish("gateway.stopped");
        api.Log(L("已停止 TCP 网关。", "TCP gateway stopped."));
    }

    private void Publish(string eventId)
    {
        foreach (var id in _settings.Backends.Select(backend => backend.ProfileId).Where(id => id.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
            api.Webhooks.PublishEvent(eventId, id);
    }

    public async Task SaveAsync(TcpGatewaySettings draft)
    {
        TcpGatewayHostRunner.ValidateSettings(draft);
        await _file.SaveAsync(draft);
        _settings = draft;
        Revision++;
        if ((await Host.RefreshStatusAsync()).IsRunning) await Host.ReloadAsync(draft);
        api.Log(L("已保存网关配置。", "Gateway settings saved."));
    }
}
