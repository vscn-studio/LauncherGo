using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using LauncherGo.PluginSdk.Hosting;

namespace LauncherGo.Shared;

// Compiled into both the launcher and the standalone Gateway extension.
internal sealed class EmbeddedModPackage(string source, string id, string version, string dll, params string[] aliases)
{
    private readonly string _legacyFolder = EmbeddedModIdentity.GetDeploymentFolderName(source, id, version, dll);
    private readonly HashSet<string> _ids = new([id, .. aliases], StringComparer.OrdinalIgnoreCase);
    private readonly string[] _files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
    private static readonly StringComparer Paths = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    internal (bool Installed, bool Current) Inspect(string mods)
    {
        var copies = FindCopies(mods);
        return (copies.Count > 0, copies.Count == 1 && File.Exists(copies[0]) && ArchiveMatches(copies[0]));
    }

    internal Task DeployAsync(string mods, CancellationToken token) => Task.Run(async () =>
    {
        var profile = Path.GetDirectoryName(mods)!;
        using var gate = await BackgroundHostFiles.AcquireControlAsync(Path.Combine(profile, ".launchergo-mods"), token).ConfigureAwait(false);
        Directory.CreateDirectory(mods);
        var copies = FindCopies(mods);
        var defaultZip = Path.Combine(mods, id + ".zip");
        var archives = copies.Where(File.Exists).OrderByDescending(path => Paths.Equals(path, defaultZip)).ThenBy(path => path, Paths).ToList();
        var current = archives.FirstOrDefault(ArchiveMatches);
        if (current != null && copies.Count == 1) return;
        var target = current ?? archives.FirstOrDefault() ?? defaultZip;
        if (!copies.Contains(target, Paths) && (File.Exists(target) || Directory.Exists(target)))
            throw new InvalidOperationException($"模组目标名称已被其他文件占用：{Path.GetFileName(target)}");

        var backup = Path.Combine(profile, "Backups", id, Guid.NewGuid().ToString("N"));
        var staged = Path.Combine(mods, "." + Guid.NewGuid().ToString("N") + ".tmp");
        var moved = new Stack<(string Original, string Backup)>();
        try
        {
            token.ThrowIfCancellationRequested();
            if (current == null)
            {
                ZipFile.CreateFromDirectory(source, staged, CompressionLevel.Fastest, includeBaseDirectory: false);
                if (!ArchiveMatches(staged)) throw new IOException($"模组 ZIP 校验失败：{id}");
            }
            foreach (var other in copies.Where(path => Directory.Exists(path) || !Paths.Equals(path, target)))
            {
                token.ThrowIfCancellationRequested();
                Directory.CreateDirectory(backup);
                var saved = Path.Combine(backup, Path.GetFileName(other));
                Move(other, saved);
                moved.Push((other, saved));
            }
            token.ThrowIfCancellationRequested();
            if (current == null)
            {
                if (File.Exists(target))
                {
                    Directory.CreateDirectory(backup);
                    File.Replace(staged, target, Path.Combine(backup, Path.GetFileName(target)));
                }
                else File.Move(staged, target);
            }
        }
        catch
        {
            while (moved.TryPop(out var entry)) Move(entry.Backup, entry.Original);
            throw;
        }
        finally { File.Delete(staged); }
    }, token);

    private List<string> FindCopies(string mods)
    {
        var copies = new List<string>();
        if (!Directory.Exists(mods)) return copies;
        foreach (var path in Directory.EnumerateFileSystemEntries(mods))
        {
            var attributes = File.GetAttributes(path);
            if (attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            bool folder = attributes.HasFlag(FileAttributes.Directory);
            if (!folder && !Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            var name = folder ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
            bool knownName = Paths.Equals(name, _legacyFolder) || _ids.Contains(name);
            try
            {
                string? modId;
                if (folder)
                {
                    var info = Path.Combine(path, "modinfo.json");
                    modId = File.Exists(info) ? ReadId(File.ReadAllText(info)) : null;
                    if (modId == null && File.Exists(Path.Combine(path, dll))) modId = id;
                }
                else
                {
                    using var archive = ZipFile.OpenRead(path);
                    var entry = archive.GetEntry("modinfo.json") ?? archive.Entries.FirstOrDefault(item =>
                        item.Name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase));
                    using var reader = entry == null ? null : new StreamReader(entry.Open());
                    modId = reader == null ? null : ReadId(reader.ReadToEnd());
                    if (modId == null && archive.GetEntry(dll) != null) modId = id;
                }
                if (modId != null && _ids.Contains(modId)) copies.Add(path);
            }
            catch (InvalidDataException) { if (!folder && knownName) copies.Add(path); }
        }
        return copies;
    }

    private static string? ReadId(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var property in doc.RootElement.EnumerateObject())
                    if (property.Name.Equals("modid", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.String)
                        return property.Value.GetString();
        }
        catch (JsonException) { }
        return null;
    }

    private bool ArchiveMatches(string path)
    {
        try
        {
            using var archive = ZipFile.OpenRead(path);
            if (archive.Entries.Count != _files.Length) return false;
            foreach (var file in _files)
            {
                var entry = archive.GetEntry(Path.GetRelativePath(source, file).Replace(Path.DirectorySeparatorChar, '/'));
                if (entry == null) return false;
                using var packed = entry.Open();
                if (!ContentMatches(file, entry.Length, packed)) return false;
            }
            return true;
        }
        catch (InvalidDataException) { return false; }
    }

    private static bool ContentMatches(string file, long length, Stream candidate)
    {
        using var original = File.OpenRead(file);
        return original.Length == length && SHA256.HashData(original).AsSpan().SequenceEqual(SHA256.HashData(candidate));
    }

    private static void Move(string sourcePath, string destination)
    {
        if (Directory.Exists(sourcePath)) Directory.Move(sourcePath, destination); else File.Move(sourcePath, destination);
    }
}
