using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LauncherGo.MvlModpack;

internal static class ModpackEndpoint
{
    public const string Path = "/modpack.json";

    public static async Task<WebApplication> StartAsync(int port, Func<CancellationToken, Task<byte[]?>> read,
        CancellationToken token)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
        {
            Args = [], ContentRootPath = AppContext.BaseDirectory, EnvironmentName = Environments.Production
        });
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        // Windows otherwise lets a wildcard listener share a port with an existing loopback service.
        if (OperatingSystem.IsWindows())
            builder.WebHost.UseSockets(options => options.CreateBoundListenSocket = BindExclusive);
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.ListenAnyIP(port);
            server.Limits.MaxConcurrentConnections = 32;
            server.Limits.MaxRequestBodySize = 0;
        });
        var app = builder.Build();
        app.Run(async context =>
        {
            var response = context.Response;
            if (context.Request.Path.Value != Path)
            {
                response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            if (!HttpMethods.IsGet(context.Request.Method))
            {
                response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                response.Headers.Allow = "GET";
                return;
            }

            using var request = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
            response.Headers.CacheControl = "no-store";
            var json = await read(request.Token);
            if (json == null)
            {
                response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }
            response.ContentType = "application/json; charset=utf-8";
            response.Headers.ContentDisposition = "attachment; filename=modpack.json";
            response.ContentLength = json.Length;
            await response.Body.WriteAsync(json, request.Token);
        });
        try
        {
            await app.StartAsync(token).ConfigureAwait(false);
            return app;
        }
        catch
        {
            await app.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static Socket BindExclusive(EndPoint address)
    {
        var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            if (address.AddressFamily == AddressFamily.InterNetworkV6) socket.DualMode = true;
            socket.ExclusiveAddressUse = true;
            socket.Bind(address);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public static async Task StopAsync(WebApplication app)
    {
        try { await app.StopAsync().ConfigureAwait(false); }
        finally { await app.DisposeAsync().ConfigureAwait(false); }
    }
}
