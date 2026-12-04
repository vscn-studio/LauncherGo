using System.IO.Compression;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Models;
using LauncherGo.Services;
using Xunit;

namespace LauncherGo.Tests;

public sealed class InstanceServerConfigTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("launchergo-config-test-").FullName;
    private readonly InstanceServerConfigService _service = new();

    private InstanceProfile Profile => new()
    {
        DirectoryPath = _directory,
        SaveDirectory = Path.Combine(_directory, "Saves"),
        ActiveSaveFile = Path.Combine(_directory, "Saves", "default.vcdbs")
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GameExportImportsWorldSettingsAndPreservesProfileAndModRules(bool wrapped)
    {
        await WriteConfigAsync("""
            {"ServerName":"Keep server","Port":42421,"WorldConfig":{
                "PlayStyle":"surviveandbuild","WorldType":"standard",
                "WorldConfiguration":{"keepModRule":"keep","deathPunishment":"drop"}}}
            """);
        var imported = JsonNode.Parse("""
            {"playstyle":"homosapiens","gameMode":"survival","worldHeight":384,
             "worldWidth":"1024000","worldLength":"512000","deathPunishment":"keep",
             "exwWeatherEvents":true,"exwEventGraceDays":"7","scribeDeliveryRadius":200}
            """)!;
        var importPath = Path.Combine(_directory, "export.json");
        await File.WriteAllTextAsync(importPath,
            (wrapped ? new JsonObject { ["WorldConfiguration"] = imported } : imported).ToJsonString());

        await _service.ImportRawJsonAsync(Profile, importPath);

        var root = JsonNode.Parse(await _service.LoadRawJsonAsync(Profile))!;
        var world = root["WorldConfig"]!;
        var rules = world["WorldConfiguration"]!;
        Assert.Equal("Keep server", root["ServerName"]!.GetValue<string>());
        Assert.Equal(42421, root["Port"]!.GetValue<int>());
        Assert.Equal("homosapiens", world["PlayStyle"]!.GetValue<string>());
        Assert.Equal(384, world["MapSizeY"]!.GetValue<int>());
        Assert.Equal(1024000, root["MapSizeX"]!.GetValue<int>());
        Assert.Equal(512000, root["MapSizeZ"]!.GetValue<int>());
        Assert.Equal(Profile.ActiveSaveFile, world["SaveFileLocation"]!.GetValue<string>());
        Assert.Equal("keep", rules["keepModRule"]!.GetValue<string>());
        Assert.Equal("keep", rules["deathPunishment"]!.GetValue<string>());
        Assert.Equal("survival", rules["gameMode"]!.GetValue<string>());
        Assert.True(rules["exwWeatherEvents"]!.GetValue<bool>());
        Assert.Equal("7", rules["exwEventGraceDays"]!.GetValue<string>());
        Assert.Equal(200, rules["scribeDeliveryRadius"]!.GetValue<int>());
        Assert.Equal("homosapiens", (await _service.LoadWorldSettingsAsync(Profile)).PlayStyle);
    }

    [Fact]
    public async Task PreviouslyImportedPlayStyleLoadsAndRawConfigCanBeSaved()
    {
        await WriteConfigAsync("""
            {"WorldConfig":{"PlayStyle":"surviveandbuild","WorldType":"standard",
                "WorldConfiguration":{"playstyle":"homosapiens","worldtype":"custom"}}}
            """);

        var world = await _service.LoadWorldSettingsAsync(Profile);
        var root = JsonNode.Parse(await _service.LoadRawJsonAsync(Profile))!;
        Assert.Equal("homosapiens", world.PlayStyle);
        Assert.Equal("custom", world.WorldType);
        await _service.SaveRawJsonAsync(Profile, root.ToJsonString());

        root = JsonNode.Parse(await _service.LoadRawJsonAsync(Profile))!;
        Assert.Equal("homosapiens", root["WorldConfig"]!["WorldConfiguration"]!["playstyle"]!.GetValue<string>());
        Assert.Equal("custom", root["WorldConfig"]!["WorldConfiguration"]!["worldtype"]!.GetValue<string>());
        var reloaded = await _service.LoadWorldSettingsAsync(Profile);
        Assert.Equal("homosapiens", reloaded.PlayStyle);
        Assert.Equal("custom", reloaded.WorldType);
    }

    private Task WriteConfigAsync(string json) =>
        File.WriteAllTextAsync(Path.Combine(_directory, "serverconfig.json"), json);

    [Fact]
    public async Task PortOnlyReadsThePortAndNeverCreatesMissingProfiles()
    {
        await WriteConfigAsync("""{"Port":"42421","ServerName":{}}""");
        Assert.Equal(42421, await _service.LoadPortAsync(Profile));
        await _service.SaveRawJsonAsync(Profile, """{"Port":4040,"ModPaths":["custom"]}""");
        Assert.Equal(4040, await _service.LoadPortAsync(Profile));
        Assert.Null(JsonNode.Parse(await _service.LoadRawJsonAsync(Profile))!["WorldConfig"]);
        await WriteConfigAsync("{}");
        Assert.Equal(42420, await _service.LoadPortAsync(Profile));
        var missing = new InstanceProfile { DirectoryPath = Path.Combine(_directory, "missing") };
        await Assert.ThrowsAsync<FileNotFoundException>(() => _service.LoadPortAsync(missing));
        Assert.False(Directory.Exists(missing.DirectoryPath));
    }

    [Fact]
    public async Task WorldOptionsUseEnabledModAssetsTranslationsAndStoredValues()
    {
        var mods = Directory.CreateDirectory(Path.Combine(_directory, "ExtraMods")).FullName;
        var root = JsonNode.Parse("""
            {"WorldConfig":{"DisabledMods":["off@1"],"WorldConfiguration":{
                "playstyle":"storm","tide":0.75,"extra":false,"nested":{"a":1}}}}
            """)!.AsObject();
        root["ModPaths"] = new JsonArray(mods);
        await WriteConfigAsync(root.ToJsonString());
        static void PackageFile(ZipArchive zip, string name, string content)
        {
            using var writer = new StreamWriter(zip.CreateEntry("pack/" + name).Open());
            writer.Write(content);
        }
        using (var zip = ZipFile.Open(Path.Combine(mods, "tides.zip"), ZipArchiveMode.Create))
        {
            PackageFile(zip, "modinfo.json", """{"modid":"tides","name":"Realistic Tides","version":"1","IconPath":"art/icon.png"}""");
            PackageFile(zip, "art/icon.png", "test icon");
            PackageFile(zip, "assets/tides/lang/en.json", """
                {"game:worldattribute-tide":"Tide","worldattribute-tide-desc":"Height<br>in blocks",
                 "worldconfig-category-sea":"Sea","worldconfig-mode-rough":"Rough"}
                """);
            PackageFile(zip, "assets/tides/lang/broken-zh-cn.json", "{");
            PackageFile(zip, "assets/tides/lang/de.json", """
                {"worldattribute-tide":"Gezeiten","worldattribute-tide-desc":"Höhe<br>in Blöcken","worldconfig-mode-rough":"Rau"}
                """);
            PackageFile(zip, "worldconfig.json", """
                { // same comments and trailing commas accepted by the game
                  "worldConfigAttributes":[
                    {"code":"tide","category":"sea","dataType":"DoubleRange","min":0,"max":2,"step":0.25,"default":"0.5","onlyDuringWorldCreate":true},
                    {"code":"mode","category":"sea","dataType":"DropDown","values":["high"],"names":["rough"],"default":"high"},
                    {"code":"storms","category":"sea","dataType":"Bool","default":false},
                    {"code":"tideDamage","category":"spawnndeath","dataType":"Bool","default":false},
                  ],
                  "playStyles":[{"code":"storm","langCode":"sea","listOrder":1.5,"worldType":"ocean","worldConfig":{"tide":1.25,"storms":true}}]}
                """);
        }
        foreach (var (id, side) in new[] { ("off", "Server"), ("client", "Client"), ("on", "Universal") })
        {
            var folder = Directory.CreateDirectory(Path.Combine(Profile.DirectoryPath, "Mods", id)).FullName;
            await File.WriteAllTextAsync(Path.Combine(folder, "modinfo.json"), $$"""{"modid":"{{id}}","side":"{{side}}","version":"1"}""");
            await File.WriteAllBytesAsync(Path.Combine(folder, "modicon.png"), []);
            await File.WriteAllTextAsync(Path.Combine(folder, "worldconfig.json"), $$"""{"worldConfigAttributes":[{"code":"{{id}}","dataType":"IntInput","default":4}]}""");
            var lang = Directory.CreateDirectory(Path.Combine(folder, "assets", id, "lang")).FullName;
            await File.WriteAllTextAsync(Path.Combine(lang, "zh-cn.json"), """{"game:worldattribute-tide":"潮高","playstyle-sea":"暴风","worldconfig-category-sea":"海洋"}""");
        }
        var older = Directory.CreateDirectory(Path.Combine(Profile.DirectoryPath, "Mods", "tides-old")).FullName;
        await File.WriteAllTextAsync(Path.Combine(older, "modinfo.json"), """{"modid":"tides","version":"0.9"}""");
        await File.WriteAllTextAsync(Path.Combine(older, "worldconfig.json"), """{"worldConfigAttributes":[{"code":"oldTide","category":"legacy","dataType":"Bool"}]}""");

        var options = await _service.LoadWorldOptionsAsync(Profile);
        Assert.Equal("Gezeiten", options.TranslatedAsset("de-DE", "worldattribute-tide"));
        Assert.Equal("Höhe\nin Blöcken", options.TranslatedAsset("de-DE", "worldattribute-tide-desc"));
        Assert.Equal("Rau", options.TranslatedAsset("de-DE", "worldconfig-mode-rough"));
        Assert.Contains("broken-zh-cn.json", Assert.Single(options.ReadErrors));
        var rules = options.Rules.ToDictionary(r => r.Definition.Key);
        var tide = rules["tide"].Definition;
        Assert.Equal("潮高", tide.LabelZh);
        Assert.Equal("海洋", tide.CategoryZh);
        Assert.Equal(("tides", "Realistic Tides"), (tide.SourceModId, tide.SourceModName));
        var categories = options.GetRuleCategories().ToList();
        var sea = Assert.Single(categories, c => c.Rules.Any(r => r.Definition.Key == "tide"));
        Assert.True(sea.IsModCategory);
        Assert.Equal(new ModIconSource(Path.Combine(mods, "tides.zip"), "pack/art/icon.png"), sea.Icon);
        Assert.Null(Assert.Single(categories, c => c.Rules.Any(r => r.Definition.Key == "oldTide")).Icon);
        Assert.Equal(new ModIconSource(Path.Combine(Profile.DirectoryPath, "Mods", "on"), "modicon.png"),
            Assert.Single(categories, c => c.Rules.Any(r => r.Definition.Key == "on")).Icon);
        foreach (var alias in new[] { "worldconfig-category-sea", "sea", "海洋", "Sea", "tides", "Realistic Tides" })
            Assert.Contains(alias, sea.SearchNames, StringComparer.OrdinalIgnoreCase);
        var shared = Assert.Single(categories, c => c.Rules.Any(r => r.Definition.Key == "tideDamage"));
        Assert.False(shared.IsModCategory);
        Assert.Null(shared.Icon);
        Assert.True(categories.IndexOf(sea) < categories.IndexOf(shared));
        Assert.DoesNotContain("Realistic Tides", shared.SearchNames);
        Assert.Equal("tides", rules["tideDamage"].Definition.SourceModId);
        Assert.Equal("Height\nin blocks", tide.DescriptionZh);
        Assert.Equal((0m, 2m, 0.25m), (tide.Minimum, tide.Maximum, tide.Step));
        Assert.True(tide.OnlyDuringWorldCreate);
        Assert.Equal(WorldRuleType.Decimal, tide.Type);
        Assert.Equal("0.75", rules["tide"].Value);
        Assert.Equal("true", rules["storms"].Value);
        Assert.Equal("Rough", Assert.Single(rules["mode"].Definition.ChoiceNamesZh));
        Assert.Equal(WorldRuleType.Number, rules["on"].Definition.Type);
        Assert.DoesNotContain("off", rules.Keys);
        Assert.DoesNotContain("client", rules.Keys);
        Assert.DoesNotContain("nested", rules.Keys);
        Assert.Equal("其他已保存规则", rules["extra"].Definition.CategoryZh);
        Assert.Equal(WorldRuleType.Boolean, rules["extra"].Definition.Type);
        var preset = Assert.Single(options.PlayStyles, p => p.Code == "storm");
        Assert.Equal(("暴风", "ocean", 1.5m), (preset.LabelZh, preset.WorldType, preset.ListOrder));
    }

    [Fact]
    public async Task PresetAndManualValuesRoundTripWithoutLosingTypesOrPaths()
    {
        await WriteConfigAsync("""
            {"ModPaths":["custom"],"WorldConfig":{"SaveFileLocation":"Saves/new.vcdbs",
             "WorldConfiguration":{"message":"old","tide":1.5,"custom":{"leave":true}}}}
            """);
        var server = await _service.LoadServerSettingsAsync(Profile);
        var world = await _service.LoadWorldSettingsAsync(Profile);
        var rules = (await _service.LoadWorldOptionsAsync(Profile)).Rules.ToDictionary(r => r.Definition.Key);
        world.PlayStyle = "rough";
        world.AppliedPreset = new("rough", "海浪", "Rough seas", "standard", 0,
            JsonNode.Parse("""{"message":"preset","tide":2,"extra":false,"levels":[2,3]}""")!.AsObject());
        rules["message"].Value = "";
        rules["tide"].Value = "2.75";
        await _service.SaveSettingsAsync(Profile, server, world, [rules["message"], rules["tide"]]);
        var root = JsonNode.Parse(await _service.LoadRawJsonAsync(Profile))!;
        var saved = root["WorldConfig"]!["WorldConfiguration"]!;
        Assert.Equal("", saved["message"]!.GetValue<string>());
        Assert.Equal(2.75m, saved["tide"]!.GetValue<decimal>());
        Assert.False(saved["extra"]!.GetValue<bool>());
        Assert.Equal(3, saved["levels"]![1]!.GetValue<int>());
        Assert.True(saved["custom"]!["leave"]!.GetValue<bool>());
        Assert.Equal(Path.Combine(_directory, "Saves", "new.vcdbs"), root["WorldConfig"]!["SaveFileLocation"]!.GetValue<string>());
        await _service.SaveRawJsonAsync(Profile, root.ToJsonString());
        SingleServerProcessController.RepairLaunchModPaths(Profile);
        SingleServerProcessController.RepairLaunchModPaths(Profile);
        root = JsonNode.Parse(await _service.LoadRawJsonAsync(Profile))!;
        var paths = root["ModPaths"]!.AsArray().Select(p => p!.GetValue<string>()).ToArray();
        Assert.Equal(new[] { "Mods", "custom", Path.Combine(_directory, "Mods") }, paths);
    }

    [Fact]
    public async Task ExistingSaveProtectsCreationOnlyRulesAndRejectsFractionalIntegers()
    {
        Directory.CreateDirectory(Profile.SaveDirectory);
        await File.WriteAllTextAsync(Profile.ActiveSaveFile, "existing");
        await WriteConfigAsync("""
            {"WorldConfig":{"Seed":"keep","PlayStyle":"old","SaveFileLocation":"Saves/default.vcdbs",
             "WorldConfiguration":{"worldWidth":"128","lives":2}}}
            """);
        var world = await _service.LoadWorldSettingsAsync(Profile);
        world.Seed = "changed";
        world.PlayStyle = "new";
        world.AppliedPreset = new("new", "新", "New", "standard", 0, JsonNode.Parse("""{"extra":true}""")!.AsObject());
        var server = await _service.LoadServerSettingsAsync(Profile);
        var rules = (await _service.LoadWorldOptionsAsync(Profile)).Rules.ToDictionary(r => r.Definition.Key);
        rules["worldWidth"].Value = "256";
        rules["lives"].Value = "3";
        await _service.SaveSettingsAsync(Profile, server, world, [rules["worldWidth"], rules["lives"]]);
        var before = await _service.LoadRawJsonAsync(Profile);
        var saved = JsonNode.Parse(before)!["WorldConfig"]!;
        Assert.Equal("keep", saved["Seed"]!.GetValue<string>());
        Assert.Equal("old", saved["PlayStyle"]!.GetValue<string>());
        Assert.Equal("128", saved["WorldConfiguration"]!["worldWidth"]!.GetValue<string>());
        Assert.Null(saved["WorldConfiguration"]!["extra"]);
        Assert.Equal(3, saved["WorldConfiguration"]!["lives"]!.GetValue<int>());
        rules["lives"].Value = "3.5";
        await Assert.ThrowsAsync<InvalidDataException>(() => _service.SaveSettingsAsync(Profile, server, world, [rules["lives"]]));
        Assert.Equal(before, await _service.LoadRawJsonAsync(Profile));
    }

    public void Dispose()
    {
        var path = Path.GetFullPath(_directory);
        var tempRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()))
                       + Path.DirectorySeparatorChar;
        if (path.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase) &&
            Path.GetFileName(path).StartsWith("launchergo-config-test-", StringComparison.Ordinal))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
