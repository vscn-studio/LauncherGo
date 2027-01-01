using System.Globalization;
using LauncherGo.Domains.Models;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.MvlModpack;

internal sealed record ModpackManifest(string GameVersion, string ModpackId, string ModpackName,
    ModpackManifest.Mod[] Mods, string ModpackVersion = "")
{
    internal sealed record Mod(string ModId, string Version, string Name);

    public string? ModpackIcon { get; init; }
    public string? ModpackSummary { get; init; }
    public string? ModpackDescription { get; init; }
    public string[]? ModpackAuthors { get; init; }
    public string[]? ModpackTags { get; init; }
    public string? ModpackWebsite { get; init; }

    internal static bool IsValidModId(string id) =>
        id.Length > 0 && char.IsAsciiLetter(id[0]) && id.All(char.IsAsciiLetterOrDigit);

    public static ModpackManifest Create(InstanceProfile profile, ModpackSettings settings, string defaultId,
        IReadOnlyList<ModEntry> installed)
    {
        var gameVersion = profile.Version.Trim().TrimStart('v', 'V');
        if (string.IsNullOrWhiteSpace(gameVersion) || gameVersion.Equals("unknown", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(L("请先设置实例的游戏版本。", "Set the instance's game version first."));

        // MVL rejects a whole manifest if any ID is invalid or appears twice.
        var mods = new SortedDictionary<string, Mod>(StringComparer.Ordinal);
        foreach (var entry in installed)
        {
            if (entry.IsDisabled || entry.Side.Equals("Server", StringComparison.OrdinalIgnoreCase)) continue;
            var id = entry.ModId.Trim().ToLowerInvariant();
            var version = entry.Version.Trim();
            if (!IsValidModId(id) || version.Length == 0 || version.Equals("unknown", StringComparison.OrdinalIgnoreCase)) continue;

            var mod = new Mod(id, version, string.IsNullOrWhiteSpace(entry.Name) ? id : entry.Name.Trim());
            if (!mods.TryAdd(id, mod) && mods[id].Version != version)
                throw new InvalidDataException(L("请只启用一个版本的模组 · ", "Enable only one version of this mod · ") + id);
        }

        if (mods.Count == 0)
            throw new InvalidDataException(L("没有可发布的通用或客户端模组。", "No universal or client mods to publish."));
        var modpackId = settings.ModpackId ?? defaultId;
        var name = settings.ModpackName ?? (string.IsNullOrWhiteSpace(profile.Name) ? modpackId : profile.Name.Trim());
        return new(gameVersion, modpackId, name, [.. mods.Values])
        {
            ModpackIcon = settings.ModpackIcon,
            ModpackSummary = settings.ModpackSummary,
            ModpackDescription = settings.ModpackDescription,
            ModpackAuthors = settings.ModpackAuthors,
            ModpackTags = settings.ModpackTags,
            ModpackWebsite = settings.ModpackWebsite
        };
    }

    public static string NextVersion(DateTime now, string? previousVersion)
    {
        const string format = "yyyy.MMdd.HHmm";
        // MVL treats equal version strings as a repair, even if the mod list changed.
        if (DateTime.TryParseExact(previousVersion, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var previous)
            && now < previous.AddMinutes(1)) now = previous.AddMinutes(1);
        return now.ToString(format, CultureInfo.InvariantCulture);
    }
}
