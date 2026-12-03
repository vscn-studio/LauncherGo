using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Configuration;
using LauncherGo.ServerMap.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerMap.Views;

internal static class MapInstanceList
{
    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, ServerMapService map,
        Action<InstanceProfile> open)
    {
        var selected = new HashSet<string>();
        var table = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        Button reset = null!;
        reset = ui.IconButton("Trash", "清空选中实例的地图配置", async () =>
        {
            var targets = api.Instances.GetProfiles().Where(p => selected.Contains(p.Id)).ToList();
            if (!await ui.ConfirmAsync("清空地图配置", string.Join("、", targets.Select(p => p.Name)), "清空", true)) return;
            foreach (var target in targets) await map.SaveSettingsAsync(target, new ServerMapSettings { Enabled = false });
            selected.Clear();
            Render();
        });
        void Render()
        {
            reset.IsEnabled = selected.Count > 0;
            table.Content = ui.Table([("",40),("实例",130),("网页服务",88),("访问地址",160),("操作",55)],
                api.Instances.GetProfiles().Select(p =>
                {
                    var state = map.GetStatus(p);
                    return new object?[] { SelectRow(p.Name, p.Id, selected, () => reset.IsEnabled = selected.Count > 0),
                        p.Name, state.IsRunning ? "运行中" : "已停止", state.Url,
                        ui.IconButton("ArrowRight", "管理地图 · " + p.Name, () => { open(p); return Task.CompletedTask; }) };
                }), 1, "暂无实例");
        }
        var page = Page(Heading("地图配置", reset), table);
        page.AttachedToVisualTree += (_, _) => Render();
        return page;
    }
}
