using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using LauncherGo.Services.Logging;
using Xunit;

namespace LauncherGo.Tests;

public sealed class StratumTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("launchergo-stratum-").FullName;
    private InstanceProfile Profile => new() { Engine = ServerEngine.Stratum, DirectoryPath = directory };

    [Fact]
    public void ExistingProfilesAndVanillaPackagesKeepTheirEngine()
    {
        Assert.Equal(ServerEngine.Vanilla, JsonSerializer.Deserialize<InstanceProfile>("""{"Version":"1.22.7"}""")!.Engine);
        Assert.False(StratumInstallation.IsPackage("vs_server_win-x64_1.22.7.zip"));
        Assert.True(StratumInstallation.IsPackage("stratum-1.22.7-stratum.3-linux-x64.zip"));
    }

    [Theory]
    [InlineData("1.22.7-stratum.3", "1.22.7")]
    [InlineData("1.22.3-stratum.15-indev.1", "1.22.3")]
    [InlineData("1.23.0-rc.2-stratum.1", "1.23.0-rc.2")]
    public void BuildRetainsBaseGameVersion(string build, string version) => Assert.Equal(version, StratumInstallation.BaseVersion(build));

    [Theory]
    [InlineData("../1.22.7-stratum.3")]
    [InlineData("1.22.7")]
    public void InvalidBuildCannotSelectProgramDirectory(string build) =>
        Assert.Throws<InvalidDataException>(() => StratumInstallation.BuildPath(directory, build));

    [Theory]
    [InlineData("1.22.7-stratum.3", true)]
    [InlineData("1.22.3-stratum.16-indev.4", true)]
    [InlineData("1.22.3-stratum.16-indev.3", false)]
    public void CatalogUsesMatchingPlatformAssetAndBootstrapGeneration(string build, bool canPrepare)
    {
        var asset = new { name = $"stratum-{build}-linux-x64.zip", size = 1234L, digest = "sha256:" + new string('a', 64),
            url = "https://api.github.com/asset", browser_download_url = "https://github.com/download" };
        var metadata = JsonSerializer.SerializeToElement(new { tag_name = "v" + build, prerelease = build.Contains("indev"),
            draft = false, assets = new[] { asset with { name = "other.zip" }, asset } });
        var result = StratumInstallation.ReleaseForPlatform(metadata, "linux-x64");
        Assert.NotNull(result);
        Assert.Equal(build, result.Build);
        Assert.Equal(asset.size, result.SizeBytes);
        Assert.Equal(canPrepare, result.SupportsPreparation);
        Assert.Null(StratumInstallation.ReleaseForPlatform(metadata, "win-x64"));
    }

    [Fact]
    public void ConfigEditorKeepsUnknownValuesAndOriginalCasingAndRejectsAnExternalChange()
    {
        var path = Path.Combine(directory, "stratum-performance.json");
        File.WriteAllText(path, """{"pregen":{"enabled":false},"Future":{"weights":[4,8]}}""");
        var draft = StratumConfiguration.Read(Profile, Path.GetFileName(path));
        draft.Settings["Pregen"]!["Enabled"] = true;
        var saved = StratumConfiguration.Save(Profile, draft);
        var json = JsonNode.Parse(File.ReadAllText(path))!;
        Assert.True(json["pregen"]!["enabled"]!.GetValue<bool>());
        Assert.Equal(8, json["Future"]!["weights"]![1]!.GetValue<int>());
        Assert.Single(Directory.GetFiles(Path.Combine(directory, "ConfigBackups")));
        File.WriteAllText(path, """{"ChangedInGame":true}""");
        Assert.Throws<IOException>(() => StratumConfiguration.Save(Profile, saved));
        Assert.Contains("ChangedInGame", File.ReadAllText(path));
    }

    [Fact]
    public void DefaultsAreLazyAndInlineLegacySettingsSurviveSidecarCreation()
    {
        Assert.True(StratumConfiguration.Read(Profile, "stratum-performance.json").Settings["Pregen"]!["Enabled"]!.GetValue<bool>());
        Assert.Empty(Directory.GetFiles(directory));
        File.WriteAllText(Path.Combine(directory, "stratum.json"), """{"performance":{"pregen":{"enabled":false},"OldBudget":57}}""");
        var draft = StratumConfiguration.Read(Profile, "stratum-performance.json");
        Assert.False(draft.Settings["Pregen"]!["Enabled"]!.GetValue<bool>());
        Assert.Equal(57, draft.Settings["OldBudget"]!.GetValue<int>());
        draft.Settings["Pregen"]!["Enabled"] = true;
        StratumConfiguration.Save(Profile, draft);
        Assert.Null(JsonNode.Parse(File.ReadAllText(Path.Combine(directory, draft.FileName)))!["Performance"]);
        Assert.Throws<InvalidOperationException>(() => StratumConfiguration.Read(new InstanceProfile(), draft.FileName));
        Assert.Throws<InvalidOperationException>(() => StratumConfiguration.Read(Profile, "../serverconfig.json"));
    }

    [Fact]
    public void EngineChangesTransferOnlyRolesAndFailClosedOnMalformedRoles()
    {
        var common = Path.Combine(directory, "serverconfig.json");
        var roles = Path.Combine(directory, "serverroles.json");
        File.WriteAllText(common, """{"Port":42500,"Roles":[{"Code":"staff","Privileges":["chat"]},{"Code":"player"}],"DefaultRoleCode":"player"}""");
        File.WriteAllText(roles, """{"CustomMetadata":42}""");
        StratumConfiguration.TransferRoles(directory, ServerEngine.Stratum);
        var authoritative = JsonNode.Parse(File.ReadAllText(roles))!.AsObject();
        Assert.Equal(42, authoritative["CustomMetadata"]!.GetValue<int>());
        Assert.Null(authoritative["Port"]);
        authoritative["DefaultRoleCode"] = "staff";
        File.WriteAllText(roles, authoritative.ToJsonString());
        StratumConfiguration.TransferRoles(directory, ServerEngine.Vanilla);
        var updated = File.ReadAllText(common);
        var vanilla = JsonNode.Parse(updated)!;
        Assert.Equal(42500, vanilla["Port"]!.GetValue<int>());
        Assert.Equal("staff", vanilla["DefaultRoleCode"]!.GetValue<string>());
        Assert.Null(vanilla["CustomMetadata"]);
        File.WriteAllText(roles, """{"Roles":[],"DefaultRoleCode":"missing"}""");
        Assert.Throws<InvalidDataException>(() => StratumConfiguration.TransferRoles(directory, ServerEngine.Vanilla));
        Assert.Equal(updated, File.ReadAllText(common));
    }

    [Fact]
    public async Task CommonImportsRespectStratumRoleAuthorityAndAllowFlatWorldSettings()
    {
        var common = Path.Combine(directory, "serverconfig.json");
        File.WriteAllText(common, """{"DefaultRoleCode":"stale","WorldConfig":{"WorldName":"Keep"}}""");
        File.WriteAllText(Path.Combine(directory, "serverroles.json"), """{"Roles":[{"Code":"staff"}],"DefaultRoleCode":"staff"}""");
        var service = new InstanceServerConfigService();
        var profile = Profile;
        profile.ActiveSaveFile = Path.Combine(directory, "Saves", "world.vcdbs");
        Assert.Equal("staff", (await service.LoadServerSettingsAsync(profile)).DefaultRoleCode);
        var data = JsonNode.Parse(await service.LoadRawJsonAsync(profile))!.AsObject();
        data["DefaultRoleCode"] = "missing";
        await Assert.ThrowsAsync<InvalidDataException>(() => service.SaveRawJsonAsync(profile, data.ToJsonString()));
        var export = Path.Combine(directory, "world.json");
        File.WriteAllText(export, """{"worldHeight":384}""");
        await service.ImportRawJsonAsync(profile, export);
        var updated = JsonNode.Parse(File.ReadAllText(common))!;
        Assert.Equal("staff", updated["DefaultRoleCode"]!.GetValue<string>());
        Assert.Equal(384, updated["WorldConfig"]!["WorldConfiguration"]!["worldHeight"]!.GetValue<int>());
    }

    [Fact]
    public void BrokenFeatureFileCanBeCorrectedWithoutLosingItsOriginalBackup()
    {
        const string broken = "{bad";
        var path = Path.Combine(directory, "stratum.json");
        File.WriteAllText(path, broken);
        var draft = StratumConfiguration.Read(Profile, "stratum.json");
        Assert.NotNull(draft.Error);
        Assert.Equal(broken, draft.Original);
        var fixedFile = StratumConfiguration.Save(Profile, draft with { Settings = new JsonObject { ["ConfigVersion"] = 4 } });
        Assert.Null(fixedFile.Error);
        Assert.Equal(broken, File.ReadAllText(Assert.Single(Directory.GetFiles(Path.Combine(directory, "ConfigBackups")))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MetricsUseTheGamePidAndCloseAfterReading(bool matching)
    {
        int pid = Random.Shared.Next(200000, int.MaxValue);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var server = new NamedPipeServerStream($"stratum-metrics-{pid}", PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        async Task Publish()
        {
            await server.WaitForConnectionAsync(limit.Token);
            using var writer = new StreamWriter(server, leaveOpen: true) { AutoFlush = true };
            await writer.WriteLineAsync(JsonSerializer.Serialize(new { pid = matching ? pid : pid - 1, tick = new { tps = 29.8 } }));
        }
        var publish = Publish();
        await using var cursor = StratumService.ReadPipeAsync(pid, limit.Token).GetAsyncEnumerator();
        if (matching)
        {
            Assert.True(await cursor.MoveNextAsync());
            Assert.Equal(29.8, cursor.Current.GetProperty("tick").GetProperty("tps").GetDouble());
        }
        else await Assert.ThrowsAsync<InvalidDataException>(async () => await cursor.MoveNextAsync());
        await publish;
    }

    [Fact]
    public void AuditRecordsUseIndividualUtcTimestampsAndTheInstanceId()
    {
        const string data = "2026-12-04T10:00:00.1234567Z [Stratum] first\n2026-12-04T10:00:02.0000000Z [Stratum] second\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(data));
        var entries = LogFileParser.Read(stream, new("stratum-audit.log", "Test", "id"), 0, stream.Length, default);
        Assert.Equal(2, entries.Count);
        Assert.All(entries, e => { Assert.Equal("id", e.InstanceId); Assert.Equal(LogSeverity.Information, e.Level); });
        Assert.Equal("Stratum", entries[0].Category);
        Assert.Equal(2, entries[1].Timestamp!.Value.ToUniversalTime().Second);
    }

    public void Dispose() => Directory.Delete(directory, true);
}
