using System.Collections.Concurrent;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace LauncherGo.Services;

internal enum ConfigFilePermissions { Default, Preserve, OwnerOnly }

internal static class ServerConfigFileIO
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly UTF8Encoding Utf8NoBom = new(false);

    public static Task WriteAllTextAtomicAsync(
        string path,
        string content,
        CancellationToken cancellationToken = default)
    {
        var normalizedPath = NormalizePath(path);
        return RunExclusiveAsync(
            normalizedPath,
            () => WriteAllTextAtomicCoreAsync(normalizedPath, content, cancellationToken),
            cancellationToken);
    }

    public static void WriteAllTextAtomic(string path, string content)
    {
        var normalizedPath = NormalizePath(path);
        RunExclusive(normalizedPath, () => WriteAllTextAtomicCore(normalizedPath, content));
    }

    public static void UpdateTextFile(string path, Func<string, string?> updater, ConfigFilePermissions permissions = ConfigFilePermissions.Default)
    {
        ArgumentNullException.ThrowIfNull(updater);

        var normalizedPath = NormalizePath(path);
        RunExclusive(normalizedPath, () =>
        {
            var currentContent = File.Exists(normalizedPath)
                ? File.ReadAllText(normalizedPath)
                : string.Empty;
            var updatedContent = updater(currentContent);
            if (updatedContent is null ||
                string.Equals(currentContent, updatedContent, StringComparison.Ordinal))
            {
                return;
            }

            WriteAllTextAtomicCore(normalizedPath, updatedContent, permissions);
        });
    }

    private static async Task RunExclusiveAsync(
        string path,
        Func<Task> action,
        CancellationToken cancellationToken)
    {
        var gate = Gates.GetOrAdd(path, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await action().ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private static void RunExclusive(string path, Action action)
    {
        var gate = Gates.GetOrAdd(path, _ => new SemaphoreSlim(1, 1));
        gate.Wait();
        try
        {
            action();
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task WriteAllTextAtomicCoreAsync(
        string path,
        string content,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path)
                        ?? throw new InvalidOperationException(ServiceMessages.Format("ServerConfigFileIOInvalidConfigurationPath", path));
        Directory.CreateDirectory(directory);

        var tempPath = BuildTempPath(path);
        try
        {
            await File.WriteAllTextAsync(tempPath, content, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            BackupExistingServerConfig(path);
            ReplaceTempFile(tempPath, path);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private static void WriteAllTextAtomicCore(string path, string content, ConfigFilePermissions permissions = ConfigFilePermissions.Default)
    {
        var directory = Path.GetDirectoryName(path)
                        ?? throw new InvalidOperationException(ServiceMessages.Format("ServerConfigFileIOInvalidConfigurationPath", path));
        Directory.CreateDirectory(directory);

        var tempPath = BuildTempPath(path);
        try
        {
            if (permissions == ConfigFilePermissions.Default) File.WriteAllText(tempPath, content, Utf8NoBom);
            else
            {
                using var writer = new StreamWriter(CreatePrivateFile(tempPath), Utf8NoBom);
                writer.Write(content);
                if (permissions == ConfigFilePermissions.Preserve && !OperatingSystem.IsWindows() && File.Exists(path))
                    File.SetUnixFileMode(tempPath, File.GetUnixFileMode(path));
            }
            BackupExistingServerConfig(path);
            // Windows File.Replace inherits the destination ACL. A newly generated secret needs the private file's ACL.
            if (permissions == ConfigFilePermissions.OwnerOnly) File.Move(tempPath, path, overwrite: true);
            else ReplaceTempFile(tempPath, path);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private static FileStream CreatePrivateFile(string path)
    {
        if (!OperatingSystem.IsWindows())
            return new FileStream(path, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
                Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new UnauthorizedAccessException();
        var acl = new FileSecurity();
        acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        acl.SetOwner(user);
        acl.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
        return new FileInfo(path).Create(FileMode.CreateNew, FileSystemRights.FullControl, FileShare.None, 4096, FileOptions.None, acl);
    }

    private static void ReplaceTempFile(string tempPath, string destinationPath)
    {
        if (File.Exists(destinationPath))
        {
            File.Replace(tempPath, destinationPath, null, ignoreMetadataErrors: true);
            return;
        }

        File.Move(tempPath, destinationPath);
    }

    private static void BackupExistingServerConfig(string destinationPath)
    {
        if (!File.Exists(destinationPath) ||
            Path.GetFileName(destinationPath).ToLowerInvariant() is not ("serverconfig.json" or "serverroles.json" or "stratum.json" or "stratum-performance.json" or "stratum-commands.json"))
        {
            return;
        }

        var directory = Path.GetDirectoryName(destinationPath)
                        ?? throw new InvalidOperationException(ServiceMessages.Format("ServerConfigFileIOInvalidConfigurationPath", destinationPath));
        var backupDirectory = Path.Combine(directory, "ConfigBackups");
        Directory.CreateDirectory(backupDirectory);

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff");
        var backupPath = Path.Combine(backupDirectory, $"{Path.GetFileNameWithoutExtension(destinationPath)}-{stamp}.json");
        if (File.Exists(backupPath))
        {
            backupPath = Path.Combine(backupDirectory, $"{Path.GetFileNameWithoutExtension(destinationPath)}-{stamp}-{Guid.NewGuid():N}.json");
        }

        File.Copy(destinationPath, backupPath, overwrite: false);
    }

    private static string BuildTempPath(string path)
    {
        return $"{path}.{Guid.NewGuid():N}.tmp";
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(ServiceMessages.Get("ServerConfigFileIOConfigurationPathCannotBeEmpty"));
        }

        return Path.GetFullPath(path.Trim());
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // 临时文件清理失败不影响主流程。
        }
    }
}
