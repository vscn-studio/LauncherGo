using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.Gateway.Configuration;
using LauncherGo.Gateway.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.Gateway.Views;

internal static class GatewaySettingsDrawer
{
    public static async Task OpenAsync(GatewayService gateway, ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var saved = await gateway.Settings.LoadAsync();
        var address = new TextBox { Text = saved.ListenAddress };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = saved.ListenPort, FormatString = "0", Width = 140 };
        var max = new NumericUpDown { Minimum = 1, Maximum = 100000, Value = saved.MaxConnections, FormatString = "0", Width = 140 };
        var perIp = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = saved.MaxConnectionsPerIp, FormatString = "0", Width = 140 };
        var timeout = new NumericUpDown { Minimum = 1, Maximum = 120, Value = saved.ConnectTimeoutSeconds, FormatString = "0", Width = 140 };
        var health = new NumericUpDown { Minimum = 1, Maximum = 300, Value = saved.HealthCheckIntervalSeconds, FormatString = "0", Width = 140 };
        var allow = new TextBox { Text = saved.AllowListText, AcceptsReturn = true, MinHeight = 60 };
        var block = new TextBox { Text = saved.BlockListText, AcceptsReturn = true, MinHeight = 60 };
        var backends = new TextBox { Text = string.Join(Environment.NewLine, saved.Backends.Select(FormatBackend)), AcceptsReturn = true, MinHeight = 150 };
        var autoStart = new CheckBox { Content = "扩展启动时自动启动网关", IsChecked = saved.AutoStart };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("监听和限制", null));
        form.Children.Add(Fields(("监听地址", address), ("监听端口", port), ("最大连接数", max), ("单 IP 最大连接数", perIp), ("连接超时（秒）", timeout), ("健康检查间隔（秒）", health)));
        form.Children.Add(Heading("访问控制", null));
        form.Children.Add(Fields(("白名单（每行一个 IP 或 CIDR）", allow), ("黑名单（每行一个 IP 或 CIDR）", block)));
        form.Children.Add(Heading("后端（名称|地址|端口|权重|状态|实例 ID）", null));
        form.Children.Add(backends);
        form.Children.Add(autoStart);
        var save = new Button { Content = "保存" };
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new GatewaySettings
                {
                    ListenAddress = Text(address), ListenPort = (int)(port.Value ?? 42421), MaxConnections = (int)(max.Value ?? 200),
                    MaxConnectionsPerIp = (int)(perIp.Value ?? 4), ConnectTimeoutSeconds = (int)(timeout.Value ?? 8),
                    HealthCheckIntervalSeconds = (int)(health.Value ?? 5), AllowListText = Text(allow), BlockListText = Text(block),
                    Backends = ParseBackends(Text(backends)), AutoStart = autoStart.IsChecked == true
                };
                next.Validate();
                await gateway.Settings.SaveAsync(next);
                ui.CloseDrawer();
                status.Text = "配置已保存，监听参数将在下次启动时生效。";
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; gateway.Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        ui.OpenDrawer("TCP 网关配置", form, save);
    }

    private static string FormatBackend(BackendSetting backend) => string.Join('|', backend.Name, backend.Host, backend.Port, backend.Weight, backend.State, backend.ProfileId);
    private static List<BackendSetting> ParseBackends(string text) => text.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line => line.Split('|')).Where(parts => parts.Length >= 3 && int.TryParse(parts[2].Trim(), out var port) && port > 0).Select(parts => new BackendSetting
    {
        Id = Guid.NewGuid().ToString("N"), Name = parts[0].Trim(), Host = parts[1].Trim(), Port = int.Parse(parts[2].Trim()),
        Weight = parts.Length > 3 && int.TryParse(parts[3], out var weight) ? Math.Max(1, weight) : 1,
        State = parts.Length > 4 && parts[4].Trim() is "Draining" or "Disabled" ? parts[4].Trim() : "Online",
        ProfileId = parts.Length > 5 ? parts[5].Trim() : string.Empty
    }).ToList();
    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
}
