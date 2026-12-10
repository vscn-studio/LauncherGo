using LauncherGo.QQBot.Services;
using System.Text.Json.Nodes;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotModReleaseTests
{
    [Theory]
    [InlineData("mods-all.zip", 4096, 201, true)]
    [InlineData("mods-all.zip", 4096, 199, false)]
    [InlineData("mods-all.zip", 1024, 201, false)]
    [InlineData("other.zip", 4096, 201, false)]
    public void UploadVerificationRequiresARecentMatchingGroupFile(string name, long size, long time, bool expected)
    {
        var listing = new JsonObject { ["files"] = new JsonArray(new JsonObject
        {
            ["file_name"] = name, ["file_size"] = size, ["upload_time"] = time
        }) };
        Assert.Equal(expected, Vs2QQProcessService.Vs2QQOneBotClient.ContainsUploadedFile(listing, "mods-all.zip", 4096, 200));
    }

    [Theory]
    [InlineData("survivalcomplements@1.0.0", "survivalcomplements", "1.0.0")]
    [InlineData("  example-mod@v2.4.1-rc.2  ", "example-mod", "v2.4.1-rc.2")]
    public void ParsesModIdAndVersion(string message, string expectedModId, string expectedVersion)
    {
        Assert.True(Vs2QQProcessService.TryParseModReleaseRequest(message, out var modId, out var version));
        Assert.Equal(expectedModId, modId);
        Assert.Equal(expectedVersion, version);
    }

    [Theory]
    [InlineData("survivalcomplements@latest")]
    [InlineData("survival complements@1.0.0")]
    [InlineData("@1.0.0")]
    [InlineData("survivalcomplements@1.0.0 extra")]
    public void RejectsInvalidModReleaseRequests(string message)
    {
        Assert.False(Vs2QQProcessService.TryParseModReleaseRequest(message, out _, out _));
    }

    [Fact]
    public void ServerStartupAndReadyTransitionsArePublishedOnlyOnce()
    {
        Assert.Equal((true, false), Vs2QQProcessService.GetServerLifecycleTransitions((false, false), (true, false)));
        Assert.Equal((false, true), Vs2QQProcessService.GetServerLifecycleTransitions((true, false), (true, true)));
        Assert.Equal((false, false), Vs2QQProcessService.GetServerLifecycleTransitions((true, true), (true, true)));
        Assert.Equal((false, false), Vs2QQProcessService.GetServerLifecycleTransitions((true, true), (false, false)));
        Assert.Equal((true, true), Vs2QQProcessService.GetServerLifecycleTransitions((false, false), (true, true)));
    }
}
