using System.Text.Json;
using System.Text.Json.Nodes;
using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public sealed record StratumBuildInfo(string Build, string BaseVersion, string Directory);
public sealed record StratumRelease(string Build, string BaseVersion, string Platform, bool Prerelease, long SizeBytes,
    string AssetUrl, string DownloadUrl, string Digest, bool SupportsPreparation);
public sealed record StratumConfigFile(string FileName, string? Original, JsonObject Settings, string? Error = null);

public interface IStratumService
{
    IReadOnlyList<StratumBuildInfo> GetBuilds();
    Task RemoveBuildAsync(string build, CancellationToken token);
    Task<IReadOnlyList<StratumRelease>> GetReleasesAsync(CancellationToken token);
    Task<string> InstallAsync(string? source, CancellationToken token = default, IProgress<DownloadProgress>? transfer = null);
    Task<string> InstallReleaseAsync(StratumRelease release, CancellationToken token, IProgress<DownloadProgress>? transfer = null);
    Task<InstanceProfile> SwitchAsync(string id, ServerEngine engine, string version, string build, bool hideBanner, CancellationToken token, string? name = null);
    StratumConfigFile ReadConfig(InstanceProfile profile, string fileName);
    StratumConfigFile SaveConfig(InstanceProfile profile, StratumConfigFile file);
    IAsyncEnumerable<JsonElement> ReadMetricsAsync(int gamePid, CancellationToken token);
}
