using LauncherGo.QQBot.Services;
using Microsoft.Data.Sqlite;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotAiBuildCreditsTests
{
    [Fact]
    public void AccountsStartAtZeroAndManualBalanceChangesArePersisted()
    {
        using var directory = new TemporaryDirectory();
        var credits = new AiBuildCredits(directory.Path);

        Assert.Equal(0, credits.Balance(12345));
        credits.SetBalance(12345, 3);
        Assert.True(credits.TryCharge(12345, "12345:message-1"));
        Assert.False(credits.TryCharge(12345, "12345:message-1"));
        Assert.Equal(2, credits.Balance(12345));

        credits.Refund(12345, "12345:message-1");
        credits.Refund(12345, "12345:message-1");
        Assert.Equal(3, credits.Balance(12345));
        credits.SetBalance(12345, 1);
        Assert.Equal(1, credits.Balance(12345));
    }

    [Fact]
    public void ManuallyAddedRedemptionCodeCanBeUsedOnlyOnceAndRecordsRedeemer()
    {
        using var directory = new TemporaryDirectory();
        var credits = new AiBuildCredits(directory.Path);
        credits.AddCodes([("BUILD-2026-A", 5)]);

        Assert.True(credits.Redeem(12345, "build-2026-a"));
        Assert.False(credits.Redeem(54321, "BUILD-2026-A"));
        Assert.Equal(5, credits.Balance(12345));
        Assert.Equal(0, credits.Balance(54321));
        var code = Assert.Single(credits.Codes());
        Assert.Equal("BUILD-2026-A", code.Code);
        Assert.Equal(12345, code.RedeemedBy);
        Assert.NotNull(code.RedeemedAt);
        var account = Assert.Single(credits.Accounts());
        Assert.Equal(12345, account.Qq);
        Assert.Equal(5, account.Balance);
    }

    [Fact]
    public void NewUserDoesNotReceiveCreditsAndBulkCodeAdditionIsAtomic()
    {
        using var directory = new TemporaryDirectory();
        var credits = new AiBuildCredits(directory.Path);
        Assert.False(credits.TryCharge(12345, "12345:request"));
        Assert.Equal(0, credits.Balance(12345));

        credits.AddCodes([("EXISTING-1", 2)]);
        Assert.Throws<SqliteException>(() => credits.AddCodes(
            [("NEW-CODE-1", 3), ("EXISTING-1", 4)]));
        Assert.Single(credits.Codes());
        Assert.Equal("EXISTING-1", Assert.Single(credits.Codes()).Code);
    }

    [Fact]
    public void CustomCodesAllowUnicodeAndSymbolsButRejectSpaces()
    {
        var parsed = AiBuildCredits.ParseCodes("活动兑换-2026! 10\nVIP+特别-礼包=25\n短码 1");

        Assert.Equal([("活动兑换-2026!", 10), ("VIP+特别-礼包", 25), ("短码", 1)], parsed);
        Assert.Throws<InvalidDataException>(() => AiBuildCredits.ParseCodes("没有积分数量"));
        Assert.Throws<InvalidDataException>(() => AiBuildCredits.ParseCodes("兑换码 0"));
        Assert.Throws<InvalidDataException>(() => AiBuildCredits.ParseCodes("活动兑换 2026! 10"));
        using var directory = new TemporaryDirectory();
        var credits = new AiBuildCredits(directory.Path);
        Assert.Throws<ArgumentException>(() => credits.AddCodes([("活动 兑换", 10)]));
    }

    [Fact]
    public async Task BlueprintZipContainsNativeBlueprintAndDirectlyOpenablePreview()
    {
        var catalog = await AiBuildGenerator.LoadCatalogAsync("1.22.7", CancellationToken.None);
        using var plan = JsonDocument.Parse("""
            {"name":"万物典藏馆","reply":"A compact display room.","operations":[["game:stonebricks-granite",0,0,0,4,0,4],["game:planks-oak-ns",0,1,0,4,1,4],["game:game:air",2,1,4,2,1,4]]}
            """);

        var archiveBytes = AiBuildGenerator.CreateArchive(plan.RootElement, catalog, "1.22.7");
        using var outerStream = new MemoryStream(archiveBytes);
        using var outer = new ZipArchive(outerStream, ZipArchiveMode.Read);
        Assert.Contains("万物典藏馆.vsbp", outer.Entries.Select(entry => entry.FullName));
        var html = await ReadText(outer, "preview/index.html");
        Assert.Contains("<script>", html);
        Assert.Contains("webkitdirectory", html);
        Assert.DoesNotContain("type=\"module\"", html);

        using var blueprintStream = new MemoryStream();
        await outer.GetEntry("万物典藏馆.vsbp")!.Open().CopyToAsync(blueprintStream);
        blueprintStream.Position = 0;
        using var blueprint = new ZipArchive(blueprintStream, ZipArchiveMode.Read);
        var schematicBytes = await ReadBytes(blueprint, "schematic.json");
        var manifest = JsonDocument.Parse(await ReadBytes(blueprint, "manifest.json"));
        Assert.Equal("1.22.7", manifest.RootElement.GetProperty("gameVersion").GetString());
        Assert.Equal(49, manifest.RootElement.GetProperty("blockCount").GetInt32());
        Assert.Equal(Convert.ToHexString(SHA256.HashData(schematicBytes)).ToLowerInvariant(),
            manifest.RootElement.GetProperty("schematicSha256").GetString());
        manifest.Dispose();
    }

    [Fact]
    public void RepeatedVanillaNamespaceIsNormalizedBeforeRegistryValidation()
    {
        Assert.Equal("game:air", AiBuildGenerator.NormalizeBlockCode("game:game:air"));
        Assert.Equal("game:stonebricks-granite", AiBuildGenerator.NormalizeBlockCode("game:game:stonebricks-granite"));
        Assert.Equal("vsroofing:roof", AiBuildGenerator.NormalizeBlockCode("vsroofing:roof"));
    }

    [Theory]
    [InlineData("<10> <1.22.7> <生成一个中世纪茅厕>")]
    [InlineData("10 1.22.7 生成一个中世纪茅厕")]
    public void BuildprintAcceptsBracketedAndPlainArguments(string arguments)
    {
        Assert.True(AiBuildService.TryParseArguments(arguments, out int detail, out string version, out string prompt));
        Assert.Equal(10, detail);
        Assert.Equal("1.22.7", version);
        Assert.Equal("生成一个中世纪茅厕", prompt);
    }

    [Fact]
    public async Task StreamingChatCompletionChunksAreAssembledIntoOnePlan()
    {
        using var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent("""
                data: {"model":"test-model","choices":[{"delta":{"content":"{\"name\":"}}]}

                data: {"choices":[{"delta":{"content":"\"测试\",\"reply\":\"ok\",\"operations\":[]}"}}]}

                data: [DONE]

                """)
        };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");

        var result = await AiBuildGenerator.ReadStreamingResponseAsync(response, CancellationToken.None);

        Assert.Contains("测试", result.Content);
        Assert.Equal("test-model", result.Model);
    }

    private static async Task<string> ReadText(ZipArchive archive, string path) =>
        Encoding.UTF8.GetString(await ReadBytes(archive, path));

    private static async Task<byte[]> ReadBytes(ZipArchive archive, string path)
    {
        using var output = new MemoryStream();
        await archive.GetEntry(path)!.Open().CopyToAsync(output);
        return output.ToArray();
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
        }
    }
}
