using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk.Hosting;
using LauncherGo.ServerMap.Configuration;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerMap.Services;

internal sealed partial class ServerMapService
{
    public Task<ServerMapModDeployment> InspectMapModAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
        Task.Run(() => InspectMapMod(builtInMapMod,
            Path.Combine(api.GetProfileDataDirectory(profile), "Mods", "servermap.zip"), cancellationToken), cancellationToken);

    internal static ServerMapModDeployment InspectMapMod(string source, string target, CancellationToken cancellationToken = default)
    {
        source = Path.GetFullPath(source);
        target = Path.GetFullPath(target);
        RejectLinkedPath(target);
        var conflicts = new List<string>();
        var installed = new List<string>();
        var mods = Path.GetDirectoryName(target)!;
        if (Directory.Exists(mods))
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(mods))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                {
                    conflicts.Add(path); // Do not follow links into another profile.
                    continue;
                }
                var (id, _) = ReadModMetadata(path);
                var canonical = path.Equals(target, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
                if (id.Equals("servermap", StringComparison.OrdinalIgnoreCase) ||
                    (canonical && File.Exists(path) && id.Length == 0))
                    installed.Add(path);
                else if (canonical)
                    conflicts.Add(path);
            }
        }
        if (installed.Count > 1) conflicts.AddRange(installed);
        var previous = installed.Count == 1 ? installed[0] : null;
        var legacyDirectory = Directory.Exists(previous) ? previous : null;
        if (previous != null && legacyDirectory == null) target = previous;
        var installedHash = legacyDirectory != null ? HashModDirectory(legacyDirectory, cancellationToken)
            : File.Exists(target) ? HashFile(target) : null;
        return new(source, target, File.Exists(source) ? HashFile(source) : "", installedHash,
            ReadModMetadata(source).Version, ReadModMetadata(previous ?? target).Version, conflicts, legacyDirectory);
    }

    private static (string Id, string Version) ReadModMetadata(string path)
    {
        try
        {
            using var archive = File.Exists(path) && Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase)
                ? ZipFile.OpenRead(path) : null;
            using var input = archive is not null
                ? archive.Entries.FirstOrDefault(e => e.FullName.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase))?.Open()
                : Directory.Exists(path) && File.Exists(Path.Combine(path, "modinfo.json"))
                    ? File.OpenRead(Path.Combine(path, "modinfo.json")) : null;
            if (input is null) return ("", "unknown");
            using var json = JsonDocument.Parse(input, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (json.RootElement.ValueKind != JsonValueKind.Object) return ("", "unknown");
            string Read(string key) => json.RootElement.EnumerateObject()
                .FirstOrDefault(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.String } value
                ? value.GetString() ?? "" : "";
            return (Read("modid"), Read("version"));
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException) { return ("", "unknown"); }
    }

    private static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input));
    }

    private static string HashModDirectory(string path, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var file in Directory.EnumerateFiles(path, "*", options).Order(StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(path, file) + "\0"));
            using var input = File.OpenRead(file);
            hash.AppendData(SHA256.HashData(input));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    public async Task<ServerMapMaintenanceResult> DeployMapModAsync(InstanceProfile profile, ServerMapModDeployment confirmed,
        CancellationToken cancellationToken = default)
    {
        using var control = await BackgroundHostFiles.AcquireControlAsync(Path.Combine(GetProfileDirectory(profile), ".deployment"), cancellationToken);
        return await Task.Run(() => DeployConfirmedMapMod(builtInMapMod,
            Path.Combine(api.GetProfileDataDirectory(profile), "Mods", "servermap.zip"),
            Path.Combine(GetProfileDirectory(profile), "Backups"), confirmed, cancellationToken), cancellationToken);
    }

    internal static ServerMapMaintenanceResult DeployConfirmedMapMod(string source, string target, string backupRoot,
        ServerMapModDeployment confirmed, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var current = InspectMapMod(source, target, cancellationToken);
        if (current.Conflicts.Count > 0)
            throw new InvalidOperationException(L("请先处理模组冲突。", "Resolve these mod conflicts first.") + "\n" + string.Join("\n", current.Conflicts));
        if (!SameMapFiles(current, confirmed))
            throw new IOException(L("模组文件已变化，请重新确认部署。", "The mod files changed. Confirm deployment again."));
        ValidateMapModPackage(source);
        if (!ReadModMetadata(source).Id.Equals("servermap", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(L("内置模组包的 modid 必须为 servermap。", "The bundled mod must use the servermap ID."));
        if (current.IsIdentical) return new(0);
        var destination = current.TargetPath;
        RejectLinkedPath(destination);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temporary = destination + $".{Guid.NewGuid():N}.tmp";
        string? backup = null;
        string? movedDirectory = null;
        try
        {
            File.Copy(source, temporary);
            if (HashFile(temporary) != current.SourceHash)
                throw new IOException(L("模组包在复制期间变化，请重试。", "The mod package changed while copying. Try again."));
            var latest = InspectMapMod(source, target, cancellationToken);
            if (!SameMapFiles(current, latest) || latest.Conflicts.Count > 0)
                throw new IOException(L("模组目录已变化，请重新确认。", "The mod folder changed. Confirm the operation again."));
            cancellationToken.ThrowIfCancellationRequested();
            if (current.TargetHash is not null)
            {
                backup = NewMaintenanceBackup(backupRoot, "mod", Path.GetDirectoryName(destination)!);
                if (current.LegacyDirectory is { } folder)
                {
                    movedDirectory = Path.Combine(backup, Path.GetFileName(folder));
                    Directory.Move(folder, movedDirectory);
                }
                else
                {
                    File.Replace(temporary, destination, Path.Combine(backup, Path.GetFileName(destination)));
                    return new(1, backup);
                }
            }
            File.Move(temporary, destination);
            return new(1, backup);
        }
        catch (Exception ex) when (backup is not null && ex is not OperationCanceledException)
        {
            if (Directory.Exists(movedDirectory)) Directory.Move(movedDirectory, current.LegacyDirectory!);
            throw new IOException($"{ex.Message}\n{L("备份", "Backup")} · {backup}", ex);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static bool SameMapFiles(ServerMapModDeployment first, ServerMapModDeployment second) =>
        first.SourcePath == second.SourcePath && first.TargetPath == second.TargetPath && first.LegacyDirectory == second.LegacyDirectory &&
        first.SourceHash == second.SourceHash && first.TargetHash == second.TargetHash;

    public async Task<ServerMapWebReset> InspectWebResetAsync(InstanceProfile profile, CancellationToken cancellationToken = default)
    {
        var settings = await LoadSettingsAsync(profile, cancellationToken);
        var runningDefault = ResolveRunningDefaultWebRoot(profile);
        var target = string.IsNullOrWhiteSpace(settings.WebRoot) ? runningDefault : settings.WebRoot;
        var requiresRestart = false;
        if (runningDefault is not null)
        {
            // host.json is the saved launch snapshot, not the editable settings.
            var active = BackgroundHostFiles.Read<ServerMapSettings>(Path.Combine(RuntimeDirectory(profile.Id), "host.json"));
            requiresRestart = active is null || !string.Equals(active.WebRoot, target, StringComparison.OrdinalIgnoreCase);
        }
        if (!File.Exists(Path.Combine(builtInWebRoot, "index.html")))
            throw new FileNotFoundException(L("内置地图网页不存在，请重新安装 Server Map。", "The bundled map page is missing. Reinstall Server Map."));
        return new(Path.GetFullPath(builtInWebRoot), target, requiresRestart);
    }

    public async Task<ServerMapMaintenanceResult> ResetWebRootAsync(InstanceProfile profile, ServerMapWebReset confirmed,
        CancellationToken cancellationToken = default)
    {
        await webUpdateGate.WaitAsync(cancellationToken);
        try
        {
            using var control = await BackgroundHostFiles.AcquireControlAsync(RuntimeDirectory(profile.Id), cancellationToken);
            var current = await InspectWebResetAsync(profile, cancellationToken);
            if (current != confirmed)
                throw new IOException(L("网页目录或运行状态已变化，请重新确认。", "The web folder or server state changed. Confirm the operation again."));
            if (current.TargetPath is null) return new(0, AppliesOnNextStart: true);
            return await Task.Run(async () =>
            {
                ValidateWebDirectories(current.SourcePath, current.TargetPath);
                var files = Directory.GetFiles(current.SourcePath, "*", SearchOption.AllDirectories);
                // Check every path before backing up or replacing anything.
                foreach (var file in files)
                {
                    RejectLinkedPath(file);
                    RejectLinkedPath(Path.Combine(current.TargetPath, Path.GetRelativePath(current.SourcePath, file)));
                }
                var backup = NewMaintenanceBackup(Path.Combine(GetProfileDirectory(profile), "Backups"), "web", current.TargetPath);
                try
                {
                    foreach (var file in files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var relative = Path.GetRelativePath(current.SourcePath, file);
                        var destination = Path.Combine(current.TargetPath, relative);
                        if (!File.Exists(destination)) continue;
                        var saved = Path.Combine(backup, relative);
                        Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
                        File.Copy(destination, saved);
                    }
                    var count = await CopyWebRootAsync(current.SourcePath, current.TargetPath, cancellationToken);
                    return new ServerMapMaintenanceResult(count, backup, RequiresHostRestart: current.RequiresHostRestart);
                }
                catch (Exception ex)
                {
                    throw new IOException($"{L("网页重置未完成，可重试。", "Resetting the web files failed. Try again.")}\n{ex.Message}\n{L("备份", "Backup")} · {backup}", ex);
                }
            }, cancellationToken);
        }
        finally { webUpdateGate.Release(); }
    }

    private static string NewMaintenanceBackup(string root, string kind, string excludedRoot)
    {
        var path = Path.GetFullPath(Path.Combine(root, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{kind}-{Guid.NewGuid():N}"));
        if (IsWithin(path, excludedRoot))
            throw new IOException(L("备份目录需位于网页和 Mods 目录之外。", "Choose a backup folder outside the web and Mods folders."));
        RejectLinkedPath(path);
        Directory.CreateDirectory(path);
        return path;
    }

    private static bool IsWithin(string path, string root)
    {
        path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        return path.Equals(root, StringComparison.OrdinalIgnoreCase) || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static void RejectLinkedPath(string path)
    {
        for (var current = Path.GetFullPath(path); !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException(string.Format(L("请选择非链接目录。当前路径为 {0}。", "Choose a folder without filesystem links. The current path is {0}."), current));
    }

    private static void ValidateWebDirectories(string source, string target)
    {
        source = Path.GetFullPath(source);
        target = Path.GetFullPath(target);
        if (target.Equals(Path.GetPathRoot(target), StringComparison.OrdinalIgnoreCase) || IsWithin(source, target) || IsWithin(target, source))
            throw new InvalidOperationException(L("自定义 WebRoot 需使用独立的子目录。", "Choose a separate subfolder for the custom WebRoot."));
        RejectLinkedPath(source);
        RejectLinkedPath(target);
    }
}
