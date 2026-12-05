using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LauncherGo.Services;

internal sealed partial class RemoteControlService
{
    private sealed record HostingAccess;
    private static readonly object CanManage = new();
    private sealed record UploadLimit(long Bytes);
    private static bool MatchesSecret(string? secret, byte[] supplied) => secret is { Length: 64 } &&
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(secret), supplied);

    private static string InstanceName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (name.Length > 100 || name is "." or ".." || name.Any(c => char.IsControl(c) || c is '/' or '\\'))
            throw new ArgumentException("Enter a valid instance name.");
        return name;
    }

    private WebApplication BuildAgent(string workspace, IPAddress address, RemoteAgentSettings settings, X509Certificate2 certificate)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [], ContentRootPath = AppContext.BaseDirectory });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.AddServerHeader = false;
            k.Listen(address, settings.Port, o => o.UseHttps(certificate));
            k.Limits.MaxRequestBodySize = 8192;
        });
        var app = builder.Build();
        var writes = new SemaphoreSlim(1);
        app.Lifetime.ApplicationStopped.Register(writes.Dispose);
        var profiles = services.GetRequiredService<IInstanceProfileService>();
        var servers = services.GetRequiredService<IServerProcessService>();
        InstanceProfile Profile(string id) => profiles.GetProfileById(id) ?? throw new KeyNotFoundException();
        app.UseRouting();
        app.Use(async (context, next) =>
        {
            var ct = context.RequestAborted;
            try
            {
                if (!AuthenticationHeaderValue.TryParse(context.Request.Headers.Authorization, out var auth) ||
                    !auth.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || auth.Parameter is not { Length: 64 } supplied)
                { context.Response.StatusCode = 401; return; }
                var store = Read(workspace);
                var bytes = Encoding.ASCII.GetBytes(supplied);
                bool hosting = settings.AllowManagement && settings.AllowHosting && store.Agent.AllowHosting && store.Agent.AllowManagement &&
                    MatchesSecret(store.HostingSecret, bytes);
                if (!store.Agent.Enabled || !(MatchesSecret(store.Secret, bytes) | hosting))
                { context.Response.StatusCode = 401; return; }
                if (context.Request.Headers.ContainsKey("Origin")) { context.Response.StatusCode = 403; return; }
                context.Response.Headers.CacheControl = "no-store";
                context.Items[typeof(HostingAccess)] = hosting;
                bool manage = settings.AllowManagement && store.Agent.AllowManagement &&
                    (hosting || !settings.AllowHosting || store.BasicManagement == true);
                context.Items[CanManage] = manage;
                var metadata = context.GetEndpoint()?.Metadata;
                if (metadata?.GetMetadata<HostingAccess>() != null)
                {
                    if (!hosting) { context.Response.StatusCode = 403; return; }
                    if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
                        limit.MaxRequestBodySize = metadata.GetMetadata<UploadLimit>()?.Bytes ?? 4 * 1024 * 1024;
                }
                if (HttpMethods.IsGet(context.Request.Method)) { await next(context); return; }
                if (!manage) { context.Response.StatusCode = 403; return; }
                if (!await writes.WaitAsync(0, ct)) { context.Response.StatusCode = 409; await context.Response.WriteAsync("Another management operation is in progress.", ct); return; }
                try { await next(context); }
                finally { writes.Release(); }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception ex) when (ex is KeyNotFoundException or FileNotFoundException or DirectoryNotFoundException) { context.Response.StatusCode = 404; }
            catch (BadHttpRequestException ex) { context.Response.StatusCode = ex.StatusCode; await context.Response.WriteAsync(ex.Message, ct); }
            catch (Exception ex) when (ex is ArgumentException or InvalidDataException or InvalidOperationException or ModelContextProtocol.McpException)
            {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync(ex.Message, ct);
            }
            catch (IOException ex)
            {
                context.Response.StatusCode = 409;
                await context.Response.WriteAsync(ex.Message, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Remote agent operation failed");
                context.Response.StatusCode = 500;
                await context.Response.WriteAsync("Agent operation failed. See the host log.", ct);
            }
        });

        var api = app.MapGroup("/agent/v1");
        api.MapGet("/host", async (HttpContext context, CancellationToken ct) =>
        {
            await servers.RefreshStatusesAsync(ct);
            var rows = profiles.GetProfiles().Select(p =>
            {
                var s = servers.GetCurrentStatus(p.Id);
                return new RemoteInstance(p.Id, p.Name, p.Version, s.IsRunning, s.OnlinePlayers, s.CpuPercent, s.MemoryBytes);
            }).ToArray();
            return new RemoteHostInfo(1, Environment.MachineName, context.Items[CanManage] is true, profiles.GetInstalledVersions().ToArray(), rows,
                context.Items[typeof(HostingAccess)] is true, true, System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier);
        });
        api.MapGet("/instances/{id}/logs", (string id, CancellationToken ct) =>
        {
            var profile = Profile(id);
            return services.GetRequiredService<ILogBrowserSession>().ReadInstance(profile, false, ct).Changes.SelectMany(c => c.Entries)
                .Where(e => e.InstanceId == profile.Id).OrderByDescending(e => e.Timestamp).ThenByDescending(e => e.Offset)
                .Take(100).Reverse().Select(e => e.RawMessage.Length <= 2000 ? e.RawMessage : e.RawMessage[..2000] + "…").ToArray();
        });
        api.MapGet("/instances/{id}/mods", (string id, CancellationToken ct) =>
            services.GetRequiredService<IInstanceModService>().GetInventoryAsync(Profile(id), ct));
        api.MapPost("/instances", async (RemoteInstanceCreation request, CancellationToken ct) =>
        {
            var name = InstanceName(request.Name);
            var version = profiles.GetInstalledVersions().FirstOrDefault(v => v.Equals(request.Version, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException("Choose a version installed on this host.");
            await profiles.CreateProfileAsync(name, version, "", ServerEngine.Vanilla, "", ct);
            return true;
        });
        api.MapPost("/instances/{id}/action", async (string id, RemoteInstanceAction request, CancellationToken ct) =>
        {
            var profile = Profile(id);
            switch (request.Action)
            {
                case "start": await servers.StartAsync(profile, ct); break;
                case "stop": await servers.StopAsync(profile.Id, TimeSpan.FromSeconds(20), ct); break;
                case "restart":
                    if ((await servers.RefreshStatusAsync(profile.Id, ct)).IsRunning)
                        await servers.StopAsync(profile.Id, TimeSpan.FromSeconds(20), ct);
                    await servers.StartAsync(profile, ct);
                    break;
                case "command":
                    if (string.IsNullOrWhiteSpace(request.Command) || request.Command.Length > 2000 || request.Command.Any(char.IsControl))
                        throw new ArgumentException("Enter one game console command.");
                    await servers.SendCommandAsync(profile.Id, request.Command.Trim(), ct);
                    break;
                default: throw new ArgumentException("Unknown instance action.");
            }
            return true;
        });
        var hosting = api.MapGroup("/hosting").WithMetadata(new HostingAccess());
        MapHostServices(hosting);
        MapInstanceHosting(hosting, Profile);
        return app;
    }
}
