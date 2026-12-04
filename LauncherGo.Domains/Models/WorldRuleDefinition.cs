namespace LauncherGo.Domains.Models;

/// <summary>
///     世界规则定义
/// </summary>
public sealed record WorldRuleDefinition
{
    public required string Key { get; init; }

    public required string LabelZh { get; init; }

    public required string LabelEn { get; init; }

    public required WorldRuleType Type { get; init; }

    public IReadOnlyList<string> Choices { get; init; } = [];

    public IReadOnlyList<string> ChoiceNames { get; init; } = [];
    public IReadOnlyList<string> ChoiceLanguageKeys { get; init; } = [];
    public IReadOnlyList<string> ChoiceNamesZh { get; init; } = [];
    public string Category { get; init; } = "world";
    public string CategoryZh { get; init; } = "世界规则";
    public string CategoryEn { get; init; } = "World rules";
    public string? SourceModId { get; init; }
    public string? SourceModName { get; init; }
    public ModIconSource? SourceModIcon { get; init; }
    public bool OnlyDuringWorldCreate { get; init; }
    public decimal? Minimum { get; init; }
    public decimal? Maximum { get; init; }
    public decimal? Step { get; init; }
    public string? UnitFormatZh { get; init; }
    public string? UnitFormatEn { get; init; }
    public decimal DisplayUnit { get; init; } = 1;

    public string? DefaultValue { get; init; }

    public string? DescriptionZh { get; init; }

    public string? DescriptionEn { get; init; }
}
