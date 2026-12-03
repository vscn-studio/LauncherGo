using System.Collections.Concurrent;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal sealed class RobotFleet(ILauncherGoExtensionApi api) : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, RobotService> _instances = new(StringComparer.OrdinalIgnoreCase);
    private readonly RobotService _shared = new(api);

    public RobotService ForProfile(string? profileId) => profileId == null ? _shared :
        _instances.GetOrAdd(profileId, id => new RobotService(api, id, async token =>
        {
            var legacy = await _shared.LoadSettingsAsync(token);
            return legacy with
            {
                Enabled = false, AutoStart = false, AccessToken = "", DatabasePath = "",
                BoundGroupIds = [], SuperUsers = [], Ai = new(),
                ProfileBindings = legacy.ProfileBindings.Where(b => b.ProfileId.Equals(id, StringComparison.OrdinalIgnoreCase)).ToArray()
            };
        }));

    public async Task StartAsync(CancellationToken token)
    {
        var bots = api.Instances.GetProfiles().Select(p => ForProfile(p.Id)).Prepend(_shared);
        foreach (var bot in bots)
        {
            try
            {
                var settings = await bot.LoadSettingsAsync(token);
                if (settings.Enabled && settings.AutoStart) await bot.StartAsync(settings, token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                api.Log($"{bot.ProfileId ?? "OneBot"} · {ex.Message}", "Error");
            }
        }
    }

    public async Task<bool> SupportsProfileAsync(string profileId, CancellationToken token)
    {
        var dedicated = ForProfile(profileId);
        var settings = await (dedicated.HasSettings ? dedicated : _shared).LoadSettingsAsync(token);
        return settings.Enabled &&
               settings.ProfileBindings.Any(b => b.ProfileId.Equals(profileId, StringComparison.OrdinalIgnoreCase));
    }

    public async ValueTask DisposeAsync() =>
        await Task.WhenAll(_instances.Values.Prepend(_shared).Select(bot => bot.DisposeAsync().AsTask()));
}
