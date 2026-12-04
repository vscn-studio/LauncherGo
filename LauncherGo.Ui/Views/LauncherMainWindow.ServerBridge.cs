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

    private async Task<bool> ConfirmBridgeForStart(IReadOnlyList<InstanceProfile> profiles, bool restart = false)
    {
        var changes = new List<string>();
        try
        {
            foreach (var profile in profiles)
            {
                var state = await Task.Run(() => Bridge.InspectDeploymentAsync(profile));
                if (state == ServerBridgeDeployment.Ready) continue;
                var action = state switch
                {
                    ServerBridgeDeployment.Install => L("安装服务端模组", "Install the server mod"),
                    ServerBridgeDeployment.Enable => L("重新启用桥接", "Re-enable the bridge"),
                    _ => L("修复或更新桥接文件", "Repair or update the bridge files")
                };
                changes.Add($"{profile.Name} · {action}");
            }
        }
        catch (Exception ex)
        {
            Report("Server Bridge", ex.Message, isError: true);
            return false;
        }
        if (restart)
        {
            var message = string.Join(", ", profiles.Select(profile => profile.Name)) + Environment.NewLine +
                L("服务器将保存并重启，在线玩家会断开连接。", "The server will save and restart, disconnecting online players.");
            if (changes.Count > 0) message += Environment.NewLine + string.Join(Environment.NewLine, changes);
            return await ConfirmationWindow.Ask(this, L("重启服务器", "Restart server"), message, L("重启", "Restart"));
        }
        return changes.Count == 0 || await ConfirmationWindow.Ask(this, L("启动前准备 Server Bridge", "Prepare Server Bridge"),
            string.Join(Environment.NewLine, changes), L("应用并启动", "Apply and start"));
    }

    private sealed class BridgeSettingsDraft(ServerBridgeSettings initial, Func<ServerBridgeSettings> read,
        Func<ServerBridgeSettings, Task> write)
    {
        private string baseline = Signature(initial);
        private static string Signature(ServerBridgeSettings value) => System.Text.Json.JsonSerializer.Serialize(
            value with { EventTypes = value.EventTypes.Order(StringComparer.OrdinalIgnoreCase).ToArray() });
        public bool HasChanges => Signature(read()) != baseline;
        public async Task Save()
        {
            var value = read();
            await write(value);
            baseline = Signature(value);
        }
    }

    private Control BuildServerBridgeSettings(InstancePage page, ConfigForm form)
    {
        var host = new ContentControl { Content = CreateProfileText(L("正在读取…", "Loading…")),
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var profile = page.Profile;
        var token = page.Lifetime.Token;
        async Task Load()
        {
            var settings = await Bridge.LoadSettingsAsync(profile, token);
            if (token.IsCancellationRequested || _configForm != form) return;
            var port = ExtensionLayout.Integer(settings.Port, 1024, 65535, _ => { });
            var timeout = ExtensionLayout.Integer(settings.QueryTimeoutMilliseconds, 500, 30000, _ => { });
            var details = ExtensionLayout.Check(L("扩展玩家资料", "Extended player details"), settings.IncludeExtendedPlayerInfo, _ => { });
            var world = ExtensionLayout.Check(L("世界信息", "World details"), settings.IncludeWorldDetails, _ => { });
            var performance = ExtensionLayout.Check(L("性能采样和运行指标", "Performance samples and runtime metrics"), settings.IncludePerformanceInfo, _ => { });
            var sensitive = ExtensionLayout.Check(L("玩家权限角色", "Player permission roles"), settings.IncludeSensitiveFields, _ => { });
            var eventChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
            var exposure = new StackPanel { Spacing = 8, Children = { details, world, performance, sensitive } };
            foreach (var (eventId, title) in new[]
            {
                ("player.joined", L("玩家加入", "Player joined")),
                ("player.left", L("玩家离开", "Player left")),
                ("player.died", L("玩家死亡", "Player died")),
                ("chat", L("游戏聊天", "Game chat")),
                ("server.notification", L("服务器通知", "Server notification")),
                ("serverauth.authenticated", L("玩家认证成功", "Player authenticated"))
            })
            {
                var check = ExtensionLayout.Check(title, settings.EventTypes.Contains(eventId, StringComparer.OrdinalIgnoreCase), _ => { });
                eventChecks[eventId] = check;
                exposure.Children.Add(check);
            }
            ServerBridgeSettings Read() => settings with
            {
                Port = (int)(port.Value ?? settings.Port),
                QueryTimeoutMilliseconds = (int)(timeout.Value ?? settings.QueryTimeoutMilliseconds),
                IncludeExtendedPlayerInfo = details.IsChecked == true, IncludeWorldDetails = world.IsChecked == true,
                IncludePerformanceInfo = performance.IsChecked == true, IncludeSensitiveFields = sensitive.IsChecked == true,
                EventTypes = settings.EventTypes.Where(id => !eventChecks.ContainsKey(id))
                    .Concat(eventChecks.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key)).ToArray()
            };
            form.Bridge = new BridgeSettingsDraft(settings, Read, value => Bridge.SaveSettingsAsync(profile, value, token));
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
            async Task Refresh()
            {
                var runtime = await Bridge.GetRuntimeStatusAsync(profile, token);
                if (token.IsCancellationRequested || _configForm != form) return;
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
            }
            var refresh = DetailButton(LucideIconKind.RefreshCw, L("刷新桥接状态", "Refresh bridge status"), Refresh);
            var reset = DetailButton(LucideIconKind.RotateCcw, L("重置桥接设置", "Reset bridge settings"), async () =>
            {
                if (!await ConfirmationWindow.Ask(this, L("重置桥接设置", "Reset bridge settings"), profile.Name, L("重置", "Reset"), true)) return;
                if (_configForm != form) return;
                var defaults = new ServerBridgeSettings();
                port.Value = settings.Port;
                timeout.Value = defaults.QueryTimeoutMilliseconds;
                details.IsChecked = defaults.IncludeExtendedPlayerInfo;
                world.IsChecked = defaults.IncludeWorldDetails;
                performance.IsChecked = defaults.IncludePerformanceInfo;
                sensitive.IsChecked = defaults.IncludeSensitiveFields;
                foreach (var (id, check) in eventChecks) check.IsChecked = defaults.EventTypes.Contains(id);
                UpdateConfigActions();
            });
            var panels = new Control[] { status, exposure, ExtensionLayout.Fields(
                (L("本地端口", "Local port"), port), (L("查询超时（毫秒）", "Timeout (ms)"), timeout)) };
            var tabs = ExtensionLayout.IconTabs((L("状态", "Status"), "Activity", new Border()),
                (L("开放信息", "Shared information"), "ListChecks", new Border()),
                (L("连接", "Connection"), "Plug", new Border()));
            var body = new ContentControl { Content = panels[0], HorizontalContentAlignment = HorizontalAlignment.Stretch };
            tabs.SelectionChanged += (_, _) => body.Content = panels[Math.Max(0, tabs.SelectedIndex)];
            var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                RowDefinitions = new RowDefinitions("Auto,*"), ColumnSpacing = 8, RowSpacing = 4 };
            layout.Children.Add(tabs);
            var actions = Actions(refresh, reset);
            actions.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(actions, 1);
            layout.Children.Add(actions);
            Grid.SetRow(body, 1);
            Grid.SetColumnSpan(body, 2);
            layout.Children.Add(body);
            host.Content = layout;
            ObserveFormEditors(layout, UpdateConfigActions);
            UpdateConfigActions();
            try { await Refresh(); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception ex) { status.Text = ex.Message; }
        }
        bool loaded = false;
        host.AttachedToVisualTree += async (_, _) =>
        {
            if (loaded) return;
            loaded = true;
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
