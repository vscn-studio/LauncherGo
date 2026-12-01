using System.Text.Json.Nodes;

namespace LauncherGo.Domains.Models;

public sealed record WorldPlayStyle(string Code, string LabelZh, string LabelEn, string WorldType,
    decimal ListOrder, JsonObject? Defaults = null, string? DescriptionZh = null, string? DescriptionEn = null);

public sealed record WorldConfigurationOptions(IReadOnlyList<WorldRuleValue> Rules, IReadOnlyList<WorldPlayStyle> PlayStyles)
{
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
