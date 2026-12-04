using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

public sealed partial class InstanceServerConfigService
{
    public async Task<WorldConfigurationOptions> LoadWorldOptionsAsync(InstanceProfile profile, CancellationToken cancellationToken = default)
    {
        var root = await LoadRootAsync(profile, cancellationToken).ConfigureAwait(false);
        var install = preferences == null ? WorkspacePathHelper.GetServerInstallPath(profile.Version) :
            LauncherWorkspacePathHelper.ServerInstallPath(preferences.Load(), profile.Version);
        if (profile.Engine == ServerEngine.Stratum && preferences != null)
            install = StratumInstallation.BuildPath(preferences.Load().ServerDirectory, profile.StratumBuild);
        return await Task.Run(() => ReadWorldOptions(profile, root, install, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    internal static WorldConfigurationOptions ReadWorldOptions(InstanceProfile profile, JsonObject root, string install, CancellationToken token)
    {
        var assets = WorldConfigAssets.Read(install, profile.DirectoryPath, root, token);
        var rules = new Dictionary<string, WorldRuleDefinition>(StringComparer.OrdinalIgnoreCase);
        var styles = new Dictionary<string, WorldPlayStyle>(StringComparer.OrdinalIgnoreCase);
        var catalog = WorldRuleCatalog.DefaultRules.ToDictionary(r => r.Key, StringComparer.OrdinalIgnoreCase);
        string En(string key, string fallback) => assets.English.GetValueOrDefault(key, fallback);
        string Zh(string key, string fallback) => assets.Chinese.GetValueOrDefault(key, fallback);
        (string Zh, string En) Category(string code, string? modName = null)
        {
            var fallback = code switch
            {
                "gamemode" => ("游戏模式", "Game mode"), "spawnndeath" => ("玩家生成和死亡", "Player spawning and death"),
                "survivalchallenges" => ("生存挑战", "Survival challenges"), "temporalstability" => ("时空稳态", "Temporal stability"),
                "worldgen" => ("世界生成", "World generation"), "multiplayer" => ("多人游戏", "Multiplayer"), _ => (code, modName ?? code)
            };
            string key = "worldconfig-category-" + code;
            var en = En(key, fallback.Item2);
            return (Zh(key, fallback.Item1 == code ? en : fallback.Item1), en);
        }
        bool NeedsFallback(string id) => !assets.Disabled.Contains(id) &&
            !assets.Definitions.Any(d => d.Mod.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (NeedsFallback("survival"))
        {
            string category = "gamemode";
            foreach (var rule in WorldRuleCatalog.DefaultRules)
            {
                category = rule.Key switch
                {
                    "playerlives" => "spawnndeath", "seasons" => "survivalchallenges", "temporalStability" => "temporalstability",
                    "worldClimate" => "worldgen", "allowLandClaiming" => "multiplayer", _ => category
                };
                var name = Category(category);
                rules[rule.Key] = rule with { Category = category, CategoryZh = name.Zh, CategoryEn = name.En,
                    DescriptionZh = Plain(Zh($"worldattribute-{rule.Key}-desc", "")), DescriptionEn = Plain(En($"worldattribute-{rule.Key}-desc", "")),
                    OnlyDuringWorldCreate = rule.Key is "startingClimate" or "graceTimer" or "worldClimate" or "landcover" or "oceanscale" or
                        "upheavelCommonness" or "geologicActivity" or "landformScale" or "worldWidth" or "worldLength" or "polarEquatorDistance" or
                        "storyStructuresDistScaling" or "globalTemperature" or "globalPrecipitation" or "globalForestation" };
            }
        }
        foreach (var (mod, modName, config, icon) in assets.Definitions)
        {
            token.ThrowIfCancellationRequested();
            foreach (var item in (config["worldConfigAttributes"] as JsonArray ?? []).OfType<JsonObject>())
            {
                if (item["code"]?.ToString() is not { Length: > 0 } key) continue;
                var category = item["category"]?.ToString() ?? mod;
                var names = Category(category, category.Equals(mod, StringComparison.OrdinalIgnoreCase) ? modName : null);
                var labelKey = "worldattribute-" + key;
                var original = catalog.GetValueOrDefault(key);
                var en = En(labelKey, original?.LabelEn ?? key);
                var desc = En(labelKey + "-desc", "");
                var values = Strings(item["values"]);
                var labels = Strings(item["names"]);
                var optionNames = values.Select((v, i) => labels.ElementAtOrDefault(i) ?? v).ToArray();
                var type = item["dataType"]?.ToString().ToLowerInvariant() switch
                {
                    "bool" => WorldRuleType.Boolean, "dropdown" or "stringrange" => WorldRuleType.Choice,
                    "intinput" or "intrange" => WorldRuleType.Number, "doubleinput" or "doublerange" => WorldRuleType.Decimal,
                    _ => WorldRuleType.Text
                };
                rules[key] = new WorldRuleDefinition
                {
                    Key = key, LabelEn = en, LabelZh = Zh(labelKey, original?.LabelZh ?? en), Type = type,
                    Category = category, CategoryEn = names.En, CategoryZh = names.Zh,
                    SourceModId = mod, SourceModName = modName, SourceModIcon = icon,
                    DescriptionZh = Plain(Zh(labelKey + "-desc", desc)), DescriptionEn = Plain(desc),
                    Choices = values, ChoiceLanguageKeys = optionNames, ChoiceNames = optionNames.Select(n => En($"worldconfig-{key}-{n}", n)).ToArray(),
                    ChoiceNamesZh = optionNames.Select(n => Zh($"worldconfig-{key}-{n}", En($"worldconfig-{key}-{n}", n))).ToArray(),
                    DefaultValue = ReadFlexibleString(item["default"]), OnlyDuringWorldCreate = ReadBool(item["onlyDuringWorldCreate"], false),
                    Minimum = Numeric(item["min"]), Maximum = Numeric(item["max"]), Step = Numeric(item["step"]),
                    UnitFormatEn = En(labelKey + "-unit", ""), UnitFormatZh = Zh(labelKey + "-unit", En(labelKey + "-unit", "")),
                    DisplayUnit = Numeric(item["displayUnit"]) ?? 1
                };
            }
            foreach (var item in (config["playStyles"] as JsonArray ?? []).OfType<JsonObject>())
            {
                if (item["code"]?.ToString() is not { Length: > 0 } code) continue;
                var key = item["langCode"]?.ToString() ?? code;
                var fallback = WorldConfigurationOptions.VanillaPlayStyles.FirstOrDefault(p => p.Code == code);
                var en = En("playstyle-" + key, fallback?.LabelEn ?? code);
                var description = En("playstyle-desc-" + key, "");
                styles.TryAdd(code, new(code, Zh("playstyle-" + key, fallback?.LabelZh ?? en), en, item["worldType"]?.ToString() ?? "standard",
                    Numeric(item["listOrder"]) ?? 0, item["worldConfig"] as JsonObject, Plain(Zh("playstyle-desc-" + key, description)), Plain(description)) { LanguageKey = key });
            }
        }
        foreach (var fallback in WorldConfigurationOptions.VanillaPlayStyles)
            if (NeedsFallback(fallback.Code == "creativebuilding" ? "creative" : "survival"))
                styles.TryAdd(fallback.Code, fallback);
        var world = GetOrCreateObject(root, "WorldConfig");
        var stored = GetOrCreateObject(world, "WorldConfiguration");
        foreach (var (key, node) in stored)
        {
            if (node is not JsonValue || rules.ContainsKey(key) || key.ToLowerInvariant() is "worldheight" or "worldtype" or "playstyle") continue;
            var labelKey = "worldattribute-" + key;
            var en = En(labelKey, key);
            var description = En(labelKey + "-desc", "Saved in this instance's WorldConfiguration. No installed server mod declares this option.");
            rules[key] = new WorldRuleDefinition
            {
                Key = key, LabelEn = en, LabelZh = Zh(labelKey, en), Category = "launcher:saved", CategoryEn = "Other saved rules", CategoryZh = "其他已保存规则",
                DescriptionEn = Plain(description), DescriptionZh = Plain(Zh(labelKey + "-desc", En(labelKey + "-desc", "保存在此实例的 WorldConfiguration 中，当前服务端模组未声明此配置项。"))),
                Type = node.GetValueKind() switch
                {
                    JsonValueKind.True or JsonValueKind.False => WorldRuleType.Boolean,
                    JsonValueKind.Number => node.AsValue().TryGetValue<long>(out _) ? WorldRuleType.Number : WorldRuleType.Decimal,
                    _ => WorldRuleType.Text
                }
            };
        }
        var active = ReadFlexibleString(stored["playstyle"]) ?? ReadFlexibleString(world["PlayStyle"]) ?? "surviveandbuild";
        var defaultsForStyle = styles.GetValueOrDefault(active)?.Defaults;
        var valuesForForm = rules.Values.Select(d => new WorldRuleValue { Definition = d, Value = ReadFlexibleString(stored[d.Key]) ??
            ReadRuleFallbackValue(d.Key, root, world) ?? ReadFlexibleString(defaultsForStyle?[d.Key]) ?? d.DefaultValue }).ToArray();
        foreach (var labels in assets.OtherLanguages.Values)
            foreach (var key in labels.Keys.Where(k => k.EndsWith("-desc") || k.StartsWith("playstyle-desc-")).ToArray())
                labels[key] = Plain(labels[key]);
        return new(valuesForForm, styles.Values.OrderBy(p => p.ListOrder).ToArray())
            { ReadErrors = assets.Errors, GameTranslations = assets.OtherLanguages };
    }

    private static string[] Strings(JsonNode? node) =>
        node is JsonArray array ? array.Select(n => ReadFlexibleString(n) ?? "").ToArray() : [];

    private static decimal? Numeric(JsonNode? node) =>
        decimal.TryParse(node?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static string Plain(string text) => WebUtility.HtmlDecode(GameMarkup().Replace(text,
        m => m.Value.StartsWith("<br", StringComparison.OrdinalIgnoreCase) ? "\n" : "")).Trim();

    [GeneratedRegex(@"<br\s*/?>|</?(?:font|strong|b|i)(?:\s+[^>]*)?>", RegexOptions.IgnoreCase)]
    private static partial Regex GameMarkup();
}
