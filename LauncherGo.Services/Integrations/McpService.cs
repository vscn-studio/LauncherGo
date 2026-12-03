using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using System.ComponentModel;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Server;

namespace LauncherGo.Services;

public sealed class McpService : IMcpService, IAsyncDisposable
{
    private readonly McpServerTool[] _tools;
    private readonly HashSet<string> _managementTools;
    private readonly SemaphoreSlim _managementGate = new(1);
    public IReadOnlyList<McpToolInfo> Tools { get; }

    public McpService(IServiceProvider services)
    {
        var handlers = new LauncherMcpTools(services);
        var catalog = typeof(LauncherMcpTools).GetMethods()
            .Select(m => (Method: m, Info: m.GetCustomAttribute<LauncherToolAttribute>()))
            .Where(x => x.Info != null)
            .Select(x => (x.Method, Info: x.Info!, Description: x.Method.GetCustomAttribute<DescriptionAttribute>()!.Description))
            .OrderBy(x => x.Info.Name, StringComparer.Ordinal).ToArray();
        Tools = catalog.Select(x => new McpToolInfo(x.Info.Name, x.Description, x.Info.Chinese, !x.Info.Management, x.Info.Destructive)).ToArray();
        _managementTools = Tools.Where(t => !t.ReadOnly).Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        _tools = catalog.Select(x => McpServerTool.Create(x.Method, handlers, new()
        {
            Name = x.Info.Name, Description = x.Description, ReadOnly = !x.Info.Management,
            Destructive = x.Info.Destructive, OpenWorld = x.Info.External
        })).ToArray();
    }
    private readonly SemaphoreSlim _gate = new(1);
    private readonly IntegrationLog _log = new();
    private volatile WebApplication? _application;
    private volatile LocalConnection? _connection;
    private sealed record LocalConnection(Uri Endpoint, string Token);

    public bool IsRunning => _application != null;
    public IReadOnlyList<string> GetLog() => _log.Snapshot();

    public async Task StartAsync(McpSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.Port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Port, 65535);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.Token);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_application != null) return;
            var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(settings.Token));
            var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [], ContentRootPath = AppContext.BaseDirectory });
            builder.Logging.ClearProviders();
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.Listen(IPAddress.Loopback, settings.Port);
                options.Limits.MaxRequestBodySize = 256 * 1024;
            });
            builder.Services.AddMcpServer(options => options.ServerInfo = new() { Name = "LauncherGo", Version = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "3.0.0" })
                .WithHttpTransport(options => options.Stateless = true)
                .WithTools(_tools.Where(t => settings.AllowManagement || !_managementTools.Contains(t.ProtocolTool.Name)))
                .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (request, token) =>
                {
                    string name = request.Params?.Name ?? "";
                    bool writing = _managementTools.Contains(name);
                    if (writing) await _managementGate.WaitAsync(token);
                    try
                    {
                        var result = await next(request, token);
                        _log.Add(name, result.IsError == true);
                        return result;
                    }
                    catch { _log.Add(name, true); throw; }
                    finally { if (writing) _managementGate.Release(); }
                }));
            var app = builder.Build();
            try
            {
                app.Use(async (context, next) =>
                {
                    var request = context.Request;
                    var origin = request.Headers.Origin;
                    if (!IsLocalHost(request.Host.Host) || origin.Count > 0 &&
                        (!Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var uri) ||
                         uri.Scheme != "http" || !IsLocalHost(uri.Host) || uri.Port != settings.Port))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return;
                    }
                    if (!AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header) ||
                        !header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(header.Parameter) ||
                        !CryptographicOperations.FixedTimeEquals(tokenHash, SHA256.HashData(Encoding.UTF8.GetBytes(header.Parameter))))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        return;
                    }
                    await next(context);
                });
                app.MapMcp("/mcp");
                await app.StartAsync(cancellationToken).ConfigureAwait(false);
                _connection = new(new Uri(settings.Endpoint), settings.Token);
                _application = app;
                _log.Add($"MCP · {settings.Endpoint}");
            }
            catch
            {
                await app.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }
        catch (Exception ex)
        {
            _log.Add(ex.Message, true);
            throw;
        }
        finally { _gate.Release(); }
    }

    private static bool IsLocalHost(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1";

    public async Task<string?> QueryInstanceToolAsync(string name, string instanceId, CancellationToken cancellationToken = default)
    {
        if (_connection is not { } connection || name is not ("instance_status" or "list_mods")) return null;
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);
        await using var client = await McpClient.CreateAsync(new HttpClientTransport(new()
        {
            Endpoint = connection.Endpoint,
            TransportMode = HttpTransportMode.StreamableHttp
        }, http), cancellationToken: cancellationToken).ConfigureAwait(false);
        var result = await client.CallToolAsync(name,
            new Dictionary<string, object?> { ["instanceId"] = instanceId }, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (result.IsError == true) return null;
        var json = JsonSerializer.Serialize(result.Content);
        return json.Length <= 12000 ? json : json[..12000];
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_application is not { } app) return;
            _connection = null;
            try { await app.StopAsync(cancellationToken).ConfigureAwait(false); }
            finally
            {
                _application = null;
                await app.DisposeAsync().ConfigureAwait(false);
                _log.Add("MCP · stopped");
            }
        }
        finally { _gate.Release(); }
    }

    public ValueTask DisposeAsync() => new(StopAsync());
}
