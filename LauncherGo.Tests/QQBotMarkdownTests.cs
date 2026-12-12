using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotMarkdownTests
{
    [Fact]
    public void PlainTextRemovesFormattingAndKeepsCommandsAndUrlFragments()
    {
        Assert.False(new RobotSettings().EnableNativeMarkdown);
        const string source = """
            ## **服务器**
            | 名称 | 版本 |
            | --- | :---: |
            | C# | 1.22 |
            - [详情](https://example.org/mod_id#details)
            ```txt
            /give player_name ore:* 3
            ```
            """;
        Assert.Equal("服务器\n名称 · 版本\nC# · 1.22\n详情（https://example.org/mod_id#details）\n/give player_name ore:* 3",
            Vs2QQProcessService.NormalizeAiReply(source));
    }

    [Fact]
    public void NativeNewsKeepsCoverAndPlainFallbackIntact()
    {
        var mod = new ModDbNewsItem(12, 34, "Tea", "Alice", "**Tea** plants", "both", "tea",
            "https://moddbcdn.vintagestory.at/tea.png", [], DateTimeOffset.UtcNow);
        var plain = Vs2QQProcessService.BuildModDbNewsMessage(mod, mod.Summary);
        var native = RobotOneBotMessageBuilder.BuildNativeMessage(plain)!;
        Assert.Equal(["markdown", "image", "markdown"], native.Select(s => (string?)s?["type"]));
        Assert.Contains("**模组** Tea", (string?)native[0]!["data"]!["content"]);
        Assert.Equal(mod.ImageUrl, (string?)native[1]!["data"]!["file"]);
        Assert.Contains($"({mod.PageUrl})", (string?)native[2]!["data"]!["content"]);
        Assert.Equal("text", (string?)plain[0]!["type"]);
        Assert.DoesNotContain("**", (string?)plain[0]!["data"]!["text"]);
        Assert.Null(RobotOneBotMessageBuilder.BuildNativeMessage(new JsonArray(plain[1]!.DeepClone())));

        var search = Vs2QQProcessService.BuildSemanticSearchMessage([mod]);
        var result = RobotOneBotMessageBuilder.BuildNativeMessage(search)!;
        Assert.Contains("**Tea** · Tea plants", (string?)result[0]!["data"]!["content"]);
    }

    [Fact]
    public async Task NativeMessagesRetryOnlyOnExplicitRejection()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = deadline.Token;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        var messages = Channel.CreateUnbounded<JsonNode>();
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.Map("/bot", async context =>
        {
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var bytes = new byte[8192];
            var responses = new Queue<string>(["failed", "ok", "ok", "async", "ok"]);
            while (true)
            {
                var frame = await socket.ReceiveAsync(bytes.AsMemory(), token);
                if (frame.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
                    return;
                }
                var request = JsonNode.Parse(bytes.AsSpan(0, frame.Count))!;
                messages.Writer.TryWrite(request);
                var ack = new JsonObject { ["status"] = responses.Dequeue(), ["echo"] = request["echo"]!.DeepClone() };
                await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
            }
        });
        await receiver.StartAsync(token);
        await using var client = new Vs2QQProcessService.Vs2QQOneBotClient(
            receiver.Urls.Single().Replace("http:", "ws:") + "/bot", null, 1, true, _ => { },
            (_, _) => Task.CompletedTask, online => { if (online) connected.TrySetResult(); });
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var run = client.RunForeverAsync(stop.Token);
        try
        {
            await connected.Task.WaitAsync(token);
            const string body = "【状态】在线\n版本：1.22";
            await client.SendGroupMsgAsync(123, RobotOneBotMessageBuilder.BuildTextMessage(body), token);
            var first = await messages.Reader.ReadAsync(token);
            Assert.Equal("send_group_msg", (string?)first["action"]);
            Assert.Equal(123, (long?)first["params"]!["group_id"]);
            var segment = first["params"]!["message"]![0]!;
            Assert.Equal("markdown", (string?)segment["type"]);
            Assert.Equal("**状态** 在线\n**版本** 1.22", (string?)segment["data"]!["content"]);
            var retry = await messages.Reader.ReadAsync(token);
            Assert.True(JsonNode.DeepEquals(RobotOneBotMessageBuilder.BuildTextMessage(body), retry["params"]!["message"]));

            await client.SendPrivateMsgAsync(456, body, token);
            var direct = await messages.Reader.ReadAsync(token);
            Assert.Equal("send_private_msg", (string?)direct["action"]);
            Assert.Equal("markdown", (string?)direct["params"]!["message"]![0]!["type"]);
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.SendGroupMsgAsync(123, body, token));
            _ = await messages.Reader.ReadAsync(token);
            await client.SendGroupMsgAsync(123, "player_*", token, literal: true);
            var literal = await messages.Reader.ReadAsync(token);
            Assert.Equal("player_*", (string?)literal["params"]!["message"]);
            Assert.True((bool?)literal["params"]!["auto_escape"]);
            Assert.False(messages.Reader.TryRead(out _));
        }
        finally
        {
            stop.Cancel();
            try { await run.WaitAsync(token); } catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        }
    }
}
