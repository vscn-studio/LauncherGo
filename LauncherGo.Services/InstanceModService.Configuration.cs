using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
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
            var walk = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            var files = new DirectoryInfo(root).EnumerateFiles("*", walk).Where(f => IsConfigurationFile(f.Name))
                .ToDictionary(f => Path.GetRelativePath(root, f.FullName).Replace('\\', '/'), StringComparer.Ordinal);
            if (files.Count == 0) return [];
            var modsRoot = WorkspacePathHelper.GetProfileModsPath(profile.DirectoryPath);
            var mods = Directory.Exists(modsRoot)
                ? ReadInstalledMods(modsRoot, [], root, token).Where(m => m.Status != "InvalidMetadata").ToArray() : [];
            var paths = files.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var packaged = new Dictionary<string, HashSet<ModEntry>>(StringComparer.OrdinalIgnoreCase);
            var referenced = new Dictionary<string, HashSet<ModEntry>>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in mods)
            {
                token.ThrowIfCancellationRequested();
                void Record(Dictionary<string, HashSet<ModEntry>> index, string candidate)
                {
                    if (!paths.Contains(candidate)) return;
                    if (!index.TryGetValue(candidate, out var owners)) index[candidate] = owners = [];
                    owners.Add(mod);
                }
                try
                {
                    ReadConfigPaths(mod.FilePath, path => Record(packaged, path), path => Record(referenced, path), token);
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    // A concurrently removed or unreadable package should not hide the instance's files.
                }
            }
            var rows = new List<ModConfigurationFile>(files.Count);
            foreach (var (relative, info) in files)
            {
                token.ThrowIfCancellationRequested();
                var component = relative.Split('/')[0];
                var stem = NormalizeConfigToken(Path.GetFileNameWithoutExtension(component));
                var exact = mods.Where(m => stem.Equals(NormalizeConfigToken(m.ModId), StringComparison.OrdinalIgnoreCase) ||
                    stem.Equals(NormalizeConfigToken(m.Name), StringComparison.OrdinalIgnoreCase));
                IEnumerable<ModEntry> candidates = packaged.TryGetValue(relative, out var packagedOwners) ? packagedOwners :
                    exact.Any() ? exact :
                    referenced.TryGetValue(relative, out var referencedOwners) ? referencedOwners :
                    mods.Where(m => IsModConfigMatch(component, m.ModId) || IsModConfigMatch(component, m.Name));
                var owners = candidates.Take(2).ToArray();
                rows.Add(new(info.FullName, relative, info.CreationTimeUtc, info.LastWriteTimeUtc, owners.Length == 1 ? owners[0] : null));
            }
            return rows.OrderBy(r => r.Owner?.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.RelativePath, StringComparer.OrdinalIgnoreCase).ToArray();
        }, token);

    private static void ReadConfigPaths(string package, Action<string> packaged, Action<string> referenced, CancellationToken token)
    {
        const long maxAssemblyBytes = 32 * 1024 * 1024;
        if (Directory.Exists(package))
        {
            var root = new DirectoryInfo(package);
            var walk = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var file in root.EnumerateFiles("*", walk))
            {
                token.ThrowIfCancellationRequested();
                var relative = Path.GetRelativePath(package, file.FullName).Replace('\\', '/');
                if (relative.StartsWith("ModConfig/", StringComparison.OrdinalIgnoreCase)) packaged(relative[10..]);
                else if (file.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase) && file.Length <= maxAssemblyBytes)
                {
                    using var stream = file.OpenRead();
                    ReadConfigLiterals(stream, referenced, token);
                }
            }
            return;
        }
        using var zip = ZipFile.OpenRead(package);
        var manifest = zip.Entries.Where(e => e.Name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase)).MinBy(e => e.FullName.Length);
        if (manifest == null) return;
        var rootPrefix = manifest.FullName[..^manifest.Name.Length];
        foreach (var entry in zip.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (!entry.FullName.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase)) continue;
            var relative = entry.FullName[rootPrefix.Length..];
            if (relative.StartsWith("ModConfig/", StringComparison.OrdinalIgnoreCase)) packaged(relative[10..]);
            else if (entry.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && entry.Length <= maxAssemblyBytes)
            {
                using var source = entry.Open();
                using var buffer = new MemoryStream((int)entry.Length);
                source.CopyTo(buffer);
                buffer.Position = 0;
                ReadConfigLiterals(buffer, referenced, token);
            }
        }
    }

    // Inspect string literals of game assemblies without loading mod code or treating bundled libraries as owners.
    private static void ReadConfigLiterals(Stream stream, Action<string> record, CancellationToken token)
    {
        try
        {
            using var pe = new PEReader(stream, PEStreamOptions.PrefetchMetadata);
            if (!pe.HasMetadata) return;
            var metadata = pe.GetMetadataReader();
            if (!metadata.AssemblyReferences.Any(h => metadata.GetString(metadata.GetAssemblyReference(h).Name)
                    .Equals("VintagestoryAPI", StringComparison.OrdinalIgnoreCase))) return;
            for (var h = metadata.GetNextHandle(default(UserStringHandle)); !h.IsNil; h = metadata.GetNextHandle(h))
            {
                token.ThrowIfCancellationRequested();
                var value = metadata.GetUserString(h);
                if (value.Length is 0 or > 1024 || !IsConfigurationFile(value)) continue;
                var path = value.Replace('\\', '/');
                record(path.StartsWith("ModConfig/", StringComparison.OrdinalIgnoreCase) ? path[10..] : path);
            }
        }
        catch (BadImageFormatException) { } // Native or incomplete DLL.
    }

    public Task DeleteConfigurationFileAsync(InstanceProfile profile, ModConfigurationFile file, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var root = ConfigRoot(profile);
        var full = Path.GetFullPath(file.FullPath);
        var relative = Path.GetRelativePath(root, full);
        if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar).Contains("..") || !IsConfigurationFile(full))
            throw new IOException(ServiceMessages.Get("InstanceModTheConfigurationPathIsOutsideTheSpecified"));
        var current = root;
        foreach (var part in relative.Split(Path.DirectorySeparatorChar).Prepend(""))
        {
            current = Path.Combine(current, part);
            if (File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException(ServiceMessages.Format("InstanceModTheConfigurationPathHasChanged", current));
        }
        File.Delete(full);
        return Task.CompletedTask;
    }
}
