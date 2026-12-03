using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Configuration;
using LauncherGo.ServerMap.Services;
using LauncherGo.ServerMap.Views;
using Microsoft.Extensions.Logging;

namespace LauncherGo.ServerMap;

public sealed class ServerMapExtension : ILauncherGoExtension
{
    private ServerMapService? _map;
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("servermap", "服务器地图", "Map")];
    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
    {
        _map = new ServerMapService(api, api.GetService<ILoggerFactory>().CreateLogger("ServerMap"));
        var previous = await new ExtensionSettingsFile<MapSettingsStore>(api.DataDirectory, () => new()).LoadAsync(token);
        foreach (var profile in api.Instances.GetProfiles())
        {
            var directory = _map.GetProfileDirectory(profile);
            if (!File.Exists(Path.Combine(directory, "launchergo-map.json")) && !File.Exists(Path.Combine(directory, "servermap.json")))
            {
                if (!previous.Profiles.ContainsKey(profile.Id) && !previous.AutoStart) continue;
                var old = previous.ForProfile(profile.Id);
                await _map.SaveSettingsAsync(profile, new ServerMapSettings { Enabled = old.Enabled, ListenAddress = old.ListenAddress,
                    ListenPort = old.ListenPort, PublicUrl = old.PublicUrl, AutoStart = old.AutoStart, RefreshSeconds = old.RefreshSeconds }, token);
            }
            if (await _map.LoadSettingsAsync(profile, token) is { Enabled: true, AutoStart: true })
            {
                try { await _map.StartAsync(profile, token); }
                catch (Exception ex) when (ex is not OperationCanceledException) { api.Log(profile.Name + " · " + ex.Message, "Error"); }
            }
        }
    }
    public async Task StopAsync(CancellationToken token)
    {
        if (_map != null) await _map.StopAllAsync(token);
        _map = null;
    }
    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui) =>
        pageId == "servermap" ? MapPage.Build(api, _map!, ui) : throw new ArgumentOutOfRangeException(nameof(pageId));
}
