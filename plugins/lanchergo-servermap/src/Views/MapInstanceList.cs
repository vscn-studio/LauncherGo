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
        reset = ui.IconButton("Trash", L("清空选中实例的地图配置", "Clear map settings for the selected instance"), async () =>
        {
            var targets = api.Instances.GetProfiles().Where(p => selected.Contains(p.Id)).ToList();
            if (!await ui.ConfirmAsync(L("清空地图配置", "Clear map settings"), string.Join("、", targets.Select(p => p.Name)), L("清空", "Clear"), true)) return;
            foreach (var target in targets) await map.SaveSettingsAsync(target, new ServerMapSettings { Enabled = false });
            selected.Clear();
            Render();
        });
        void Render()
        {
            reset.IsEnabled = selected.Count > 0;
            table.Content = ui.Table([("",40),(L("实例", "Instance"),130),(L("网页服务", "Web host"),88),(L("访问地址", "Map URL"),160),(L("操作", "Actions"),55)],
                api.Instances.GetProfiles().Select(p =>
                {
                    var state = map.GetStatus(p);
                    return new object?[] { SelectRow(p.Name, p.Id, selected, () => reset.IsEnabled = selected.Count > 0),
                        p.Name, state.IsRunning ? L("运行中", "Running") : L("已停止", "Stopped"), state.Url,
                        ui.IconButton("ArrowRight", L("管理地图 · ", "Manage map · ") + p.Name, () => { open(p); return Task.CompletedTask; }) };
                }), 1, L("暂无实例", "No instances"));
        }
        var page = Page(Heading(L("地图配置", "Map settings"), reset), table);
        page.AttachedToVisualTree += (_, _) => Render();
        return page;
    }
}
