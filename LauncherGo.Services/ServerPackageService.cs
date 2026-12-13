using System.Globalization;
using System.Text.Json.Nodes;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Downloads;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

public sealed partial class ServerPackageService : IServerPackageService
{
    private static readonly TimeSpan CatalogRequestTimeout = TimeSpan.FromSeconds(15);
    private static readonly HttpClient HttpClient = new();
    private readonly ILauncherPreferencesService _preferencesService;

    public ServerPackageService(ILauncherPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;
    }

    public IReadOnlyDictionary<string, string> GetInstalledVanillaDirectories(string serverDirectory) =>
        LauncherWorkspacePathHelper.InstalledVanillaDirectories(serverDirectory);

    public async Task<IReadOnlyList<ServerDownloadEntry>> GetServerDownloadEntriesAsync(
        CancellationToken cancellationToken = default)
    {
        var preferences = _preferencesService.LoadForStartup();
        var result = new List<ServerDownloadEntry>();
        var errors = new List<string>();

        var sources = new[] { preferences.ServerDownloadCatalogUrl };

        foreach (var source in sources)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                continue;
            }

            try
            {
                result.AddRange(await LoadCatalogEntriesAsync(source, cancellationToken));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                errors.Add(ex.Message);
            }
        }

        if (result.Count > 0 || errors.Count == 0)
        {
            return result
                .OrderByDescending(entry => entry.Version, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        throw new InvalidOperationException(ServiceMessages.Format("ServerPackageCouldNotLoadTheServerVersions", string.Join("; ", errors)));
    }

    private static async Task<IReadOnlyList<ServerDownloadEntry>> LoadCatalogEntriesAsync(
        string catalogUrl,
        CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(CatalogRequestTimeout);

        await using var stream = await HttpClient.GetStreamAsync(catalogUrl, timeoutCts.Token);
        var rootNode = await JsonNode.ParseAsync(stream, cancellationToken: timeoutCts.Token);
        if (rootNode is not JsonObject rootObject)
        {
            return [];
        }

        var result = new List<ServerDownloadEntry>();
        foreach (var versionNode in rootObject)
        {
            if (versionNode.Value is not JsonObject versionObject)
            {
                continue;
            }

            foreach (var platformNode in versionObject)
            {
                var platformKey = platformNode.Key;
                if (!platformKey.Contains("server", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (platformNode.Value is not JsonObject artifactObject)
                {
                    continue;
                }

                var fileName = artifactObject["filename"]?.GetValue<string>();
                var fileSizeValue = artifactObject["filesize"]?.GetValue<string>();
                var fileSize = FormatCatalogFileSize(fileSizeValue);
                var cdnUrl = artifactObject["urls"]?["cdn"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(cdnUrl) ||
                    LauncherWorkspacePathHelper.TryExtractVersionFromPackageName(fileName) is null)
                {
                    continue;
                }

                var fileSizeBytes = long.TryParse(fileSizeValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSize) && parsedSize >= 0
                    ? parsedSize
                    : (long?)null;

                result.Add(new ServerDownloadEntry
                {
                    Version = versionNode.Key,
                    Platform = platformKey,
                    FileSize = fileSize,
                    FileSizeBytes = fileSizeBytes,
                    Md5 = artifactObject["md5"]?.GetValue<string>() ?? string.Empty,
                    FileName = fileName,
                    CdnUrl = cdnUrl,
                });
            }
        }

        return result;
    }

    internal static string FormatCatalogFileSize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        if (!long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bytes) || bytes < 0)
        {
            return trimmed;
        }

        if (bytes >= 1024L * 1024 * 1024)
        {
            return $"{bytes / 1024d / 1024d / 1024d:F2} GB";
        }

        if (bytes >= 1024L * 1024)
        {
            return $"{bytes / 1024d / 1024d:F1} MB";
        }

        if (bytes >= 1024)
        {
            return $"{bytes / 1024d:F1} KB";
        }

        return $"{bytes} B";
    }

    public Task DownloadByCdnAsync(string cdnUrl, string targetFilePath, IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) => DownloadByCdnAsync(cdnUrl, targetFilePath, progress, cancellationToken, null);

    public Task DownloadByCdnAsync(string cdnUrl, string targetFilePath, IProgress<double>? progress,
        CancellationToken cancellationToken, IProgress<DownloadProgress>? transfer)
    {
        var preferences = _preferencesService.LoadForStartup();
        return new HttpRangeFileDownloader(HttpClient).DownloadAsync(cdnUrl, targetFilePath, new()
        {
            EnableRangeRequests = preferences.EnableChunkedDownloads && preferences.DownloadChunkCount > 1,
            SegmentCount = preferences.DownloadChunkCount,
            MaxConcurrentDownloads = preferences.DownloadThreadCount
        }, progress, cancellationToken, transfer);
    }

    public Task DeleteServerPackageAsync(
        string serverDirectory,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serverDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (fileName.IndexOfAny(['/', '\\']) >= 0 ||
            fileName != Path.GetFileName(fileName) || !IsServerPackageFileName(fileName))
            throw new ArgumentException(ServiceMessages.Get("ServerPackageInvalidServerPackageFileName"), nameof(fileName));

        cancellationToken.ThrowIfCancellationRequested();
        var root = Path.GetFullPath(serverDirectory.Trim());
        File.Delete(Path.Combine(root, fileName));
        return Task.CompletedTask;
    }

    public Task<int> ClearDownloadCacheAsync(
        string serverDirectory,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(serverDirectory))
        {
            return Task.FromResult(0);
        }

        var root = Path.GetFullPath(serverDirectory.Trim());
        if (!Directory.Exists(root))
        {
            return Task.FromResult(0);
        }

        var deleted = 0;
        var packagePaths = Directory.EnumerateFiles(root, "*.zip", SearchOption.TopDirectoryOnly)
            .Concat(Directory.EnumerateFiles(root, "*.tar.gz", SearchOption.TopDirectoryOnly));
        foreach (var path in packagePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsServerPackageFileName(Path.GetFileName(path)))
            {
                continue;
            }

            File.Delete(path);
            deleted++;
        }

        return Task.FromResult(deleted);
    }


    public async Task<string> ImportServerPackageAsync(
        string sourceFilePath,
        string targetDirectory,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new InvalidOperationException(ServiceMessages.Get("ServerPackageSelectAFileToImport"));
        }

        if (string.IsNullOrWhiteSpace(targetDirectory))
        {
            throw new InvalidOperationException(ServiceMessages.Get("ServerPackageServerDirectoryCannotBeEmpty"));
        }

        var sourceFullPath = Path.GetFullPath(sourceFilePath.Trim());
        if (!File.Exists(sourceFullPath))
        {
            throw new InvalidOperationException(ServiceMessages.Format("ServerPackageFileToImportNotFound", sourceFullPath));
        }

        var fileName = Path.GetFileName(sourceFullPath);
        if (!IsServerPackageFileName(fileName))
        {
            throw new InvalidOperationException(ServiceMessages.Get("ServerPackageSelectAVintageStoryServerPackageNamed"));
        }

        var targetRoot = Path.GetFullPath(targetDirectory.Trim());
        Directory.CreateDirectory(targetRoot);

        var targetFilePath = Path.Combine(targetRoot, fileName);

        var stage = targetFilePath + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            await using (var source = File.OpenRead(sourceFullPath))
            await using (var destination = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await source.CopyToAsync(destination, cancellationToken);
            File.Move(stage, targetFilePath, true);
        }
        finally { File.Delete(stage); }
        return targetFilePath;
    }

    private static bool IsServerPackageFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var version = LauncherWorkspacePathHelper.TryExtractVersionFromPackageName(fileName);
        return !string.IsNullOrWhiteSpace(version);
    }
}
