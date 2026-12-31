using System.Collections.Concurrent;
using System.IO.Compression;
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
    [InlineData("按最近两次开服模组清单生成更新公告，发给我 TXT 文件", ModListExportFormat.Txt)]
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

    private static async Task WithOneBotAsync(
        Func<JsonObject, JsonObject> respond,
        Func<Vs2QQProcessService.Vs2QQOneBotClient, CancellationToken, Task> test,
        Action<string>? log = null)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = deadline.Token;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var receiver = builder.Build();
        receiver.UseWebSockets();
        receiver.Map("/bot", async context =>
        {
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var buffer = new byte[8192];
            while (true)
            {
                var frame = await socket.ReceiveAsync(buffer.AsMemory(), token);
                if (frame.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
                    return;
                }
                var request = JsonNode.Parse(buffer.AsSpan(0, frame.Count))!.AsObject();
                var ack = respond(request);
                ack["echo"] = request["echo"]!.DeepClone();
                await socket.SendAsync(Encoding.UTF8.GetBytes(ack.ToJsonString()), WebSocketMessageType.Text, true, token);
            }
        });
        await receiver.StartAsync(token);
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var client = new Vs2QQProcessService.Vs2QQOneBotClient(
            receiver.Urls.Single().Replace("http:", "ws:") + "/bot", null, 1, true, log ?? (_ => { }),
            (_, _) => Task.CompletedTask, online => { if (online) connected.TrySetResult(); })
            { GroupUploadRetryDelay = TimeSpan.FromMilliseconds(10) };
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var run = client.RunForeverAsync(stop.Token);
        try
        {
            await connected.Task.WaitAsync(token);
            await test(client, token);
        }
        finally
        {
            stop.Cancel();
            try { await run.WaitAsync(token); } catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task UploadsTheCompleteMarkdownFileToTheOriginatingChatAndCleansUp(bool group, bool accepted)
    {
        var folder = Directory.CreateTempSubdirectory("qqbot-exports-");
        var observed = new TaskCompletionSource<(JsonObject Request, string Document)>(TaskCreationOptions.RunContinuationsAsynchronously);
        JsonObject Respond(JsonObject request)
        {
            var path = (string)request["params"]!["file"]!;
            observed.SetResult((request, File.ReadAllText(path)));
            return new JsonObject { ["status"] = accepted ? "ok" : "failed" };
        }
        async Task Test(Vs2QQProcessService.Vs2QQOneBotClient client, CancellationToken token)
        {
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
        try { await WithOneBotAsync(Respond, Test); }
        finally { folder.Delete(true); }
    }

    private const string HighwayError = "highway upload error_code=102902 (cmdId=71 chunk=1048576/184411719 offset=163577856 segRetCode=0)";

    [Theory]
    [InlineData("wording", HighwayError, "missing", true, 2)]
    [InlineData("message", "highway upload error_code=302902 (cmdId=71 chunk=123/456)", "missing", true, 2)]
    [InlineData("msg", HighwayError, "found", true, 1)]
    [InlineData("wording", HighwayError, "unavailable", false, 1)]
    [InlineData("wording", HighwayError, "rejectedAgain", false, 2)]
    [InlineData("wording", "permission denied", null, false, 1)]
    [InlineData("wording", "group file uploaded (fileId=123) but chat post failed: " + HighwayError, null, false, 1)]
    [InlineData("wording", "highway upload error_code=102902 (cmdId=72 chunk=1/2)", null, false, 1)]
    public async Task GroupZipRetriesOnlyVerifiedBackpressureOnce(
        string field, string detail, string? scenario, bool success, int expectedUploads)
    {
        const string name = "mods-all-第一轮测试.zip";
        var folder = Directory.CreateTempSubdirectory("qqbot-zip-");
        var file = Path.Combine(folder.FullName, name);
        using (var zip = ZipFile.Open(file, ZipArchiveMode.Create))
        using (var stream = zip.CreateEntry("Mods/test.zip").Open())
            stream.Write([1, 2, 3]);
        var size = new FileInfo(file).Length;
        var log = new ConcurrentQueue<string>();
        var requests = new ConcurrentQueue<JsonObject>();
        var uploads = 0;
        JsonObject Respond(JsonObject request)
        {
            requests.Enqueue(request);
            if ((string?)request["action"] == "get_group_root_files")
            {
                if (scenario == "unavailable") return new JsonObject { ["status"] = "failed" };
                var files = new JsonArray();
                if (scenario == "found")
                    files.Add(new JsonObject { ["file_name"] = name, ["file_size"] = size,
                        ["upload_time"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() });
                return new JsonObject { ["status"] = "ok", ["data"] = new JsonObject { ["files"] = files } };
            }
            if (++uploads == 2 && scenario != "rejectedAgain")
                return new JsonObject { ["status"] = "ok" };
            return new JsonObject { ["status"] = "failed", ["retcode"] = 100, ["data"] = null,
                [field] = detail + "\r\n    at sendChunk (private-path)" };
        }
        async Task Test(Vs2QQProcessService.Vs2QQOneBotClient client, CancellationToken token)
        {
            Task<bool> Upload() => client.UploadGroupFileAsync(123, file, name, token);
            if (success) Assert.True(await Upload());
            else
            {
                var error = await Assert.ThrowsAnyAsync<InvalidOperationException>(Upload);
                Assert.DoesNotContain(detail, error.Message);
                Assert.DoesNotContain("private-path", error.Message);
            }
            Assert.Contains(log, line => line.Contains(detail));
            Assert.DoesNotContain(log, line => line.Contains("private-path"));
            Assert.Equal(expectedUploads, uploads);
            Assert.Equal(expectedUploads + (scenario == null ? 0 : 1), requests.Count);
            Assert.All(requests, request => Assert.Equal(123L, (long?)request["params"]!["group_id"]));
            if (scenario != null) Assert.Equal("get_group_root_files", (string?)requests.ElementAt(1)["action"]);
            foreach (var request in requests.Where(r => (string?)r["action"] == "upload_group_file"))
            {
                Assert.Equal(file, (string?)request["params"]!["file"]);
                Assert.Equal(name, (string?)request["params"]!["name"]);
            }
        }
        try { await WithOneBotAsync(Respond, Test, log.Enqueue); }
        finally { folder.Delete(true); }
    }
}
