using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using LauncherGo.Abstractions.Services;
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
        bool IsDownloaded,
        string? InstallDirectory)
    {
        public string DisplayName => DownloadEntry == null && !IsDownloaded ? "Vintage Story " + Version : GetServerPackageDisplayName(FileName);
    }

    private sealed record Md5CacheEntry(long SizeBytes, DateTime LastWriteTimeUtc, string Md5);

    private readonly SemaphoreSlim _serverPackageRefreshGate = new(1, 1);
    private readonly Dictionary<string, Md5CacheEntry> _serverPackageMd5Cache = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<ServerDownloadEntry> _serverCatalogEntries = [];
    private string? _loadedServerCatalogUrl;
    private string? _serverCatalogError;
    private string? _serverPackageReadError;
    private int _serverPackageRefreshRequest;
    private bool _serverCatalogLoaded;
    private bool _serverCatalogLoading;
    private readonly DetailLayout _versionTableLayout = new() { Hidden = { 3, 6 } };
    private readonly DetailLayout _stratumTableLayout = new() { Hidden = { 4, 6 } };
    private IReadOnlyList<StratumRelease> _stratumReleases = [];
    private bool _stratumCatalogLoaded;
    private bool _stratumCatalogLoading;
    private string? _stratumCatalogError;
    private IReadOnlyList<ServerPackageRow> _versionRows = [];

    private async Task RefreshServerPackageTableAsync()
    {
        var request = Interlocked.Increment(ref _serverPackageRefreshRequest);
        await _serverPackageRefreshGate.WaitAsync();
        try
        {
            if (request != Volatile.Read(ref _serverPackageRefreshRequest))
                return;

            var serverDirectory = _preferencesService.Load().ServerDirectory;
            var (localPackages, installed) = await Task.Run(() => (ReadLocalServerPackages(serverDirectory), _packages.GetInstalledVanillaDirectories(serverDirectory)));
            if (request != Volatile.Read(ref _serverPackageRefreshRequest))
                return;

            _versionRows = CreateServerPackageRows(localPackages, installed);
            _serverPackageReadError = null;
            RenderServerPackageTable();
        }
        catch (Exception ex)
        {
            _serverPackageReadError = L("读取本地服务端包失败", "Could not read local packages") + " · " + ex.Message;
            _versionRows = [];
            RenderServerPackageTable();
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
            var platform = match.Groups["platform"].Value;
            if (!ServerDownloadEntry.IsCurrentPlatform(platform)) continue;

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
                FormatServerPlatform(platform),
                info.Length,
                cached.Md5));
        }

        foreach (var stalePath in _serverPackageMd5Cache.Keys.Where(path => !currentFiles.Contains(path)).ToArray())
            _serverPackageMd5Cache.Remove(stalePath);

        return packages;
    }

    private IReadOnlyList<ServerPackageRow> CreateServerPackageRows(IReadOnlyList<LocalServerPackage> localPackages,
        IReadOnlyDictionary<string, string> installed)
    {
        var localByName = localPackages.ToDictionary(package => package.FileName, StringComparer.OrdinalIgnoreCase);
        var remoteFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<ServerPackageRow>();

        foreach (var entry in _serverCatalogEntries)
        {
            if (entry.FileName.IndexOfAny(['/', '\\']) >= 0 ||
                !string.Equals(Path.GetFileName(entry.FileName), entry.FileName, StringComparison.Ordinal))
                continue;

            var match = ServerPackageFilePattern.Match(entry.FileName);
            if (!match.Success)
                continue;

            var platform = match.Groups["platform"].Value;
            if (!ServerDownloadEntry.IsCurrentPlatform(platform)) continue;

            if (!remoteFileNames.Add(entry.FileName))
                continue;

            localByName.TryGetValue(entry.FileName, out var local);
            rows.Add(new ServerPackageRow(
                entry.FileName,
                entry.Version,
                FormatServerPlatform(platform),
                local?.SizeBytes ?? entry.FileSizeBytes,
                entry.FileSize,
                local?.Md5 ?? entry.Md5,
                entry,
                local != null, installed.GetValueOrDefault(entry.Version)));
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
                true, installed.GetValueOrDefault(local.Version)));
        }

        var listedVersions = rows.Select(row => row.Version).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (version, directory) in installed.Where(item => !listedVersions.Contains(item.Key)))
            rows.Add(new(version, version, FormatServerPlatform(ServerDownloadEntry.CurrentPlatform), null, "—", "", null, false, directory));

        return rows
            .OrderByDescending(row => row.Version, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Platform, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.FileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private void OnVersionSearch(object? sender, TextChangedEventArgs e) => RenderServerPackageTable();

    private bool StratumTab => VersionTabs.SelectedIndex == 1;
    private void OnVersionTabChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.Source != VersionTabs || ServerPackagesTableHost == null) return;
        ServerPackagesScrollViewer.Offset = default;
        RenderServerPackageTable();
        if (VersionsPage.IsVisible) _ = LoadVersionCatalogAsync();
    }

    private async void OnRefreshVersionCatalog(object? sender, RoutedEventArgs e)
    {
        if (StratumTab) _stratumCatalogLoaded = false;
        else _serverCatalogLoaded = false;
        RefreshVersions();
        await LoadVersionCatalogAsync();
    }

    private Task LoadVersionCatalogAsync() => StratumTab ? LoadStratumCatalogAsync() : LoadServerPackageCatalogAsync();

    private async Task LoadStratumCatalogAsync()
    {
        if (_stratumCatalogLoaded || _stratumCatalogLoading) return;
        _stratumCatalogLoading = true;
        _stratumCatalogError = null;
        RenderServerPackageTable();
        try
        {
            _stratumReleases = await Stratum.GetReleasesAsync(_networkLifetime.Token);
            _stratumCatalogLoaded = true;
        }
        catch (OperationCanceledException) when (_networkLifetime.IsCancellationRequested) { }
        catch (Exception ex) { _stratumCatalogError = L("获取 Stratum 发行列表失败", "Could not load Stratum releases") + " · " + ex.Message; }
        finally { _stratumCatalogLoading = false; RenderServerPackageTable(); }
    }

    private void RenderStratumPackages(string query)
    {
        var table = CreateDetailTable(_stratumTableLayout, (L("构建", "Build"), 226), (L("游戏版本", "Game version"), 110),
            (L("发行通道", "Channel"), 104), (L("大小", "Size"), 94), (L("平台", "Platform"), 104),
            (L("状态", "Status"), 92), (L("目录", "Directory"), 200), (L("操作", "Actions"), 90));
        var installed = _stratumBuilds.ToDictionary(b => b.Build);
        var remote = _stratumReleases.DistinctBy(r => r.Build).ToDictionary(r => r.Build);
        foreach (var build in installed.Keys.Union(remote.Keys))
        {
            installed.TryGetValue(build, out var local);
            remote.TryGetValue(build, out var release);
            var version = local?.BaseVersion ?? release!.BaseVersion;
            var platform = FormatServerPlatform(release?.Platform ?? (OperatingSystem.IsWindows() ? "win-x64" : "linux-x64"));
            string channel = release == null ? "—" : release.Prerelease ? L("预发行", "Prerelease") : L("稳定版", "Stable");
            string state = local != null ? L("已安装", "Installed") : release is { SupportsPreparation: false }
                ? L("旧版安装器", "Legacy installer") : L("可下载", "Available");
            if (!string.Join(' ', "Stratum", build, version, platform, channel, state).Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            Button action;
            if (local != null)
                action = DeleteButton(L("删除 Stratum 构建", "Remove Stratum build"), build, async () =>
                {
                    await Stratum.RemoveBuildAsync(build, _networkLifetime.Token);
                    RefreshVersions();
                });
            else if (release is { SupportsPreparation: false })
            {
                action = TableIconButton(LucideIconKind.ExternalLink, L("此构建缺少独立安装接口，查看上游发行页", "Legacy bootstrap. Open the upstream release page"));
                action.Click += (_, _) => OpenPath("https://github.com/StratumServer/Stratum/releases/tag/v" + build);
            }
            else
            {
                var key = "stratum:" + build;
                action = VersionDownloadButton(key, L("安装 Stratum 构建", "Install Stratum build"), () =>
                    RunDownloadAsync(key, "Stratum · " + build, async progress =>
                    {
                        await Task.Run(() => Stratum.InstallReleaseAsync(release!, _networkLifetime.Token, progress));
                        RefreshVersions();
                    }));
            }
            var size = CreateProfileText(release == null ? "—" : FileSizeLabel(release.SizeBytes));
            size.Tag = release?.SizeBytes ?? -1L;
            AddDetailRow(table, build, version, channel, size, platform, state,
                local == null ? CreateProfileText("—") : DirectoryCell(local.Directory, local.Directory), Actions(action));
        }
        if (_stratumCatalogLoading) AddTableMessage(table, L("正在获取 Stratum 发行列表…", "Loading Stratum releases…"));
        else if (_stratumCatalogError != null) AddTableMessage(table, _stratumCatalogError);
        else if (table.RowDefinitions.Count == 1) AddTableMessage(table, L("没有匹配的 Stratum 构建", "No matching Stratum builds"));
        ServerPackagesTableHost.Content = table;
    }

    private Button VersionDownloadButton(string key, string label, Func<Task> download)
    {
        var button = TableIconButton(LucideIconKind.Download, label);
        button.Width = 72;
        button.Click += async (_, _) => await download();
        WatchDownloadButton(button, key, showText: true, percentOnly: true);
        return button;
    }

    private void RenderServerPackageTable()
    {
        if (ServerPackagesTableHost == null) return;
        ImportServerPackageButton.IsVisible = !StratumTab;
        ImportStratumFolder.IsVisible = ImportStratumZip.IsVisible = StratumTab;
        RefreshVersionCatalog.IsEnabled = !(StratumTab ? _stratumCatalogLoading : _serverCatalogLoading);
        var query = VersionSearch.Text?.Trim() ?? "";
        if (StratumTab) { RenderStratumPackages(query); return; }
        var rows = _versionRows.Where(row => row.FileName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || row.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || row.Version.Contains(query, StringComparison.OrdinalIgnoreCase)
            || row.Platform.Contains(query, StringComparison.OrdinalIgnoreCase)
            || row.Md5.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        var table = CreateDetailTable(_versionTableLayout,
            (L("名称", "Name"), 260),
            (L("版本", "Version"), 104),
            (L("大小", "Size"), 92),
            ("MD5", 220),
            (L("平台", "Platform"), 116),
            (L("状态", "Status"), 92),
            (L("目录", "Directory"), 320),
            (L("操作", "Actions"), 90));
        var serverDirectory = _preferencesService.Load().ServerDirectory;

        foreach (var row in rows)
        {
            var size = CreateProfileText(row.SizeBytes is { } sizeBytes
                ? FileSizeLabel(sizeBytes)
                : row.SizeLabel);
            size.Tag = row.SizeBytes ?? -1L;

            var name = CopyCell(CreateProfileText(row.DisplayName), L("复制名称", "Copy name"));

            var md5Text = CreateProfileText(string.IsNullOrWhiteSpace(row.Md5) ? "—" : row.Md5);
            md5Text.Tag = row.Md5;
            md5Text.FontFamily = (FontFamily)this.FindResource("ConsoleFont")!;
            md5Text.FontSize = 11;
            var md5 = CopyCell(md5Text, L("复制 MD5", "Copy MD5"));

            Control packageAction;
            if (row.IsDownloaded)
            {
                packageAction = DeleteButton(L("删除服务端包", "Delete server package"), row.FileName,
                    () => DeleteServerPackageAsync(row.FileName));
            }
            else if (row.DownloadEntry is { } entry)
            {
                packageAction = VersionDownloadButton("vanilla:" + row.FileName, L("下载服务端", "Download server package"),
                    () => DownloadServerPackageAsync(entry));
            }
            else
            {
                var open = TableIconButton(LucideIconKind.FolderOpen, L("打开安装目录", "Open installation folder"));
                open.Tag = row.InstallDirectory;
                open.Click += OnOpenDirectory;
                packageAction = open;
            }

            var path = row.InstallDirectory ?? (row.IsDownloaded ? serverDirectory : null);
            Control directory = path == null ? CreateProfileText("—", 0.6) : DirectoryCell(path, path);

            AddDetailRow(table,
                name,
                row.Version,
                size,
                md5,
                row.Platform,
                row.InstallDirectory != null ? L("已安装", "Installed") : row.IsDownloaded ? L("已下载", "Downloaded") : L("可下载", "Available"),
                directory,
                Actions(packageAction));
        }

        if (_serverPackageReadError is { } localError) AddTableMessage(table, localError);
        if (_serverCatalogError is { } catalogError) AddTableMessage(table, catalogError);
        if (rows.Length == 0 && _serverPackageReadError == null && _serverCatalogError == null)
            AddTableMessage(table, _serverCatalogLoading
                ? L("正在获取服务端列表…", "Loading server packages…")
                : query.Length > 0 ? L("没有匹配的服务端包", "No matching packages") : L("暂无服务端包", "No server packages"));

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
        _serverCatalogError = null;
        RenderServerPackageTable();
        try
        {
            _serverCatalogEntries = await _packages.GetServerDownloadEntriesAsync(_networkLifetime.Token);
            _loadedServerCatalogUrl = catalogUrl;
            _serverCatalogLoaded = true;
        }
        catch (Exception ex)
        {
            _serverCatalogError = L("获取服务端版本目录失败", "Could not load the server catalog") + " · " + ex.Message;
        }
        finally
        {
            _serverCatalogLoading = false;
            await RefreshServerPackageTableAsync();
        }
    }

    private async Task DownloadServerPackageAsync(ServerDownloadEntry entry)
    {
        await RunDownloadAsync("vanilla:" + entry.FileName, "Vintage Story · " + entry.Version, async progress =>
        {
            var root = _preferencesService.Load().ServerDirectory;
            var fileName = entry.FileName;
            if (fileName.IndexOfAny(['/', '\\']) >= 0 ||
                !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) ||
                !ServerPackageFilePattern.IsMatch(fileName))
                throw new InvalidDataException(L("目录返回的服务端文件名无效。", "The catalog returned an invalid server filename."));

            Directory.CreateDirectory(root);
            var partial = Path.Combine(root, Guid.NewGuid().ToString("N") + ".part");
            try
            {
                await _packages.DownloadByCdnAsync(entry.CdnUrl, partial, null, _networkLifetime.Token, progress);
                File.Move(partial, Path.Combine(root, fileName), overwrite: true);
            }
            finally
            {
                File.Delete(partial);
            }

            RefreshVersions();
        }, expectedSize: entry.FileSizeBytes);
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
