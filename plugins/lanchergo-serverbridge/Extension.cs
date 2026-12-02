using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;

namespace LauncherGo.ServerBridge;

public sealed class ServerBridgeExtension : ILauncherGoExtension
{
    private readonly Dictionary<string, ServerBridgeSubscription> _subscriptions = new(StringComparer.OrdinalIgnoreCase);
    private ILauncherGoExtensionApi? _api;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("serverbridge", "ServerBridge", "Cable")];

    public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        api.Log("ServerBridge 扩展已启动。");
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var subscription in _subscriptions.Values.ToArray())
            await subscription.DisposeAsync();
        _subscriptions.Clear();
        _api?.Log("ServerBridge 扩展已停止。");
        _api = null;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "serverbridge") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));

        var profiles = api.Instances.GetProfiles();
        var picker = new ComboBox { ItemsSource = profiles, SelectedIndex = profiles.Count > 0 ? 0 : -1, HorizontalAlignment = HorizontalAlignment.Stretch };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var output = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var events = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var method = new TextBox { Text = "server.status" };
        var arguments = new TextBox { Text = "{}", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 72 };
        var command = new TextBox { PlaceholderText = "例如 /announce Hello" };
        var body = new StackPanel { Spacing = 12 };
        var reload = new Button { Content = "刷新", MinWidth = 72 };
        var configure = new Button { Content = "配置", MinWidth = 72 };
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8 };
        heading.Children.Add(new TextBlock { Text = "ServerBridge", FontSize = 22, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(reload, 1); Grid.SetColumn(configure, 2); heading.Children.Add(reload); heading.Children.Add(configure);
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 14 };
        root.Children.Add(new StackPanel { Spacing = 8, Children = { heading, Caption("实例", picker), status } });
        Grid.SetRow(body, 1); root.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });

        InstanceProfile? Selected() => picker.SelectedItem as InstanceProfile;

        async Task SubscribeAsync(InstanceProfile profile, ServerBridgeSettings settings)
        {
            if (_subscriptions.Remove(profile.Id, out var old)) await old.DisposeAsync();
            try
            {
                var subscription = await api.ServerBridge.SubscribeAsync(profile,
                    new ServerBridgeSubscriptionOptions { Events = settings.EventTypes, StartFromLatest = true, MaxQueueSize = 256 },
                    evt =>
                    {
                        Dispatcher.UIThread.Post(() =>
                        {
                            var line = $"[{evt.TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}] {evt.Event} {evt.Data.ToJsonString(JsonOptions)}";
                            events.Text = Append(events.Text, line, 120);
                        });
                        return Task.CompletedTask;
                    });
                _subscriptions[profile.Id] = subscription;
            }
            catch (Exception ex) { status.Text = $"事件订阅失败：{ex.Message}"; }
        }

        async Task RenderAsync()
        {
            body.Children.Clear();
            var profile = Selected();
            if (profile is null) { status.Text = "没有可用实例。"; body.Children.Add(Message("请先创建或导入实例。")); return; }
            try
            {
                var bridge = api.ServerBridge;
                var settings = await bridge.LoadSettingsAsync(profile);
                var runtime = await bridge.GetRuntimeStatusAsync(profile);
                var installed = bridge.IsServerBridgeModInstalled(profile);
                var enabled = installed && await bridge.GetServerBridgeModEnabledAsync(profile);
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
                body.Children.Add(Caption("方法", method));
                body.Children.Add(Caption("参数 JSON", arguments));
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
            if (Selected() is { } profile) _ = OpenSettingsAsync(profile, api, ui, status, RenderAsync);
        };
        reload.Click += async (_, _) => await RenderAsync();
        picker.SelectionChanged += async (_, _) => await RenderAsync();
        _ = RenderAsync();
        return root;
    }

    private static async Task OpenSettingsAsync(InstanceProfile profile, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui,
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
        var save = new Button { Content = "保存", MinWidth = 88 };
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
        var cancel = new Button { Content = "取消", MinWidth = 72 };
        cancel.Click += (_, _) => ui.CloseDrawer();
        form.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { cancel, save } });
        ui.OpenDrawer($"ServerBridge · {profile.Name}", new ScrollViewer { Content = form, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
    }

    private static string[] Split(string value) => value.Split([',', '，', ';', '；', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
    private static NumericUpDown Number(int value, double min, double max) => new() { Minimum = (decimal)min, Maximum = (decimal)max, Value = value, FormatString = "0", Width = 140 };
    private static string Append(string? existing, string line, int max) => string.Join(Environment.NewLine, (existing ?? "").Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Append(line).TakeLast(max));
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static StackPanel Caption(string title, Control control) => new() { Spacing = 4, Children = { new TextBlock { Text = title, Foreground = Brushes.Gray }, control } };
    private static StackPanel Fields(params (string Label, Control Control)[] fields) { var stack = new StackPanel { Spacing = 8 }; foreach (var field in fields) stack.Children.Add(Caption(field.Label, field.Control)); return stack; }
    private static DockPanel Heading(string title, Control? trailing) { var panel = new DockPanel { LastChildFill = true }; if (trailing is not null) { DockPanel.SetDock(trailing, Dock.Right); panel.Children.Add(trailing); } panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }); return panel; }
    private static TextBlock Message(string text) => new() { Text = text, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap };
}
