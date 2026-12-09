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
    public void InitialBalanceChargeAndRefundAreIdempotent()
    {
        using var directory = new TemporaryDirectory();
        var credits = new AiBuildCredits(directory.Path);

        Assert.Equal(0, credits.Balance(12345));
        Assert.Equal(3, credits.EnsureInitialBalance(12345));
        Assert.True(credits.TryCharge(12345, "12345:message-1"));
        Assert.False(credits.TryCharge(12345, "12345:message-1"));
        Assert.Equal(2, credits.Balance(12345));

        credits.Refund(12345, "12345:message-1");
        credits.Refund(12345, "12345:message-1");
        Assert.Equal(3, credits.Balance(12345));
    }

    [Fact]
    public void RedemptionCodeCanBeUsedOnlyOnce()
    {
        using var directory = new TemporaryDirectory();
        var credits = new AiBuildCredits(directory.Path);
        var code = credits.IssueCode(98765, 5);

        Assert.True(credits.Redeem(12345, code.ToLowerInvariant()));
        Assert.False(credits.Redeem(54321, code));
        Assert.Equal(8, credits.Balance(12345));
        Assert.Equal(0, credits.Balance(54321));
    }

    [Fact]
    public async Task BlueprintZipContainsNativeBlueprintAndDirectlyOpenablePreview()
    {
        var catalog = await AiBuildGenerator.LoadCatalogAsync("1.22.7", CancellationToken.None);
        using var plan = JsonDocument.Parse("""
            {"name":"万物典藏馆","reply":"A compact display room.","operations":[["game:stonebricks-granite",0,0,0,4,0,4],["game:planks-oak-ns",0,1,0,4,1,4],["game:air",2,1,4,2,1,4]]}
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
