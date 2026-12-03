using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Services;
using LauncherGo.ServerMap.Views;

namespace LauncherGo.ServerMap;

public sealed class ServerMapExtension : ILauncherGoExtension
{
    private MapService? _map;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() => [new("servermap", "服务器地图", "Map")];

    public async Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        var map = new MapService(api);
        _map = map;
        map.Log("ServerMap 扩展已加载。");
        var profiles = api.Instances.GetProfiles();
        var settings = await map.Settings.LoadAsync(cancellationToken);
        var autoProfile = profiles.FirstOrDefault(profile => settings.ForProfile(profile.Id).AutoStart)
            ?? (settings.AutoStart && profiles.Count > 0 ? profiles[0] : null);
        if (autoProfile is not null)
        {
            try { await map.StartAsync(autoProfile, settings.ForProfile(autoProfile.Id), cancellationToken); }
            catch (Exception ex) { map.Log("自动启动地图失败：" + ex.Message, "Error"); }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_map is not { } map) return;
        await map.StopAsync(cancellationToken);
        map.Log("ServerMap 扩展已停止。");
        _map = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "servermap") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));
        return MapPage.Build(api, _map ?? throw new InvalidOperationException("扩展尚未启动。"), ui);
    }
}
