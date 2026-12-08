using LauncherGo.QQBot.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotModDbNewsTests
{
    [Fact]
    public void NewsMessageContainsPlainTextImageAndRegularModPageUrl()
    {
        var item = new ModDbNewsItem(123, 456, "Example Mod", "Author", "A useful mod.", "both",
            null, null, ["Utility"], DateTimeOffset.Parse("2026-12-08T08:30:00Z"));

        var message = Vs2QQProcessService.BuildModDbNewsMessage(item, "Adds a useful feature.");

        Assert.Equal(["text", "text"], message.Select(segment => (string?)segment?["type"]));
        Assert.Contains("Example Mod", (string?)message[0]?["data"]?["text"]);
        Assert.Contains("Adds a useful feature.", (string?)message[0]?["data"]?["text"]);
        Assert.Contains("【无封面】", (string?)message[0]?["data"]?["text"]);
        Assert.Equal("https://mods.vintagestory.at/show/mod/123", (string?)message[1]?["data"]?["text"]);
        Assert.DoesNotContain("[", (string?)message[1]?["data"]?["text"]);
    }

    [Fact]
    public void NewsMessageUsesOfficialCoverAndEscapedAliasWhenAvailable()
    {
        var item = new ModDbNewsItem(123, 456, "Example Mod", "Author", "A useful mod.", "client",
            "example mod", "https://moddbcdn.vintagestory.at/example.png", [], DateTimeOffset.UtcNow);

        var message = Vs2QQProcessService.BuildModDbNewsMessage(item, "");

        Assert.Equal("https://moddbcdn.vintagestory.at/example.png", (string?)message[1]?["data"]?["file"]);
        Assert.Equal("https://mods.vintagestory.at/example%20mod", (string?)message[2]?["data"]?["text"]);
    }

    [Fact]
    public void AiSelectionIgnoresUnknownIdsAndDuplicateAuthors()
    {
        var newer = Item(1, 10, DateTimeOffset.Parse("2026-12-08T09:00:00Z")) with { Author = "Same" };
        var duplicateAuthor = Item(2, 20, DateTimeOffset.Parse("2026-12-08T08:00:00Z")) with { Author = "same" };
        var otherAuthor = Item(3, 30, DateTimeOffset.Parse("2026-12-08T07:00:00Z")) with { Author = "Other" };
        var response = """
            [
              {"assetId":10,"summary":"Newest"},
              {"assetId":20,"summary":"Duplicate author"},
              {"assetId":30,"summary":"Other author"},
              {"assetId":999,"summary":"Unknown mod"}
            ]
            """;

        var result = Vs2QQProcessService.ParseModDbAiResponse(response, [newer, duplicateAuthor, otherAuthor]);

        Assert.Equal([10L, 30L], result.Select(post => post.Item.AssetId));
        Assert.Equal(["Newest", "Other author"], result.Select(post => post.Summary));
    }

    [Fact]
    public void UnpublishedModsAreOrderedAndEqualTimestampReleasesAreTrackedByAsset()
    {
        var cursor = DateTimeOffset.Parse("2026-12-08T08:00:00Z");
        var older = Item(1, 10, cursor.AddSeconds(-1));
        var seen = Item(2, 20, cursor);
        var newAtCursor = Item(2, 21, cursor);
        var newer = Item(3, 30, cursor.AddSeconds(1));

        var result = ModDbDailyNewsScheduler.FindUnpublished(
            [newer, older, newAtCursor, seen], cursor, new HashSet<long> { 20 });

        Assert.Equal([21L, 30L], result.Select(item => item.AssetId));
    }

    [Fact]
    public void DailyPublishTimeUsesTheNextLocalOccurrence()
    {
        var now = new DateTime(2026, 12, 8, 8, 30, 0, DateTimeKind.Local);

        Assert.Equal(TimeSpan.FromMinutes(30), ModDbDailyNewsScheduler.DelayUntilNextRun(new(9, 0), now));
        Assert.Equal(TimeSpan.FromHours(23.5), ModDbDailyNewsScheduler.DelayUntilNextRun(new(8, 0), now));
    }

    private static ModDbNewsItem Item(long modId, long assetId, DateTimeOffset releasedAt) =>
        new(modId, assetId, "Mod " + modId, "Author", "Summary", "both", null, null, [], releasedAt);
}
