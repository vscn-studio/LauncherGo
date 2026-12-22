using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using LauncherGo.Services.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LauncherGo.Tests;

[Collection("Launcher restart")]
public sealed class QQBotRelayTests
{
    [Fact]
    public async Task SameAccountOnDifferentWebSocketsAnswersOnlyOnTheBoundConnection()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-qq-groups-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var profiles = DispatchProxy.Create<IInstanceProfileService, ServerAdministrationTests.ScheduleProxy>();
        ((ServerAdministrationTests.ScheduleProxy)profiles).Profiles =
        [
            new() { Id = "a", Name = "Survival", DirectoryPath = root.FullName },
            new() { Id = "b", Name = "Creative", DirectoryPath = root.FullName }
        ];
        await using var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton(profiles).AddSingleton(DispatchProxy.Create<IServerProcessService, ChatServers>())
            .BuildServiceProvider();
        var api = new ExtensionManager.ExtensionApi(services, "qqbot", root.FullName, (_, _) => { });
        await using var receiver = CreateReceiver();
        var a = MapOneBot(receiver, "/a", token);
        var b = MapOneBot(receiver, "/b", token);
        await receiver.StartAsync(token);
        try
        {
            await using var fleet = new RobotFleet(api);
            foreach (var (id, group) in new[] { ("a", 101L), ("b", 202L) })
            {
                var bot = fleet.ForProfile(id);
                await bot.SaveSettingsAsync(new()
                {
                    OneBotWsUrl = receiver.Urls.Single().Replace("http:", "ws:") + "/" + id,
                    AccessToken = "test-" + id, BoundGroupIds = [group]
                }, token);
                await bot.StartAsync(token);
            }

            var peers = await Task.WhenAll(a.Connected, b.Connected).WaitAsync(token);
            foreach (var peer in peers)
            {
                await SendGroupAsync(peer, 303, 1, "/help", token);
                await SendGroupAsync(peer, 101, 2, "/server status", token);
                await SendGroupAsync(peer, 202, 3, "/server players", token);
            }
            var first = await a.Replies.ReadAsync(token);
            var second = await b.Replies.ReadAsync(token);
            Assert.Equal(101, (long)first["group_id"]!);
            Assert.Contains("Survival", (string)first["message"]!);
            Assert.Equal(202, (long)second["group_id"]!);
            Assert.Contains("Creative", (string)second["message"]!);
        }
        finally
        {
            await receiver.StopAsync();
            root.Delete(true);
        }
        Assert.False(a.Replies.TryRead(out _));
        Assert.False(b.Replies.TryRead(out _));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SharedConnectionRelaysChatOncePerDestination(bool share)
    {
        Assert.False(new RobotSettings().RelayAcrossAllLinks);
        var root = Directory.CreateTempSubdirectory("launchergo-qq-relay-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var profiles = DispatchProxy.Create<IInstanceProfileService, ServerAdministrationTests.ScheduleProxy>();
        var instances = ((ServerAdministrationTests.ScheduleProxy)profiles).Profiles =
            new[] { "a", "b", "c", "offline", "admin" }
                .Select(id => new InstanceProfile { Id = id, Name = "World " + id, DirectoryPath = root.FullName }).ToArray();
        var servers = DispatchProxy.Create<IServerProcessService, ChatServers>();
        var commands = ((ChatServers)servers).Sent.Reader;
        ((ChatServers)servers).Statuses = instances.Select(p => new ServerRuntimeStatus
            { ProfileId = p.Id, IsRunning = p.Id != "offline" }).ToArray();
        var bridge = DispatchProxy.Create<IServerBridgeService, ChatBridge>();
        var handlers = ((ChatBridge)bridge).Handlers;
        await using var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton(profiles).AddSingleton(servers).AddSingleton(bridge).BuildServiceProvider();
        var api = new ExtensionManager.ExtensionApi(services, "qqbot", root.FullName, (_, _) => { });

        await using var receiver = CreateReceiver();
        var (connected, replies) = MapOneBot(receiver, "/bot", token);
        await receiver.StartAsync(token);
        try
        {
            await using var bot = new RobotService(api);
            await bot.SaveSettingsAsync(new()
            {
                OneBotWsUrl = receiver.Urls.Single().Replace("http:", "ws:") + "/bot",
                BoundGroupIds = [999], RelayAcrossAllLinks = share, EnableNativeMarkdown = true,
                ProfileBindings =
                [
                    new() { ProfileId = "a", GroupId = "101" },
                    new() { ProfileId = "a", GroupId = "101", SuperUserId = "123", GroupName = " 村民 群 " },
                    new() { ProfileId = "b", GroupId = "101" },
                    new() { ProfileId = "c", GroupId = "202" },
                    new() { ProfileId = "offline", GroupId = "202" },
                    new() { ProfileId = "admin", SuperUserId = "456" }
                ]
            }, token);
            var saved = await bot.LoadSettingsAsync(token);
            Assert.Equal(share, saved.RelayAcrossAllLinks);
            Assert.All(saved.ProfileBindings.Where(b => b.GroupId == "101"), b => Assert.Equal("村民 群", b.GroupName));
            await bot.StartAsync(token);
            var peer = await connected.WaitAsync(token);
            while (!handlers.ContainsKey("a") || !handlers.ContainsKey("admin") || !bot.GetCurrentStatus().IsConnected)
                await Task.Delay(10, token);

            await SendGroupAsync(peer, 101, 1, "hi\nthere", token);
            var targets = new List<string>();
            string? groupMessage = null;
            for (var i = 0; i < (share ? 3 : 2); i++)
            {
                var (profile, command) = await commands.ReadAsync(token);
                targets.Add(profile);
                Assert.Matches(@"^/announce \[村民 群 \d\d:\d\d:\d\d\]\s?Alex[：:] ?hi there$", command);
                groupMessage ??= command["/announce ".Length..];
                Assert.Equal("/announce " + groupMessage, command);
            }
            Assert.Equal(share ? ["a", "b", "c"] : new[] { "a", "b" }, targets.Order());
            if (share)
            {
                var copy = await replies.ReadAsync(token);
                Assert.Equal(202, (long)copy["group_id"]!);
                Assert.Equal(groupMessage, (string?)copy["message"]);
            }

            Task Emit(string type, string message) => handlers["a"](new()
            {
                Event = type, Data = new JsonObject { ["name"] = "Sam", ["message"] = message }
            });
            await handlers["admin"](new()
            {
                Event = "chat", Data = new JsonObject { ["name"] = "Owner", ["message"] = "private" }
            });
            await Emit("server.notification", groupMessage!);
            await Emit("chat", "Sam: hello");
            var messages = new List<JsonNode>();
            for (var i = 0; i < (share ? 2 : 1); i++) messages.Add(await replies.ReadAsync(token));
            Assert.Equal(share ? [101L, 202L] : new[] { 101L }, messages.Select(m => (long)m["group_id"]!).Order());
            var gameMessage = (string)messages[0]["message"]!;
            Assert.Matches(@"^\[World a \d\d:\d\d:\d\d\]\s?Sam[：:] ?hello$", gameMessage);
            Assert.All(messages, m => Assert.Equal(gameMessage, (string?)m["message"]));
            if (share)
            {
                var first = await commands.ReadAsync(token);
                var second = await commands.ReadAsync(token);
                Assert.Equal(["b", "c"], new[] { first.Profile, second.Profile }.Order());
                Assert.Equal("/announce " + gameMessage, first.Command);
                Assert.Equal(first.Command, second.Command);
            }
            await Emit("chat", gameMessage);
            await Emit("server.notification", gameMessage);
            await Emit("player.joined", "");
            Assert.Equal(101, (long)(await replies.ReadAsync(token))["group_id"]!);
            await SendGroupAsync(peer, 202, 2, "no name", token);
            Assert.StartsWith("/announce [202 ", (await commands.ReadAsync(token)).Command);
            if (share)
            {
                Assert.StartsWith("/announce [202 ", (await commands.ReadAsync(token)).Command);
                Assert.StartsWith("/announce [202 ", (await commands.ReadAsync(token)).Command);
                Assert.Equal(101, (long)(await replies.ReadAsync(token))["group_id"]!);
            }
            await bot.StopAsync(TimeSpan.FromSeconds(5), token);
            Assert.False(commands.TryRead(out _));
            Assert.False(replies.TryRead(out _));
        }
        finally
        {
            await receiver.StopAsync();
            root.Delete(true);
        }
    }

    private static WebApplication CreateReceiver()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        var receiver = builder.Build();
        receiver.UseWebSockets();
        return receiver;
    }

    private static (Task<WebSocket> Connected, ChannelReader<JsonNode> Replies) MapOneBot(
        WebApplication receiver, string path, CancellationToken token)
    {
        var connected = new TaskCompletionSource<WebSocket>(TaskCreationOptions.RunContinuationsAsynchronously);
        var replies = Channel.CreateUnbounded<JsonNode>();
        receiver.Map(path, async context =>
        {
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            connected.TrySetResult(socket);
            var bytes = new byte[16384];
            while (true)
            {
                var frame = await socket.ReceiveAsync(bytes.AsMemory(), token);
                if (frame.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
                    return;
                }
                var request = JsonNode.Parse(bytes.AsSpan(0, frame.Count))!;
                var ack = new JsonObject { ["status"] = "ok", ["echo"] = request["echo"]!.DeepClone() };
                await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
                replies.Writer.TryWrite(request["params"]!);
            }
        });
        return (connected.Task, replies.Reader);
    }

    private static Task SendGroupAsync(WebSocket peer, long group, int id, string text, CancellationToken token)
    {
        var payload = new JsonObject
        {
            ["post_type"] = "message", ["message_type"] = "group", ["group_id"] = group,
            ["user_id"] = 77, ["self_id"] = 88, ["message_id"] = id, ["raw_message"] = text,
            ["sender"] = new JsonObject { ["card"] = "Alex" }
        };
        return peer.SendAsync(Encoding.UTF8.GetBytes(payload.ToJsonString()), WebSocketMessageType.Text, true, token);
    }

    public class ChatServers : ServerAdministrationTests.ServerProxy
    {
        public readonly Channel<(string Profile, string Command)> Sent = Channel.CreateUnbounded<(string, string)>();
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method!.Name != "SendCommandAsync") return base.Invoke(method, args);
            Sent.Writer.TryWrite(((string)args![0]!, (string)args[1]!));
            return Task.CompletedTask;
        }
    }

    public class ChatBridge : DispatchProxy
    {
        public readonly ConcurrentDictionary<string, Func<ServerBridgeEvent, Task>> Handlers = new();
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "GetServerBridgeModEnabledAsync": return Task.FromResult(true);
                case "LoadSettingsAsync": return Task.FromResult(new ServerBridgeSettings { Enabled = true });
                case "SubscribeAsync":
                    Handlers[((InstanceProfile)args![0]!).Id] = (Func<ServerBridgeEvent, Task>)args[2]!;
                    return Task.FromResult(new ServerBridgeSubscription(() => Task.CompletedTask));
                default: throw new NotSupportedException(method.Name);
            }
        }
    }
}
