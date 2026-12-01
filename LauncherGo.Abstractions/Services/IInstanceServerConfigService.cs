using LauncherGo.Domains.Models;

namespace LauncherGo.Abstractions.Services;

public interface IInstanceServerConfigService
{
    Task<ServerCommonSettings> LoadServerSettingsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default);

    async Task<int> LoadPortAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
        (await LoadServerSettingsAsync(profile, cancellationToken)).Port;

    Task<WorldSettings> LoadWorldSettingsAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorldRuleValue>> LoadWorldRulesAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default);

    async Task<WorldConfigurationOptions> LoadWorldOptionsAsync(InstanceProfile profile, CancellationToken cancellationToken = default) =>
        new(await LoadWorldRulesAsync(profile, cancellationToken), WorldConfigurationOptions.VanillaPlayStyles);

    Task SaveSettingsAsync(
        InstanceProfile profile,
        ServerCommonSettings serverSettings,
        WorldSettings worldSettings,
        IReadOnlyList<WorldRuleValue> rules,
        CancellationToken cancellationToken = default);

    Task<string> LoadRawJsonAsync(
        InstanceProfile profile,
        CancellationToken cancellationToken = default);

    Task SaveRawJsonAsync(
        InstanceProfile profile,
        string json,
        CancellationToken cancellationToken = default);

    Task ImportRawJsonAsync(
        InstanceProfile profile,
        string jsonFilePath,
        CancellationToken cancellationToken = default);
}
