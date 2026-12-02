using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace LauncherGo.Services;

public sealed class McpService(IInstanceProfileService profiles, IServerProcessService servers, IInstanceModService mods)
    : IMcpService, IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1);
    private readonly IntegrationLog _log = new();
    private volatile WebApplication? _application;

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
                .WithTools([
                    Tool("list_instances", "List configured Vintage Story instances and their running state.", ListInstances),
                    Tool("instance_status", "Read runtime and online player information by instanceId.", InstanceStatus),
                    Tool("list_mods", "List the mods of an instance by instanceId.", ListMods)
                ]);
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

    private static McpServerTool Tool(string name, string description, Delegate handler) =>
        McpServerTool.Create(handler, new() { Name = name, Description = description, ReadOnly = true, Destructive = false, OpenWorld = false });

    private object ListInstances()
    {
        _log.Add("list_instances");
        return profiles.GetProfiles().Select(p => new { instanceId = p.Id, p.Name, p.Version, running = servers.GetCurrentStatus(p.Id).IsRunning }).ToArray();
    }

    private InstanceProfile Resolve(string instanceId, string tool)
    {
        var profile = profiles.GetProfileById(instanceId);
        if (profile == null)
        {
            _log.Add($"{tool} · unknown instance", true);
            throw new McpException("Unknown instance ID.");
        }
        _log.Add($"{tool} · {profile.Name}");
        return profile;
    }

    private object InstanceStatus(string instanceId)
    {
        var profile = Resolve(instanceId, "instance_status");
        var status = servers.GetCurrentStatus(profile.Id);
        return new { instanceId = profile.Id, profile.Name, status.IsRunning, status.StartedAtUtc, status.CpuPercent, status.MemoryBytes, status.OnlinePlayers, status.OnlinePlayerNames };
    }

    private async Task<object> ListMods(string instanceId, CancellationToken cancellationToken)
    {
        var profile = Resolve(instanceId, "list_mods");
        var entries = await mods.GetModsAsync(profile, cancellationToken);
        return entries.Select(m => new { m.ModId, m.Name, m.Version, enabled = !m.IsDisabled }).ToArray();
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_application is not { } app) return;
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
