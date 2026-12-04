using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private void OpenStratumOperations(InstanceProfile profile)
    {
        if (profile.Engine != ServerEngine.Stratum) return;
        ProfilesListBox.SelectedItem = profile;
        var commandButtons = new List<Button>();
        var statusText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var feedback = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, MaxHeight = 130 };
        var tokenSource = new CancellationTokenSource();
        var token = tokenSource.Token;
        bool active = true;

        Button CommandButton(string label, Func<string> command)
        {
            var button = new Button { Content = label };
            commandButtons.Add(button);
            button.Click += async (_, _) => await RunAction(label, async () =>
            {
                var state = _serverProcessService.GetCurrentStatus(profile.Id);
                if (!state.IsRunning || !state.CanSendCommands)
                    throw new InvalidOperationException(L("实例控制台当前不可用。", "The instance console is unavailable."));
                var line = "/stratum " + command();
                await _serverProcessService.SendCommandAsync(profile.Id, line, token);
                if (active) feedback.Text = L("已发送 ", "Sent ") + line;
            }, button);
            return button;
        }

        var metricValues = new Dictionary<string, TextBlock>();
        var metrics = StratumSettingTable();
        void Metric(string path, string label)
        {
            var value = CreateProfileText("—");
            metricValues.Add(path, value);
            AddDetailRow(metrics, label, value);
        }
        Metric("tick.tps", "TPS");
        Metric("tick.targetTps", L("目标 TPS", "Target TPS"));
        Metric("tick.mspt", "MSPT (ms)");
        Metric("proc.cpuPercent", "CPU (%)");
        Metric("mem.processMB", L("工作集 (MiB)", "Working set (MiB)"));
        Metric("mem.managedMB", L("托管内存 (MiB)", "Managed memory (MiB)"));
        Metric("mem.pauseTimePct", L("GC 暂停 (%)", "GC pause (%)"));
        Metric("proc.threads", L("进程线程", "Process threads"));
        Metric("players.online", L("在线玩家", "Players online"));
        Metric("players.queued", L("排队玩家", "Queued players"));
        Metric("world.chunks", L("已加载区块", "Loaded chunks"));
        Metric("world.entities", L("实体总数", "Entities"));
        Metric("world.fastChunkQueue", L("快速区块队列", "Fast chunk queue"));
        Metric("world.requestedColumns", L("已请求区块列", "Requested chunk columns"));
        Metric("net.tcpKbps", "TCP (KiB/s)");
        Metric("net.udpKbps", "UDP (KiB/s)");
        Metric("protection.packets.dropped", L("丢弃的数据包", "Dropped packets"));
        Metric("protection.timingsRunning", L("计时采集中", "Timings recording"));
        Metric("preflight.summary", L("预检结果", "Preflight result"));

        var diagnostics = new ComboBox { ItemsSource = new[] { "status", "health", "doctor", "preflight", "perf",
            "chunks", "queues", "entities", "regions", "pathfinding", "packets", "players", "timings start", "timings stop",
            "timings report", "timings listeners", "reload" }, SelectedIndex = 0, MinWidth = 150 };
        var execute = CommandButton(L("执行", "Run"), () => (string)diagnostics.SelectedItem!);
        var pregen = BuildPregenControls(CommandButton);
        var tabs = ExtensionLayout.IconTabs(
            (L("实时指标", "Live metrics"), "Activity", ExtensionLayout.Page(metrics)),
            (L("诊断与配置重载", "Diagnostics and reload"), "Terminal", ExtensionLayout.Page(
                ExtensionLayout.Caption(L("控制台命令", "Console command"), Actions(diagnostics, execute)))),
            (L("区块预生成", "Pregeneration"), "Map", ExtensionLayout.Page(pregen)));
        var console = TableIconButton(LucideIconKind.Terminal, L("打开实例控制台", "Open instance console"));
        console.Click += (_, _) =>
        {
            CloseAdministrationDrawer();
            ProfilesListBox.SelectedItem = profile;
            TerminalOverlay.IsVisible = true;
            LogViewer.TextArea.Focus();
        };
        var audit = TableIconButton(LucideIconKind.ScrollText, L("Stratum 审计日志", "Stratum audit log"));
        audit.Click += (_, e) => { OnNavigate(LogsNav, e); LogsPage.ShowSource(profile.Id, "stratum-audit.log"); };
        var header = new DockPanel();
        var actions = Actions(audit, console);
        DockPanel.SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        header.Children.Add(statusText);
        var panel = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 8 };
        panel.Children.Add(header);
        Grid.SetRow(tabs, 1);
        panel.Children.Add(tabs);
        Grid.SetRow(feedback, 2);
        panel.Children.Add(feedback);

        CancellationTokenSource? subscription = null;
        void State()
        {
            var state = _serverProcessService.GetCurrentStatus(profile.Id);
            foreach (var button in commandButtons) button.IsEnabled = state.IsRunning && state.CanSendCommands;
            if (tabs.SelectedIndex != 0) statusText.Text = state.IsRunning ? $"{profile.StratumBuild} · PID {state.ProcessId}" : L("服务器已停止", "Server stopped");
        }
        void OnState(object? sender, ServerRuntimeStatus state)
        {
            if (state.ProfileId == profile.Id) Dispatcher.UIThread.Post(() => { if (active) State(); });
        }
        void OnLine(object? sender, ProfileLogLine line)
        {
            if (line.ProfileId == profile.Id) Dispatcher.UIThread.Post(() =>
            {
                if (active && tabs.SelectedIndex != 0) feedback.Text = line.Line;
            });
        }
        async Task Watch(CancellationToken stop)
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    var state = _serverProcessService.GetCurrentStatus(profile.Id);
                    foreach (var value in metricValues.Values) value.Text = "—";
                    statusText.Text = !state.IsRunning ? L("服务器已停止", "Server stopped")
                        : L("等待 Stratum 指标管道", "Waiting for Stratum metrics") + $" · PID {state.ProcessId}";
                    if (state.IsRunning && state.ProcessId is int pid)
                    {
                        try
                        {
                            await foreach (var frame in Stratum.ReadMetricsAsync(pid, stop))
                            {
                                if (stop.IsCancellationRequested || _serverProcessService.GetCurrentStatus(profile.Id).ProcessId != pid) break;
                                foreach (var (path, value) in metricValues)
                                {
                                    var item = frame;
                                    foreach (var part in path.Split('.'))
                                        if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(part, out item)) break;
                                    value.Text = item.ValueKind switch
                                    {
                                        JsonValueKind.True => L("是", "Yes"), JsonValueKind.False => L("否", "No"),
                                        JsonValueKind.Number or JsonValueKind.String => item.ToString(), _ => "—"
                                    };
                                }
                                var phase = frame.TryGetProperty("runPhase", out var phaseValue) ? phaseValue.ToString() : "";
                                var sampled = frame.TryGetProperty("ts", out var ts) && ts.TryGetInt64(out var ms)
                                    ? DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("HH:mm:ss") : "—";
                                statusText.Text = $"{profile.StratumBuild} · PID {pid} · {phase} · {sampled}";
                            }
                        }
                        catch (Exception ex) when (ex is IOException or InvalidDataException or TimeoutException or JsonException or UnauthorizedAccessException)
                        {
                            if (stop.IsCancellationRequested) return;
                            statusText.Text = L("未收到指标，正在重连。服务端启动中或管道已被占用。", "No metrics yet. Retrying while the server starts or the pipe is busy.");
                            foreach (var value in metricValues.Values) value.Text = "—";
                        }
                    }
                    await Task.Delay(1800, stop);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        }
        void SelectTab()
        {
            subscription?.Cancel();
            subscription?.Dispose();
            subscription = null;
            State();
            if (active && tabs.SelectedIndex == 0 && IsVisible)
            {
                subscription = CancellationTokenSource.CreateLinkedTokenSource(token);
                _ = Watch(subscription.Token);
            }
        }
        tabs.SelectionChanged += (sender, e) => { if (e.Source == tabs) SelectTab(); };
        void VisibilityChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == IsVisibleProperty) SelectTab();
        }
        panel.DetachedFromVisualTree += (_, _) =>
        {
            active = false;
            _serverProcessService.StatusChanged -= OnState;
            _logTailService.ProfileLogLineReceived -= OnLine;
            PropertyChanged -= VisibilityChanged;
            tokenSource.Cancel();
            subscription?.Dispose();
            tokenSource.Dispose();
        };
        OpenAdministrationDrawer(L("Stratum 运行管理", "Stratum operations") + " · " + profile.Name, panel);
        _serverProcessService.StatusChanged += OnState;
        _logTailService.ProfileLogLineReceived += OnLine;
        PropertyChanged += VisibilityChanged;
        SelectTab();
    }

    private Control BuildPregenControls(Func<string, Func<string>, Button> command)
    {
        var shape = new ComboBox { ItemsSource = new[] { L("圆形", "Radius"), L("矩形", "Rectangle") }, SelectedIndex = 0 };
        var radius = ExtensionLayout.Integer(8, 1, int.MaxValue, _ => { });
        NumericUpDown Coord() => new() { Minimum = int.MinValue, Maximum = int.MaxValue, Value = 0, Increment = 1, FormatString = "0" };
        var x = Coord(); var z = Coord(); var x2 = Coord(); var z2 = Coord();
        var center = new CheckBox { Content = L("指定中心区块", "Specify center chunk") };
        var radiusRow = ExtensionLayout.Caption(L("半径（区块）", "Radius (chunks)"), radius);
        Grid Pair(Control first, Control second)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
            grid.Children.Add(first);
            Grid.SetColumn(second, 1);
            grid.Children.Add(second);
            return grid;
        }
        var first = Pair(ExtensionLayout.Caption("X", x), ExtensionLayout.Caption("Z", z));
        var second = Pair(ExtensionLayout.Caption("X₂", x2), ExtensionLayout.Caption("Z₂", z2));
        void Paint()
        {
            bool rect = shape.SelectedIndex == 1;
            center.IsVisible = radiusRow.IsVisible = !rect;
            first.IsVisible = rect || center.IsChecked == true;
            second.IsVisible = rect;
        }
        static string Integer(NumericUpDown field)
        {
            if (field.Value is not decimal v || v != decimal.Truncate(v)) throw new FormatException("A whole number is required.");
            return v.ToString("0", CultureInfo.InvariantCulture);
        }
        string Area() => shape.SelectedIndex == 1 ? $"rect {Integer(x)} {Integer(z)} {Integer(x2)} {Integer(z2)}"
            : $"radius {Integer(radius)}" + (center.IsChecked == true ? $" {Integer(x)} {Integer(z)}" : "");
        var state = new ComboBox { ItemsSource = new[] { "status", "pause", "resume", "skip", "stop", "queue list", "queue clear" }, SelectedIndex = 0 };
        shape.SelectionChanged += (_, _) => Paint();
        center.IsCheckedChanged += (_, _) => Paint();
        Paint();
        return new StackPanel { Spacing = 10, Children = {
            ExtensionLayout.Caption(L("预生成范围（区块坐标）", "Generation area (chunk coordinates)"), shape),
            radiusRow, center, first, second, Actions(command(L("开始预生成", "Start pregeneration"), () => "pregen start " + Area()),
                command(L("加入队列", "Add to queue"), () => "pregen queue " + Area())),
            ExtensionLayout.Caption(L("任务与队列", "Job and queue"), Actions(state, command(L("执行", "Run"), () => "pregen " + (string)state.SelectedItem!))) } };
    }
}
