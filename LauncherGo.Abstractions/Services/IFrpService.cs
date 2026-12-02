using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IFrpService
{
    IReadOnlyList<FrpProfile> GetProfiles();
    FrpProfile AddProfile(string name, string? configPath = null);
    void UpdateProfile(FrpProfile original, FrpProfile updated);
    Task RemoveProfileAsync(Guid id, CancellationToken token = default);
    string ResolvePath(string path);
    void UpdateConfigFile(string path, string expected, string updated);
    FrpRuntimeStatus GetCurrentStatus(Guid id);
    Task<bool> StartAsync(Guid id, CancellationToken token = default);
    Task StopAsync(Guid id, CancellationToken token = default);
}
