using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Configuration;
using LauncherGo.ServerMap.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerMap.Views;

internal static class MapSettingsDrawer
{
    public static async Task OpenAsync(InstanceProfile profile, MapService map, ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var saved = await map.LoadSettingsAsync(profile);
        var enabled = new CheckBox { Content = "启用地图服务", IsChecked = saved.Enabled };
        var address = new TextBox { Text = saved.ListenAddress };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = saved.ListenPort, FormatString = "0", Width = 140 };
        var publicUrl = new TextBox { Text = saved.PublicUrl };
        var autoStart = new CheckBox { Content = "扩展启动时自动启动首个实例", IsChecked = saved.AutoStart };
        var refresh = new NumericUpDown { Minimum = 2, Maximum = 300, Value = saved.RefreshSeconds, FormatString = "0", Width = 140 };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("地图服务", null));
        form.Children.Add(enabled);
        form.Children.Add(Fields(("监听地址", address), ("监听端口", port), ("公开地址（可选）", publicUrl), ("网页刷新间隔（秒）", refresh)));
        form.Children.Add(autoStart);
        var save = new Button { Content = "保存" };
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new MapSettings
                {
                    Enabled = enabled.IsChecked == true, ListenAddress = Text(address), ListenPort = (int)(port.Value ?? 5081),
                    PublicUrl = Text(publicUrl), AutoStart = autoStart.IsChecked == true, RefreshSeconds = (int)(refresh.Value ?? 10)
                };
                await map.SaveSettingsAsync(profile, next);
                ui.CloseDrawer();
                status.Text = "配置已保存。";
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; map.Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        ui.OpenDrawer($"服务器地图 · {profile.Name}", form, save);
    }

    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
}
