using System.Collections.Specialized;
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
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LauncherGo.Tests;

[CollectionDefinition("Launcher restart", DisableParallelization = true)]
public sealed class LauncherRestartCollection;

[Collection("Launcher restart")]
public sealed class QQBotRestartTests
{
    [Fact]
    public async Task RelaunchDrainsAiResumesOnlyManualConnectionAndRetiresRemovedInstance()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-qq-restart-");
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = limit.Token;
        var profiles = DispatchProxy.Create<IInstanceProfileService, ObservableProfiles>();
        var index = (ObservableProfiles)profiles;
        index.Profiles = [new() { Id = "old", Name = "game", DirectoryPath = root.FullName }];
        var servers = DispatchProxy.Create<IServerProcessService, ServerAdministrationTests.ServerProxy>();
        await using var services = new ServiceCollection().AddLogging().AddLauncherGoServices()
            .AddSingleton(profiles).AddSingleton(servers).BuildServiceProvider();
        var api = new ExtensionManager.ExtensionApi(services, "qqbot", root.FullName, (_, _) => { });
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        var open = Channel.CreateUnbounded<WebSocket>();
        var close = Channel.CreateUnbounded<WebSocketCloseStatus?>();
        var replies = Channel.CreateUnbounded<string>();
        var aiEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aiAborted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.MapPost("/chat/completions", async (HttpContext context) =>
        {
            aiEntered.TrySetResult();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token, context.RequestAborted);
            try { await Task.Delay(Timeout.Infinite, timeout.Token); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { aiAborted.TrySetResult(); }
        });
        receiver.Map("/bot", async context =>
        {
            if (context.Request.Headers.Authorization != "Bearer loopback-test") { context.Response.StatusCode = 401; return; }
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            open.Writer.TryWrite(socket);
            byte[] buffer = new byte[16384];
            while (true)
            {
                var frame = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                if (frame.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
                    close.Writer.TryWrite(frame.CloseStatus);
                    return;
                }
                var action = JsonNode.Parse(buffer.AsSpan(0, frame.Count))!;
                var ack = new JsonObject { ["status"] = "ok", ["echo"] = action["echo"]!.DeepClone() };
                await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
                replies.Writer.TryWrite(action["params"]!["message"]!.ToString());
            }
        });
        await receiver.StartAsync(token);
        var url = receiver.Urls.Single();
        var settings = new RobotSettings
        {
            Enabled = true, AutoStart = false, OneBotWsUrl = url.Replace("http:", "ws:") + "/bot", AccessToken = "loopback-test",
            SuperUsers = [101], BoundGroupIds = [202], Ai = new() { Enabled = true, BaseUrl = url, Model = "loopback" }
        };
        async Task Send(WebSocket peer, int id, string command)
        {
            var message = new JsonObject { ["post_type"] = "message", ["message_type"] = "group", ["group_id"] = 202,
                ["user_id"] = 101, ["self_id"] = 303, ["message_id"] = id, ["raw_message"] = command };
            await peer.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, token);
        }
        var first = new RobotFleet(api);
        var next = new RobotFleet(api);
        try
        {
            await first.ForProfile(null).SaveSettingsAsync(new() { Enabled = false }, token);
            var oldPage = first.ForProfile("old");
            await oldPage.SaveSettingsAsync(settings, token);
            await oldPage.StartAsync(token);
            var oldSocket = await open.Reader.ReadAsync(token);
            await Assert.ThrowsAsync<InvalidOperationException>(() => next.ForProfile("old").StartAsync(token));
            await Send(oldSocket, 1, "/ai test");
            await aiEntered.Task.WaitAsync(token);
            var handoff = new Dictionary<string, string[]>();
            AppContext.SetData("LauncherGo.RestartingServices", handoff);
            await first.DisposeAsync();
            AppContext.SetData("LauncherGo.RestartingServices", null);
            await aiAborted.Task.WaitAsync(token);
            Assert.Equal(WebSocketCloseStatus.NormalClosure, await close.Reader.ReadAsync(token));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => oldPage.StartAsync(token));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => oldPage.ApplySettingsAsync(settings, true));
            Assert.Equal(["old"], handoff["qqbot"]);

            AppContext.SetData("LauncherGo.ResumingServices", handoff);
            await next.StartAsync(token);
            AppContext.SetData("LauncherGo.ResumingServices", null);
            var socket = await open.Reader.ReadAsync(token);
            await Send(socket, -2, "/server players");
            var plain = await replies.Reader.ReadAsync(token);
            Assert.Contains("game", plain);
            Assert.DoesNotContain("markdown", plain);
            await Send(socket, -2, "/server players");
            await Send(socket, -3, "/help");
            Assert.Contains("/help", await replies.Reader.ReadAsync(token));

            index.RemoveCurrent();
            Assert.Equal(WebSocketCloseStatus.NormalClosure, await close.Reader.ReadAsync(token));
            index.Profiles = [new() { Id = "new", Name = "game", DirectoryPath = root.FullName }];
            var newProfile = next.ForProfile("new");
            await newProfile.SaveSettingsAsync(settings with { EnableNativeMarkdown = true }, token);
            Assert.True((await newProfile.LoadSettingsAsync(token)).EnableNativeMarkdown);
            await newProfile.StartAsync(token);
            var newSocket = await open.Reader.ReadAsync(token);
            await Send(newSocket, -4, "/server players");
            var reply = JsonNode.Parse(await replies.Reader.ReadAsync(token))![0]!;
            Assert.Equal("markdown", (string?)reply["type"]);
            Assert.Contains("game", (string?)reply["data"]!["content"]);

            var shared = next.ForProfile(null);
            await shared.SaveSettingsAsync(settings, token);
            await shared.StartAsync(token);
            var sharedSocket = await open.Reader.ReadAsync(token);
            while (!shared.GetCurrentStatus().IsConnected) await Task.Delay(10, token);
            await Send(sharedSocket, -5, "/server players");
            await Send(newSocket, -5, "/server players");
            Assert.Contains("game", await replies.Reader.ReadAsync(token));
            await next.DisposeAsync();
            Assert.Equal(WebSocketCloseStatus.NormalClosure, await close.Reader.ReadAsync(token));
            Assert.Equal(WebSocketCloseStatus.NormalClosure, await close.Reader.ReadAsync(token));
            Assert.False(replies.Reader.TryRead(out _));
        }
        finally
        {
            AppContext.SetData("LauncherGo.RestartingServices", null);
            AppContext.SetData("LauncherGo.ResumingServices", null);
            await first.DisposeAsync();
            await next.DisposeAsync();
            await receiver.StopAsync();
            root.Delete(true);
        }
    }

    public class ObservableProfiles : ServerAdministrationTests.ScheduleProxy, INotifyCollectionChanged
    {
        public event NotifyCollectionChangedEventHandler? CollectionChanged;
        public void RemoveCurrent()
        {
            var removed = Profiles;
            Profiles = [];
            CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Remove, removed));
        }
    }
}
