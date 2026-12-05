using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Services.Downloads;
using LauncherGo.Services.Paths;

namespace LauncherGo.Services;

public sealed class LauncherUpdateService : ILauncherUpdateService, IDisposable
{
    private const string Repository = "vscn-studio/LauncherGo";
    private static readonly HttpClient HttpClient = CreateHttpClient();
    private static readonly HttpRangeFileDownloader FileDownloader = new(HttpClient);
    private readonly ILauncherPreferencesService _preferencesService;
    private Process? _waitingUpdater;

    public LauncherUpdateService(ILauncherPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;
        CacheMaintenance.Request(Path.Combine(LauncherPathHelper.AppRoot, "updates"), CacheKind.Update);
    }

    public string CurrentVersion => ReadCurrentVersion();

    public LauncherPackageKind PackageKind => DetectPackageKind();

    public async Task<LauncherUpdateCheckResult> CheckLatestAsync(
        GitHubProxyKind proxy,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default)
    {
        var endpoint = includePrerelease
            ? $"https://api.github.com/repos/{Repository}/releases?per_page=100"
            : $"https://api.github.com/repos/{Repository}/releases/latest";
        var apiUrl = BuildProxyUrl(endpoint, proxy);
        using var response = await HttpClient.GetAsync(apiUrl, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        GitHubReleaseDto release;
        if (includePrerelease)
        {
            var releases = await JsonSerializer.DeserializeAsync<List<GitHubReleaseDto>>(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false)
                ?? [];
            release = SelectNewestRelease(releases)
                ?? throw new InvalidOperationException(ServiceMessages.Get("UpdateGitHubDidNotReturnAnAvailableRelease"));
        }
        else
        {
            release = await JsonSerializer.DeserializeAsync<GitHubReleaseDto>(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false)
                ?? throw new InvalidOperationException(ServiceMessages.Get("UpdateGitHubReturnedEmptyReleaseInformation"));
        }

        var releaseModel = new LauncherUpdateRelease
        {
            TagName = release.TagName ?? string.Empty,
            Name = release.Name ?? release.TagName ?? string.Empty,
            Body = RemoveProxyPrefix(release.Body ?? string.Empty, proxy),
            HtmlUrl = release.HtmlUrl ?? string.Empty,
            IsPrerelease = release.Prerelease,
            PublishedAtUtc = release.PublishedAt,
            Assets = (release.Assets ?? [])
                .Where(asset => !string.IsNullOrWhiteSpace(asset.Name) && !string.IsNullOrWhiteSpace(asset.BrowserDownloadUrl))
                .Select(asset => new LauncherUpdateAsset
                {
                    Name = asset.Name!,
                    DownloadUrl = BuildProxyUrl(asset.BrowserDownloadUrl!, proxy),
                    Size = asset.Size,
                    Digest = asset.Digest ?? string.Empty
                })
                .ToList()
        };

        var current = CurrentVersion;
        var latest = NormalizeVersion(releaseModel.TagName);
        var isAvailable = CompareVersions(latest, current) > 0;
        var package = SelectUpdatePackage(releaseModel.Assets, PackageKind);
        return new LauncherUpdateCheckResult
        {
            Release = releaseModel,
            CurrentVersion = current,
            LatestVersion = latest,
            PackageKind = package.Kind,
            SelectedAsset = package.Asset,
            IsUpdateAvailable = isAvailable
        };
    }

    private static GitHubReleaseDto? SelectNewestRelease(IEnumerable<GitHubReleaseDto> releases) =>
        releases
            .Where(static release => !release.Draft && !string.IsNullOrWhiteSpace(release.TagName))
            .OrderByDescending(static release => release.PublishedAt ?? release.CreatedAt ?? DateTimeOffset.MinValue)
            .FirstOrDefault();

    internal static string? SelectNewestReleaseTag(IEnumerable<LauncherReleaseCandidate> releases) =>
        releases
            .Where(static release => !release.IsDraft && !string.IsNullOrWhiteSpace(release.TagName))
            .OrderByDescending(static release => release.PublishedAtUtc ?? release.CreatedAtUtc ?? DateTimeOffset.MinValue)
            .Select(static release => release.TagName)
            .FirstOrDefault();

    public Task PrepareAndLaunchUpdateAsync(LauncherUpdateCheckResult update, GitHubProxyKind proxy, IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) => PrepareAndLaunchUpdateAsync(update, proxy, progress, cancellationToken, null);

    public async Task PrepareAndLaunchUpdateAsync(
        LauncherUpdateCheckResult update,
        GitHubProxyKind proxy,
        IProgress<double>? progress,
        CancellationToken cancellationToken,
        IProgress<DownloadProgress>? transfer)
    {
        if (!update.IsUpdateAvailable)
            throw new InvalidOperationException(ServiceMessages.Get("UpdateTheLatestVersionIsAlreadyInstalled"));

        var asset = update.SelectedAsset ?? throw new InvalidOperationException(
            ServiceMessages.Format("UpdateNoUpdatePackageWasFoundForThis", update.PackageKind));
        var cacheRoot = Path.Combine(LauncherPathHelper.AppRoot, "updates");
        var updateRoot = Path.Combine(cacheRoot, WorkspacePathHelper.SanitizeFileName(update.LatestVersion) + "-" + Guid.NewGuid().ToString("N"));
        using var updateLease = await Task.Run(() =>
        {
            using var gate = CacheDirectoryLease.EnterRoot(cacheRoot, wait: true, cancellationToken);
            Directory.CreateDirectory(updateRoot);
            return CacheDirectoryLease.Acquire(updateRoot);
        }, cancellationToken).ConfigureAwait(false);
        CacheMaintenance.Request(cacheRoot, CacheKind.Update);
        var fileName = Path.GetFileName(asset.Name);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidDataException(ServiceMessages.Get("UpdateInvalidUpdateFileName"));
        var assetPath = Path.Combine(updateRoot, fileName);

        var preferences = _preferencesService.Load();
        await FileDownloader.DownloadAsync(
            asset.DownloadUrl,
            assetPath,
            new HttpRangeFileDownloadOptions
            {
                EnableRangeRequests = preferences.EnableChunkedDownloads,
                SegmentCount = preferences.DownloadChunkCount,
                MaxConcurrentDownloads = preferences.DownloadThreadCount
            },
            progress,
            cancellationToken, transfer).ConfigureAwait(false);
        transfer?.Report(DownloadProgress.Preparing);
        await VerifyDigestAsync(assetPath, asset.Digest, cancellationToken).ConfigureAwait(false);

        if (update.PackageKind is LauncherPackageKind.LinuxPortable or LauncherPackageKind.LinuxDebian)
        {
            using var folder = Process.Start(new ProcessStartInfo("xdg-open") { UseShellExecute = false, ArgumentList = { updateRoot } });
            return;
        }

        var scriptPath = Path.Combine(updateRoot, "apply-update.ps1");
        await File.WriteAllTextAsync(scriptPath, BuildUpdateScript(), cancellationToken).ConfigureAwait(false);
        var processPath = Environment.ProcessPath ?? throw new InvalidOperationException(ServiceMessages.Get("UpdateCouldNotDetermineTheApplicationPath"));
        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -ParentProcessId {Environment.ProcessId} -Asset \"{assetPath}\" -Kind \"{update.PackageKind}\" -InstallDir \"{AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)}\" -Executable \"{processPath}\""
        };
        var updater = Process.Start(startInfo) ?? throw new InvalidOperationException(ServiceMessages.Get("UpdateCouldNotStartTheUpdater"));
        // Keep our lease until the updater has acquired its own, before the UI exits.
        try
        {
            var deadline = DateTimeOffset.UtcNow.AddSeconds(15);
            while (!File.Exists(Path.Combine(updateRoot, ".updater-ready")))
            {
                if (updater.HasExited || DateTimeOffset.UtcNow >= deadline)
                    throw new InvalidOperationException(ServiceMessages.Get("UpdateTheUpdaterCouldNotOpenTheUpdate"));
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
            CancelUpdater(Interlocked.Exchange(ref _waitingUpdater, updater));
        }
        catch
        {
            CancelUpdater(updater);
            throw;
        }

    }

    internal static LauncherPackageKind DetectPackageKind(string? baseDirectory = null)
    {
        var root = baseDirectory ?? AppContext.BaseDirectory;
        var executable = Environment.ProcessPath ?? string.Empty;
        var markerPath = Path.Combine(root, "launchergo-package-kind.txt");
        if (File.Exists(markerPath) && Enum.TryParse<LauncherPackageKind>(File.ReadAllText(markerPath).Trim(), true, out var markedKind))
            return markedKind;
        if (File.Exists(Path.Combine(root, "unins000.exe")) || File.Exists(Path.Combine(root, "unins001.exe")))
        {
            var hasSymbols = Directory.EnumerateFiles(root, "*.pdb", SearchOption.TopDirectoryOnly).Any();
            return hasSymbols ? LauncherPackageKind.Installer : LauncherPackageKind.SmallInstaller;
        }

        if (File.Exists(Path.Combine(root, "coreclr.dll")) || File.Exists(Path.Combine(root, "hostfxr.dll")))
            return LauncherPackageKind.SmallPackage;
        return executable.EndsWith("LauncherGo.App.exe", StringComparison.OrdinalIgnoreCase)
            ? LauncherPackageKind.Portable
            : LauncherPackageKind.Unknown;
    }

    internal static (LauncherPackageKind Kind, LauncherUpdateAsset? Asset) SelectUpdatePackage(
        IReadOnlyList<LauncherUpdateAsset> assets, LauncherPackageKind installed)
    {
        LauncherUpdateAsset? Find(LauncherPackageKind kind)
        {
            var prefix = kind switch
            {
                LauncherPackageKind.LinuxPortable => "LauncherGo-portable-",
                LauncherPackageKind.LinuxDebian => "launchergo_",
                LauncherPackageKind.Installer => "LauncherGo-Setup-",
                LauncherPackageKind.SmallInstaller => "LauncherGo-Small-Setup-",
                LauncherPackageKind.Portable => "LauncherGo-portable-",
                LauncherPackageKind.SmallPackage => "LauncherGo-small-package-",
                _ => null
            };
            if (prefix == null) return null;
            var suffix = kind switch
            {
                LauncherPackageKind.LinuxPortable => "-linux-x64.tar.gz",
                LauncherPackageKind.LinuxDebian => "_amd64.deb",
                LauncherPackageKind.Installer or LauncherPackageKind.SmallInstaller => ".exe",
                _ => ".zip"
            };
            return assets.FirstOrDefault(asset => asset.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                                                 asset.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }

        var exact = Find(installed);
        if (exact != null) return (installed, exact);
        return installed switch
        {
            LauncherPackageKind.SmallInstaller => (LauncherPackageKind.Installer, Find(LauncherPackageKind.Installer)),
            LauncherPackageKind.SmallPackage => (LauncherPackageKind.Portable, Find(LauncherPackageKind.Portable)),
            _ => (installed, null)
        };
    }

    internal static string BuildProxyUrl(string url, GitHubProxyKind proxy)
    {
        var prefix = proxy switch
        {
            GitHubProxyKind.GhProxy => "https://gh-proxy.com/",
            GitHubProxyKind.GhProxyV6 => "https://v6.gh-proxy.com/",
            GitHubProxyKind.GhProxyHk => "https://hk.gh-proxy.com/",
            GitHubProxyKind.GhProxyCdn => "https://cdn.gh-proxy.com/",
            GitHubProxyKind.GhProxyEdgeOne => "https://edgeone.gh-proxy.com/",
            _ => string.Empty
        };
        return prefix + url;
    }

    private static string RemoveProxyPrefix(string body, GitHubProxyKind proxy)
    {
        var prefix = BuildProxyUrl(string.Empty, proxy);
        return string.IsNullOrWhiteSpace(prefix) ? body : body.Replace(prefix, string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task VerifyDigestAsync(string path, string digest, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(digest))
            return;
        var parts = digest.Split(':', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !parts[0].Equals("sha256", StringComparison.OrdinalIgnoreCase))
            return;
        await using var stream = File.OpenRead(path);
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken)).ToLowerInvariant();
        if (!actual.Equals(parts[1], StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(ServiceMessages.Get("UpdateTheUpdatePackageFailedSHAVerification"));
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("LauncherGo", ReadCurrentVersion()));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    internal static string ReadCurrentVersion()
    {
        var entry = Assembly.GetEntryAssembly();
        var value = entry?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(value)) return NormalizeVersion(value);
        try { return NormalizeVersion(FileVersionInfo.GetVersionInfo(Environment.ProcessPath ?? string.Empty).ProductVersion ?? "0.0.0"); }
        catch { return "0.0.0"; }
    }

    internal static string NormalizeVersion(string? value)
    {
        var text = (value ?? string.Empty).Trim().TrimStart('v', 'V');
        var metadata = text.IndexOf('+');
        return metadata >= 0 ? text[..metadata] : text;
    }

    internal static int CompareVersions(string left, string right)
    {
        var leftParts = SplitSemanticVersion(left);
        var rightParts = SplitSemanticVersion(right);
        var coreComparison = CompareNumericIdentifiers(leftParts.Core, rightParts.Core);
        if (coreComparison != 0) return coreComparison;

        if (leftParts.Prerelease.Count == 0 && rightParts.Prerelease.Count == 0) return 0;
        if (leftParts.Prerelease.Count == 0) return 1;
        if (rightParts.Prerelease.Count == 0) return -1;

        for (var i = 0; i < Math.Max(leftParts.Prerelease.Count, rightParts.Prerelease.Count); i++)
        {
            if (i >= leftParts.Prerelease.Count) return -1;
            if (i >= rightParts.Prerelease.Count) return 1;

            var leftIdentifier = leftParts.Prerelease[i];
            var rightIdentifier = rightParts.Prerelease[i];
            var leftIsNumber = long.TryParse(leftIdentifier, out var leftNumber);
            var rightIsNumber = long.TryParse(rightIdentifier, out var rightNumber);
            if (leftIsNumber && rightIsNumber)
            {
                if (leftNumber != rightNumber) return leftNumber.CompareTo(rightNumber);
                continue;
            }
            if (leftIsNumber != rightIsNumber) return leftIsNumber ? -1 : 1;

            var identifierComparison = string.Compare(leftIdentifier, rightIdentifier, StringComparison.Ordinal);
            if (identifierComparison != 0) return identifierComparison;
        }
        return 0;
    }

    private static (IReadOnlyList<string> Core, IReadOnlyList<string> Prerelease) SplitSemanticVersion(string value)
    {
        var normalized = NormalizeVersion(value);
        var separator = normalized.IndexOf('-');
        var core = separator >= 0 ? normalized[..separator] : normalized;
        var prerelease = separator >= 0 ? normalized[(separator + 1)..] : string.Empty;
        return (
            core.Split('.', StringSplitOptions.RemoveEmptyEntries),
            prerelease.Split('.', StringSplitOptions.RemoveEmptyEntries));
    }

    private static int CompareNumericIdentifiers(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        for (var i = 0; i < Math.Max(left.Count, right.Count); i++)
        {
            _ = long.TryParse(i < left.Count ? left[i] : "0", out var leftNumber);
            _ = long.TryParse(i < right.Count ? right[i] : "0", out var rightNumber);
            if (leftNumber != rightNumber) return leftNumber.CompareTo(rightNumber);
        }
        return 0;
    }

    public void CancelPendingUpdate() => CancelUpdater(Interlocked.Exchange(ref _waitingUpdater, null));

    private static void CancelUpdater(Process? updater)
    {
        if (updater == null) return;
        using (updater)
        {
            try { if (!updater.HasExited) updater.Kill(); }
            catch (InvalidOperationException) when (updater.HasExited) { }
        }
    }

    public void Dispose() => Interlocked.Exchange(ref _waitingUpdater, null)?.Dispose();

    internal static string BuildUpdateScript() => """
param([int]$ParentProcessId, [string]$Asset, [string]$Kind, [string]$InstallDir, [string]$Executable)
$ErrorActionPreference = 'Stop'
$updateLease = $null
try {
  $updateLease = [System.IO.File]::Open((Join-Path $PSScriptRoot '.use-lock'), [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::Read)
  [System.IO.File]::WriteAllText((Join-Path $PSScriptRoot '.updater-ready'), 'ready')
  Wait-Process -Id $ParentProcessId -ErrorAction SilentlyContinue
  if (Get-Process -Id $ParentProcessId -ErrorAction SilentlyContinue) { throw 'LauncherGo did not exit; update cancelled.' }
  Start-Sleep -Milliseconds 500
  if ($Kind -eq 'Installer' -or $Kind -eq 'SmallInstaller') {
    Start-Process -FilePath $Asset -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -Wait
  } else {
    $stage = Join-Path $PSScriptRoot 'stage'
    Expand-Archive -LiteralPath $Asset -DestinationPath $stage -Force
    Copy-Item -Path (Join-Path $stage '*') -Destination $InstallDir -Recurse -Force
  }
  Remove-Item -LiteralPath $Asset -Force -ErrorAction SilentlyContinue
  Start-Process -FilePath $Executable
} catch {
  Add-Content -LiteralPath (Join-Path $PSScriptRoot 'update-error.log') -Value $_
  if (-not (Get-Process -Id $ParentProcessId -ErrorAction SilentlyContinue)) { Start-Process -FilePath $Executable }
} finally {
  if ($null -ne $updateLease) { $updateLease.Dispose() }
}
""";

    private sealed class GitHubReleaseDto
    {
        [JsonPropertyName("tag_name")] public string? TagName { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("body")] public string? Body { get; set; }
        [JsonPropertyName("html_url")] public string? HtmlUrl { get; set; }
        [JsonPropertyName("prerelease")] public bool Prerelease { get; set; }
        [JsonPropertyName("draft")] public bool Draft { get; set; }
        [JsonPropertyName("published_at")] public DateTimeOffset? PublishedAt { get; set; }
        [JsonPropertyName("created_at")] public DateTimeOffset? CreatedAt { get; set; }
        [JsonPropertyName("assets")] public List<GitHubAssetDto>? Assets { get; set; }
    }

    private sealed class GitHubAssetDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("browser_download_url")] public string? BrowserDownloadUrl { get; set; }
        [JsonPropertyName("size")] public long Size { get; set; }
        [JsonPropertyName("digest")] public string? Digest { get; set; }
    }
}

internal sealed class LauncherReleaseCandidate
{
    public string TagName { get; init; } = string.Empty;
    public bool IsPrerelease { get; init; }
    public bool IsDraft { get; init; }
    public DateTimeOffset? PublishedAtUtc { get; init; }
    public DateTimeOffset? CreatedAtUtc { get; init; }
}
