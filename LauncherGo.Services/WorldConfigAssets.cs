using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LauncherGo.Domains.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LauncherGo.Services;

internal sealed partial class WorldConfigAssets
{
    private static readonly JsonNodeOptions IgnoreCase = new() { PropertyNameCaseInsensitive = true };
    public List<(string Mod, string Name, JsonObject Config, ModIconSource? Icon)> Definitions { get; } = [];
    public Dictionary<string, string> English { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Chinese { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Dictionary<string, string>> OtherLanguages { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Errors { get; } = [];
    public HashSet<string> Disabled { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static WorldConfigAssets Read(string install, string profile, JsonObject root, CancellationToken token)
    {
        var assets = new WorldConfigAssets();
        var disabled = (root["WorldConfig"]?["DisabledMods"] as JsonArray ?? [])
            .Select(x => x?.ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool IsDisabled(string id, string? version)
        {
            if (!disabled.Contains(id) && !disabled.Contains($"{id}@{version}")) return false;
            assets.Disabled.Add(id);
            return true;
        }
        assets.TryRead(install, () =>
        {
            foreach (var langFile in DirectoryLanguages(install))
            {
                token.ThrowIfCancellationRequested();
                assets.TryRead(langFile, () => { using var file = File.OpenRead(Path.Combine(install, langFile)); assets.AddLanguage(langFile, file); });
            }
        });

        var roots = new List<string>
            { Path.Combine(install, "Mods"), Path.Combine(profile, "Mods") };
        foreach (var node in root["ModPaths"] as JsonArray ?? [])
            if (node?.ToString() is { Length: > 0 } path)
                assets.TryRead(path, () => roots.Add(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, install))));
        foreach (var folder in roots.Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal).Where(Directory.Exists))
        {
            string[] paths = [];
            assets.TryRead(folder, () => paths = Directory.GetFileSystemEntries(folder));
            foreach (var path in paths.Order(StringComparer.OrdinalIgnoreCase))
            {
                token.ThrowIfCancellationRequested();
                string name = Path.GetFileName(path);
                if (name.StartsWith('.') || name.Contains(".launchergobak-", StringComparison.OrdinalIgnoreCase)) continue;
                assets.TryRead(path, () =>
                {
                    if (Directory.Exists(path))
                    {
                        if (!File.Exists(Path.Combine(path, "modinfo.json"))) return;
                        var files = new List<string> { "modinfo.json" };
                        if (File.Exists(Path.Combine(path, "worldconfig.json"))) files.Add("worldconfig.json");
                        assets.TryRead(path, () => files.AddRange(DirectoryLanguages(path)));
                        assets.AddPackage(path, files, file => File.OpenRead(Path.Combine(path, file)),
                            file => File.Exists(Path.Combine(path, file)) ? new(path, file) : null, IsDisabled, token);
                    }
                    else if (Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        using var zip = ZipFile.OpenRead(path);
                        var manifest = zip.Entries.Where(e => Path.GetFileName(e.FullName).Equals("modinfo.json", StringComparison.OrdinalIgnoreCase))
                            .MinBy(e => e.FullName.Length);
                        if (manifest == null) return;
                        var prefix = manifest.FullName[..^"modinfo.json".Length];
                        var entries = zip.Entries.Where(e => e.FullName.StartsWith(prefix, StringComparison.Ordinal))
                            .ToLookup(e => e.FullName[prefix.Length..], StringComparer.OrdinalIgnoreCase);
                        assets.AddPackage(path, entries.Select(g => g.Key), key => entries[key].Last().Open(),
                            key => entries[key].LastOrDefault() is { } icon ? new(path, icon.FullName) : null, IsDisabled, token);
                    }
                    else if (Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase) &&
                             WorldConfigAssembly.Read(path) is { } assembly && !IsDisabled(assembly.Id, assembly.Version))
                    {
                        using var reader = new StringReader(assembly.Json);
                        ModIconSource? icon = null;
                        if (!string.IsNullOrWhiteSpace(assembly.IconPath) && ModIconSource.RelativeAssetPath(assembly.IconPath) is { } asset)
                        {
                            var assetRoot = Path.Combine(install, "assets");
                            if (File.Exists(Path.Combine(assetRoot, asset))) icon = new(assetRoot, asset);
                        }
                        assets.Definitions.Add((assembly.Id, assembly.Name, ReadObject(reader), icon));
                    }
                });
            }
        }
        return assets;
    }

    private void TryRead(string source, Action read)
    {
        try { read(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or
            JsonException or System.Text.Json.JsonException or BadImageFormatException or ArgumentException or FormatException or InvalidOperationException)
        { Errors.Add($"{source} · {ex.Message}"); }
    }

    private void AddPackage(string path, IEnumerable<string> files, Func<string, Stream> open,
        Func<string, ModIconSource?> findIcon, Func<string, string?, bool> disabled, CancellationToken token)
    {
        var relevant = files.Where(f => LanguagePath().IsMatch(f) || f.Equals("worldconfig.json", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (relevant.Length < 2) return;
        using var manifest = open(relevant.First(f => f.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase)));
        using var manifestText = new StreamReader(manifest);
        var info = ReadObject(manifestText);
        if (info["modid"]?.ToString() is not { Length: > 0 } id || disabled(id, info["version"]?.ToString())) return;
        foreach (var name in relevant)
        {
            token.ThrowIfCancellationRequested();
            if (name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase)) continue;
            TryRead(Path.GetFileName(path) + "/" + name, () =>
            {
                using var stream = open(name);
                if (name.Equals("worldconfig.json", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(info["side"]?.ToString(), "client", StringComparison.OrdinalIgnoreCase)) return;
                    using var reader = new StreamReader(stream);
                    var icon = ModIconSource.RelativeAssetPath(info["iconpath"]?.ToString()) is { } asset ? findIcon(asset) : null;
                    Definitions.Add((id, info["name"]?.ToString() ?? id, ReadObject(reader), icon));
                }
                else AddLanguage(name, stream);
            });
        }
    }

    private static JsonObject ReadObject(TextReader text)
    {
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
        var obj = JObject.Load(reader);
        return JsonNode.Parse(obj.ToString(Formatting.None), IgnoreCase)!.AsObject();
    }

    [GeneratedRegex(@"^assets/[^/]+/lang/(?:[^/]+-)?(?<lang>zh-cn|en|de|fr|es-es|pl|pt-br|ru)\.json$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LanguagePath();

    private static IEnumerable<string> DirectoryLanguages(string root)
    {
        var assets = Path.Combine(root, "assets");
        if (!Directory.Exists(assets)) yield break;
        foreach (var domain in Directory.EnumerateDirectories(assets))
        {
            var lang = Path.Combine(domain, "lang");
            if (!Directory.Exists(lang)) continue;
            foreach (var path in Directory.EnumerateFiles(lang, "*.json"))
            {
                var name = Path.GetRelativePath(root, path).Replace('\\', '/');
                if (LanguagePath().IsMatch(name)) yield return name;
            }
        }
    }

    private void AddLanguage(string path, Stream stream)
    {
        var language = LanguagePath().Match(path).Groups["lang"].Value;
        Dictionary<string, string> labels;
        if (language.Equals("en", StringComparison.OrdinalIgnoreCase)) labels = English;
        else if (language.Equals("zh-cn", StringComparison.OrdinalIgnoreCase)) labels = Chinese;
        else if (!OtherLanguages.TryGetValue(language, out labels!))
            OtherLanguages[language] = labels = new(StringComparer.OrdinalIgnoreCase);
        using var text = new StreamReader(stream);
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
        foreach (var property in JObject.Load(reader).Properties())
        {
            var key = property.Name;
            if (key.StartsWith("game:", StringComparison.OrdinalIgnoreCase)) key = key[5..];
            if (property.Value.Type == JTokenType.String &&
                (key.StartsWith("worldattribute-", StringComparison.OrdinalIgnoreCase) ||
                 key.StartsWith("worldconfig-", StringComparison.OrdinalIgnoreCase) || key.StartsWith("playstyle-", StringComparison.OrdinalIgnoreCase)))
                labels[key] = property.Value.ToString();
        }
    }
}
