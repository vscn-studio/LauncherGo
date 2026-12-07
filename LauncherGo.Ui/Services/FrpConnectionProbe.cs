using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LauncherGo.Ui.Configuration;
using Tomlyn;
using Tomlyn.Model;

namespace LauncherGo.Ui.Services;

internal enum FrpConnectionState
{
    Stopped, Checking, Running, Waiting, Closed, StartError, HealthCheckFailed, NotReported,
    PublicReachable, PublicUnreachable, ServerReachable, ServerUnreachable, ApiUnavailable, Unknown
}

internal enum FrpLatencyTarget { PublicTcp, ServerTcp, ServerIcmp }

internal sealed record FrpLatency(FrpLatencyTarget Target, string Endpoint, TimeSpan? Duration, string? Error);

internal sealed record FrpConnectionReading(FrpConnectionState State, string? Address = null, string? Detail = null, FrpLatency? Latency = null);

internal sealed class FrpConnectionProbe
{
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(3);
    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
        { Timeout = CheckTimeout, MaxResponseContentBufferSize = 2 * 1024 * 1024 };
    private static readonly SemaphoreSlim ProbeSlots = new(8);
    private readonly FrpClientDocument _config;
    private readonly string _user = "";
    private readonly bool _tcpTransport;
    private readonly Uri? _statusUri;
    private readonly AuthenticationHeaderValue? _authorization;
    private readonly string? _invalidSetting;

    // Read the semantic TOML tables here so dotted keys, inline tables and [webServer] are equivalent.
    public FrpConnectionProbe(FrpClientDocument config)
    {
        _config = config;
        TomlTable? settings;
        try { settings = TomlSerializer.Deserialize<TomlTable>(config.Source); }
        catch (TomlException) { _invalidSetting = "TOML"; return; }
        static object? Get(TomlTable? table, string key) =>
            table != null && table.TryGetValue(key, out var value) ? value : null;
        _user = Get(settings, "user") as string ?? "";
        _tcpTransport = Get(Get(settings, "transport") as TomlTable, "protocol") is null or "" or "tcp" or "websocket" or "wss";
        var web = Get(settings, "webServer") as TomlTable;
        var configuredPort = Get(web, "port");
        if (configuredPort is null or 0L) return;
        if (configuredPort is not long port || port is < 1 or > 65535) { _invalidSetting = "webServer.port"; return; }
        var host = Get(web, "addr") as string;
        host = host switch { null or "" or "0.0.0.0" => "127.0.0.1", "::" or "[::]" => "::1", _ => host };
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) host = "127.0.0.1";
        if (!IPAddress.TryParse(host, out var address) || !IPAddress.IsLoopback(address))
        {
            _invalidSetting = "webServer.addr";
            return;
        }
        var scheme = Get(web, "tls") is TomlTable ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
        _statusUri = new UriBuilder(scheme, address.ToString(), (int)port, "/api/status").Uri;
        var user = Get(web, "user") as string ?? "";
        var password = Get(web, "password") as string ?? "";
        if (user.Length > 0 || password.Length > 0)
            _authorization = new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
    }

    public async Task<FrpConnectionReading[]> CheckAsync(IReadOnlyList<FrpMapping> mappings, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_invalidSetting != null)
            return mappings.Select(_ => new FrpConnectionReading(FrpConnectionState.ApiUnavailable, Detail: _invalidSetting)).ToArray();
        Dictionary<string, ProxyStatus[]>? reported = null;
        if (_statusUri != null)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, _statusUri);
                request.Headers.Authorization = _authorization;
                using var response = await Client.SendAsync(request, token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                var content = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
                reported = JsonSerializer.Deserialize<Dictionary<string, ProxyStatus[]>>(content)
                    ?? throw new JsonException();
            }
            catch (Exception ex) when (!token.IsCancellationRequested && ex is HttpRequestException or JsonException or OperationCanceledException)
            {
                return mappings.Select(_ => new FrpConnectionReading(FrpConnectionState.ApiUnavailable,
                    _statusUri.ToString(), ex.Message)).ToArray();
            }
        }

        var checks = new Dictionary<(string Host, int Port), Task<(TimeSpan? Duration, string? Error)>>();
        async Task<FrpConnectionReading> CheckMapping(FrpMapping mapping)
        {
            var status = reported == null ? null : ReadProxy(reported, mapping);
            if (status is { State: not FrpConnectionState.Running }) return status;
            var (target, host, port) = MeasurementTarget(mapping, status?.Address);
            if (string.IsNullOrWhiteSpace(host)) return status ?? new(FrpConnectionState.Unknown);
            if (!checks.TryGetValue((host, port), out var check))
                checks[(host, port)] = check = MeasureAsync(host, port, token);
            var (duration, error) = await check.ConfigureAwait(false);
            string endpoint = port == 0 ? host : FrpMapping.Endpoint(host, port);
            var latency = new FrpLatency(target, endpoint, duration, error);
            if (status != null) return status with { Latency = latency };
            var state = (target, error) switch
            {
                (FrpLatencyTarget.PublicTcp, null) => FrpConnectionState.PublicReachable,
                (FrpLatencyTarget.PublicTcp, _) => FrpConnectionState.PublicUnreachable,
                (FrpLatencyTarget.ServerTcp, null) => FrpConnectionState.ServerReachable,
                (FrpLatencyTarget.ServerTcp, _) => FrpConnectionState.ServerUnreachable,
                _ => FrpConnectionState.Unknown
            };
            return new(state, endpoint, error, latency);
        }
        return await Task.WhenAll(mappings.Select(CheckMapping)).ConfigureAwait(false);
    }

    private (FrpLatencyTarget Target, string Host, int Port) MeasurementTarget(FrpMapping mapping, string? reported)
    {
        if (mapping.Type is "tcp" or "http" or "https" or "tcpmux")
        {
            foreach (var address in mapping.PublicConnections(_config.Server, reported))
            {
                var url = mapping.Type is "tcp" or "tcpmux" ? $"tcp://{address}" : address;
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Port > 0 &&
                    uri.HostNameType is UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6 && !uri.Host.Contains('*'))
                    return (FrpLatencyTarget.PublicTcp, uri.IdnHost, uri.Port);
            }
        }
        // UDP and private proxies have no generic request/response. Label their shared server measurement separately.
        return _tcpTransport && _config.Port > 0 ? (FrpLatencyTarget.ServerTcp, _config.Server, _config.Port)
            : (FrpLatencyTarget.ServerIcmp, _config.Server, 0);
    }

    private sealed record ProxyStatus(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("err")] string? Error,
        [property: JsonPropertyName("remote_addr")] string? RemoteAddress);

    private FrpConnectionReading ReadProxy(Dictionary<string, ProxyStatus[]> reported, FrpMapping mapping)
    {
        reported.TryGetValue(mapping.Type, out var group);
        var proxy = group?.FirstOrDefault(p => p?.Name == mapping.Name);
        if (proxy == null && _user.Length > 0)
            proxy = group?.FirstOrDefault(p => p?.Name == $"{_user}.{mapping.Name}");
        if (proxy == null) return new(FrpConnectionState.NotReported);
        var state = proxy.Status switch
        {
            "running" => FrpConnectionState.Running,
            "new" or "wait start" => FrpConnectionState.Waiting,
            "start error" => FrpConnectionState.StartError,
            "check failed" => FrpConnectionState.HealthCheckFailed,
            "closed" => FrpConnectionState.Closed,
            _ => FrpConnectionState.Unknown
        };
        return new(state, proxy.RemoteAddress, state == FrpConnectionState.Unknown ? proxy.Status : proxy.Error);
    }

    private static async Task<(TimeSpan? Duration, string? Error)> MeasureAsync(string host, int port, CancellationToken token)
    {
        await ProbeSlots.WaitAsync(token).ConfigureAwait(false);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(CheckTimeout);
            host = host.Trim('[', ']');
            if (port == 0)
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, CheckTimeout, [], cancellationToken: timeout.Token).ConfigureAwait(false);
                return reply.Status == IPStatus.Success ? (TimeSpan.FromMilliseconds(reply.RoundtripTime), null) : (null, reply.Status.ToString());
            }
            using var socket = new TcpClient();
            long start = Stopwatch.GetTimestamp();
            await socket.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
            return (Stopwatch.GetElapsedTime(start), null);
        }
        catch (Exception ex) when (!token.IsCancellationRequested && ex is SocketException or ArgumentException or OperationCanceledException
            or PingException or PlatformNotSupportedException or UnauthorizedAccessException)
        {
            return (null, ex.Message);
        }
        finally { ProbeSlots.Release(); }
    }
}
