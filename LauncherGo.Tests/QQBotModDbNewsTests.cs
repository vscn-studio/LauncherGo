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
    public void SemanticSearchResultsAreOnePlainTextMessageWithOneModPerLine()
    {
        var first = new ModDbNewsItem(123, 456, "Tea Mod", "Author", "Adds tea\nplants.", "both",
            "tea-mod", null, [], DateTimeOffset.UtcNow);
        var second = new ModDbNewsItem(124, 457, "Herbal Mod", "Author", "Adds herbs.", "both",
            "herbal-mod", null, [], DateTimeOffset.UtcNow);

        var message = Vs2QQProcessService.BuildSemanticSearchMessage([first, second]);
        var text = (string?)message[0]?["data"]?["text"];

        Assert.Single(message);
        Assert.Equal(2, text!.Split('\n').Length);
        Assert.Equal("Tea Mod｜Adds tea plants.｜https://mods.vintagestory.at/tea-mod", text.Split('\n')[0]);
        Assert.Equal("Herbal Mod｜Adds herbs.｜https://mods.vintagestory.at/herbal-mod", text.Split('\n')[1]);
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
    public async Task MixedDigestRespectsBothRankingsFiltersAndGroupHistoryAcrossRestarts()
    {
        var root = Directory.CreateTempSubdirectory("moddb-digest-");
        try
        {
            var now = DateTimeOffset.UtcNow;
            var mods = Enumerable.Range(1, 15).Select(i => Item(i, i, now.AddHours(i)) with { Author = "Author " + i }).ToArray();
            mods[9] = mods[9] with { Author = "AUTHOR 3" };
            var sent = new List<ModDbNewsItem>();
            var recent = new List<ModDbNewsItem> { mods[0], mods[9] };
            recent.AddRange(mods.Skip(10));
            ModDbDailyNewsScheduler Create() => new(root.FullName,
                (items, limit, _) => Task.FromResult<IReadOnlyList<ModDbNewsPost>>(items.Where(i => i.ModId != 2)
                    .Take(limit!.Value).Select(i => new ModDbNewsPost(i, i.Summary)).ToArray()),
                (item, _, _, _) => { sent.Add(item); return Task.CompletedTask; }, _ => { },
                (newReleases, _, _) => Task.FromResult<IReadOnlyList<ModDbNewsItem>>(newReleases ? mods.Take(6).ToArray() : recent));

            var scheduler = Create();
            Assert.Equal(10, await scheduler.PushLatestAsync(10, 100, default));
            Assert.Equal([1L, 3, 4, 5, 6], sent.Where(i => i.FromNewReleases).Select(i => i.ModId));
            Assert.Equal([11L, 12, 13, 14, 15], sent.Where(i => !i.FromNewReleases).Select(i => i.ModId));
            sent.Clear();
            recent[0] = recent[0] with { LastReleasedAtUtc = now.AddDays(1) };
            Assert.Equal(0, await Create().PushBatchAsync(2, 100, true, () => false, default));
            Assert.Equal(2, await Create().PushBatchAsync(2, 100, true, () => true, default));
            Assert.Equal([1L, 10], sent.Select(i => i.ModId));
            Assert.Equal(0, await Create().PushBatchAsync(2, 100, true, () => true, default));
            Assert.Equal(2, await Create().PushBatchAsync(2, 101, true, () => true, default));
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData("08:30", "09:00", "18:00", "09:00", 0)]
    [InlineData("09:00", "09:00", "18:00", "09:30", 0)]
    [InlineData("17:45", "09:00", "18:00", "09:00", 1)]
    [InlineData("23:50", "22:00", "02:00", "00:00", 1)]
    [InlineData("01:45", "22:00", "02:00", "22:00", 0)]
    [InlineData("23:50", "00:00", "00:00", "00:00", 1)]
    public void IntervalSlotsFollowLocalWindow(string current, string start, string end, string expected, int days)
    {
        var day = new DateTime(2026, 12, 10);
        var next = ModDbDailyNewsScheduler.NextInterval(day + TimeOnly.Parse(current).ToTimeSpan(),
            TimeOnly.Parse(start), TimeOnly.Parse(end), 30);
        Assert.Equal(day.AddDays(days) + TimeOnly.Parse(expected).ToTimeSpan(), next);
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
