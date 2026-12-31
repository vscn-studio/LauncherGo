using System.Text.Json.Nodes;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotGroupAiTests
{
    [Fact]
    public void GroupAiRequiresAnActualMentionOfTheConnectedBot()
    {
        var message = JsonNode.Parse("""[{"type":"at","data":{"qq":"12345"}},{"type":"text","data":{"text":"介绍模组"}}]""")!;
        var eventPayload = new JsonObject { ["message"] = message };

        Assert.True(Vs2QQProcessService.TryGetMentionPrompt(eventPayload, "@Bot 介绍模组", 12345, out var prompt));
        Assert.Equal("介绍模组", prompt);
        Assert.False(Vs2QQProcessService.TryGetMentionPrompt(eventPayload, "@Bot 介绍模组", 67890, out _));
    }

    [Theory]
    [InlineData("https://mods.vintagestory.at/vscngroundworks", "vscngroundworks")]
    [InlineData("https://mods.vintagestory.at/show/mod/12787", "id:12787")]
    public void RecognizesOfficialModDbLinks(string url, string expectedAlias)
    {
        Assert.True(Vs2QQProcessService.TryParseModDbUrl(url, out var alias));
        Assert.Equal(expectedAlias, alias);
    }

    [Theory]
    [InlineData("https://mods.vintagestory.at.evil.test/example")]
    [InlineData("http://mods.vintagestory.at/example")]
    [InlineData("https://example.test/example")]
    [InlineData("https://mods.vintagestory.at/show/mod/no-id")]
    [InlineData("https://mods.vintagestory.at/show%2Fmod%2F80747")]
    public void RejectsInvalidModDbLinks(string url) =>
        Assert.False(Vs2QQProcessService.TryParseModDbUrl(url, out _));

    [Theory]
    [InlineData("slssmod", "/api/mod/slssmod,/slssmod,/api/mod/13632")]
    [InlineData("show/mod/80747", "/show/mod/80747,/api/mod/13632")]
    public async Task ResolvesModDbPageToItsModId(string path, string expectedPaths)
    {
        var handler = new ModDbHandler(requestPath => requestPath switch
        {
            "/api/mod/slssmod" => """{"statuscode":"404"}""",
            "/slssmod" or "/show/mod/80747" => """
                <script>assetid = 80747;</script>
                <script nonce="example" type="text/javascript">
                    modId = 13632;
                </script>
                """,
            "/api/mod/13632" => """
                {"statuscode":"200","mod":{"modid":13632,"assetid":80747,"urlalias":"slssmod",
                 "name":"Seraph Living Survival Simulation","text":"<strong>Seraph 1.0.11</strong>. Get vsslssmod-1.0.11.zip directly. Supports Vintage Story 1.22.7.",
                 "releases":[
                    {"modversion":"1.0.11","created":"2026-12-12 09:29:13"},
                    {"modversion":"1.0.14","created":"2026-12-13 13:03:34","changelog":"<p>新增地面睡眠</p>"},
                    {"modversion":"1.0.13","created":"2026-12-13 10:31:52"},
                    {"modversion":" ","created":"2026-12-14 08:00:00"},null]}}
                """,
            _ => throw new InvalidOperationException(requestPath)
        });
        using var client = new HttpClient(handler);
        Assert.True(Vs2QQProcessService.TryParseModDbUrl("https://mods.vintagestory.at/" + path, out var alias));

        var item = await Vs2QQProcessService.FetchModDbItemAsync(client, alias, CancellationToken.None);

        Assert.Equal("Seraph Living Survival Simulation", item?.Name);
        Assert.Equal("https://mods.vintagestory.at/slssmod", item?.PageUrl);
        Assert.Equal("1.0.14", item?.LatestVersion);
        Assert.Equal("Supports Vintage Story 1.22.7.", item?.Summary);
        Assert.Equal("新增地面睡眠", item?.LatestChangelog);
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 13, 3, 34, TimeSpan.Zero), item?.LastReleasedAtUtc);
        var summary = await Vs2QQProcessService.SummarizeModDbItemAsync(new RobotAiSettings(), "最新版本号是多少？", item!, CancellationToken.None);
        var message = Vs2QQProcessService.BuildModDbNewsMessage(item!, summary);
        var text = (string?)message[0]?["data"]?["text"];
        Assert.Contains("最新版本：1.0.14", text);
        Assert.DoesNotContain("1.0.11", text);
        var native = RobotOneBotMessageBuilder.BuildNativeMessage(message);
        Assert.Contains("**最新版本** 1.0.14", (string?)native?[0]?["data"]?["content"]);
        Assert.Equal(expectedPaths.Split(','), handler.Paths);
    }

    [Fact]
    public async Task MatchingModIdentifierNeedsOnlyOneRequest()
    {
        var handler = new ModDbHandler(_ => """{"mod":{"modid":123,"assetid":456,"urlalias":"example"}}""");
        using var client = new HttpClient(handler);

        var item = await Vs2QQProcessService.FetchModDbItemAsync(client, "example", CancellationToken.None);

        Assert.Equal(123L, item?.ModId);
        Assert.Null(item?.LatestVersion);
        var text = (string?)Vs2QQProcessService.BuildModDbNewsMessage(item!, "")[0]?["data"]?["text"];
        Assert.DoesNotContain("最新版本", text);
        Assert.Equal(["/api/mod/example"], handler.Paths);
    }

    [Theory]
    [InlineData("example")]
    [InlineData("id:456")]
    public async Task RejectsModDetailsForADifferentPage(string alias)
    {
        using var client = new HttpClient(new ModDbHandler(path => path.StartsWith("/api/", StringComparison.Ordinal)
            ? """{"mod":{"modid":123,"assetid":789,"urlalias":"other"}}"""
            : "<script>modId = 123;</script>"));

        Assert.Null(await Vs2QQProcessService.FetchModDbItemAsync(client, alias, CancellationToken.None));
    }

    [Theory]
    [InlineData("对比前磁盘模组清单模组清单与2026年12月30日10点正在运行时的模组清单，生成简明更新公告。", 0)]
    [InlineData("生成模组公告，对比当前目录与 2026年12月30日 10时05分的开服清单", 5)]
    [InlineData("比较当前磁盘模组与 2026-12-30 10:30 的快照，生成更新公告", 30)]
    [InlineData("Compare mods on disk to the snapshot at 2026-12-30T02:20:00Z for an update announcement", 20)]
    public void AnnouncementUsesTheRequestedInventoryTime(string prompt, int minute)
    {
        Assert.True(Vs2QQProcessService.IsModAnnouncement(prompt));
        Assert.True(Vs2QQProcessService.TryAnnouncementTime(prompt, out var instant));
        Assert.Equal(new DateTimeOffset(2026, 12, 30, 2, minute, 0, TimeSpan.Zero), instant);
    }

    [Fact]
    public async Task AnnouncementRequiresMcpAndDoesNotInterceptOtherQuestions()
    {
        Assert.False(Vs2QQProcessService.IsModAnnouncement("对比两次开服模组清单，导出为 .md"));
        Assert.False(Vs2QQProcessService.IsModAnnouncement("帮我写一个模组更新公告的模板"));
        Assert.False(Vs2QQProcessService.TryAnnouncementTime("2026年12月32日10点", out _));
        Assert.False(Vs2QQProcessService.TryAnnouncementTime("2026-12-30 10:00 和 2026-12-31 10:00", out _));
        const string prompt = "对比上次开服和当前目录的模组，生成更新公告";
        using var client = new HttpClient();
        async Task<string> Ask(bool enabled) => await Vs2QQProcessService.BuildModAnnouncementAsync(
            new() { UseMcp = enabled }, prompt, null, client, _ => { }, default);
        Assert.Contains("允许 /ai", await Ask(false));
        Assert.Contains("启动 LauncherGo MCP", await Ask(true));
    }

    private sealed class ModDbHandler(Func<string, string> respond) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            Assert.Equal("https://mods.vintagestory.at", uri.GetLeftPart(UriPartial.Authority));
            Paths.Add(uri.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(respond(uri.AbsolutePath)) });
        }
    }

    [Fact]
    public void WikiLinksAreLimitedToTheSupportedProject()
    {
        Assert.True(Vs2QQProcessService.TryGetPublicWikiUrl("https://github.com/vscn-studio/Civilization-Simulation-Wiki", out _));
        Assert.True(Vs2QQProcessService.TryGetPublicWikiUrl("https://vscn-studio.github.io/Civilization-Simulation-Wiki/", out _));
        Assert.False(Vs2QQProcessService.TryGetPublicWikiUrl("https://github.com/example/other-wiki", out _));
    }

    [Fact]
    public void AiAnswerFormattingRemovesMarkdownAndBlankLines()
    {
        Assert.Equal("【状态】服务器运行中\n【版本】1.22", Vs2QQProcessService.NormalizeAiReply("**【状态】** 服务器运行中\n\n- `【版本】` 1.22"));
    }
}
