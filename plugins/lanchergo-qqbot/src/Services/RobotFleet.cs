using System.Collections.Specialized;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Configuration;

namespace LauncherGo.QQBot.Services;

internal sealed class RobotFleet : IAsyncDisposable
{
    private readonly ILauncherGoExtensionApi api;
    private readonly Dictionary<string, RobotService> _instances = new(StringComparer.OrdinalIgnoreCase);
    private readonly RobotService _shared;
    internal AiBuildService AiBuilds { get; }
    private bool _disposed;

    public RobotFleet(ILauncherGoExtensionApi api)
    {
        this.api = api;
        AiBuilds = new AiBuildService(api.DataDirectory);
        _shared = new(api, yieldGroup: AnotherConnectionHandlesGroup, aiBuildService: AiBuilds);
        if (api.Instances is INotifyCollectionChanged profiles) profiles.CollectionChanged += OnProfilesChanged;
    }

    public RobotService ForProfile(string? profileId)
    {
        lock (_instances)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (profileId == null) return _shared;
            if (_instances.TryGetValue(profileId, out var existing)) return existing;
            return _instances[profileId] = new RobotService(api, profileId, async token =>
            {
                var legacy = await _shared.LoadSettingsAsync(token);
                return legacy with
                {
                    Enabled = false, AutoStart = false, AccessToken = "", DatabasePath = "",
                    BoundGroupIds = [], SuperUsers = [], Ai = new(), ModDbNews = new(), Webhook = new(),
                    ProfileBindings = legacy.ProfileBindings.Where(b => b.ProfileId.Equals(profileId, StringComparison.OrdinalIgnoreCase)).ToArray()
                };
            }, AnotherConnectionHandlesGroup, AiBuilds);
        }
    }

    private bool AnotherConnectionHandlesGroup(string? profileId, RobotSettings current, long group)
    {
        bool bound = current.BoundGroupIds.Contains(group);
        if (bound && profileId != null) return false;
        lock (_instances)
        {
            return _instances.Values.Prepend(_shared).Any(other =>
                other.ProfileId != profileId && (!bound || other.ProfileId != null) &&
                other.ConnectedSettings is { } settings && settings.BoundGroupIds.Contains(group) &&
                settings.AccessToken == current.AccessToken && new Uri(settings.OneBotWsUrl) == new Uri(current.OneBotWsUrl));
        }
    }

    private void OnProfilesChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Remove || args.OldItems == null) return;
        foreach (InstanceProfile profile in args.OldItems)
        {
            RobotService? bot;
            lock (_instances) _instances.TryGetValue(profile.Id, out bot);
            if (bot == null) continue;
            _ = RetireProfileAsync(profile, bot);
        }
    }

    private async Task RetireProfileAsync(InstanceProfile profile, RobotService bot)
    {
        try { await bot.DisposeAsync().ConfigureAwait(false); }
        catch (Exception ex) { api.Log(profile.Name + " · " + ex.Message, "Error"); }
        finally
        {
            lock (_instances)
                if (_instances.GetValueOrDefault(profile.Id) == bot) _instances.Remove(profile.Id);
        }
    }

    public async Task StartAsync(CancellationToken token)
    {
        // The BCL-only handoff also lets this extension run with the original 3.0 PluginSdk.
        var resume = AppContext.GetData("LauncherGo.ResumingServices") as IReadOnlyDictionary<string, string[]>;
        string[]? running = resume?.GetValueOrDefault("qqbot");
        var bots = api.Instances.GetProfiles().Select(p => ForProfile(p.Id)).Prepend(_shared);
        foreach (var bot in bots)
        {
            try
            {
                var settings = await bot.LoadSettingsAsync(token);
                if (settings.Enabled && (running?.Contains(bot.ProfileId ?? "", StringComparer.OrdinalIgnoreCase) ?? settings.AutoStart))
                    await bot.StartAsync(token);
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

    public async ValueTask DisposeAsync()
    {
        RobotService[] bots;
        lock (_instances)
        {
            _disposed = true;
            if (api.Instances is INotifyCollectionChanged profiles) profiles.CollectionChanged -= OnProfilesChanged;
            bots = _instances.Values.Prepend(_shared).ToArray();
        }
        var state = AppContext.GetData("LauncherGo.RestartingServices") as IDictionary<string, string[]>;
        var wasRunning = await Task.WhenAll(bots.Select(bot => bot.RetireAsync())).ConfigureAwait(false);
        if (state != null)
            state["qqbot"] = bots.Where((_, index) => wasRunning[index]).Select(bot => bot.ProfileId ?? "").ToArray();
    }
}
