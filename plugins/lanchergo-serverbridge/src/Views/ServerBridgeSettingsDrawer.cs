using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerBridge.Views;

internal static class ServerBridgeSettingsDrawer
{
    public static async Task OpenAsync(InstanceProfile profile, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui,
        TextBlock status, Func<Task> reload)
    {
        var service = api.ServerBridge;
        var saved = await service.LoadSettingsAsync(profile);
        var enabled = new CheckBox { Content = "启用 ServerBridge", IsChecked = saved.Enabled };
        var port = Number(saved.Port, 1024, 65535);
        var timeout = Number(saved.QueryTimeoutMilliseconds, 500, 30000);
        var maxCommand = Number(saved.MaxCommandLength, 256, 16384);
        var extended = new CheckBox { Content = "扩展玩家信息", IsChecked = saved.IncludeExtendedPlayerInfo };
        var world = new CheckBox { Content = "世界详情", IsChecked = saved.IncludeWorldDetails };
        var performance = new CheckBox { Content = "性能信息", IsChecked = saved.IncludePerformanceInfo };
        var sensitive = new CheckBox { Content = "敏感字段", IsChecked = saved.IncludeSensitiveFields };
        var fallback = new CheckBox { Content = "允许旧版转发回退", IsChecked = saved.AllowRelayFallback };
        var events = new TextBox { Text = string.Join(", ", saved.EventTypes) };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("连接", null));
        form.Children.Add(enabled);
        form.Children.Add(Fields(("本机端口", port), ("查询超时（毫秒）", timeout), ("最大指令长度", maxCommand), ("事件类型（逗号分隔）", events)));
        form.Children.Add(Heading("数据字段", null));
        form.Children.Add(new StackPanel { Spacing = 6, Children = { extended, world, performance, sensitive, fallback } });
        var save = new Button { Content = "保存" };
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new ServerBridgeSettings
                {
                    Enabled = enabled.IsChecked == true, Port = (int)(port.Value ?? 19090), QueryTimeoutMilliseconds = (int)(timeout.Value ?? 5000),
                    MaxCommandLength = (int)(maxCommand.Value ?? 4096), AllowRelayFallback = fallback.IsChecked == true,
                    IncludeExtendedPlayerInfo = extended.IsChecked == true, IncludeWorldDetails = world.IsChecked == true,
                    IncludePerformanceInfo = performance.IsChecked == true, IncludeSensitiveFields = sensitive.IsChecked == true,
                    EventTypes = Split(Text(events))
                };
                await service.SaveSettingsAsync(profile, next);
                api.Log($"已保存实例 {profile.Name} 的 ServerBridge 配置。", "Information");
                ui.CloseDrawer();
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; api.Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        ui.OpenDrawer($"ServerBridge · {profile.Name}", form, save);
    }

    private static string[] Split(string value) => value.Split([',', '，', ';', '；', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
    private static NumericUpDown Number(int value, double min, double max) => new() { Minimum = (decimal)min, Maximum = (decimal)max, Value = value, FormatString = "0", Width = 140 };
}
