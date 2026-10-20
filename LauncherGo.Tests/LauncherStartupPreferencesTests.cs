using System.Reflection;
using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class LauncherStartupPreferencesTests
{
    [Fact]
    public void OpenApiAutoStart_SurvivesPreferenceNormalizationAndSerialization()
    {
        var preferences = new LauncherPreferences
        {
            AutoStartOpenApiOnLaunch = true,
            AutoStartServerProfileIds = ["first", "second"]
        };
        var normalize = typeof(LauncherPreferencesService).GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;

        var normalized = (LauncherPreferences)normalize.Invoke(null, [preferences])!;
        var loaded = JsonSerializer.Deserialize<LauncherPreferences>(JsonSerializer.Serialize(normalized))!;

        Assert.True(loaded.AutoStartOpenApiOnLaunch);
        Assert.Equal(new[] { "first", "second" }, loaded.AutoStartServerProfileIds);
    }

    [Fact]
    public void LegacyPreferences_DefaultToManualOpenApiStartupAndEmptyPeers()
    {
        var preferences = JsonSerializer.Deserialize<LauncherPreferences>("{}")!;

        Assert.False(preferences.AutoStartOpenApiOnLaunch);
        Assert.Empty(preferences.EasyTier.PeerNodesText);
    }
}
