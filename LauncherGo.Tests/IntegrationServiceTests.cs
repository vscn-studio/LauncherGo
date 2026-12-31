using System.Net;
using System.IO.Compression;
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
using LauncherGo.Services.Players;
using LauncherGo.QQBot;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using LauncherGo.ServerAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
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

    private sealed class ReleaseCatalog : IModUpdateService
    {
        public int Calls;
        public int Peak;
        private int _running;
        public async Task<ModUpdateCheckResult> CheckAsync(ModEntry mod, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            int current = Interlocked.Increment(ref _running);
            lock (this) Peak = Math.Max(Peak, current);
            try
            {
                await Task.Delay(25, cancellationToken);
                if (mod.ModId == "missing") throw new HttpRequestException("Release unavailable");
                return new() { ModId = mod.ModId, CurrentVersion = mod.Version, LatestVersion = "2.0", IsUpdateAvailable = true };
            }
            finally { Interlocked.Decrement(ref _running); }
        }
        public Task<IReadOnlyList<ModRelease>> GetReleasesAsync(string modId, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<ModRelease>>(new[] { "3.0", "2.0", "1.1", "1.0" }.Select(v =>
                new ModRelease(v + ".zip", v, "", "") { Changelog = v == "1.0" ? "" : "Notes-" + v, GameVersions = ["1.22.7"] }).ToArray());
    }

    private sealed class InstallReleaseCatalog(string root) : IModUpdateService
    {
        public Task<ModUpdateCheckResult> CheckAsync(ModEntry mod, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<ModRelease>> GetReleasesAsync(string modId, CancellationToken token) => Task.FromResult<IReadOnlyList<ModRelease>>(
            [new("kit-1.zip", "1.0", root + "/1.0.zip", ""), new("kit-2.zip", "2.0", root + "/2.0.zip", ""),
                new("kit-2-alt.zip", "2.0", root + "/2.0.zip", "")]);
    }

    [Fact]
    public async Task BotInstallsAnExactUninstalledReleaseAndCanSwitchVersionsWithinItsInstanceScope()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = deadline.Token;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var download = builder.Build();
        download.MapGet("/{version}.zip", (string version) =>
        {
            using var buffer = new MemoryStream();
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
            using (var writer = new StreamWriter(zip.CreateEntry("modinfo.json").Open()))
                writer.Write($$"""{"modid":"kit","version":"{{version}}"}""");
            return Results.Bytes(buffer.ToArray());
        });
        await download.StartAsync(ct);
        await File.WriteAllTextAsync(Path.Combine(_workspace.FullName, "serverconfig.json"), "{}", ct);
        var mods = new InstanceModService(new InstanceServerConfigService());
        using var services = new ServiceCollection().AddSingleton(_profiles).AddSingleton<IInstanceModService>(mods)
            .AddSingleton<IModUpdateService>(new InstallReleaseCatalog(download.Urls.Single())).BuildServiceProvider();
        var settings = LocalMcpSettings();
        await using var server = new McpService(services);
        await server.StartAsync(settings, ct);
        await using (var readOnly = await RobotMcpSession.ConnectAsync(settings, () => _profiles.GetProfiles().ToArray(), ct))
        {
            Assert.DoesNotContain("install_mod", readOnly.Definitions.ToJsonString());
            Assert.Contains("kit-1.zip", (await readOnly.CallAsync("list_mod_releases", """{"modId":"kit","version":"v1.0"}""", ct)).Text);
        }
        await server.StopAsync(ct);
        settings.AllowManagement = true;
        await server.StartAsync(settings, ct);
        await using var session = await RobotMcpSession.ConnectAsync(settings, () => _profiles.GetProfiles().ToArray(), ct);
        Assert.False(session.IsReadOnly("install_mod"));
        Assert.True((await session.CallAsync("install_mod", """{"instanceId":"other","modId":"kit","version":"1.0"}""", ct)).IsError);
        Assert.True((await session.CallAsync("install_mod", """{"modId":"kit","version":"missing"}""", ct)).IsError);
        Assert.True((await session.CallAsync("install_mod", """{"modId":"kit","version":"2.0"}""", ct)).IsError);
        var first = await session.CallAsync("install_mod", """{"modId":"kit","version":"v1.0"}""", ct);
        Assert.False(first.IsError, first.Text);
        Assert.Equal("1.0", Assert.Single(await mods.GetInventoryAsync(_profiles.GetProfiles().Single(), ct)).Version);
        var retry = await session.CallAsync("install_mod", """{"modId":"kit","version":"1.0"}""", ct);
        Assert.False(retry.IsError, retry.Text);
        await mods.SetModEnabledAsync(_profiles.GetProfiles().Single(), "kit", "1.0", false, ct);
        var updated = await session.CallAsync("install_mod", """{"modId":"kit","version":"2.0","fileName":"kit-2.zip"}""", ct);
        Assert.False(updated.IsError, updated.Text);
        var installed = Assert.Single(await mods.GetModsAsync(_profiles.GetProfiles().Single(), ct));
        Assert.Equal("2.0", installed.Version);
        Assert.True(installed.IsDisabled);
        Assert.Equal("kit-2.zip", Path.GetFileName(installed.FilePath));
        Assert.Contains("kit-2.zip", updated.Text);
        var alternate = await session.CallAsync("install_mod", """{"modId":"kit","version":"2.0","fileName":"kit-2-alt.zip"}""", ct);
        Assert.False(alternate.IsError, alternate.Text);
        Assert.Contains("kit-2-alt.zip", alternate.Text);
        var switched = Assert.Single(await mods.GetModsAsync(_profiles.GetProfiles().Single(), ct));
        Assert.Equal("kit-2-alt.zip", Path.GetFileName(switched.FilePath));
        Assert.True(switched.IsDisabled);
    }

    [Fact]
    public async Task BotPagesTheInstalledInventoryAndCoalescesReadOnlyUpdateRequests()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = timeout.Token;
        var catalog = new ReleaseCatalog();
        foreach (var id in Enumerable.Range(0, 60).Select(i => "mod" + i.ToString("00")).Prepend("missing"))
        {
            var folder = _workspace.CreateSubdirectory("Mods/" + id);
            File.WriteAllText(Path.Combine(folder.FullName,"modinfo.json"), $$"""{"modid":"{{id}}","version":"1.0"}""");
        }
        var settings = LocalMcpSettings();
        using var services = new ServiceCollection().AddSingleton(_profiles)
            .AddSingleton<IInstanceModService>(new InstanceModService(new InstanceServerConfigService()))
            .AddSingleton<IModUpdateService>(catalog).BuildServiceProvider();
        await using var server = new McpService(services);
        await server.StartAsync(settings, ct);
        await using var session = await RobotMcpSession.ConnectAsync(settings, () => _profiles.GetProfiles().ToArray(), ct);
        var first = JsonNode.Parse((await session.CallAsync("list_mods", "{}", ct)).Text)!;
        Assert.Equal(61, (int)first["total"]!);
        Assert.Equal(50, (int)first["nextOffset"]!);
        Assert.Equal(50, first["mods"]!.AsArray().Count);
        var next = JsonNode.Parse((await session.CallAsync("list_mods", """{"offset":50}""", ct)).Text)!;
        Assert.Equal(11, next["mods"]!.AsArray().Count);
        var batched = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => session.CallAsync("check_mod_updates_batch", """{"limit":8}""", ct)));
        Assert.Equal(8, catalog.Calls);
        Assert.InRange(catalog.Peak, 2, 4);
        var page = JsonNode.Parse(batched[0].Text)!;
        Assert.Equal(8, (int)page["nextOffset"]!);
        Assert.Contains("Release unavailable", batched[0].Text);
        Assert.Equal(7, page["results"]!.AsArray().Count(x => (bool?)x!["isUpdateAvailable"] == true));
        Assert.Equal(batched[0], batched[1]);
        Assert.True((await session.CallAsync("check_mod_updates_batch", """{"instanceId":"other","limit":8}""", ct)).IsError);

        using var locked = new FileStream(Path.Combine(_workspace.FullName, "Mods", "in-progress.zip"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var duringUpdate = JsonNode.Parse((await session.CallAsync("list_mods", """{"limit":100}""", ct)).Text)!;
        Assert.Equal(62, (int)duringUpdate["total"]!);
        Assert.Contains(duringUpdate["mods"]!.AsArray(), m => (string?)m!["name"] == "in-progress.zip" && (string?)m["version"] == "unknown");
    }

    [Fact]
    public async Task McpNegotiatesWithDiscourseAndSdkClientsAndStopsListening()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = deadline.Token;
        using var port = new TcpListener(IPAddress.Loopback, 0);
        port.Start();
        var settings = new McpSettings { Token = Guid.NewGuid().ToString("N"), Port = ((IPEndPoint)port.LocalEndpoint).Port };
        var fixture = _workspace.CreateSubdirectory("Mods/fixture");
        var manifest = Path.Combine(fixture.FullName, "modinfo.json");
        File.WriteAllText(manifest, """{"modid":"fixture","version":"1.0"}""");
        ModVersionHistory.RecordLaunch(_workspace.FullName, DateTimeOffset.UtcNow, ct);
        File.WriteAllText(manifest, """{"modid":"fixture","version":"v2.0"}""");
        using var services = new ServiceCollection()
            .AddSingleton(_profiles)
            .AddSingleton(_servers)
            .AddSingleton<IInstanceModService>(new InstanceModService(new InstanceServerConfigService()))
            .AddSingleton<IModVersionHistory, ModVersionHistory>()
            .AddSingleton<IModUpdateService>(new ReleaseCatalog())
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
            Assert.Contains("list_mod_snapshots", toolNames);
            Assert.Contains("compare_mod_snapshots", toolNames);
            Assert.Contains("get_mod_changelog", toolNames);
            var instances = await client.CallToolAsync("list_instances", cancellationToken: ct);
            Assert.Contains("Vintage test", Assert.IsType<TextContentBlock>(Assert.Single(instances.Content)).Text);
            var status = await client.CallToolAsync("instance_status", new Dictionary<string,object?> { ["instanceId"] = "a" }, cancellationToken: ct);
            Assert.NotEqual(true, status.IsError);
            var missing = await client.CallToolAsync("instance_status", new Dictionary<string,object?> { ["instanceId"] = "missing" }, cancellationToken: ct);
            Assert.True(missing.IsError);
            var mods = await client.CallToolAsync("list_mods", new Dictionary<string,object?> { ["instanceId"] = "a" }, cancellationToken: ct);
            Assert.NotEqual(true, mods.IsError);
            async Task<string> ReadTool(string name, Dictionary<string,object?> args)
            {
                args["instanceId"] = "a";
                var result = await client.CallToolAsync(name, args, cancellationToken: ct);
                Assert.NotEqual(true, result.IsError);
                return string.Join(" ", result.Content.OfType<TextContentBlock>().Select(block => block.Text));
            }
            var snapshots = JsonNode.Parse(await ReadTool("list_mod_snapshots", []))!.AsArray();
            var recordedSnapshot = Assert.Single(snapshots);
            var snapshotQuery = await ReadTool("list_mod_snapshots", new()
            {
                ["at"] = DateTimeOffset.Parse((string)recordedSnapshot!["startedAtUtc"]!).AddSeconds(1).ToString("O")
            });
            var selectedSnapshot = JsonNode.Parse(snapshotQuery)!["snapshot"];
            Assert.Equal((long)recordedSnapshot["id"]!, (long)selectedSnapshot!["id"]!);
            var diff = await ReadTool("compare_mod_snapshots", new() { ["fromId"] = 1 });
            Assert.Contains("changed", diff);
            Assert.Contains("1.0", diff);
            Assert.Contains("v2.0", diff);
            var args = new Dictionary<string,object?> { ["modId"] = "fixture", ["fromVersion"] = "1.0", ["version"] = "v2.0" };
            var notes = await ReadTool("get_mod_changelog", args);
            Assert.Contains("Notes-1.1", notes);
            Assert.Contains("Notes-2.0", notes);
            Assert.Contains("1.22.7", notes);
            Assert.DoesNotContain("Notes-3.0", notes);
            Assert.DoesNotContain("1.0.zip", notes);
            fixture.Delete(true);
            Assert.True((await client.CallToolAsync("get_mod_changelog", args, cancellationToken: ct)).IsError);
            args["snapshotId"] = 1;
            args["fromVersion"] = "v2.0";
            args["version"] = "1.0";
            var older = await ReadTool("get_mod_changelog", args);
            Assert.Contains("1.0.zip", older);
            Assert.DoesNotContain("Notes-", older);
            args["version"] = "1.0.5";
            Assert.True((await client.CallToolAsync("get_mod_changelog", args, cancellationToken: ct)).IsError);
        }
        Assert.Contains(service.GetLog(), s => s.Contains("instance_status"));
        Assert.DoesNotContain(service.GetLog(), s => s.Contains(settings.Token));
        await service.StopAsync(ct);
        port.Start();
        Assert.False(service.IsRunning);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InstanceBotsConnectSeparatelyAndAiQueriesOnlyItsInstance(bool interruptModSummary)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var first = _profiles.GetProfiles().Single();
        var second = new InstanceProfile { Id = "b", Name = "Other instance", DirectoryPath = _workspace.CreateSubdirectory("b").FullName };
        ((ServerAdministrationTests.ScheduleProxy)_profiles).Profiles = [first, second];
        foreach (var profile in new[] { first, second })
        {
            var mod = Directory.CreateDirectory(Path.Combine(profile.DirectoryPath, "Mods", "kit"));
            File.WriteAllText(Path.Combine(mod.FullName, "modinfo.json"), $$"""{"modid":"kit","name":"kit-{{profile.Id}}","version":"1.0"}""");
            var logs = Directory.CreateDirectory(Path.Combine(profile.DirectoryPath, "Logs"));
            File.WriteAllText(Path.Combine(logs.FullName, "server-main.log"),
                $"5.12.2026 10:00:00 [Error] example-{profile.Id}\n5.12.2026 10:01:00 [Notification] ignore-this-info\n");
        }

        var mcpSettings = LocalMcpSettings();
        await using var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton<ILauncherPreferencesService>(new BotPreferences(new() { WorkspaceRoot = _workspace.FullName, Mcp = mcpSettings }))
            .AddSingleton(_profiles).AddSingleton(_servers).BuildServiceProvider();
        var hooks = services.GetRequiredService<IInstanceHookService>();
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        var mcp = services.GetRequiredService<IMcpService>();
        await mcp.StartAsync(mcpSettings, token);

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        const string aiReply = "Recent error: example-a [CQ:at,qq=all]";
        var replies = Channel.CreateUnbounded<(string Instance, string Action, JsonNode Message)>();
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
            var prompt = instance == first.Id ? interruptModSummary ? "/ai Show my mods" : "/ai Show recent errors" : "/help";
            var qqId = instance == first.Id ? 101L : 102L;
            var message = new JsonObject { ["post_type"] = "message", ["message_type"] = "private", ["raw_message"] = prompt, ["user_id"] = qqId };
            await socket.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, token);
            var bytes = new byte[8192];
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(bytes), token);
            var action = JsonNode.Parse(Encoding.UTF8.GetString(bytes, 0, result.Count))!;
            await replies.Writer.WriteAsync((instance, (string)action["action"]!, action["params"]!["message"]!), token);
            var ack = new JsonObject { ["status"] = "ok", ["retcode"] = 0, ["echo"] = action["echo"]!.DeepClone() };
            await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
            await socket.ReceiveAsync(new ArraySegment<byte>(bytes), context.RequestAborted);
        });
        receiver.MapPost("/chat/completions", async (HttpRequest request) =>
        {
            var call = await request.ReadFromJsonAsync<JsonObject>(token);
            Assert.Equal("Bearer mock-ai", request.Headers.Authorization.ToString());
            Assert.Equal("test-model", (string?)call!["model"]);
            var definitions = call["tools"]!.AsArray().Select(t => t!["function"]!).ToDictionary(f => (string)f["name"]!);
            Assert.Contains("level", definitions["read_logs"]["parameters"]!["properties"]!.AsObject());
            Assert.Contains("fromId", definitions["compare_mod_snapshots"]["parameters"]!["properties"]!.AsObject());
            Assert.Contains("list_mod_snapshots", definitions.Keys);
            Assert.Contains("get_mod_changelog", definitions.Keys);
            Assert.Contains("check_mod_updates_batch", definitions.Keys);
            Assert.DoesNotContain(definitions["list_mods"]["parameters"]!["required"]!.AsArray(), item => (string?)item == "instanceId");
            Assert.DoesNotContain("start_instance", definitions.Keys);
            Assert.DoesNotContain("read_player_logs", definitions.Keys);
            var messages = call["messages"]!.AsArray();
            var toolCalls = messages.SelectMany(m => m!["tool_calls"] as JsonArray ?? []).ToArray();
            var callIds = toolCalls.Select(c => (string)c!["id"]!).ToArray();
            Assert.Equal(callIds.Length, callIds.Distinct().Count());
            Assert.All(toolCalls, c => Assert.Equal("function", (string?)c!["type"]));
            Assert.All(toolCalls, c => Assert.NotNull(c!["function"]!["arguments"]!.GetValue<string>()));
            var toolReplies = messages.Where(m => (string?)m!["role"] == "tool").ToArray();
            Assert.Equal(callIds, toolReplies.Select(m => (string)m!["tool_call_id"]!));
            var outputs = toolReplies.Select(m => (string)m!["content"]!).ToArray();
            if (outputs.Length == 0)
                return Results.Text("""
                    {"choices":[{"message":{"role":"assistant","tool_calls":[{"id":"list","type":"function","function":{"name":"list_instances","arguments":"{}"}}]}}]}
                    """, "application/json");
            Assert.Contains(first.Name, outputs[0]);
            Assert.DoesNotContain(second.Name, outputs[0]);
            if (interruptModSummary)
            {
                if (outputs.Length == 1)
                    return Results.Text("""
                        {"choices":[{"message":{"role":"assistant","tool_calls":[{"id":"list","function":{"name":"list_mods","arguments":{}}}]}}]}
                        """, "application/json");
                Assert.Contains("kit-a", outputs[1]);
                Assert.Contains("total", outputs[1]);
                Assert.DoesNotContain("kit-b", outputs[1]);
                if (outputs.Length == 2)
                    return Results.Text("""
                        {"choices":[{"message":{"role":"assistant","tool_calls":[{"id":"list","type":"function","function":{"name":"check_mod_updates","arguments":"{\"modId\":\"missing\"}"}}]}}]}
                        """, "application/json");
                Assert.Contains("Tool error", outputs[2]);
                return Results.StatusCode(503);
            }
            if (outputs.Length == 1)
                return Results.Text("""
                    {"choices":[{"message":{"role":"assistant","tool_calls":[
                    {"id":"logs","type":"function","function":{"name":"read_logs","arguments":"{\"level\":\"Error\",\"search\":\"example\",\"limit\":1}"}},
                    {"id":"foreign","type":"function","function":{"name":"instance_status","arguments":"{\"instanceId\":\"b\"}"}}]}}]}
                    """, "application/json");
            Assert.Contains("example-a", outputs[1]);
            Assert.DoesNotContain("example-b", outputs[1]);
            Assert.DoesNotContain("ignore-this-info", outputs[1]);
            Assert.Contains("not available", outputs[2]);
            Assert.DoesNotContain(second.Name, outputs[2]);
            return Results.Json(new { choices = new[] { new { message = new { role = "assistant", content = aiReply } } } });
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
            var result = new Dictionary<string, (string Action, JsonNode Message)>();
            for (int i = 0; i < 2; i++)
            {
                var reply = await replies.Reader.ReadAsync(token);
                result.Add(reply.Instance, (reply.Action, reply.Message));
            }
            Assert.Equal("send_private_msg", result[first.Id].Action);
            var segment = Assert.Single(result[first.Id].Message.AsArray());
            Assert.Equal("text", (string?)segment!["type"]);
            var answer = (string?)segment["data"]!["text"];
            if (interruptModSummary)
            {
                Assert.Contains("kit-a · 1.0", answer);
                Assert.DoesNotContain("kit-b", answer);
                Assert.Contains("HTTP 503", answer);
            }
            else Assert.Equal(aiReply, answer);
            var help = result[second.Id].Message.GetValue<string>();
            Assert.Contains("/help", help);
            Assert.DoesNotContain("/ai ", help);
            var delivered = await events.Reader.ReadAsync(token);
            Assert.Equal(first.Id, delivered.InstanceId);
            Assert.Contains(await hooks.GetAvailableEventsAsync(second.Id, token), item => item.Id == "qqbot.connected");
        }
        finally { await extension.StopAsync(CancellationToken.None); }
        Assert.Empty(await hooks.GetAvailableEventsAsync(second.Id, token));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GlobalBotUsesTheRunningMcpCatalogAndForwardsManagementArguments(bool management)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var settings = LocalMcpSettings();
        settings.AllowManagement = management;
        using var services = new ServiceCollection().AddSingleton(_profiles).AddSingleton(_servers).BuildServiceProvider();
        await using var server = new McpService(services);
        await server.StartAsync(settings, timeout.Token);
        InstanceProfile[]? scope = null;
        await using var session = await RobotMcpSession.ConnectAsync(settings, () => scope, timeout.Token);
        var names = session.Definitions.AsArray().Select(t => (string)t!["function"]!["name"]!).Order().ToArray();
        Assert.Equal(server.Tools.Where(t => t.ReadOnly || management).Select(t => t.Name).Order(), names);
        var result = await session.CallAsync("send_server_command", """{"instanceId":"a","command":"/time"}""", timeout.Token);
        if (management) Assert.Equal(("a", "/time"), Assert.Single(Runtime.Commands));
        else
        {
            Assert.True(result.IsError);
            Assert.Contains("unavailable", result.Text);
            Assert.Empty(Runtime.Commands);
        }
        scope = [];
        Assert.Contains("unavailable", (await session.CallAsync("read_player_logs", """{"uid":"other"}""", timeout.Token)).Text);
        Assert.Contains("not available", (await session.CallAsync("read_logs", """{"instanceId":"launcher"}""", timeout.Token)).Text);
    }

    [Fact]
    public async Task ScopedBotListsPlayersFromItsInstanceIncludingLocalBans()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var profile = _profiles.GetProfiles().Single();
        var data = Directory.CreateDirectory(Path.Combine(profile.DirectoryPath, "Playerdata"));
        File.WriteAllText(Path.Combine(data.FullName, "playerdata.json"), """[{"PlayerUID":"uid-local","LastKnownPlayername":"Local"}]""");
        File.WriteAllText(Path.Combine(_workspace.FullName, PlayerReviewState.FileName),
            """{"Bans":{"uid-local":["Local"],"uid-workspace":["WorkspaceOnly"]}}""");
        using var players = new PlayerReviewService(_servers, NullLogger<PlayerReviewService>.Instance, _workspace.FullName);
        using var services = new ServiceCollection().AddSingleton(_profiles).AddSingleton<IPlayerReviewService>(players).BuildServiceProvider();
        var settings = LocalMcpSettings();
        await using var server = new McpService(services);
        await server.StartAsync(settings, timeout.Token);
        InstanceProfile[]? scope = null;
        await using var session = await RobotMcpSession.ConnectAsync(settings, () => scope, timeout.Token);
        Assert.Contains("uid-workspace", (await session.CallAsync("list_players", "{}", timeout.Token)).Text);
        scope = [profile];
        var result = await session.CallAsync("list_players", "{}", timeout.Token);
        var row = Assert.Single(JsonNode.Parse(result.Text)!.AsArray())!;
        Assert.Equal("uid-local", (string?)row["uid"]);
        Assert.True((bool)row["banned"]!);
    }

    [Fact]
    public async Task BotDistinguishesIncompleteAndEmptyComparisonsAndKeepsChangesBeyondTheModelLimit()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = deadline.Token;
        using var services = new ServiceCollection().AddSingleton(_profiles).AddSingleton(_servers)
            .AddSingleton<IModVersionHistory, ModVersionHistory>().BuildServiceProvider();
        var settings = LocalMcpSettings();
        await using var server = new McpService(services);
        await server.StartAsync(settings, ct);
        await using var session = await RobotMcpSession.ConnectAsync(settings, () => null, ct);
        using var metadata = new HttpClient(new AnnouncementMetadata());
        Task<string> Ask() => Vs2QQProcessService.BuildModAnnouncementAsync(new() { UseMcp = true },
            "对比上次开服和当前磁盘模组清单，生成更新公告", session, metadata, _ => { }, ct);

        var mods = _workspace.CreateSubdirectory("Mods");
        ModVersionHistory.RecordLaunch(_workspace.FullName, DateTimeOffset.UtcNow, ct);
        Assert.EndsWith("【添加模组】\n无\n【更新模组】\n无\n【删除模组】\n无", await Ask());
        using (var locked = File.Open(Path.Combine(mods.FullName, "broken.zip"), FileMode.Create, FileAccess.Write, FileShare.None))
            Assert.Contains("未生成公告", await Ask());

        for (int n = 0; n < 250; n++)
            File.WriteAllText(Path.Combine(mods.FullName, $"unidentified-package-{n:D3}.zip"), "invalid");
        var modelReply = await session.CallAsync("compare_mod_snapshots", """{"instanceId":"a","fromId":1}""", ct);
        Assert.Contains("[Tool output truncated]", modelReply.Text);
        var announcement = await Ask();
        Assert.Contains("【251】unidentified-package-249.zip", announcement);
        Assert.DoesNotContain("truncated", announcement);
        Assert.EndsWith("【删除模组】\n无", announcement);
    }

    private sealed class AnnouncementReleases : IModUpdateService
    {
        public Task<ModUpdateCheckResult> CheckAsync(ModEntry mod, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<ModRelease>> GetReleasesAsync(string modId, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<ModRelease>>([
                new("future.zip", "1.0.45", "", "") { Changelog = "Uninstalled" },
                new("other.zip", "1.0.44", "", "") { Changelog = "Unrelated package" },
                new("current.zip", "1.0.44", "", "") { Changelog = "Current fixes" },
                new("middle.zip", "1.0.43", "", "") { Changelog = new string('x', 25000) + "Intermediate fixes" },
                new("old.zip", "1.0.42", "", "") { Changelog = "Already installed" }
            ]);
    }

    private sealed class AnnouncementMetadata : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var response = request.RequestUri!.AbsolutePath switch
            {
                "/api/mod/vsslssmod" => """
                    {"mod":{"urlalias":"slssmod","name":"Seraph Living Survival Simulation","text":"Stale description","releases":[
                        {"modidstr":"other","filename":"other.zip"},
                        {"modidstr":"vsslssmod","filename":"middle.zip"},
                        {"modidstr":"vsslssmod","filename":"current.zip"}]}}
                    """,
                "/api/mod/clothingzfightfix" => """{"mod":{"assetid":89706,"modid":123,"text":"<p>Fix clipping</p>"}}""",
                "/api/mod/retired" => """{"mod":{"urlalias":"old-page","text":"Original function"}}""",
                _ => """{"statuscode":404}"""
            };
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(response) });
        }
    }

    [Fact]
    public async Task BotBuildsAnnouncementFromScopedMcpHistoryAndKeepsEveryReleaseEvenIfAiOmitsRows()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = deadline.Token;
        void Write(string id, string version)
        {
            var path = Path.Combine(_workspace.CreateSubdirectory("Mods/" + id).FullName, "modinfo.json");
            File.WriteAllText(path, $$"""{"modid":"{{id}}","name":"{{id}}","version":"{{version}}"}""");
        }
        Write("vsslssmod", "1.0.42");
        Write("retired", "1.1");
        ModVersionHistory.RecordLaunch(_workspace.FullName, DateTimeOffset.Parse("2026-12-30T01:00Z"), ct);
        Directory.Delete(Path.Combine(_workspace.FullName, "Mods", "retired"), true);
        Write("vsslssmod", "1.0.43");
        ModVersionHistory.RecordLaunch(_workspace.FullName, DateTimeOffset.Parse("2026-12-30T03:00Z"), ct);
        Write("vsslssmod", "1.0.44");
        Write("clothingzfightfix", "1.0.1");
        Write("private", "1.0");
        var settings = LocalMcpSettings();
        using var services = new ServiceCollection().AddSingleton(_profiles).AddSingleton(_servers)
            .AddSingleton<IModVersionHistory, ModVersionHistory>().AddSingleton<IModUpdateService, AnnouncementReleases>()
            .BuildServiceProvider();
        await using var server = new McpService(services);
        await server.StartAsync(settings, ct);
        await using var session = await RobotMcpSession.ConnectAsync(settings, () => _profiles.GetProfiles().ToArray(), ct);
        using var metadata = new HttpClient(new AnnouncementMetadata());

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var ai = builder.Build();
        var sources = new List<string>();
        ai.MapPost("/chat/completions", async (HttpRequest request) =>
        {
            var call = await request.ReadFromJsonAsync<JsonObject>(ct);
            var input = JsonNode.Parse((string)call!["messages"]![1]!["content"]!)!;
            var results = new JsonArray();
            foreach (var row in input["sources"]!.AsArray())
            {
                var source = (string)(row!["changelog"] ?? row["description"])!;
                sources.Add(source);
                if (source == "Original function") continue;
                results.Add(new JsonObject
                {
                    ["id"] = (int)row["id"]!,
                    ["name"] = (string)row["modId"]! == "vsslssmod" ? "生存模拟" : "服装修复",
                    ["summary"] = source switch
                    {
                        "Current fixes" => "https://mods.vintagestory.at/vsslssmod",
                        "Fix clipping" => "修复穿模",
                        _ => source.Contains("Intermediate fixes") ? "中间版本修复" : "改进"
                    }
                });
            }
            return Results.Json(new { choices = new[] { new { message = new { content = results.ToJsonString() } } } });
        });
        await ai.StartAsync(ct);
        var options = new RobotAiSettings { UseMcp = true, BaseUrl = ai.Urls.Single(), Model = "test" };
        Task<string> Ask(string prompt) => Vs2QQProcessService.BuildModAnnouncementAsync(options, prompt, session, metadata, _ => { }, ct);
        const string request = "对比前磁盘模组清单模组清单与2026年12月30日10点正在运行时的模组清单，识别新增、更新、删除的模组，并生成简明更新公告。\n【更新时间】\nYYYY-MM-DD HH:mm 北京时间";
        Assert.Contains("有权访问", await Ask("实例=b " + request));
        Assert.Contains("没有找到", await Ask(request.Replace("30日", "29日")));
        Assert.Empty(sources);

        var announcement = await Ask(request);
        Assert.Contains("【添加模组】\n【1】服装修复（clothingzfightfix） 1.0.1\nhttps://mods.vintagestory.at/show/mod/89706\n修复穿模", announcement);
        Assert.Contains("【2】private 1.0\n未查到 ModDB 链接", announcement);
        Assert.Contains("【更新模组】\n【1】生存模拟（Seraph Living Survival Simulation） 1.0.42 → 1.0.44\nhttps://mods.vintagestory.at/slssmod", announcement);
        Assert.Contains("1.0.43：", announcement);
        Assert.Contains("中间版本修复\n1.0.44：Current fixes", announcement);
        Assert.Contains("【删除模组】\n【1】retired 1.1\nhttps://mods.vintagestory.at/old-page\nOriginal function", announcement);
        Assert.DoesNotContain("https://mods.vintagestory.at/vsslssmod", announcement);
        Assert.DoesNotContain("\n\n", announcement);
        Assert.Equal(25000, sources.Sum(s => s.TakeWhile(c => c == 'x').Count()));
        Assert.DoesNotContain(sources, s => s is "Uninstalled" or "Unrelated package" or "Already installed" or "Stale description");
        Assert.Contains(server.GetLog(), line => line.Contains("compare_mod_snapshots"));
        Assert.Contains(server.GetLog(), line => line.Contains("get_mod_changelog"));
        var later = await Ask(request.Replace("30日10点", "30日12点"));
        Assert.Contains("【删除模组】\n无", later);
        Assert.Contains("1.0.43 → 1.0.44", later);
        Assert.DoesNotContain("中间版本修复", later);
        var launches = await Ask("对比最近两次开服的模组清单，生成更新公告");
        Assert.Contains("1.0.42 → 1.0.43", launches);
        Assert.Contains("【添加模组】\n无", launches);
        Assert.DoesNotContain("1.0.44", launches);
    }

    private static McpSettings LocalMcpSettings()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return new() { Port = ((IPEndPoint)listener.LocalEndpoint).Port, Token = Guid.NewGuid().ToString("N") };
    }

    private sealed class BotPreferences(LauncherPreferences preferences) : ILauncherPreferencesService
    {
        public LauncherPreferences Load() => preferences;
        public void Save(LauncherPreferences value) => throw new NotSupportedException();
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

    [Theory]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.Equals, "Alice", true, "alice", true)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.Equals, "Alice", false, "alice", false)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.NotEquals, "Bob", true, "Alice", true)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.NotEquals, "Alice", true, "Alice", false)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.NotEquals, "Bob", true, null, false)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.Contains, "LIC", true, "Alice", true)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.StartsWith, "Al", false, "Alice", true)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.EndsWith, "ICE", true, "Alice", true)]
    [InlineData(InstanceHookField.Player, InstanceHookComparison.Contains, "Bob", true, "Alice", false)]
    [InlineData(InstanceHookField.Message, InstanceHookComparison.Contains, "storm", true, "Alice", true)]
    [InlineData(InstanceHookField.Event, InstanceHookComparison.Equals, "plugin.notice", false, "Alice", true)]
    [InlineData(InstanceHookField.InstanceId, InstanceHookComparison.Equals, "a", false, "Alice", true)]
    [InlineData(InstanceHookField.InstanceName, InstanceHookComparison.Equals, "Vintage test", false, "Alice", true)]
    public async Task WebhookConditionsFilterExtensionEvents(InstanceHookField field, InstanceHookComparison comparison,
        string value, bool ignoreCase, string? player, bool matches)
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
        using var notice = hooks.RegisterEvent(new("plugin.notice", "Notice", "通知"), (_, _) => Task.FromResult(true));
        using var marker = hooks.RegisterEvent(new("plugin.marker", "Marker", "标记"), (_, _) => Task.FromResult(true));
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        hooks.Save(new() { Name = "Filtered", Url = receiver.Urls.Single(), Events = InstanceEventKind.None,
            AdditionalEvents = ["plugin.notice"], Conditions = [new() { Field = field, Comparison = comparison, Value = value, IgnoreCase = ignoreCase }] });
        hooks.Save(new() { Name = "Marker", Url = receiver.Urls.Single(), Events = InstanceEventKind.None, AdditionalEvents = ["plugin.marker"] });
        hooks.PublishEvent("plugin.notice", "a", player, "A storm is coming");
        hooks.PublishEvent("plugin.marker", "a");
        if (matches)
        {
            var received = await events.Reader.ReadAsync(ct);
            Assert.Equal(("plugin.notice", player), (received.Event, received.Player));
        }
        Assert.Equal("plugin.marker", (await events.Reader.ReadAsync(ct)).Event);
        Assert.False(events.Reader.TryRead(out _));
    }

    [Fact]
    public async Task WebhookPlayerConditionsRequireEveryMatchAndPersistWithLegacyRules()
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
        var directory = _workspace.CreateSubdirectory("integrations");
        await File.WriteAllTextAsync(Path.Combine(directory.FullName, "hooks.json"),
            $$"""[{"name":"Legacy","enabled":false,"url":"{{receiver.Urls.Single()}}","events":"PlayerJoined"}]""", ct);
        await using var hooks = new InstanceHookService(_servers, _profiles);
        using var marker = hooks.RegisterEvent(new("plugin.marker", "Marker", "标记"), (_, _) => Task.FromResult(true));
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        Assert.Empty(Assert.Single(hooks.GetRules()).Conditions);
        var rule = new InstanceHook { Name = "Only Alice", Url = receiver.Urls.Single(),
            Events = InstanceEventKind.ServerStarted | InstanceEventKind.PlayerJoined, Conditions = [
                new() { Field = InstanceHookField.Player, Value = "Alice", IgnoreCase = false },
                new() { Field = InstanceHookField.InstanceName, Comparison = InstanceHookComparison.Contains, Value = "Vintage" },
                new() { Field = InstanceHookField.Event, Value = "player.joined" }] };
        hooks.Save(rule);
        hooks.Save(new() { Name = "Marker", Url = receiver.Urls.Single(), Events = InstanceEventKind.None, AdditionalEvents = ["plugin.marker"] });
        void State(params string[] players) => Runtime.Publish(new() { ProfileId = "a", IsRunning = true, OnlinePlayerNames = players });
        State();
        State("Bob");
        State("alice");
        State();
        State("Alice");
        hooks.PublishEvent("plugin.marker", "a");
        var received = await events.Reader.ReadAsync(ct);
        Assert.Equal(("player.joined", "Alice"), (received.Event, received.Player));
        Assert.Equal("plugin.marker", (await events.Reader.ReadAsync(ct)).Event);
        Assert.False(events.Reader.TryRead(out _));
        await hooks.OpenWorkspaceAsync(Path.Combine(_workspace.FullName, "other"));
        await hooks.OpenWorkspaceAsync(_workspace.FullName);
        Assert.Equal(rule.Conditions.ToArray(), hooks.GetRules().Single(r => r.Id == rule.Id).Conditions.ToArray());
        Assert.Throws<ArgumentException>(() => hooks.Save(rule with { Conditions = [new() { Value = "" }] }));
        Assert.Throws<ArgumentException>(() => hooks.Save(rule with { Conditions = [new() { Field = (InstanceHookField)99, Value = "Alice" }] }));
        Assert.Throws<ArgumentException>(() => hooks.Save(rule with { Conditions = [new() { Comparison = (InstanceHookComparison)99, Value = "Alice" }] }));
    }
}
