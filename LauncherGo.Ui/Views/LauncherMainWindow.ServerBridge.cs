using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private IServerBridgeService Bridge => ServiceLocator.GetRequiredService<IServerBridgeService>();

    private Task<bool> ConfirmBridgeDeployment(string instance, bool creating) =>
        ConfirmationWindow.Ask(this, creating ? L("创建实例", "Create instance") : L("启动服务器", "Start server"),
            instance + Environment.NewLine + L("LauncherGo 将检查并部署此实例必需的 Server Bridge 服务端模组。",
                "LauncherGo will verify and deploy the required Server Bridge mod for this instance."),
            creating ? L("创建并部署", "Create and deploy") : L("部署并启动", "Deploy and start"));

    private Control BuildServerBridgeSettings(InstancePage page)
    {
        var host = new ContentControl { Content = CreateProfileText(L("正在读取…", "Loading…")) };
        var profile = page.Profile;
        var token = page.Lifetime.Token;
        async Task Load()
        {
            var settings = await Bridge.LoadSettingsAsync(profile, token);
            if (token.IsCancellationRequested) return;
            var port = ExtensionLayout.Integer(settings.Port, 1024, 65535, _ => { });
            var timeout = ExtensionLayout.Integer(settings.QueryTimeoutMilliseconds, 500, 30000, _ => { });
            var details = settings.IncludeExtendedPlayerInfo;
            var world = settings.IncludeWorldDetails;
            var performance = settings.IncludePerformanceInfo;
            var sensitive = settings.IncludeSensitiveFields;
            var events = settings.EventTypes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var connection = ExtensionLayout.Fields(
                (L("本地端口", "Local port"), port),
                (L("查询超时（毫秒）", "Timeout (ms)"), timeout));
            var exposure = new StackPanel { Spacing = 8 };
            exposure.Children.Add(ExtensionLayout.Check(L("扩展玩家资料", "Extended player details"), details, value => details = value));
            exposure.Children.Add(ExtensionLayout.Check(L("世界信息", "World details"), world, value => world = value));
            exposure.Children.Add(ExtensionLayout.Check(L("性能采样和运行指标", "Performance samples and runtime metrics"), performance, value => performance = value));
            var role = ExtensionLayout.Check(L("玩家权限角色", "Player permission roles"), sensitive, value => sensitive = value);
            exposure.Children.Add(role);
            foreach (var (eventId, title) in new[]
            {
                ("player.joined", L("玩家加入", "Player joined")),
                ("player.left", L("玩家离开", "Player left")),
                ("player.died", L("玩家死亡", "Player died")),
                ("chat", L("游戏聊天", "Game chat")),
                ("server.notification", L("服务器通知", "Server notification")),
                ("serverauth.authenticated", L("玩家认证成功", "Player authenticated"))
            })
                exposure.Children.Add(ExtensionLayout.Check(title, events.Contains(eventId), value =>
                {
                    if (value) events.Add(eventId); else events.Remove(eventId);
                }));

            var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
            var summary = new StackPanel { Spacing = 8 };
            summary.Children.Add(status);
            var refresh = FormAction(L("刷新状态", "Refresh status"), async () =>
            {
                var runtime = await Bridge.GetRuntimeStatusAsync(profile, token);
                var label = runtime.State switch
                {
                    ServerBridgeRuntimeState.Ready => L("已连接", "Connected"),
                    ServerBridgeRuntimeState.NotDeployed => L("等待部署", "Pending deployment"),
                    _ => L("等待服务器连接", "Waiting for server")
                };
                status.Text = $"{label} · 127.0.0.1:{runtime.Port}" + (runtime.IsReady ? $" · {runtime.Version}" : "");
                if (runtime.IsReady && settings.IncludePerformanceInfo)
                {
                    var result = await Bridge.QueryAsync(profile, "server.status", cancellationToken: token);
                    if (result.Data?["performance"] is JsonObject data)
                        status.Text += Environment.NewLine + DescribeBridgePerformance(data);
                }
            });
            summary.Children.Add(refresh);
            status.Text = (Bridge.IsServerBridgeModInstalled(profile) ? L("已部署", "Deployed") : L("等待部署", "Pending deployment"))
                          + $" · 127.0.0.1:{settings.Port}";
            var save = FormAction(L("保存桥接配置", "Save bridge settings"), async () =>
            {
                await Bridge.SaveSettingsAsync(profile, settings with
                {
                    Enabled = true, Port = (int)(port.Value ?? settings.Port),
                    QueryTimeoutMilliseconds = (int)(timeout.Value ?? settings.QueryTimeoutMilliseconds),
                    IncludeExtendedPlayerInfo = details, IncludeWorldDetails = world,
                    IncludePerformanceInfo = performance, IncludeSensitiveFields = sensitive,
                    EventTypes = events.ToArray()
                }, token);
                Report(L("服务器桥接", "Server Bridge"), L("配置已保存", "Settings saved"));
            });
            var reset = FormAction(L("重置桥接设置", "Reset bridge settings"), async () =>
            {
                if (!await ConfirmationWindow.Ask(this, L("重置桥接设置", "Reset bridge settings"), profile.Name, L("重置", "Reset"), true)) return;
                await Bridge.SaveSettingsAsync(profile, new ServerBridgeSettings { Enabled = true, AccessToken = settings.AccessToken, Port = settings.Port }, token);
                await Load();
            });
            var tabs = ExtensionLayout.IconTabs(
                (L("状态", "Status"), "Activity", summary),
                (L("开放信息", "Shared information"), "ListChecks", exposure),
                (L("连接", "Connection"), "Plug", connection));
            host.Content = ExtensionLayout.Page(tabs, Actions(save, reset));
        }
        host.AttachedToVisualTree += async (_, _) =>
        {
            try { await Load(); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception ex) { host.Content = CreateProfileText(ex.Message); }
        };
        return host;
    }

    private string DescribeBridgePerformance(JsonObject data)
    {
        string Metric(string key, string unit) => data[key] is JsonValue value && value.TryGetValue<double>(out var number)
            ? $"{number:0.##}{unit}" : "—";
        return $"{Metric("tps", " TPS")}  ·  {Metric("msptP95", " ms p95")}  ·  {Metric("cpuPercent", "% CPU")}  ·  {Metric("workingSetMb", " MiB")}";
    }

    private readonly Dictionary<string, (Ellipse Dot, Button Toggle)> _profileIndicators = new(StringComparer.OrdinalIgnoreCase);
    private DateTimeOffset _nextBridgeMetrics;
    private bool _readingBridgeMetrics;
    private readonly Dictionary<string, JsonObject> _bridgeMetrics = new(StringComparer.OrdinalIgnoreCase);

    private void PaintProfileIndicator(string profileId, ServerRuntimeStatus? runtime)
    {
        var (dot, toggle) = _profileIndicators[profileId];
        string? operation = _serverOperations.GetValueOrDefault(profileId);
        var (color, icon, label) = operation switch
        {
            "starting" => (Brushes.DodgerBlue, LucideIconKind.LoaderCircle, L("正在启动", "Starting")),
            "stopping" => (Brushes.DarkOrange, LucideIconKind.Hourglass, L("正在停止", "Stopping")),
            "restarting" => (Brushes.DarkOrange, LucideIconKind.RefreshCw, L("正在重启", "Restarting")),
            _ when runtime is { IsRunning: true, IsReady: true } =>
                (Brushes.SeaGreen, LucideIconKind.Square, L("正在运行 · 停止服务器", "Running · Stop server")),
            _ when runtime is { IsRunning: true, ProcessId: null } =>
                (Brushes.DarkOrange, LucideIconKind.RefreshCw, L("正在连接服务端 · 停止服务器", "Connecting to server · Stop server")),
            _ when runtime is { IsRunning: true } =>
                (Brushes.DodgerBlue, LucideIconKind.LoaderCircle, L("服务器正在加载 · 停止服务器", "Loading world · Stop server")),
            _ => (Brushes.Gray, LucideIconKind.Play, L("已停止 · 启动服务器", "Stopped · Start server"))
        };
        dot.Fill = color;
        AutomationProperties.SetName(dot, label);
        ToolTip.SetTip(dot, label);
        toggle.IsEnabled = operation == null && !_serverBusy && !_globalServerBusy;
        if (toggle.Content is LucideIcon glyph) glyph.Kind = icon;
        AutomationProperties.SetName(toggle, label);
        ToolTip.SetTip(toggle, label);
    }

    private void PaintInstanceOverview(IReadOnlyList<ServerRuntimeStatus> running)
    {
        if (!InstancesPage.IsEffectivelyVisible || InstanceContentPage.IsVisible ||
            !InstanceOverview.IsEffectivelyVisible) return;
        using var app = Process.GetCurrentProcess();
        InstanceCountValue.Text = $"{running.Count(status => status.IsReady)} / {_profiles.Count}";
        OnlinePlayersValue.Text = running.Sum(status => status.OnlinePlayers).ToString();
        ProcessUsageValue.Text = FileSizeLabel(app.WorkingSet64);
        HostResourcesValue.Text = $"{Environment.ProcessorCount} {L("线程", "logical CPUs")}";
        var data = running.Select(s => _bridgeMetrics.GetValueOrDefault(s.ProfileId ?? "")).OfType<JsonObject>().ToArray();
        var rates = data.Select(d => d["tps"]?.GetValue<double>()).OfType<double>().ToArray();
        InstanceTickValue.Text = rates.Length == 0 ? "—" : $"{rates.Average():0.#} TPS";
        if (!_readingBridgeMetrics && _nextBridgeMetrics <= DateTimeOffset.UtcNow)
            _ = RefreshBridgeMetricsAsync(running);
    }

    private async Task RefreshBridgeMetricsAsync(IReadOnlyList<ServerRuntimeStatus> running)
    {
        _readingBridgeMetrics = true;
        _nextBridgeMetrics = DateTimeOffset.UtcNow.AddSeconds(5);
        try
        {
            var profiles = _profiles.Where(p => running.Any(status => status.ProfileId == p.Id)).ToArray();
            var samples = await Task.WhenAll(profiles.Select(async profile =>
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try
                {
                    var result = await Bridge.QueryAsync(profile, "server.status", cancellationToken: timeout.Token);
                    return (profile.Id, Performance: result.Data?["performance"] as JsonObject);
                }
                catch (Exception) { return (profile.Id, Performance: (JsonObject?)null); }
            }));
            _bridgeMetrics.Clear();
            foreach (var sample in samples) if (sample.Performance != null) _bridgeMetrics[sample.Id] = sample.Performance;
        }
        finally { _readingBridgeMetrics = false; }
    }
}
