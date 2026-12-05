using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface ILauncherUpdateService
{
    string CurrentVersion { get; }

    LauncherPackageKind PackageKind { get; }
    void CancelPendingUpdate() { }

    Task<LauncherUpdateCheckResult> CheckLatestAsync(
        GitHubProxyKind proxy,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default);

    Task PrepareAndLaunchUpdateAsync(
        LauncherUpdateCheckResult update,
        GitHubProxyKind proxy,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);

    Task PrepareAndLaunchUpdateAsync(LauncherUpdateCheckResult update, GitHubProxyKind proxy, IProgress<double>? progress,
        CancellationToken cancellationToken, IProgress<DownloadProgress>? transfer) =>
        PrepareAndLaunchUpdateAsync(update, proxy, progress, cancellationToken);
}
