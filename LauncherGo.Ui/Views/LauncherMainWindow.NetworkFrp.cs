using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using LauncherGo.Ui.Services;
using Lucide.Avalonia;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private static readonly string[] FrpConfigPatterns = ["*.toml", "*.ini", "*.json", "*.yaml", "*.yml", "*.conf", "*.cfg", "*"];

    private Button NetworkButton(LucideIconKind icon, string label, Func<Task> action)
    {
        var button = TableIconButton(icon, label);
        button.Click += async (_, _) => await NetworkAction(action, label);
        return button;
    }

    private void BuildFrpPane(StackPanel page)
    {
        var profiles = _frp.GetProfiles();
        var connections = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var connectionUpdates = new Dictionary<Guid, Action<FrpProfile, FrpRuntimeStatus>>();
        void RefreshConnections()
        {
            connectionUpdates.Clear();
            connections.Content = EditTable(FrpConnectionsTable(_frp.GetProfiles(), connectionUpdates), 0);
            _paintNetworkStatus?.Invoke();
        }
        var add = NetworkButton(LucideIconKind.Plus, L("新建启动配置", "New launch profile"), () =>
        {
            int n = 1;
            while (profiles.Any(p => p.Name == $"FRP {n}")) n++;
            _frp.AddProfile($"FRP {n}");
            ShowNetworkPane();
            return Task.CompletedTask;
        });
        var import = NetworkButton(LucideIconKind.Import, L("导入 FRP 配置", "Import FRP configuration"), async () =>
        {
            var path = await PickNetworkFile(L("选择 FRP 配置文件", "Select an FRP configuration"), FrpConfigPatterns);
            if (path != null)
            {
                _frp.AddProfile(Path.GetFileNameWithoutExtension(path), path);
                ShowNetworkPane();
            }
        });
        page.Children.Add(ListHeading(L("启动配置", "Launch profiles"), add, import));
        var table = CreateDetailTable((L("名称", "Name"), 122), (L("配置文件", "Configuration file"), 120),
            (L("状态", "Status"), 128), (L("自动启动", "Autostart"), 78), (L("运行", "Run"), 60), (L("操作", "Actions"), 152));
        var paint = new List<Action>();
        foreach (var original in profiles)
        {
            var profile = original;
            void Update(FrpProfile next)
            {
                if (next == profile) return;
                _frp.UpdateProfile(profile, next);
                profile = next;
            }
            var name = NetworkText(L("配置名称", "Profile name"), profile.Name, v =>
            {
                if (profile.Name == v) return;
                Update(profile with { Name = v });
                RefreshConnections();
            });
            var file = CreateProfileText(profile.ConfigPath);
            var status = LabeledText("");
            var auto = DetailSwitch(profile.AutoStart, L("随启动器启动", "Start with launcher") + " · " + profile.Name);
            auto.IsCheckedChanged += (_, _) =>
            {
                try { Update(profile with { AutoStart = auto.IsChecked == true }); }
                catch (Exception ex) { auto.IsChecked = profile.AutoStart; Report(profile.Name, ex.Message, true); }
            };
            var (run, showRunning) = NetworkSwitch(L("启停", "Start / stop") + " · " + profile.Name, () => _frp.GetCurrentStatus(profile.Id).IsRunning,
                () => StartFrp(profile.Id), () => StopFrp(profile.Id));
            Button edit = null!;
            var launch = NetworkButton(LucideIconKind.Settings2, L("启动设置", "Launch settings") + " · " + profile.Name, () =>
            {
                OpenFrpSettings(() => profile, Update, file, edit, RefreshConnections);
                return Task.CompletedTask;
            });
            edit = NetworkButton(LucideIconKind.FilePenLine, L("编辑配置文件", "Edit configuration") + " · " + profile.Name, async () =>
            {
                string path = _frp.ResolvePath(profile.ConfigPath);
                string saved = await File.ReadAllTextAsync(path, _networkLifetime.Token);
                var editor = new ModConfigEditorWindow(path, _localization.CurrentCulture.TwoLetterISOLanguageName == "zh", text =>
                {
                    _frp.UpdateConfigFile(path, saved, text);
                    saved = text;
                    return Task.CompletedTask;
                }, saved);
                await editor.ShowDialog(this);
                if (editor.WasSaved && NetworkPage.IsVisible && !_easySelected) ShowNetworkPane();
            });
            var restart = NetworkButton(LucideIconKind.RotateCw, L("重启", "Restart") + " · " + profile.Name, async () =>
            {
                await StopFrp(profile.Id);
                await StartFrp(profile.Id);
            });
            var remove = NetworkButton(LucideIconKind.Trash, L("移除启动配置", "Remove launch profile"), async () =>
            {
                if (!await ConfirmationWindow.Ask(this, L("移除启动配置？", "Remove launch profile?"),
                    profile.Name + Environment.NewLine + L("运行中的进程会停止，原配置文件会保留。",
                        "Any running process will stop. The configuration file will be kept."), L("移除", "Remove"), true)) return;
                await _frp.RemoveProfileAsync(profile.Id);
                _ownedFrp.Remove(profile.Id);
                ShowNetworkPane();
            });
            AddDetailRow(table, name, file, status, auto, run, Actions(launch, edit, restart, remove));
            edit.IsEnabled = profile.ConfigPath.Length > 0;
            paint.Add(() =>
            {
                var state = _frp.GetCurrentStatus(profile.Id);
                showRunning(state.IsRunning);
                restart.IsEnabled = state.IsRunning;
                status.Text = state.IsRunning ? L("运行中", "Running") + " · " + state.ProcessId : L("已停止", "Stopped");
                connectionUpdates.GetValueOrDefault(profile.Id)?.Invoke(profile, state);
            });
        }
        if (profiles.Count == 0) AddTableMessage(table, L("暂无 FRP 启动配置", "No FRP launch profiles"));
        page.Children.Add(EditTable(table, 1));
        page.Children.Add(ListHeading(L("连接信息", "Connections")));
        page.Children.Add(connections);
        RefreshConnections();
        _paintNetworkStatus = () => { foreach (var update in paint) update(); };
    }

    private Grid FrpConnectionsTable(IReadOnlyList<FrpProfile> profiles, Dictionary<Guid, Action<FrpProfile, FrpRuntimeStatus>> updates)
    {
        var table = CreateDetailTable((L("名称", "Name"), 180), (L("协议", "Protocol"), 80),
            (L("本地服务", "Local service"), 210), (L("公网连接", "Public connection"), 240), (_localization["QqbotLatency"], 140));
        foreach (var profile in profiles)
        {
            if (Path.GetFileNameWithoutExtension(profile.ExecutablePath.Replace('\\', '/')).Equals("frps", StringComparison.OrdinalIgnoreCase)
                || !Path.GetExtension(profile.ConfigPath).Equals(".toml", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                var doc = new FrpClientDocument(File.ReadAllText(_frp.ResolvePath(profile.ConfigPath)));
                if (doc.IsServerConfig) continue;
                var rows = new List<FrpConnectionRow>();
                foreach (var mapping in doc.Mappings.Where(mapping => mapping.Enabled))
                {
                    var name = CreateProfileText(mapping.Name);
                    ToolTip.SetTip(name, profile.Name);
                    var nameCell = NameWithStatusDot(name, out var dot);
                    var local = mapping.LocalService;
                    var address = CreateProfileText("");
                    var latency = CreateProfileText("—");
                    var publicCell = CopyCell(address, L("复制公网连接", "Copy public connection"), out var copy);
                    rows.Add(new(mapping, dot, address, copy, latency));
                    AddDetailRow(table, nameCell, mapping.Type.ToUpperInvariant(), local.Length > 0
                        ? CopyCell(CreateProfileText(local), L("复制本地服务", "Copy local service")) : LabeledText("—"), publicCell, latency);
                }
                if (rows.Count > 0) updates[profile.Id] = MonitorFrpConnections(table, doc, rows);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or OverflowException)
            {
                AddTableMessage(table, profile.Name + " · " + ex.Message);
            }
        }
        if (table.RowDefinitions.Count == 1) AddTableMessage(table, L("配置文件中暂无连接信息", "No connections in the configuration files"));
        return table;
    }

    private sealed record FrpConnectionRow(FrpMapping Mapping, Ellipse Dot, TextBlock Address, Button Copy, TextBlock Latency);

    private Action<FrpProfile, FrpRuntimeStatus> MonitorFrpConnections(Grid table, FrpClientDocument doc, List<FrpConnectionRow> rows)
    {
        var mappings = rows.Select(row => row.Mapping).ToArray();
        CancellationTokenSource? pending = null;
        FrpConnectionProbe? probe = null;
        (bool Running, int? Pid, DateTimeOffset? Started)? process = null;
        long nextCheck = 0;
        table.DetachedFromVisualTree += (_, _) => pending?.Cancel();

        async Task Check(FrpProfile profile, CancellationTokenSource request)
        {
            try
            {
                if (probe == null)
                {
                    var source = await File.ReadAllTextAsync(_frp.ResolvePath(profile.ConfigPath), request.Token);
                    request.Token.ThrowIfCancellationRequested();
                    if (source != doc.Source) doc = new FrpClientDocument(source);
                    probe = new FrpConnectionProbe(doc);
                }
                var readings = await probe.CheckAsync(mappings, request.Token);
                if (request.IsCancellationRequested) return;
                var checkedAt = DateTimeOffset.Now;
                for (int i = 0; i < rows.Count; i++)
                    PaintFrpConnection(rows[i], profile, doc, readings[i], checkedAt);
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or OverflowException)
            {
                if (request.IsCancellationRequested) return;
                var unavailable = new FrpConnectionReading(FrpConnectionState.ApiUnavailable, Detail: ex.Message);
                foreach (var row in rows) PaintFrpConnection(row, profile, doc, unavailable, DateTimeOffset.Now);
            }
            finally
            {
                if (pending == request)
                {
                    pending = null;
                    nextCheck = Environment.TickCount64 + 10_000;
                }
                request.Dispose();
            }
        }

        return (profile, runtime) =>
        {
            var identity = (runtime.IsRunning, runtime.ProcessId, runtime.StartedAtUtc);
            if (process != identity)
            {
                process = identity;
                var previous = pending;
                pending = null;
                previous?.Cancel();
                probe = null;
                nextCheck = 0;
                var initial = new FrpConnectionReading(runtime.IsRunning ? FrpConnectionState.Checking : FrpConnectionState.Stopped);
                foreach (var row in rows) PaintFrpConnection(row, profile, doc, initial, null);
            }
            if (!runtime.IsRunning || pending != null || Environment.TickCount64 < nextCheck || _networkClosed) return;
            pending = CancellationTokenSource.CreateLinkedTokenSource(_networkLifetime.Token);
            _ = Check(profile, pending);
        };
    }

    private void PaintFrpConnection(FrpConnectionRow row, FrpProfile profile, FrpClientDocument doc,
        FrpConnectionReading reading, DateTimeOffset? checkedAt)
    {
        var (mapping, dot, address, copy, latency) = row;
        var reported = reading.State == FrpConnectionState.Running ? reading.Address : null;
        var remote = string.Join(Environment.NewLine, mapping.PublicConnections(doc.Server, reported));
        copy.IsVisible = remote.Length > 0;
        copy.Tag = copy.IsVisible ? remote : null;
        address.Text = copy.IsVisible ? remote : mapping.PortMapping && mapping.RemotePort == 0 ? L("服务端分配", "Server-assigned") : "—";
        var (color, labelKey) = reading.State switch
        {
            FrpConnectionState.Stopped => (Brushes.Gray, "FrpConnectionStopped"),
            FrpConnectionState.Checking => (Brushes.DodgerBlue, "FrpConnectionChecking"),
            FrpConnectionState.Running => (Brushes.SeaGreen, "FrpConnectionRegistered"),
            FrpConnectionState.Waiting => (Brushes.DodgerBlue, "FrpConnectionWaiting"),
            FrpConnectionState.Closed => (Brushes.Gray, "FrpConnectionClosed"),
            FrpConnectionState.StartError => (Brushes.IndianRed, "FrpConnectionStartError"),
            FrpConnectionState.HealthCheckFailed => (Brushes.IndianRed, "FrpConnectionHealthCheckFailed"),
            FrpConnectionState.NotReported => (Brushes.DarkOrange, "FrpConnectionNotReported"),
            FrpConnectionState.PublicReachable => (Brushes.SeaGreen, "FrpConnectionPublicReachable"),
            FrpConnectionState.PublicUnreachable => (Brushes.IndianRed, "FrpConnectionPublicUnreachable"),
            FrpConnectionState.ServerReachable => (Brushes.DodgerBlue, "FrpConnectionServerReachable"),
            FrpConnectionState.ServerUnreachable => (Brushes.IndianRed, "FrpConnectionServerUnreachable"),
            FrpConnectionState.ApiUnavailable => (Brushes.DarkOrange, "FrpConnectionApiUnavailable"),
            _ => (Brushes.DarkOrange, "FrpConnectionUnknown")
        };
        var lines = new List<string> { _localization[labelKey], $"{profile.Name} · {mapping.Name} · {mapping.Type.ToUpperInvariant()}",
            _localization.Format("FrpConnectionServerAddress", FrpMapping.Endpoint(doc.Server, doc.Port)) };
        if (mapping.LocalService.Length > 0) lines.Add(_localization.Format("FrpConnectionLocalAddress", mapping.LocalService));
        if (remote.Length > 0) lines.Add(_localization.Format("FrpConnectionPublicAddress", remote));
        if (reading.State == FrpConnectionState.ApiUnavailable && reading.Address != null)
            lines.Add(_localization.Format("FrpConnectionApiAddress", reading.Address));
        var latencyTip = _localization[labelKey];
        latency.Text = "—";
        if (reading.Latency is { } measurement)
        {
            string value = measurement.Duration is { } elapsed ? elapsed.TotalMilliseconds < 1 ? "<1 ms"
                : elapsed.TotalMilliseconds.ToString("N0", _localization.CurrentCulture) + " ms" : "—";
            latency.Text = measurement.Target == FrpLatencyTarget.PublicTcp || measurement.Duration == null
                ? value : _localization.Format("FrpLatencyServerValue", value);
            var targetKey = measurement.Target switch
            {
                FrpLatencyTarget.PublicTcp => "FrpLatencyPublicTcp",
                FrpLatencyTarget.ServerTcp => "FrpLatencyServerTcp",
                _ => "FrpLatencyServerIcmp"
            };
            latencyTip = _localization.Format(targetKey, measurement.Endpoint, value);
            lines.Add(latencyTip);
            if (measurement.Error is { } error)
            {
                latencyTip += Environment.NewLine + error;
                if (error != reading.Detail) lines.Add(error);
            }
        }
        ToolTip.SetTip(latency, latencyTip);
        AutomationProperties.SetName(latency, latencyTip);
        if (!string.IsNullOrEmpty(reading.Detail)) lines.Add(reading.Detail);
        if (reading.State is FrpConnectionState.PublicReachable or FrpConnectionState.PublicUnreachable
            or FrpConnectionState.ServerReachable or FrpConnectionState.ServerUnreachable ||
            reading is { State: FrpConnectionState.Unknown, Detail: null })
            lines.Add(_localization["FrpConnectionEnableApi"]);
        if (checkedAt.HasValue) lines.Add(_localization.Format("FrpConnectionLastChecked", checkedAt.Value));
        var tip = string.Join(Environment.NewLine, lines);
        dot.Fill = color;
        ToolTip.SetTip(dot, tip);
        AutomationProperties.SetName(dot, tip);
    }

    private void OpenFrpSettings(Func<FrpProfile> current, Action<FrpProfile> save, TextBlock file, Button edit, Action refreshConnections)
    {
        var section = new StackPanel { Spacing = 10 };
        section.DetachedFromVisualTree += (_, _) => refreshConnections();
        var content = new ScrollViewer { Content = section, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        OpenAdministrationDrawer(L("启动设置", "Launch settings") + " · " + current().Name, content);
        BuildFrpSettings(section, current, save, file, edit);
    }

    private async Task StopFrp(Guid id)
    {
        await _frp.StopAsync(id);
        _ownedFrp.Remove(id);
    }

    private void BuildFrpSettings(StackPanel section, Func<FrpProfile> current, Action<FrpProfile> save, TextBlock file, Button edit)
    {
        section.Children.Add(ListHeading(L("启动设置", "Launch settings") + " · " + current().Name));
        var form = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 14, RowSpacing = 8 };
        void Field(string label, Control input)
        {
            int row = form.RowDefinitions.Count;
            form.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var caption = LabeledText(label);
            Grid.SetRow(caption, row); Grid.SetRow(input, row); Grid.SetColumn(input, 1);
            form.Children.Add(caption); form.Children.Add(input);
        }
        DockPanel WithPicker(TextBox input, string title, string[]? filePatterns = null)
        {
            var pick = NetworkButton(LucideIconKind.FolderOpen, title, async () =>
            {
                if (filePatterns == null) await PickDirectory(input, title, _frp.ResolvePath("."));
                else if (await PickNetworkFile(title, filePatterns) is { } path) input.Text = path;
                FlushNetworkEdits();
            });
            pick.Margin = new Thickness(6, 0, 0, 0);
            var panel = new DockPanel();
            DockPanel.SetDock(pick, Dock.Right);
            panel.Children.Add(pick); panel.Children.Add(input);
            return panel;
        }
        var mappings = new StackPanel { Spacing = 6 };
        var executable = L("可执行文件", "Executable");
        Field(executable, WithPicker(NetworkText(executable, current().ExecutablePath, v =>
        {
            save(current() with { ExecutablePath = v });
            ShowFrpMappings(mappings, current());
        }),
            L("选择可执行文件", "Choose executable"), OperatingSystem.IsWindows() ? ["*.exe"] : ["*"]));
        var config = L("配置文件", "Configuration file");
        Field(config, WithPicker(NetworkText(config, current().ConfigPath, path =>
        {
            save(current() with { ConfigPath = path });
            file.Text = path;
            edit.IsEnabled = path.Length > 0;
            ShowFrpMappings(mappings, current());
        }), L("选择配置文件", "Choose configuration file"), FrpConfigPatterns));
        var args = L("启动参数", "Arguments");
        var arguments = NetworkText(args, current().Arguments, v => save(current() with { Arguments = v }));
        arguments.PlaceholderText = "-c \"{config}\"";
        Field(args, arguments);
        var cwd = L("工作目录", "Working directory");
        var directory = NetworkText(cwd, current().WorkingDirectory, v => save(current() with { WorkingDirectory = v }));
        directory.PlaceholderText = L("默认使用配置文件所在目录", "Defaults to the configuration file's directory");
        Field(cwd, WithPicker(directory, L("选择工作目录", "Choose working directory")));
        section.Children.Add(form);
        section.Children.Add(mappings);
        ShowFrpMappings(mappings, current());
    }

    // Only the optional mapping table interprets client TOML. All launch profiles can edit their original file.
    private void ShowFrpMappings(StackPanel host, FrpProfile profile)
    {
        host.Children.Clear();
        var file = profile.ConfigPath;
        if (Path.GetFileNameWithoutExtension(profile.ExecutablePath).Equals("frps", StringComparison.OrdinalIgnoreCase)) return;
        if (!Path.GetExtension(file).Equals(".toml", StringComparison.OrdinalIgnoreCase)) return;
        string path = _frp.ResolvePath(file);
        if (!File.Exists(path)) return;
        FrpClientDocument doc;
        try { doc = new FrpClientDocument(File.ReadAllText(path)); }
        catch (Exception ex) when (ex is InvalidDataException or OverflowException or IOException)
        {
            host.Children.Add(LabeledText(L("请使用配置文件编辑器查看此文件。", "Open this file in the configuration editor.")));
            return;
        }
        if (doc.IsServerConfig) return;
        string baseline = doc.Source;
        void Write()
        {
            var text = doc.Render();
            _frp.UpdateConfigFile(path, baseline, text);
            baseline = text;
        }
        void Change(Action action)
        {
            try { action(); Write(); }
            catch (Exception ex) { Report(L("端口映射", "Port mappings"), ex.Message, true); ShowFrpMappings(host, profile); }
        }
        void EditText(string value, Func<string> get, Action<string> set)
        {
            string previous = get();
            set(value);
            try { Write(); }
            catch { set(previous); throw; }
        }
        var add = AddListButton(L("添加映射", "Add mapping"), () =>
        {
            FlushNetworkEdits();
            int n = 1;
            while (doc.Mappings.Any(r => r.Name == $"game-{n}")) n++;
            Change(() => doc.Mappings.Add(new FrpMapping { Name = $"game-{n}" }));
            ShowFrpMappings(host, profile);
        });
        host.Children.Add(ListHeading(L("端口映射", "Port mappings"), add));
        var table = CreateDetailTable((L("启用", "Enabled"), 58), (L("名称", "Name"), 112), (L("协议", "Protocol"), 100),
            (L("本地地址", "Local host"), 118), (L("本地端口", "Local port"), 100),
            (L("远端端口", "Remote port"), 140), (L("操作", "Actions"), 58));
        foreach (var row in doc.Mappings)
        {
            var remove = RemoveDraftButton(L("删除映射", "Delete mapping"), () => row.Name, () =>
            {
                FlushNetworkEdits();
                Change(() => doc.Mappings.Remove(row));
                ShowFrpMappings(host, profile);
            });
            var name = NetworkText(L("映射名称", "Mapping name"), row.Name, v => EditText(v, () => row.Name, value => row.Name = value));
            var toggle = ScheduleToggle(L("启用映射", "Enable mapping"), row.Enabled, v => Change(() => row.Enabled = v));
            AddDetailRow(table, toggle, name, row.PortMapping ? ScheduleChoice(L("协议", "Protocol"), row.Type == "tcp" ? 0 : 1,
                    ["TCP", "UDP"], i => Change(() => row.Type = i == 0 ? "tcp" : "udp")) : LabeledText(row.Type),
                row.PortMapping && !row.UsesPlugin ? NetworkText("localIP", row.LocalHost,
                    v => EditText(v, () => row.LocalHost, value => row.LocalHost = value)) : LabeledText("—"),
                row.PortMapping && !row.UsesPlugin ? ScheduleNumber("localPort", row.LocalPort, 1, 65535, v => Change(() => row.LocalPort = v)) : LabeledText("—"),
                row.PortMapping ? FrpRemotePort(row.RemotePort, v => Change(() => row.RemotePort = v)) : LabeledText("—"), remove);
        }
        if (doc.Mappings.Count == 0) AddTableMessage(table, L("暂无映射", "No mappings"));
        host.Children.Add(EditTable(table, 1));
    }

    private NumericUpDown FrpRemotePort(int value, Action<int> change)
    {
        var input = new NumericUpDown { Minimum = 0, Maximum = 65535, Increment = 1, FormatString = "0",
            Value = value == 0 ? null : value, PlaceholderText = L("服务端分配", "Server-assigned"), ShowButtonSpinner = false };
        AutomationProperties.SetName(input, L("远端端口", "Remote port"));
        ToolTip.SetTip(input, L("留空或填写 0 时由服务端分配端口。", "Leave empty or enter 0 for a server-assigned port."));
        input.ValueChanged += (_, args) =>
        {
            var port = (int)(args.NewValue ?? 0);
            if (port != (int)(args.OldValue ?? 0)) change(port);
        };
        return input;
    }
}
