using System.Text.Json.Serialization;

namespace LauncherGo.Domains.Models;

public sealed record ModVersionPeriod(long Id, DateTimeOffset StartedAtUtc, DateTimeOffset? UntilUtc);

public sealed record ModVersionItem(string ModId, string Name, string Version)
{
    [JsonIgnore]
    public string Key => ModId.Length == 0 ? "file:" + Name : "id:" + ModId;

    public static ModVersionItem From(ModEntry mod) =>
        new(mod.ModId, mod.ModId.Length == 0 ? Path.GetFileName(mod.FilePath) : mod.Name, mod.Version);
}

public sealed record ModVersionDifference(ModVersionItem Mod, string[] Before, string[] After)
{
    public string Change => Before.Length == 0 ? "added" : After.Length == 0 ? "removed" :
        Before.SequenceEqual(After, StringComparer.Ordinal) ? "unchanged" : "changed";

    public static IReadOnlyList<ModVersionDifference> Compare(IEnumerable<ModVersionItem> before, IEnumerable<ModVersionItem> after)
    {
        var left = before.ToLookup(m => m.Key, StringComparer.OrdinalIgnoreCase);
        var right = after.ToLookup(m => m.Key, StringComparer.OrdinalIgnoreCase);
        static string[] Versions(IEnumerable<ModVersionItem> items) => items.Select(m => m.Version).Order(StringComparer.Ordinal).ToArray();
        return left.Select(g => g.Key).Union(right.Select(g => g.Key), StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(key => new ModVersionDifference(right[key].FirstOrDefault() ?? left[key].First(), Versions(left[key]), Versions(right[key])))
            .ToArray();
    }
}
