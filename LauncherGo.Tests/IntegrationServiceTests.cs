using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Extensions;
using LauncherGo.QQBot;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using LauncherGo.ServerAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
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
        using var services = new ServiceCollection()
            .AddSingleton(_profiles)
            .AddSingleton(_servers)
            .AddSingleton<IInstanceModService>(new InstanceModService(new InstanceServerConfigService()))
            .BuildServiceProvider();
        await using var service = new McpService(services);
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
            var toolNames = (await client.ListToolsAsync(cancellationToken: ct)).Select(t => t.Name).ToArray();
            Assert.Contains("instance_status", toolNames);
            Assert.Contains("list_instances", toolNames);
            Assert.Contains("list_mods", toolNames);
            var instances = await client.CallToolAsync("list_instances", cancellationToken: ct);
            Assert.Contains("Vintage test", Assert.IsType<TextContentBlock>(Assert.Single(instances.Content)).Text);
            var status = await client.CallToolAsync("instance_status", new Dictionary<string,object?> { ["instanceId"] = "a" }, cancellationToken: ct);
            Assert.NotEqual(true, status.IsError);
            var missing = await client.CallToolAsync("instance_status", new Dictionary<string,object?> { ["instanceId"] = "missing" }, cancellationToken: ct);
            Assert.True(missing.IsError);
            var mods = await client.CallToolAsync("list_mods", new Dictionary<string,object?> { ["instanceId"] = "a" }, cancellationToken: ct);
            Assert.NotEqual(true, mods.IsError);
        }
        Assert.Contains(service.GetLog(), s => s.Contains("instance_status"));
        Assert.DoesNotContain(service.GetLog(), s => s.Contains(settings.Token));
        await service.StopAsync(ct);
        port.Start();
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task InstanceBotsConnectSeparatelyAndAiQueriesOnlyItsInstance()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var first = _profiles.GetProfiles().Single();
        var second = new InstanceProfile { Id = "b", Name = "Other instance", DirectoryPath = _workspace.CreateSubdirectory("b").FullName };
        ((ServerAdministrationTests.ScheduleProxy)_profiles).Profiles = [first, second];

        await using var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton(_profiles).AddSingleton(_servers).BuildServiceProvider();
        var hooks = services.GetRequiredService<IInstanceHookService>();
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        var mcp = services.GetRequiredService<IMcpService>();
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        await mcp.StartAsync(new McpSettings { Port = port, Token = Guid.NewGuid().ToString("N") }, token);

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        var replies = Channel.CreateUnbounded<(string Instance, string Action, string Text)>();
        var events = Channel.CreateUnbounded<InstancePushEvent>();
        receiver.Map("/bot/{instance}", async context =>
        {
            var instance = (string)context.Request.RouteValues["instance"]!;
            if (context.Request.Headers.Authorization.ToString() != "Bearer token-" + instance)
            {
                context.Response.StatusCode = 401;
                return;
            }
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var prompt = instance == first.Id ? "/ai Status?" : "/help";
            var qqId = instance == first.Id ? 101L : 102L;
            var message = new JsonObject { ["post_type"] = "message", ["message_type"] = "private", ["raw_message"] = prompt, ["user_id"] = qqId };
            await socket.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, token);
            var bytes = new byte[8192];
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(bytes), token);
            var action = JsonNode.Parse(Encoding.UTF8.GetString(bytes, 0, result.Count))!;
            await replies.Writer.WriteAsync((instance, (string)action["action"]!, (string)action["params"]!["message"]!), token);
            var ack = new JsonObject { ["status"] = "ok", ["retcode"] = 0, ["echo"] = action["echo"]!.DeepClone() };
            await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
            await socket.ReceiveAsync(new ArraySegment<byte>(bytes), context.RequestAborted);
        });
        receiver.MapPost("/chat/completions", async (HttpRequest request) =>
        {
            var call = await request.ReadFromJsonAsync<JsonObject>(token);
            Assert.Equal("Bearer mock-ai", request.Headers.Authorization.ToString());
            Assert.Equal("test-model", (string?)call!["model"]);
            if (call["tools"] is JsonArray)
                return Results.Text("""
                    {"choices":[{"message":{"role":"assistant","tool_calls":[{"id":"call-1","type":"function","function":{"name":"instance_status","arguments":"{\"instanceId\":\"b\"}"}}]}}]}
                    """, "application/json");
            var toolData = (string)call["messages"]!.AsArray().Last()!["content"]!;
            Assert.Contains(first.Name, toolData);
            Assert.DoesNotContain(second.Name, toolData);
            return Results.Text("""{"choices":[{"message":{"role":"assistant","content":"AI answered for the first instance."}}]}""", "application/json");
        });
        receiver.MapMethods("/hook", ["PATCH"], async (HttpRequest request) =>
        {
            Assert.Equal("Bearer notification", request.Headers.Authorization.ToString());
            await events.Writer.WriteAsync((await request.ReadFromJsonAsync<InstancePushEvent>(token))!, token);
            return Results.NoContent();
        });
        await receiver.StartAsync(token);
        var url = receiver.Urls.Single();
        hooks.Save(new() { Name = "Only the first bot", ProfileId = first.Id, Method = "PATCH", Url = url + "/hook",
            BearerToken = "notification", Events = InstanceEventKind.None, AdditionalEvents = ["qqbot.connected"] });
        var api = new ExtensionManager.ExtensionApi(services, "qqbot", _workspace.CreateSubdirectory("qq").FullName, (_, _) => { });
        await using (var fleet = new RobotFleet(api))
        {
            foreach (var profile in new[] { first, second })
                await fleet.ForProfile(profile.Id).SaveSettingsAsync(new RobotSettings
                {
                    Enabled = true, AutoStart = true, OneBotWsUrl = url.Replace("http:", "ws:") + "/bot/" + profile.Id,
                    AccessToken = "token-" + profile.Id, SuperUsers = [profile.Id == first.Id ? 101 : 102],
                    Ai = new() { Enabled = profile.Id == first.Id, BaseUrl = url, ApiKey = "mock-ai", Model = "test-model", UseMcp = true }
                }, token);
        }
        var extension = new QQBotExtension();
        try
        {
            await extension.StartAsync(api, token);
            var result = new Dictionary<string, (string Action, string Text)>();
            for (int i = 0; i < 2; i++)
            {
                var reply = await replies.Reader.ReadAsync(token);
                result.Add(reply.Instance, (reply.Action, reply.Text));
            }
            Assert.Equal(("send_private_msg", "AI answered for the first instance."), result[first.Id]);
            Assert.Contains("/help", result[second.Id].Text);
            Assert.DoesNotContain("/ai", result[second.Id].Text);
            var delivered = await events.Reader.ReadAsync(token);
            Assert.Equal(first.Id, delivered.InstanceId);
            Assert.Contains(await hooks.GetAvailableEventsAsync(second.Id, token), item => item.Id == "qqbot.connected");
        }
        finally { await extension.StopAsync(CancellationToken.None); }
        Assert.Empty(await hooks.GetAvailableEventsAsync(second.Id, token));
    }

    [Fact]
    public async Task AuthenticationHookRequiresTheExtensionAndEnabledModsAndBridgeEvent()
    {
        const string eventId = "serverauth.authenticated";
        var profile = _profiles.GetProfiles().Single();
        await using var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton(_profiles).AddSingleton(_servers).BuildServiceProvider();
        var hooks = services.GetRequiredService<IInstanceHookService>();
        var bridge = services.GetRequiredService<IServerBridgeService>();
        var auth = services.GetRequiredService<IServerAuthService>();
        var api = new ExtensionManager.ExtensionApi(services, "serverauth", _workspace.FullName, (_, _) => { });
        var extension = new ServerAuthExtension();
        async Task<bool> IsAvailable() => (await hooks.GetAvailableEventsAsync(profile.Id)).Any(item => item.Id == eventId);

        await File.WriteAllTextAsync(Path.Combine(profile.DirectoryPath, "serverconfig.json"),
            """{"WorldConfig":{"DisabledMods":[]}}""");
        await bridge.EnsureServerBridgeModDeployedAsync(profile);
        await auth.SaveSettingsAsync(profile, new ServerAuthSettings { Enabled = true });
        await extension.StartAsync(api, CancellationToken.None);
        try
        {
            Assert.False(await IsAvailable());
            await auth.EnsureAuthModDeployedAsync(profile);
            Assert.True(await IsAvailable());
            var settings = await bridge.LoadSettingsAsync(profile);
            await bridge.SaveSettingsAsync(profile, settings with { EventTypes = [] });
            Assert.False(await IsAvailable());
            await bridge.SaveSettingsAsync(profile, settings);
            await bridge.SetServerBridgeModEnabledAsync(profile, false);
            Assert.False(await IsAvailable());
            await bridge.SetServerBridgeModEnabledAsync(profile, true);
            Assert.True(await IsAvailable());
        }
        finally { await extension.StopAsync(CancellationToken.None); }
        Assert.False(await IsAvailable());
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
