using System.IO.Compression;
using LauncherGo.Domains.Models;

namespace LauncherGo.Services;

public partial class InstanceModService
{
    private static bool IsConfigurationFile(string path) => Path.GetExtension(path).ToLowerInvariant()
        is ".json" or ".jsonc" or ".xml" or ".cfg" or ".ini" or ".toml" or ".yaml" or ".yml" or ".txt";

    private static string ConfigRoot(InstanceProfile profile) =>
        Path.Combine(WorkspacePathHelper.ResolveProfileDataPath(profile.DirectoryPath), "ModConfig");

    public Task<IReadOnlyList<ModConfigurationFile>> GetConfigurationFilesAsync(InstanceProfile profile, CancellationToken token = default) =>
        Task.Run<IReadOnlyList<ModConfigurationFile>>(() =>
        {
            var root = ConfigRoot(profile);
            if (!Directory.Exists(root)) return [];
            var modsRoot = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
            var mods = Directory.Exists(modsRoot)
                ? ReadInstalledMods(modsRoot, [], root, token).Where(m => m.Status != "InvalidMetadata").ToArray() : [];
            var templates = new Dictionary<string, List<(ModEntry Mod, string Entry)>>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in mods)
                foreach (var (relative, entry) in ConfigurationTemplates(mod))
                {
                    if (!templates.TryGetValue(relative, out var matches)) templates[relative] = matches = [];
                    matches.Add((mod, entry));
                }
            var rows = new List<ModConfigurationFile>();
            var walk = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var path in Directory.EnumerateFiles(root, "*", walk).Where(IsConfigurationFile))
            {
                token.ThrowIfCancellationRequested();
                var info = new FileInfo(path);
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                var candidates = templates.GetValueOrDefault(relative);
                var template = candidates is { Count: 1 } ? candidates[0] : default;
                var owner = template.Mod;
                if (owner == null && candidates == null)
                {
                    var component = relative.Split('/')[0];
                    var exact = mods.Where(m => NormalizeConfigToken(Path.GetFileNameWithoutExtension(component))
                        .Equals(NormalizeConfigToken(m.ModId), StringComparison.OrdinalIgnoreCase)).ToArray();
                    var matches = exact.Length > 0 ? exact : mods.Where(m => IsModConfigMatch(component, m.ModId) ||
                        IsModConfigMatch(component, m.Name)).ToArray();
                    if (matches.Length == 1) owner = matches[0];
                }
                rows.Add(new(path, relative, info.CreationTimeUtc, info.LastWriteTimeUtc, owner, template.Entry));
            }
            return rows.OrderBy(r => r.Owner?.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.RelativePath, StringComparer.OrdinalIgnoreCase).ToArray();
        }, token);

    // Only the package's ModConfig tree mirrors runtime files. Assets and ConfigLib schemas have different formats.
    private static IEnumerable<(string Relative, string Entry)> ConfigurationTemplates(ModEntry mod)
    {
        if (Directory.Exists(mod.FilePath))
        {
            var dir = Directory.EnumerateDirectories(mod.FilePath).FirstOrDefault(d => Path.GetFileName(d).Equals("ModConfig", StringComparison.OrdinalIgnoreCase));
            if (dir == null || File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) yield break;
            var walk = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var path in Directory.EnumerateFiles(dir, "*", walk).Where(IsConfigurationFile))
                yield return (Path.GetRelativePath(dir, path).Replace('\\', '/'), Path.GetRelativePath(mod.FilePath, path));
            yield break;
        }
        using var zip = ZipFile.OpenRead(mod.FilePath);
        var manifest = zip.Entries.Where(e => e.Name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase)).MinBy(e => e.FullName.Length);
        if (manifest == null) yield break;
        var prefix = manifest.FullName[..^manifest.Name.Length] + "ModConfig/";
        foreach (var item in zip.Entries.Where(e => e.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && IsConfigurationFile(e.Name)))
            yield return (item.FullName[prefix.Length..], item.FullName);
    }

    private static string CheckedFile(string root, string path)
    {
        var full = Path.GetFullPath(path);
        var relative = Path.GetRelativePath(root, full);
        if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar).Contains("..") || !IsConfigurationFile(full))
            throw new IOException("配置文件路径超出指定目录。");
        var current = root;
        foreach (var part in relative.Split(Path.DirectorySeparatorChar).Prepend(""))
        {
            current = Path.Combine(current, part);
            if (File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException($"配置文件路径已变更 · {current}");
        }
        return full;
    }

    public Task DeleteConfigurationFileAsync(InstanceProfile profile, ModConfigurationFile file, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        File.Delete(CheckedFile(ConfigRoot(profile), file.FullPath));
        return Task.CompletedTask;
    }

    public async Task RestoreConfigurationFileAsync(InstanceProfile profile, ModConfigurationFile file, CancellationToken token = default)
    {
        var target = CheckedFile(ConfigRoot(profile), file.FullPath);
        var rows = await GetConfigurationFilesAsync(profile, token).ConfigureAwait(false);
        var current = rows.FirstOrDefault(r => r.FullPath == target);
        if (current?.Owner == null || current.Owner.FilePath != file.Owner?.FilePath || current.TemplatePath != file.TemplatePath)
            throw new IOException("配置来源已变更，请刷新列表后重试。");
        if (current.TemplatePath == null)
        {
            await DeleteConfigurationFileAsync(profile, current, token);
            return;
        }
        var package = current.Owner.FilePath;
        using var zip = Directory.Exists(package) ? null : ZipFile.OpenRead(package);
        using var input = zip == null ? File.OpenRead(CheckedFile(package, Path.Combine(package, current.TemplatePath))) :
            zip.GetEntry(current.TemplatePath)?.Open() ?? throw new IOException("找不到模组的默认配置。");
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await input.CopyToAsync(output, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            File.Move(temp, CheckedFile(ConfigRoot(profile), target), true);
        }
        finally { File.Delete(temp); }
    }
}
