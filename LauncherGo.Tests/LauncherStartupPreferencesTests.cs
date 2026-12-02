using System.Reflection;
using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class LauncherStartupPreferencesTests
{
    [Fact]
    public void ServerAutoStartProfiles_SurvivePreferenceNormalizationAndSerialization()
    {
        var preferences = new LauncherPreferences
        {
            AutoStartServerProfileIds = ["first", "second"]
        };
        var normalize = typeof(LauncherPreferencesService).GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;

        var normalized = (LauncherPreferences)normalize.Invoke(null, [preferences])!;
        var loaded = JsonSerializer.Deserialize<LauncherPreferences>(JsonSerializer.Serialize(normalized))!;

        Assert.Equal(new[] { "first", "second" }, loaded.AutoStartServerProfileIds);
    }

    [Fact]
    public void LegacyPreferences_DefaultToEmptyPeers()
    {
        var preferences = JsonSerializer.Deserialize<LauncherPreferences>("{}")!;

        Assert.Empty(preferences.EasyTier.PeerNodesText);
    }
}
