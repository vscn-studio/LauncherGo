using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using Lucide.Avalonia;
using Tomlyn.Parsing;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private string _frpDiskSource = "", _frpRaw = "";
    private string? _vendorSource, _vendorText;

    private void ReadFrpDocument(string text)
    {
        _frpRaw = text;
        _frpDocument = null;
        _frpParseError = null;
        try { _frpDocument = new FrpClientDocument(text); }
        catch (Exception ex) { _frpParseError = ex.Message; }
    }

    private void BuildFrpPane(StackPanel page)
    {
        var options = _frpOptions!;
        var clients = CreateDetailTable((L("客户端", "Client"), 125), (L("状态", "Status"), 142),
            (L("启动命令", "Start command"), 176), (L("随启动器启动", "Autostart"), 105), (L("运行", "Run"), 60), (L("操作", "Actions"), 82));
        var updates = new List<Action>();
        TextBox? vendorCommand = null;
        void Client(IFrpService service, bool thirdParty)
        {
            string name = thirdParty ? L("第三方 frpc", "Third-party frpc") : "FRP";
            var status = LabeledText("");
            var serviceName = thirdParty ? "frpc" : "FRP";
            var run = NetworkSwitch(L("启停", "Start / stop") + " " + name, () => service.GetCurrentStatus().IsRunning,
                async () => { if (await SaveFrpDraftAsync()) await StartNetwork(serviceName, service.StartAsync); },
                async () => { await StopFrpAsync(service); _networkInUse.Remove(serviceName); });
            var command = ScheduleText(L("启动命令", "Start command"), thirdParty ? options.ThirdPartyFrpcCommand : options.FrpCommand,
                v => { if (thirdParty) options.ThirdPartyFrpcCommand = v; else options.FrpCommand = v; });
            if (thirdParty) vendorCommand = command;
            var auto = ScheduleToggle(L("随启动器启动", "Start with launcher") + " " + name, thirdParty ? _vendorAuto : _frpAuto,
                v => { if (thirdParty) _vendorAuto = v; else _frpAuto = v; });
            var import = ImportClientButton(L("导入客户端", "Import client") + " · " + name, service.ImportExecutableAsync);
            var edit = TableIconButton(LucideIconKind.FilePenLine, L("编辑配置文件", "Edit configuration") + " · " + name);
            edit.Click += async (_, _) => await NetworkAction(() => EditFrpTextAsync(service, thirdParty));
            AddDetailRow(clients, name, status, command, auto, run, Actions(import, edit));
            updates.Add(() =>
            {
                var state = service.GetCurrentStatus();
                run.IsChecked = state.IsRunning;
                status.Text = state.IsRunning ? L("运行中", "Running") + " · " + state.ProcessId : L("已停止", "Stopped");
                import.IsEnabled = !state.IsRunning;
                edit.IsEnabled = !thirdParty || options.ThirdPartyFrpcLaunchMode == ThirdPartyFrpcLaunchMode.ConfigFile;
            });
        }
        Client(_frp, false);
        Client(_vendor, true);
        page.Children.Add(EditTable(clients, 2));
        var mode = ScheduleChoice(L("第三方启动模式", "Third-party mode"), (int)options.ThirdPartyFrpcLaunchMode,
            [L("配置文件", "Config file"), L("仅命令", "Command only")], v =>
            {
                options.ThirdPartyFrpcLaunchMode = (ThirdPartyFrpcLaunchMode)v;
                if (options.ThirdPartyFrpcCommand is "" or FrpIntegrationSettings.DefaultThirdPartyFrpcConfigCommand or FrpIntegrationSettings.DefaultThirdPartyFrpcCommand)
                    vendorCommand!.Text = options.ThirdPartyFrpcLaunchMode == ThirdPartyFrpcLaunchMode.CommandOnly
                        ? FrpIntegrationSettings.DefaultThirdPartyFrpcCommand : FrpIntegrationSettings.DefaultThirdPartyFrpcConfigCommand;
                SetVendorCommandVisibility();
                _paintNetworkStatus?.Invoke();
            });
        void SetVendorCommandVisibility()
        {
            bool masked = options.ThirdPartyFrpcLaunchMode == ThirdPartyFrpcLaunchMode.CommandOnly;
            vendorCommand!.PasswordChar = masked ? '●' : '\0';
            vendorCommand.Classes.Set("revealPasswordButton", masked);
            vendorCommand.RevealPassword = false;
        }
        SetVendorCommandVisibility();
        _paintNetworkStatus = () => { foreach (var update in updates) update(); };
        if (_frpDocument is not { } config)
        {
            page.Children.Add(FieldCaption(L("第三方启动模式", "Third-party mode"), mode));
            page.Children.Add(new SelectableTextBlock { Text = _frpParseError, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            return;
        }
        page.Children.Add(FieldLine(
            FieldCaption(L("FRP 服务端", "FRP server"), ScheduleText("serverAddr", config.Server, v => config.Server = v), 208),
            FieldCaption(L("服务端口", "Server port"), ScheduleNumber("serverPort", config.Port, 1, 65535, v => config.Port = v), 106),
            FieldCaption(L("第三方启动模式", "Third-party mode"), mode)));
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Refresh()
        {
            var table = CreateDetailTable((L("启用", "Enabled"), 58), (L("名称", "Name"), 116), (L("协议", "Protocol"), 106),
                (L("本地地址", "Local host"), 128), (L("本地端口", "Local port"), 103),
                (L("远端端口", "Remote port"), 103), (L("操作", "Actions"), 58));
            foreach (var row in config.Mappings)
            {
                var remove = RemoveDraftButton(L("删除映射", "Delete mapping"), () => row.Name,
                    () => { config.Mappings.Remove(row); Refresh(); });
                var basic = row.PortMapping;
                AddDetailRow(table, ScheduleToggle(L("启用映射", "Enable mapping"), row.Enabled, v => row.Enabled = v),
                    ScheduleText(L("映射名称", "Mapping name"), row.Name, v => row.Name = v),
                    basic ? ScheduleChoice(L("协议", "Protocol"), row.Type == "tcp" ? 0 : 1, ["TCP", "UDP"], v => row.Type = v == 0 ? "tcp" : "udp") : LabeledText(row.Type),
                    basic && !row.UsesPlugin ? ScheduleText("localIP", row.LocalHost, v => row.LocalHost = v) : LabeledText(row.UsesPlugin ? L("插件", "Plugin") : "—"),
                    basic && !row.UsesPlugin ? ScheduleNumber("localPort", row.LocalPort, 0, 65535, v => row.LocalPort = v) : LabeledText("—"),
                    basic ? ScheduleNumber("remotePort", row.RemotePort, 0, 65535, v => row.RemotePort = v) : LabeledText("—"), remove);
            }
            if (config.Mappings.Count == 0) AddTableMessage(table, L("暂无映射", "No mappings"));
            host.Content = EditTable(table, 1);
        }
        page.Children.Add(ListHeading(L("端口映射", "Port mappings"), AddListButton(L("添加映射", "Add mapping"), () =>
        {
            int n = 1;
            while (config.Mappings.Any(r => r.Name == $"game-{n}")) n++;
            config.Mappings.Add(new FrpMapping { Name = $"game-{n}" });
            Refresh();
        })));
        page.Children.Add(host);
        Refresh();
    }

    private async Task EditFrpTextAsync(IFrpService service, bool thirdParty)
    {
        string text;
        if (thirdParty)
        {
            _vendorSource ??= await service.LoadConfigAsync();
            text = _vendorText ?? _vendorSource;
        }
        else text = _frpDocument?.Render(validate: false) ?? _frpRaw;
        var editor = new ModConfigEditorWindow(service.ConfigPath, _localization.CurrentCulture.Name.StartsWith("zh"), value =>
        {
            if (thirdParty) _vendorText = value;
            else
            {
                var syntax = SyntaxParser.Parse(value);
                if (syntax.HasErrors) throw new InvalidDataException(syntax.Diagnostics.ToString());
                ReadFrpDocument(value);
            }
            return Task.CompletedTask;
        }, text);
        await editor.ShowDialog(this);
        if (!editor.WasSaved || !NetworkPage.IsVisible) return;
        await ShowNetworkPaneAsync();
        NetworkMessage.Text = L("配置草稿已更新", "Configuration draft updated");
    }

    private bool NetworkDraftChanged()
    {
        var prefs = _preferencesService.Load();
        if (_easySelected) return _easyOptions != null && EasyDraftChanged(prefs);
        if (_frpOptions == null) return false;
        try
        {
            return (_frpDocument?.Render() ?? _frpRaw) != _frpDiskSource ||
                (_vendorText != null && _vendorText != _vendorSource) || _frpAuto != prefs.AutoStartFrpOnLaunch ||
                _vendorAuto != prefs.AutoStartThirdPartyFrpcOnLaunch || _frpOptions != prefs.Frp;
        }
        catch (InvalidDataException) { return true; }
    }

    private async Task<bool> SaveFrpDraftAsync()
    {
        var options = _frpOptions!;
        var prefs = _preferencesService.Load();
        string config = _frpDocument?.Render(validate: false) ?? _frpRaw;
        bool fileChanged = config != _frpDiskSource;
        bool vendorChanged = _vendorText != null && _vendorText != _vendorSource;
        if (fileChanged) _frpDocument?.ValidateMappings();
        var affected = new List<(string Name, IFrpService Service)>();
        if ((fileChanged || options.FrpCommand != prefs.Frp.FrpCommand) && _frp.GetCurrentStatus().IsRunning) affected.Add(("FRP", _frp));
        if ((vendorChanged || options.ThirdPartyFrpcCommand != prefs.Frp.ThirdPartyFrpcCommand ||
            options.ThirdPartyFrpcLaunchMode != prefs.Frp.ThirdPartyFrpcLaunchMode) && _vendor.GetCurrentStatus().IsRunning) affected.Add(("frpc", _vendor));
        if (affected.Count > 0 && !await ConfirmNetworkRestart(string.Join(", ", affected.Select(a => a.Name)))) return false;
        async Task<bool> NeedsWrite(IFrpService service, string? baseline, string draft)
        {
            var disk = await service.LoadConfigAsync();
            if (disk == draft) return false;
            if (disk != baseline) throw new IOException(L("配置文件已被其他程序修改，请重新加载。", "The configuration changed on disk. Reload it before applying."));
            return true;
        }
        bool writeFrp = fileChanged && await NeedsWrite(_frp, _frpDiskSource, config);
        bool writeVendor = vendorChanged && await NeedsWrite(_vendor, _vendorSource, _vendorText!);
        if (writeFrp) await _frp.SaveConfigAsync(config);
        if (writeVendor) await _vendor.SaveConfigAsync(_vendorText!);
        prefs = _preferencesService.Load();
        if (prefs.Frp != options || prefs.AutoStartFrpOnLaunch != _frpAuto || prefs.AutoStartThirdPartyFrpcOnLaunch != _vendorAuto)
        {
            prefs.Frp = options with { };
            prefs.AutoStartFrpOnLaunch = _frpAuto;
            prefs.AutoStartThirdPartyFrpcOnLaunch = _vendorAuto;
            _preferencesService.Save(prefs);
        }
        _frpDiskSource = config;
        if (vendorChanged) _vendorSource = _vendorText;
        await Task.WhenAll(affected.Select(async item =>
        {
            var (name, service) = item;
            await StopFrpAsync(service);
            await StartNetwork(name, service.StartAsync);
        }));
        if (NetworkPage.IsVisible && !_easySelected) await ShowNetworkPaneAsync(true);
        NetworkMessage.Text = L("配置已应用", "Configuration applied");
        return true;
    }

    private Task<bool> ConfirmNetworkRestart(string names) => ConfirmationWindow.Ask(this,
        L("应用配置并重启服务？", "Apply and restart services?"), names, L("应用并重启", "Apply and restart"));
}
