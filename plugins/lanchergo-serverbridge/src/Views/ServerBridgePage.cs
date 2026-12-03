using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerBridge.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerBridge.Views;

internal static class ServerBridgePage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, BridgeSubscriptions subscriptions)
    {
        var profiles = api.Instances.GetProfiles();
        var picker = new ComboBox { ItemsSource = profiles, SelectedIndex = profiles.Count > 0 ? 0 : -1, HorizontalAlignment = HorizontalAlignment.Stretch };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var output = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var events = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var method = new TextBox { Text = "server.status" };
        var arguments = new TextBox { Text = "{}", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 72 };
        var queryFields = Fields(("方法", method), ("参数 JSON", arguments));
        var command = new TextBox { PlaceholderText = "例如 /announce Hello" };
        var body = new StackPanel { Spacing = 12 };
        var reload = ui.AddPageAction("RefreshCw", "刷新");
        var configure = ui.AddPageAction("Settings", "配置 ServerBridge");

        InstanceProfile? Selected() => picker.SelectedItem as InstanceProfile;

        async Task SubscribeAsync(InstanceProfile profile, ServerBridgeSettings settings)
        {
            try
            {
                await subscriptions.SubscribeAsync(api.ServerBridge, profile, settings.EventTypes,
                    evt =>
                    {
                        Dispatcher.UIThread.Post(() =>
                        {
                            var line = $"[{evt.TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}] {evt.Event} {evt.Data.ToJsonString(JsonOptions)}";
                            events.Text = Append(events.Text, line, 120);
                        });
                        return Task.CompletedTask;
                    });
            }
            catch (Exception ex) { status.Text = $"事件订阅失败：{ex.Message}"; }
        }

        async Task RenderAsync()
        {
            var profile = Selected();
            configure.IsEnabled = profile != null;
            if (profile is null) { body.Children.Clear(); status.Text = "请先创建或导入实例。"; return; }
            try
            {
                var bridge = api.ServerBridge;
                var settings = await bridge.LoadSettingsAsync(profile);
                var runtime = await bridge.GetRuntimeStatusAsync(profile);
                var installed = bridge.IsServerBridgeModInstalled(profile);
                var enabled = installed && await bridge.GetServerBridgeModEnabledAsync(profile);
                if (Selected() != profile) return;
                body.Children.Clear();
                status.Text = $"{profile.Name} · {runtime.State} · {runtime.Message} · 端口 {settings.Port}";

                var deploy = new Button { Content = installed ? "重新部署" : "部署并启用", MinWidth = 110 };
                deploy.Click += async (_, _) =>
                {
                    deploy.IsEnabled = false;
                    try { await bridge.EnsureServerBridgeModDeployedAsync(profile, enableMod: true); api.Log($"已为实例 {profile.Name} 部署 ServerBridge。", "Information"); await RenderAsync(); }
                    catch (Exception ex) { status.Text = ex.Message; api.Log(ex.Message, "Error"); }
                    finally { deploy.IsEnabled = true; }
                };
                var toggle = new CheckBox { Content = "启用模组", IsChecked = enabled, VerticalAlignment = VerticalAlignment.Center };
                toggle.IsCheckedChanged += async (_, _) =>
                {
                    try { await bridge.SetServerBridgeModEnabledAsync(profile, toggle.IsChecked == true); await RenderAsync(); }
                    catch (Exception ex) { status.Text = ex.Message; toggle.IsChecked = enabled; }
                };
                var rotate = new Button { Content = "轮换令牌", MinWidth = 92 };
                rotate.Click += async (_, _) => { await bridge.RotateAccessTokenAsync(profile); await RenderAsync(); };
                body.Children.Add(Heading("运行状态", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { deploy, toggle, rotate } }));

                var query = new Button { Content = "查询", MinWidth = 72 };
                query.Click += async (_, _) =>
                {
                    try
                    {
                        var node = JsonNode.Parse(arguments.Text ?? "{}");
                        var result = await bridge.QueryAsync(profile, method.Text?.Trim() ?? "", node as JsonObject);
                        output.Text = result.Success ? result.Data?.ToJsonString(JsonOptions) ?? "{}" : $"{result.ErrorCode}: {result.Error}";
                    }
                    catch (Exception ex) { output.Text = ex.Message; }
                };
                body.Children.Add(Heading("查询服务器", query));
                body.Children.Add(queryFields);
                body.Children.Add(output);

                var send = new Button { Content = "发送指令", MinWidth = 92 };
                send.Click += async (_, _) =>
                {
                    try { await bridge.ExecuteCommandAsync(profile, command.Text?.Trim() ?? ""); command.Clear(); status.Text = "指令已发送。"; }
                    catch (Exception ex) { status.Text = ex.Message; }
                };
                body.Children.Add(Heading("服务器指令", send));
                body.Children.Add(command);
                body.Children.Add(Heading("事件日志", null));
                body.Children.Add(events);
                await SubscribeAsync(profile, settings);
            }
            catch (Exception ex) { status.Text = ex.Message; body.Children.Add(Message("读取 ServerBridge 数据失败。")); api.Log(ex.Message, "Error"); }
        }

        configure.Click += (_, _) =>
        {
            if (Selected() is { } profile) _ = ServerBridgeSettingsDrawer.OpenAsync(profile, api, ui, status, RenderAsync);
        };
        reload.Click += async (_, _) => await RenderAsync();
        picker.SelectionChanged += async (_, _) => await RenderAsync();
        _ = RenderAsync();
        return Page(Caption("实例", picker), status, body);
    }

    private static string Append(string? existing, string line, int max) => string.Join(Environment.NewLine, (existing ?? "").Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Append(line).TakeLast(max));

    private static TextBlock Message(string text) => new() { Text = text, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap };
}
