using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Gateway.Configuration;
using LauncherGo.QQBot.Configuration;
using LauncherGo.Services;
using LauncherGo.Ui.Views;
using Xunit;

namespace LauncherGo.Tests;

public sealed class LauncherStartupPreferencesTests
{
    [Fact]
    public void FirstRunWaitsForSelectionAndEarlierSavedWorkspacesSkipSetup()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-first-run-");
        try
        {
            var path = Path.Combine(root.FullName, "launcher-preferences.json");
            Assert.False(LauncherPreferencesService.ReadPreferences(path).IsOnboardingCompleted);
            Assert.False(File.Exists(path));
            File.WriteAllText(path, "{}");
            Assert.False(LauncherPreferencesService.ReadPreferences(path).IsOnboardingCompleted);

            var workspace = Path.Combine(root.FullName, "custom workspace");
            var saved = JsonSerializer.Serialize(new LauncherPreferences { WorkspaceRoot = workspace, StartHiddenOnLaunch = true });
            File.WriteAllText(path, saved);
            var existing = LauncherPreferencesService.ReadPreferences(path);
            Assert.True(existing.IsOnboardingCompleted);
            Assert.True(existing.StartHiddenOnLaunch);
            Assert.Equal(workspace, existing.WorkspaceRoot);
            Assert.Equal(Path.Combine(workspace, "compressed-saves"), existing.SaveCompression.CompressionPath);
            Assert.False(Directory.Exists(workspace));
            Assert.Equal(saved, File.ReadAllText(path));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void ResetWorkspaceResumesGuideUntilSelectionsAreSaved()
    {
        var root = Directory.CreateTempSubdirectory("launchergo-resume-");
        try
        {
            var path = Path.Combine(root.FullName, "launcher-preferences.json");
            var reset = new LauncherPreferences { WorkspaceRoot = root.FullName, ResumeSetupAfterReset = true };
            File.WriteAllText(path, JsonSerializer.Serialize(reset));
            var pending = LauncherPreferencesService.ReadPreferences(path);
            Assert.False(pending.IsOnboardingCompleted);
            Assert.True(pending.ResumeSetupAfterReset);
            Assert.Equal(root.FullName, pending.WorkspaceRoot);

            var selection = new WorkspaceSetupWindow.Selection(root.FullName, "en-US",
                ThemeMode.Dark, new AppearanceSettings());
            selection.WriteTo(pending);
            File.WriteAllText(path, JsonSerializer.Serialize(pending));
            var saved = LauncherPreferencesService.ReadPreferences(path);
            Assert.True(saved.IsOnboardingCompleted);
            Assert.False(saved.ResumeSetupAfterReset);
            Assert.Equal("en-US", saved.Language);
            Assert.Equal(selection.Theme, saved.ThemeMode);
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Upgrade2xPreservesOriginalAndImportsSettingsOnce(bool hasGateway)
    {
        var root = Directory.CreateTempSubdirectory("launchergo-v2-upgrade-");
        try
        {
            string path = Path.Combine(root.FullName, "launcher-preferences.json");
            var legacy = new JsonObject
            {
                ["WorkspaceRoot"] = root.FullName, ["AutoStartRobotOnLaunch"] = true,
                ["DefaultLaunchProfileId"] = "valley", ["AutoStartServerOnLaunch"] = false,
                ["Robot"] = JsonNode.Parse("""
                    {"BoundGroupIdsText":"30，40;30\ninvalid -2","SuperUsersText":"123",
                     "AccessToken":"old-credential","OneBotWsUrl":"ws://localhost:3020",
                     "ProfileBindings":[{"ProfileId":"valley","GroupId":"40"}],"DatabasePath":"qqbot/old.db"}
                    """)
            };
            if (hasGateway)
            {
                legacy["AutoStartGatewayOnLaunch"] = true;
                legacy["TcpGateway"] = JsonNode.Parse("""
                    {"ListenPort":42423,"Backends":[{"Id":"test","RoutingState":"Draining","ProfileId":"valley"}]}
                    """);
            }
            else
            {
                legacy["OpenServerQuery"] = new JsonObject { ["Port"] = 8080 };
                legacy["AutoStartOpenServerQueryOnLaunch"] = true;
            }
            File.WriteAllText(path, legacy.ToJsonString(), new System.Text.UTF8Encoding(true));
            var original = File.ReadAllBytes(path);
            void Upgrade() => ServerConfigFileIO.UpdateTextFile(path, json => LegacyPreferences.Upgrade(path, json));
            Upgrade();
            var upgraded = JsonNode.Parse(File.ReadAllText(path))!;
            Assert.Equal("valley", (string?)upgraded["DefaultLaunchProfileId"]);
            Assert.Equal(root.FullName, (string?)upgraded["WorkspaceRoot"]);
            Assert.False(LegacyPreferences.NeedsUpgrade(upgraded.ToJsonString()));
            Assert.Equal(original, File.ReadAllBytes(path + ".v2.bak"));
            var data = Path.Combine(root.FullName, "extensions", "data");
            var botPath = Path.Combine(data, "qqbot", "settings.json");
            var bot = JsonSerializer.Deserialize<RobotSettings>(File.ReadAllText(botPath))!;
            Assert.True(bot.AutoStart);
            Assert.Equal("old-credential", bot.AccessToken);
            Assert.Equal("ws://localhost:3020", bot.OneBotWsUrl);
            Assert.Equal(new long[] { 30, 40 }, bot.BoundGroupIds);
            Assert.Equal(123, Assert.Single(bot.SuperUsers));
            Assert.Equal("valley", Assert.Single(bot.ProfileBindings).ProfileId);
            Assert.Equal(Path.Combine(root.FullName, "qqbot", "old.db"), bot.DatabasePath);
            var gatewayPath = Path.Combine(data, "gateway", "settings.json");
            Assert.Equal(hasGateway, File.Exists(gatewayPath));
            if (hasGateway)
            {
                var gateway = JsonSerializer.Deserialize<TcpGatewaySettings>(File.ReadAllText(gatewayPath))!;
                Assert.True(gateway.AutoStart);
                Assert.Equal(42423, gateway.ListenPort);
                Assert.Equal(TcpGatewayBackendRoutingState.Draining, Assert.Single(gateway.Backends).RoutingState);
            }

            // Simulate an interrupted migration after extension files were written.
            File.WriteAllBytes(path, original);
            File.WriteAllText(botPath, """{"AccessToken":"user-edited"}""");
            Upgrade();
            Upgrade();
            Assert.Equal("""{"AccessToken":"user-edited"}""", File.ReadAllText(botPath));
            Assert.Equal(original, File.ReadAllBytes(path + ".v2.bak"));
            Assert.False(LegacyPreferences.NeedsUpgrade(File.ReadAllText(path)));
        }
        finally { root.Delete(true); }
    }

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

    [Fact]
    public void AppearanceSurvivesNormalizationAndPreferenceRoundTrip()
    {
        var old = JsonSerializer.Deserialize<LauncherPreferences>("{}")!;
        Assert.Equal(new AppearanceSettings(), old.Appearance);
        old.Appearance = new() { Preset = ThemePreset.Forest, AccentColor = " 1234ab ", BackgroundColor = "bad",
            BackgroundImage = " wallpaper.png ", BackgroundOpacity = 0, InterfaceScale = 170,
            FontSize = 22, HighContrast = true, ReduceMotion = true, StrongFocus = false };
        var normalize = typeof(LauncherPreferencesService).GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;
        var saved = (LauncherPreferences)normalize.Invoke(null, [old])!;
        var actual = JsonSerializer.Deserialize<LauncherPreferences>(JsonSerializer.Serialize(saved))!.Appearance;
        Assert.Equal(old.Appearance with { AccentColor = "#1234AB", BackgroundColor = "", BackgroundImage = "wallpaper.png",
            BackgroundOpacity = 50, InterfaceScale = 150 }, actual);
    }
}
