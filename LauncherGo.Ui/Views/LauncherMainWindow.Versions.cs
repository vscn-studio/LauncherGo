using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private static readonly Regex ServerPackageFilePattern = new(
        @"^vs_server_(?<platform>[a-z0-9-]+)_(?<version>\d+(?:\.\d+)+(?:[-+][a-z0-9.-]+)?)\.(?:zip|tar\.gz)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private sealed record LocalServerPackage(string FileName, string Version, string Platform, long SizeBytes, string Md5);

    private sealed record ServerPackageRow(
        string FileName,
        string Version,
        string Platform,
        long? SizeBytes,
        string SizeLabel,
        string Md5,
        ServerDownloadEntry? DownloadEntry,
        bool IsDownloaded);

    private sealed record Md5CacheEntry(long SizeBytes, DateTime LastWriteTimeUtc, string Md5);

    private readonly SemaphoreSlim _serverPackageRefreshGate = new(1, 1);
    private readonly Dictionary<string, Md5CacheEntry> _serverPackageMd5Cache = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<ServerDownloadEntry> _serverCatalogEntries = [];
    private string? _loadedServerCatalogUrl;
    private int _serverPackageRefreshRequest;
    private bool _serverCatalogLoaded;
    private bool _serverCatalogLoading;

    private async Task RefreshServerPackageTableAsync()
    {
        var request = Interlocked.Increment(ref _serverPackageRefreshRequest);
        await _serverPackageRefreshGate.WaitAsync();
        try
        {
            if (request != Volatile.Read(ref _serverPackageRefreshRequest))
                return;

            var serverDirectory = _preferencesService.Load().ServerDirectory;
            var localPackages = await Task.Run(() => ReadLocalServerPackages(serverDirectory));
            if (request != Volatile.Read(ref _serverPackageRefreshRequest))
                return;

            RenderServerPackageTable(CreateServerPackageRows(localPackages));
        }
        catch (Exception ex)
        {
            Report("版本列表加载失败", ex.Message);
            RenderServerPackageTable([]);
        }
        finally
        {
            _serverPackageRefreshGate.Release();
        }
    }

    private IReadOnlyList<LocalServerPackage> ReadLocalServerPackages(string serverDirectory)
    {
        if (!Directory.Exists(serverDirectory))
            return [];

        var packages = new List<LocalServerPackage>();
        var currentFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var packagePaths = Directory.EnumerateFiles(serverDirectory, "*.zip", SearchOption.TopDirectoryOnly)
            .Concat(Directory.EnumerateFiles(serverDirectory, "*.tar.gz", SearchOption.TopDirectoryOnly));
        foreach (var path in packagePaths)
        {
            var fileName = Path.GetFileName(path);
            var match = ServerPackageFilePattern.Match(fileName);
            if (!match.Success)
                continue;

            var info = new FileInfo(path);
            currentFiles.Add(path);
            if (!_serverPackageMd5Cache.TryGetValue(path, out var cached) ||
                cached.SizeBytes != info.Length || cached.LastWriteTimeUtc != info.LastWriteTimeUtc)
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                var md5 = Convert.ToHexString(MD5.HashData(stream));
                cached = new Md5CacheEntry(info.Length, info.LastWriteTimeUtc, md5);
                _serverPackageMd5Cache[path] = cached;
            }

            packages.Add(new LocalServerPackage(
                fileName,
                match.Groups["version"].Value,
                FormatServerPlatform(match.Groups["platform"].Value),
                info.Length,
                cached.Md5));
        }

        foreach (var stalePath in _serverPackageMd5Cache.Keys.Where(path => !currentFiles.Contains(path)).ToArray())
            _serverPackageMd5Cache.Remove(stalePath);

        return packages;
    }

    private IReadOnlyList<ServerPackageRow> CreateServerPackageRows(IReadOnlyList<LocalServerPackage> localPackages)
    {
        var localByName = localPackages.ToDictionary(package => package.FileName, StringComparer.OrdinalIgnoreCase);
        var remoteFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<ServerPackageRow>();

        foreach (var entry in _serverCatalogEntries)
        {
            if (entry.FileName.IndexOfAny(['/', '\\']) >= 0 ||
                !string.Equals(Path.GetFileName(entry.FileName), entry.FileName, StringComparison.Ordinal) ||
                !ServerPackageFilePattern.IsMatch(entry.FileName) ||
                !remoteFileNames.Add(entry.FileName))
                continue;

            localByName.TryGetValue(entry.FileName, out var local);
            rows.Add(new ServerPackageRow(
                entry.FileName,
                entry.Version,
                FormatServerPlatform(ServerPackageFilePattern.Match(entry.FileName).Groups["platform"].Value),
                local?.SizeBytes ?? entry.FileSizeBytes,
                entry.FileSize,
                local?.Md5 ?? entry.Md5,
                entry,
                local != null));
        }

        foreach (var local in localPackages)
        {
            if (remoteFileNames.Contains(local.FileName))
                continue;

            rows.Add(new ServerPackageRow(
                local.FileName,
                local.Version,
                local.Platform,
                local.SizeBytes,
                FileSizeLabel(local.SizeBytes),
                local.Md5,
                null,
                true));
        }

        return rows
            .OrderByDescending(row => row.Version, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Platform, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.FileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private void RenderServerPackageTable(IReadOnlyList<ServerPackageRow> rows)
    {
        var layout = new DetailLayout();
        var table = CreateDetailTable(layout,
            (L("名称", "Name"), 220),
            (L("版本", "Version"), 104),
            (L("大小", "Size"), 92),
            ("MD5", 240),
            (L("平台", "Platform"), 116),
            (L("操作", "Actions"), 108));
        var serverDirectory = _preferencesService.Load().ServerDirectory;

        foreach (var row in rows)
        {
            var size = CreateProfileText(row.SizeBytes is { } sizeBytes
                ? FileSizeLabel(sizeBytes)
                : row.SizeLabel);
            size.Tag = row.SizeBytes ?? -1L;

            var md5 = CreateProfileText(string.IsNullOrWhiteSpace(row.Md5) ? "—" : row.Md5);
            md5.Tag = row.Md5;
            md5.FontFamily = (FontFamily)Resources["ConsoleFont"]!;
            md5.FontSize = 11;

            var download = TableIconButton(LucideIconKind.Download, L("下载服务端", "Download server package"));
            if (row.DownloadEntry is { } entry)
                download.Click += async (_, _) => await DownloadServerPackageAsync(entry);
            else
                download.IsEnabled = false;

            var delete = DetailButton(LucideIconKind.Trash, L("删除服务端包", "Delete server package"),
                row.IsDownloaded ? () => DeleteServerPackageAsync(row.FileName) : null);

            var openDirectory = TableIconButton(LucideIconKind.FolderOpen, L("打开下载目录", "Open package folder"));
            openDirectory.Tag = serverDirectory;
            openDirectory.IsEnabled = row.IsDownloaded;
            openDirectory.Click += OnOpenDirectory;

            AddDetailRow(table,
                GetServerPackageDisplayName(row.FileName),
                row.Version,
                size,
                md5,
                row.Platform,
                Actions(download, delete, openDirectory));
        }

        if (rows.Count == 0)
            AddTableMessage(table, _serverCatalogLoading
                ? L("正在获取服务端列表…", "Loading server packages…")
                : L("暂无服务端包", "No server packages"));

        ServerPackagesTableHost.Content = table;
    }

    private async Task LoadServerPackageCatalogAsync()
    {
        var catalogUrl = _preferencesService.Load().ServerDownloadCatalogUrl;
        if (_serverCatalogLoading ||
            (_serverCatalogLoaded && string.Equals(_loadedServerCatalogUrl, catalogUrl, StringComparison.Ordinal)))
            return;

        _serverCatalogEntries = [];
        _serverCatalogLoaded = false;
        _serverCatalogLoading = true;
        try
        {
            Report("任务开始", "获取服务端版本目录");
            _serverCatalogEntries = await _packages.GetServerDownloadEntriesAsync();
            _loadedServerCatalogUrl = catalogUrl;
            _serverCatalogLoaded = true;
            Report("任务完成", $"加载 {_serverCatalogEntries.Count} 个服务端包");
        }
        catch (Exception ex)
        {
            Report("错误", $"获取服务端版本目录：{ex.Message}");
        }
        finally
        {
            _serverCatalogLoading = false;
            await RefreshServerPackageTableAsync();
        }
    }

    private async Task DownloadServerPackageAsync(ServerDownloadEntry entry)
    {
        await RunAction($"下载服务端 {entry.Version}", async () =>
        {
            var root = _preferencesService.Load().ServerDirectory;
            var fileName = entry.FileName;
            if (fileName.IndexOfAny(['/', '\\']) >= 0 ||
                !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) ||
                !ServerPackageFilePattern.IsMatch(fileName))
                throw new InvalidDataException("目录返回的服务端文件名无效。");

            Directory.CreateDirectory(root);
            var partial = Path.Combine(root, Guid.NewGuid().ToString("N") + ".part");
            try
            {
                await _packages.DownloadByCdnAsync(entry.CdnUrl, partial);
                File.Move(partial, Path.Combine(root, fileName), overwrite: true);
            }
            finally
            {
                File.Delete(partial);
            }

            RefreshVersions();
        }, entry.FileName);
    }

    private async Task DeleteServerPackageAsync(string fileName)
    {
        var serverDirectory = _preferencesService.Load().ServerDirectory;
        await _packages.DeleteServerPackageAsync(serverDirectory, fileName);
        RefreshVersions();
    }

    private static string FormatServerPlatform(string platform)
    {
        var value = platform.Replace("server", "", StringComparison.OrdinalIgnoreCase)
            .Trim(' ', '-', '_');
        if (value.StartsWith("windows", StringComparison.OrdinalIgnoreCase))
            return AddArchitecture("Windows", value["windows".Length..].Trim('-', '_', ' '));
        if (value.StartsWith("win", StringComparison.OrdinalIgnoreCase))
            return AddArchitecture("Windows", value["win".Length..].Trim('-', '_', ' '));
        if (value.StartsWith("linux", StringComparison.OrdinalIgnoreCase))
            return AddArchitecture("Linux", value["linux".Length..].Trim('-', '_', ' '));
        if (value.StartsWith("macos", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("osx", StringComparison.OrdinalIgnoreCase))
            return AddArchitecture("macOS", value[(value.StartsWith("macos", StringComparison.OrdinalIgnoreCase) ? "macos" : "osx").Length..]
                .Trim('-', '_', ' '));
        return value;
    }

    private static string AddArchitecture(string platform, string architecture) =>
        string.IsNullOrWhiteSpace(architecture) ? platform : $"{platform} {architecture}";

    private static string GetServerPackageDisplayName(string fileName)
    {
        var extensionLength = fileName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
            ? ".tar.gz".Length
            : Path.GetExtension(fileName).Length;
        return fileName[..^extensionLength];
    }
}
