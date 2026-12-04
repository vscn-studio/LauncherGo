using System.Text.Json.Nodes;

namespace LauncherGo.Domains.Models;

public sealed record WorldPlayStyle(string Code, string LabelZh, string LabelEn, string WorldType,
    decimal ListOrder, JsonObject? Defaults = null, string? DescriptionZh = null, string? DescriptionEn = null)
{
    public string LanguageKey { get; init; } = Code;
}

public sealed record ModIconSource(string PackagePath, string AssetPath)
{
    public static string? RelativeAssetPath(string? declared)
    {
        var path = string.IsNullOrWhiteSpace(declared) ? "modicon.png" : declared.Replace('\\', '/');
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var relative = string.Join('/', parts.Where(part => part != "."));
        return path.StartsWith('/') || Path.IsPathRooted(relative) || parts.Contains("..") || relative.Length == 0 ? null : relative;
    }
}

public sealed record WorldRuleCategory(IReadOnlyList<WorldRuleValue> Rules, bool IsModCategory, string[] SearchNames)
{
    public ModIconSource? Icon { get; init; }
}

public sealed record WorldConfigurationOptions(IReadOnlyList<WorldRuleValue> Rules, IReadOnlyList<WorldPlayStyle> PlayStyles)
{
    public IReadOnlyDictionary<string, Dictionary<string, string>> GameTranslations { get; init; } =
        new Dictionary<string, Dictionary<string, string>>();

    public string? TranslatedAsset(string cultureName, string key)
    {
        if (!GameTranslations.TryGetValue(cultureName, out var labels))
            GameTranslations.TryGetValue(cultureName.Split('-')[0], out labels);
        return labels?.GetValueOrDefault(key);
    }

    public IEnumerable<WorldRuleCategory> GetRuleCategories()
    {
        var categories = new List<WorldRuleCategory>();
        foreach (var group in Rules.GroupBy(r => r.Definition.Category, StringComparer.OrdinalIgnoreCase))
        {
            var first = group.First().Definition;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { first.Category, first.CategoryZh, first.CategoryEn, "worldconfig-category-" + first.Category };
            bool fromMods = group.All(r => r.Definition.SourceModId is not (null or "game" or "creative" or "survival"));
            ModIconSource? icon = null;
            // A mod represents the entire category only when it owns every rule in it.
            if (fromMods && group.All(r => string.Equals(r.Definition.SourceModId, first.SourceModId, StringComparison.OrdinalIgnoreCase)))
            {
                names.Add(first.SourceModId!);
                if (!string.IsNullOrWhiteSpace(first.SourceModName)) names.Add(first.SourceModName);
                icon = first.SourceModIcon;
            }
            categories.Add(new(group.ToArray(), fromMods, names.ToArray()) { Icon = icon });
        }
        return categories.OrderByDescending(c => c.IsModCategory);
    }

    public IReadOnlyList<string> ReadErrors { get; init; } = [];
    public static IReadOnlyList<WorldPlayStyle> VanillaPlayStyles { get; } =
    [
        new("surviveandbuild", "标准", "Standard", "standard", 5),
        new("exploration", "探索", "Exploration", "standard", 10),
        new("wildernesssurvival", "荒野求生", "Wilderness survival", "standard", 15),
        new("homosapiens", "智人", "Homo sapiens", "standard", 20),
        new("creativebuilding", "超平坦创造模式", "Superflat creative", "superflat", 30)
    ];
}
