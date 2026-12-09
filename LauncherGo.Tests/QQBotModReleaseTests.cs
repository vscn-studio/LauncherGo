using LauncherGo.QQBot.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class QQBotModReleaseTests
{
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
