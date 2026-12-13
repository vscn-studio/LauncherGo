using System.IO.Compression;
using LauncherGo.QQBot.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotWikiSearchTests
{
    private const string Repo = "https://github.com/vscn-studio/Civilization-Simulation-Wiki";

    [Theory]
    [InlineData("查 Wiki：怎么止血？")]
    [InlineData("搜索wiki 怎么止血？")]
    [InlineData("文明模拟 Wiki 怎么止血？")]
    [InlineData(PublicWikiSearch.Site + "，怎么止血？")]
    [InlineData("怎么止血？ " + PublicWikiSearch.Site)]
    public void ExtractsQuestionWithoutTheWikiUrlOrCommand(string prompt)
    {
        var (_, wiki, question) = Vs2QQProcessService.ParseGroupQuestion(prompt);
        Assert.Equal(new Uri(PublicWikiSearch.Site), wiki);
        Assert.Equal("怎么止血？", question);
    }

    [Theory]
    [InlineData(Repo + "-other")]
    [InlineData("https://vscn-studio.github.io/Civilization-Simulation-Wiki-copy/")]
    [InlineData("https://example.test/wiki")]
    [InlineData("Wikipedia 是什么")]
    [InlineData("搜索模组")]
    public void LeavesUnrelatedQuestionsAlone(string prompt) =>
        Assert.Null(Vs2QQProcessService.ParseGroupQuestion(prompt).Wiki);

    [Theory]
    [InlineData(PublicWikiSearch.Site)]
    [InlineData(PublicWikiSearch.Site + "index.html")]
    [InlineData(Repo)]
    [InlineData(Repo + "/tree/main/docs")]
    [InlineData(Repo + "/blob/main/docs/index.md")]
    public async Task SearchesFullWikiAndCachesDocumentsAcrossQuestions(string url)
    {
        var handler = new WikiHandler();
        using var client = new HttpClient(handler);
        var wiki = new PublicWikiSearch(client);
        var source = new Uri(url);
        var results = await wiki.SearchAsync(source, "铜浴桶容量多少？", CancellationToken.None);

        Assert.Contains("300 L", results.First().Text);
        Assert.Equal(PublicWikiSearch.Site + "guide/care.html", results.First().Url);
        Assert.Empty(await wiki.SearchAsync(source, "如何建造太空飞船？", CancellationToken.None));
        Assert.Equal(1, handler.Requests);
    }

    [Theory]
    [InlineData(Repo + "/blob/main/docs/guide/care.md")]
    [InlineData(PublicWikiSearch.Site + "guide/care.html?from=bot")]
    [InlineData(PublicWikiSearch.Site + "guide/care")]
    public async Task UsesTheLinkedPageEvenWithIdenticalFilenames(string url)
    {
        using var client = new HttpClient(new WikiHandler());
        var wiki = new PublicWikiSearch(client);
        var results = await wiki.SearchAsync(new Uri(url), "怎么止血？", CancellationToken.None);
        Assert.NotEmpty(results);
        Assert.All(results, s => Assert.Equal("guide/care", s.Path));
        Assert.Contains("按住 P", results.First().Text);
    }

    [Fact]
    public async Task ResolvesEncodedVitePressSectionLink()
    {
        using var client = new HttpClient(new WikiHandler());
        var wiki = new PublicWikiSearch(client);
        var url = PublicWikiSearch.Site + "guide/care.html#" + Uri.EscapeDataString("_1-用水清洁");
        var result = Assert.Single(await wiki.SearchAsync(new Uri(url), "总结一下", CancellationToken.None));
        Assert.Equal(url, result.Url);
        Assert.Contains("300 L", result.Text);
    }

    [Fact]
    public async Task HonorsSectionAnchorsAndRetainsTableHeadersAcrossChunks()
    {
        using var client = new HttpClient(new WikiHandler());
        var wiki = new PublicWikiSearch(client);
        var url = PublicWikiSearch.Site + "guide/care.html#duration";
        var results = await wiki.SearchAsync(new Uri(url), "潜伏多久？", CancellationToken.None);
        Assert.Equal(url, results.First().Url);
        Assert.Contains("生理小时", results.First().Text);
        Assert.Contains("潜伏", results.First().Text);
        Assert.All(results, s => Assert.Equal("病程", s.Heading));
    }

    private sealed class WikiHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("https://codeload.github.com/vscn-studio/Civilization-Simulation-Wiki/zip/refs/heads/main",
                request.RequestUri!.AbsoluteUri);
            Requests++;
            using var bytes = new MemoryStream();
            using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
            {
                void Add(string path, string text)
                {
                    using var writer = new StreamWriter(zip.CreateEntry("Civilization-Simulation-Wiki-main/" + path).Open());
                    writer.Write(text);
                }
                Add("README.md", "# 铜浴桶容量\n太空飞船");
                Add("docs/index.md", "# 入口\n选择阅读入口");
                Add("docs/admin/care.md", "# 止血\n## 止血\n止血管理");
                Add("docs/guide/care.md", "# 护理\n## 止血\n按住 P 止血\n" +
                    string.Concat(Enumerable.Repeat("无关段落\n", 2400)) +
                    "## 1. 用水清洁\n铜浴桶容量 300 L。\n## 病程 {#duration}\n| 阶段 | 生理小时 |\n| --- | --- |\n" +
                    string.Concat(Enumerable.Repeat("| 其他 | 1 |\n", 150)) + "| 潜伏 | 2.5 |\n");
            }
            return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(bytes.ToArray()) });
        }
    }
}
