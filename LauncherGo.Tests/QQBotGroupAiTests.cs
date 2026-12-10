using System.Text.Json.Nodes;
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
    public void RejectsNonOfficialModDbLinks(string url) =>
        Assert.False(Vs2QQProcessService.TryParseModDbUrl(url, out _));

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
