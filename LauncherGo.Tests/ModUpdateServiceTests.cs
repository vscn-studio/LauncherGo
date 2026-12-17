using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ModUpdateServiceTests
{
    [Theory]
    [InlineData("1.0.0", "1.1.0", true)]
    [InlineData("v1.2.0", "1.2.0", false)]
    [InlineData("1.2.0-beta.2", "1.2.0-beta.10", true)]
    [InlineData("1.2.0", "1.2.0-beta.1", false)]
    [InlineData("unknown", "unknown", false)]
    public void CompareVersionsDetectsSemanticUpdates(string current, string latest, bool expectedUpdate)
    {
        var comparison = ModUpdateService.CompareVersions(current, latest);

        Assert.Equal(expectedUpdate, comparison < 0);
    }

    [Fact]
    public void SelectLatestReleaseUsesVersionBeforeCreatedTime()
    {
        using var document = JsonDocument.Parse("""
            [
              { "modversion": "1.19.8", "created": "2026-10-04T12:00:00Z" },
              { "modversion": "2.0.0", "created": "2026-10-01T12:00:00Z" },
              { "modversion": "1.20.0", "created": "2026-10-03T12:00:00Z" }
            ]
            """);

        var selected = ModUpdateService.SelectLatestRelease(document.RootElement.EnumerateArray());

        Assert.Equal("2.0.0", selected.GetProperty("modversion").GetString());
    }

    [Fact]
    public void SelectLatestReleaseUsesNewestCreatedTimeForDuplicateVersions()
    {
        using var document = JsonDocument.Parse("""
            [
              { "modversion": "2.0.0", "created": "2026-10-01T12:00:00Z" },
              { "modversion": "2.0.0", "created": "2026-10-04T12:00:00Z" }
            ]
            """);

        var selected = ModUpdateService.SelectLatestRelease(document.RootElement.EnumerateArray());

        Assert.Equal("2026-10-04T12:00:00Z", selected.GetProperty("created").GetString());
    }

    [Fact]
    public void ResponseKeepsEachReleasesChangelogAndCompatibleGameVersions()
    {
        using var document = JsonDocument.Parse("""
            {
              "statuscode": "200",
              "mod": {
                "urlalias": "example",
                "releases": [
                  { "modversion": "1.0.0", "filename": "old.zip", "mainfile": "https://example.test/old.zip",
                    "created": "2026-10-05T12:00:00Z", "changelog": "<p>Old release</p>", "tags": ["1.21.6"] },
                  { "modversion": "2.0.0", "filename": "new.zip", "mainfile": "https://example.test/new.zip",
                    "created": "2026-10-04T12:00:00Z", "changelog": "<p>New &amp; improved</p><p>Second paragraph</p>",
                    "tags": ["1.22.7", " 1.22.8 ", "1.22.7", "", null, 42] },
                  { "modversion": "0.9.0" }
                ]
              }
            }
            """);
        var mod = new ModEntry { Name = "Example", ModId = "example", Version = "1.0.0", Side = "Server", FilePath = "old.zip", Status = "Valid" };

        var result = ModUpdateService.ParseResponse(mod, document.RootElement);
        var summary = ModUpdateService.ParseResponse(mod, document.RootElement, latestOnly: true);
        Assert.Equal(result.LatestVersion, summary.LatestVersion);
        Assert.Empty(Assert.Single(summary.Releases).Changelog);

        Assert.True(result.IsUpdateAvailable);
        Assert.Equal("2.0.0", result.LatestVersion);
        Assert.Equal(["2.0.0", "1.0.0", "0.9.0"], result.Releases.Select(release => release.Version));
        Assert.Equal("New & improved\n\nSecond paragraph", result.Releases[0].Changelog);
        Assert.Equal(result.Changelog, result.Releases[0].Changelog);
        Assert.Equal(["1.22.7", "1.22.8"], result.Releases[0].GameVersions);
        Assert.Equal("2026-10-04 20:00:00", result.Releases[0].Created);
        Assert.Equal("https://example.test/new.zip", result.Releases[0].DownloadUrl);
        Assert.False(result.Releases[0].IsInstalledVersion);
        Assert.True(result.Releases[1].IsInstalledVersion);
        Assert.Equal("Old release", result.Releases[1].Changelog);
        Assert.Equal(["1.21.6"], result.Releases[1].GameVersions);
        Assert.Empty(result.Releases[2].Changelog);
        Assert.Empty(result.Releases[2].GameVersions);

        var restored = JsonSerializer.Deserialize<ModUpdateCheckResult>(JsonSerializer.Serialize(result))!;
        Assert.Equal(result.Releases[0].Changelog, restored.Releases[0].Changelog);
        Assert.Equal(result.Releases[0].GameVersions, restored.Releases[0].GameVersions);
    }

    [Fact]
    public void CachedReleasesWithoutDetailsStillLoad()
    {
        var release = JsonSerializer.Deserialize<ModRelease>("""
            { "FileName": "old.zip", "Version": "1.0.0", "DownloadUrl": "https://example.test/old.zip",
              "Created": "2026-10-04 20:00:00", "IsInstalledVersion": true }
            """)!;
        Assert.Equal("1.0.0", release.Version);
        Assert.True(release.IsInstalledVersion);
        Assert.Empty(release.Changelog);
        Assert.Empty(release.GameVersions);
    }

    [Fact]
    public void ResolvesMalformedRelativeModDbDownloadPath()
    {
        using var document = JsonDocument.Parse("""
            {
              "statuscode": "200",
              "mod": {
                "releases": [
                  { "modversion": "1.0.0", "filename": "example mod.zip", "fileid": 12345, "mainfile": "/download//example%20mod.zip" }
                ]
              }
            }
            """);
        var mod = new ModEntry { Name = "Example", ModId = "example", Version = "1.0.0", Side = "Server", FilePath = "example.zip", Status = "Valid" };

        var result = ModUpdateService.ParseResponse(mod, document.RootElement);

        Assert.Equal("https://mods.vintagestory.at/download/12345/example%20mod.zip", result.DownloadUrl);
    }
}
