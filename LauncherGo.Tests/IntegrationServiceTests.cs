using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace LauncherGo.Tests;

public sealed class IntegrationServiceTests : IDisposable
{
    private readonly DirectoryInfo _workspace = Directory.CreateTempSubdirectory("LauncherGo-integrations-");
    private readonly IInstanceProfileService _profiles = DispatchProxy.Create<IInstanceProfileService, ServerAdministrationTests.ScheduleProxy>();
    private readonly IServerProcessService _servers = DispatchProxy.Create<IServerProcessService, ServerAdministrationTests.ServerProxy>();
    private ServerAdministrationTests.ServerProxy Runtime => (ServerAdministrationTests.ServerProxy)_servers;

    public IntegrationServiceTests() => ((ServerAdministrationTests.ScheduleProxy)_profiles).Profiles =
        [new() { Id = "a", Name = "Vintage test", DirectoryPath = _workspace.FullName, Version = "1.22" }];

    public void Dispose() => _workspace.Delete(true);

    [Fact]
    public async Task McpNegotiatesWithDiscourseAndSdkClientsAndStopsListening()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = deadline.Token;
        using var port = new TcpListener(IPAddress.Loopback, 0);
        port.Start();
        var settings = new McpSettings { Token = Guid.NewGuid().ToString("N"), Port = ((IPEndPoint)port.LocalEndpoint).Port };
        await using var service = new McpService(_profiles, _servers, new InstanceModService(new InstanceServerConfigService()));
        await Assert.ThrowsAsync<IOException>(() => service.StartAsync(settings, ct));
        Assert.False(service.IsRunning);
        port.Stop();
        await service.StartAsync(settings, ct);
        using var http = new HttpClient();
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/event-stream");
        var init = new { jsonrpc = "2.0", id = 1, method = "initialize", @params = new { protocolVersion = "2025-03-26",
            capabilities = new { }, clientInfo = new { name = "Discourse AI MCP Client", version = "1" } } };
        using (var unauthorized = await http.PostAsJsonAsync(settings.Endpoint, init, ct)) Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        http.DefaultRequestHeaders.Authorization = new("Bearer", settings.Token);
        http.DefaultRequestHeaders.Add("Origin", "https://other.invalid");
        using (var rejected = await http.PostAsJsonAsync(settings.Endpoint, init, ct)) Assert.Equal(HttpStatusCode.Forbidden, rejected.StatusCode);
        http.DefaultRequestHeaders.Remove("Origin");
        using (var response = await http.PostAsJsonAsync(settings.Endpoint, init, ct))
        {
            response.EnsureSuccessStatusCode();
            Assert.Contains("2025-03-26", await response.Content.ReadAsStringAsync(ct));
        }
        await using (var client = await McpClient.CreateAsync(new HttpClientTransport(new() {
            Endpoint = new Uri(settings.Endpoint), AdditionalHeaders = new Dictionary<string,string> { ["Authorization"] = "Bearer " + settings.Token }
        }), cancellationToken: ct))
        {
            Assert.Equal(["instance_status", "list_instances", "list_mods"], (await client.ListToolsAsync(cancellationToken: ct)).Select(t => t.Name).Order());
            var instances = await client.CallToolAsync("list_instances", cancellationToken: ct);
            Assert.Contains("Vintage test", Assert.IsType<TextContentBlock>(Assert.Single(instances.Content)).Text);
            var status = await client.CallToolAsync("instance_status", new Dictionary<string,object?> { ["instanceId"] = "a" }, cancellationToken: ct);
            Assert.NotEqual(true, status.IsError);
            var missing = await client.CallToolAsync("instance_status", new Dictionary<string,object?> { ["instanceId"] = "missing" }, cancellationToken: ct);
            Assert.True(missing.IsError);
            var mods = await client.CallToolAsync("list_mods", new Dictionary<string,object?> { ["instanceId"] = "a" }, cancellationToken: ct);
            Assert.NotEqual(true, mods.IsError);
        }
        Assert.Contains(service.GetLog(), s => s.Contains("instance_status · Vintage test"));
        Assert.DoesNotContain(service.GetLog(), s => s.Contains(settings.Token));
        await service.StopAsync(ct);
        port.Start();
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task WebhookFiltersInstancesAndTransitionsAndUsesOnlyTheActiveWorkspace()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = deadline.Token;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        var events = Channel.CreateUnbounded<InstancePushEvent>();
        receiver.MapPost("/", async (InstancePushEvent item) => { await events.Writer.WriteAsync(item); return Results.NoContent(); });
        await receiver.StartAsync(ct);
        await using var hooks = new InstanceHookService(_servers, _profiles);
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        var rule = new InstanceHook { Name = "Audit", ProfileId = "a", Url = receiver.Urls.Single(),
            Events = InstanceEventKind.ServerStarted | InstanceEventKind.ServerStopped | InstanceEventKind.PlayerJoined | InstanceEventKind.PlayerLeft };
        hooks.Save(rule);
        void State(string id, bool running, params string[] players) => Runtime.Publish(new() { ProfileId = id, IsRunning = running, OnlinePlayerNames = players });
        State("b", true);
        State("a", true);
        State("a", true, "Alice");
        State("a", true, "Alice");
        State("a", true);
        State("a", false);
        var reader = events.Reader;
        Assert.Equal("server.started", (await reader.ReadAsync(ct)).Event);
        var joined = await reader.ReadAsync(ct);
        Assert.Equal(("player.joined", "a", "Vintage test", "Alice"), (joined.Event, joined.InstanceId, joined.InstanceName, joined.Player));
        var left = await reader.ReadAsync(ct);
        Assert.Equal(("player.left", "Alice"), (left.Event, left.Player));
        Assert.Equal("server.stopped", (await reader.ReadAsync(ct)).Event);
        hooks.Save(rule with { Enabled = false });
        State("a", true);
        await hooks.TestAsync(rule.Id, ct);
        Assert.Equal("hook.test", (await reader.ReadAsync(ct)).Event);
        var other = Path.Combine(_workspace.FullName,"other");
        await hooks.OpenWorkspaceAsync(other);
        Assert.Empty(hooks.GetRules());
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        Assert.False(Assert.Single(hooks.GetRules()).Enabled);
        hooks.Remove(rule.Id);
        await hooks.OpenWorkspaceAsync(other);
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        Assert.Empty(hooks.GetRules());
        Assert.False(reader.TryRead(out _));
    }

    [Fact]
    public async Task OneBotConnectsAuthenticatesAndAnswersBoundGroupWithoutMods()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var ct = deadline.Token;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        var token = Guid.NewGuid().ToString("N");
        var reply = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.MapGet("/", async context =>
        {
            if (context.Request.Headers.Authorization != "Bearer " + token) { context.Response.StatusCode = 401; return; }
            using var ws = await context.WebSockets.AcceptWebSocketAsync();
            try
            {
                var command = JsonSerializer.SerializeToUtf8Bytes(new { post_type = "message", message_type = "group",
                    group_id = 23, user_id = 456, self_id = 99, message = "/server status" });
                await ws.SendAsync(command, WebSocketMessageType.Text, true, ct);
                var buffer = new byte[8192];
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                using var action = JsonDocument.Parse(buffer.AsMemory(0, result.Count));
                var root = action.RootElement;
                var echo = JsonSerializer.SerializeToUtf8Bytes(new { echo = root.GetProperty("echo").GetString(), status = "ok", retcode = 0 });
                await ws.SendAsync(echo, WebSocketMessageType.Text, true, ct);
                reply.TrySetResult(root.Clone());
                await finished.Task.WaitAsync(ct);
            }
            catch (Exception e) { reply.TrySetException(e); }
        });
        await receiver.StartAsync(ct);
        var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton(_profiles).AddSingleton(_servers);
        await using var provider = services.BuildServiceProvider();
        var bot = provider.GetRequiredService<Vs2QQProcessService>();
        Runtime.Statuses = [new() { ProfileId = "a", IsRunning = true, OnlinePlayers = 2 }];
        var result = await bot.StartAsync(new RobotSettings { OneBotWsUrl = receiver.Urls.Single().Replace("http:", "ws:"),
            DatabasePath = Path.Combine(_workspace.FullName, "bot.db"), AccessToken = token,
            ProfileBindings = [new() { ProfileId = "a", GroupId = "23" }] }, ct);
        Assert.True(result.IsSuccess, result.Message);
        try
        {
            var action = await reply.Task.WaitAsync(ct);
            Assert.True(bot.IsConnected);
            Assert.Equal("send_group_msg", action.GetProperty("action").GetString());
            Assert.Equal(23, action.GetProperty("params").GetProperty("group_id").GetInt32());
            Assert.Contains("Vintage test · 运行中", action.GetProperty("params").GetProperty("message").GetString());
            Assert.Contains("在线 2 人", action.GetProperty("params").GetProperty("message").GetString());
        }
        finally
        {
            finished.TrySetResult();
            await bot.StopAsync(TimeSpan.FromSeconds(4));
        }
        Assert.False(bot.CurrentStatus.IsRunning);
    }

    [Fact]
    public async Task SmtpDeliversInstanceNotificationToConfiguredRecipient()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var ct = deadline.Token;
        var received = new List<string>();
        async Task Receive()
        {
            using var peer = await listener.AcceptTcpClientAsync(ct);
            using var input = new StreamReader(peer.GetStream(), Encoding.ASCII);
            using var output = new StreamWriter(peer.GetStream(), Encoding.ASCII) { AutoFlush = true, NewLine = "\r\n" };
            await output.WriteLineAsync("220 loopback ESMTP");
            while (await input.ReadLineAsync(ct) is { } line)
            {
                received.Add(line);
                if (line == "DATA")
                {
                    await output.WriteLineAsync("354 send mail");
                    while (await input.ReadLineAsync(ct) is { } content && content != ".") received.Add(content);
                }
                await output.WriteLineAsync(line == "QUIT" ? "221 bye" : "250 OK");
                if (line == "QUIT") break;
            }
        }
        var receiving = Receive();
        await using var hooks = new InstanceHookService(_servers, _profiles);
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        var rule = new InstanceHook { Channel = PushChannel.Smtp, Name = "Mail", MailHost = "127.0.0.1",
            MailPort = ((IPEndPoint)listener.LocalEndpoint).Port, StartTls = false, From = "server@example.test", To = "ops@example.test" };
        hooks.Save(rule);
        Runtime.Publish(new() { ProfileId = "a", IsRunning = true });
        await receiving;
        Assert.Contains(received, l => l.Contains("RCPT TO:<ops@example.test>", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(received, l => l.Contains("server.started"));
        Assert.Contains(received, l => l.Contains("Vintage test"));
    }
}
