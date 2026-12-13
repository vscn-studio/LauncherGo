using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.QQBot.Services;
using LauncherGo.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotAttachmentTests
{
    [Theory]
    [InlineData("整理服务器模组列表清单，发给我markdown文件，其中包括模组库链接等信息", ModListExportFormat.Markdown)]
    [InlineData("帮我导出本服模组清单为 .md", ModListExportFormat.Markdown)]
    [InlineData("服务器模组清单导出为 PDF", ModListExportFormat.Pdf)]
    [InlineData("导出模组列表为 Excel", ModListExportFormat.Xlsx)]
    [InlineData("把已安装的模组整理成 TXT 文件", ModListExportFormat.Txt)]
    [InlineData("Send me the installed mod list as a CSV file", ModListExportFormat.Csv)]
    public void FullInventoryRequestsUseTheInstanceExporter(string prompt, ModListExportFormat expected)
    {
        var request = Vs2QQProcessService.ParseAiAttachment(prompt);
        Assert.Equal((expected, true), request!.Value);
    }

    [Theory]
    [InlineData("整理服务器启动教程，发给我 Markdown 文档", ModListExportFormat.Markdown)]
    [InlineData("对比两次开服的模组清单，导出为 .md", ModListExportFormat.Markdown)]
    [InlineData("把本服已停用的模组整理成 txt 文件", ModListExportFormat.Txt)]
    public void GeneratedDocumentsKeepTheirRequestedFormat(string prompt, ModListExportFormat expected)
    {
        var request = Vs2QQProcessService.ParseAiAttachment(prompt);
        Assert.Equal((expected, false), request!.Value);
    }

    [Theory]
    [InlineData("列出模组列表，用 Markdown 表格回复")]
    [InlineData("什么是 Markdown 文件？")]
    [InlineData("怎么导出模组清单为 Markdown 文件？")]
    [InlineData("列出安装的模组，不要发送 markdown 文件")]
    [InlineData("Send a Markdown table without an attachment")]
    [InlineData("导出模组列表为 md 或 PDF")]
    [InlineData("导出所有模组为 zip")]
    public void DoesNotUploadForChatQuestionsOrAmbiguousRequests(string prompt) =>
        Assert.Null(Vs2QQProcessService.ParseAiAttachment(prompt));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task UploadsTheCompleteMarkdownFileToTheOriginatingChatAndCleansUp(bool group, bool accepted)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = deadline.Token;
        var folder = Directory.CreateTempSubdirectory("qqbot-exports-");
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        var observed = new TaskCompletionSource<(JsonObject Request, string Document)>(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.Map("/bot", async context =>
        {
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var buffer = new byte[8192];
            var frame = await socket.ReceiveAsync(buffer.AsMemory(), token);
            var request = JsonNode.Parse(buffer.AsSpan(0, frame.Count))!.AsObject();
            var path = (string)request["params"]!["file"]!;
            observed.SetResult((request, await File.ReadAllTextAsync(path, token)));
            var ack = new JsonObject { ["echo"] = request["echo"]!.DeepClone(), ["status"] = accepted ? "ok" : "failed" };
            await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
            await socket.ReceiveAsync(buffer.AsMemory(), token);
        });
        await receiver.StartAsync(token);
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var client = new Vs2QQProcessService.Vs2QQOneBotClient(
            receiver.Urls.Single().Replace("http:", "ws:") + "/bot", null, 1, true, _ => { },
            (_, _) => Task.CompletedTask, online => { if (online) connected.TrySetResult(); });
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var run = client.RunForeverAsync(stop.Token);
        try
        {
            await connected.Task.WaitAsync(token);
            var message = new JsonObject { ["message_type"] = group ? "group" : "private", ["user_id"] = 456L };
            if (group) message["group_id"] = 123L;
            var mods = Enumerable.Range(1, 100).Select(i => new ModEntry
            {
                Name = $"模组 {i}", ModId = $"test{i}", Version = "1.0.14", Side = "Both",
                FilePath = "local-only.zip", Status = "Valid"
            }).ToArray();
            var export = new ModListExportService();
            Task<bool> Upload() => Vs2QQProcessService.UploadAttachmentAsync(client, message, folder.FullName, "mods.md",
                (stream, ct) => export.ExportAsync(new InstanceProfile { Name = "测试服" }, mods,
                    ModListExportFormat.Markdown, stream, ct, new ModListExportOptions { ResolveWebsiteUrls = false }), token);
            if (accepted) Assert.True(await Upload());
            else await Assert.ThrowsAnyAsync<InvalidOperationException>(Upload);

            var (request, document) = await observed.Task.WaitAsync(token);
            Assert.Equal(group ? "upload_group_file" : "upload_private_file", (string?)request["action"]);
            Assert.Equal(group ? 123L : 456L, (long?)request["params"]![group ? "group_id" : "user_id"]);
            Assert.Equal("mods.md", (string?)request["params"]!["name"]);
            Assert.Contains("Mods: 100", document);
            Assert.Contains("模组 100 | test100 | 1.0.14", document);
            Assert.Contains("[ModDB](https://mods.vintagestory.at/test100)", document);
            Assert.DoesNotContain("local-only.zip", document);
            Assert.Empty(folder.EnumerateFiles("*", SearchOption.AllDirectories));
        }
        finally
        {
            stop.Cancel();
            try { await run.WaitAsync(token); } catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            folder.Delete(true);
        }
    }
}
