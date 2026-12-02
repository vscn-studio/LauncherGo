using System.Security.Cryptography;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Styling;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private enum IntegrationGroup { None, Mcp, Hooks, Robots }
    private readonly IMcpService _mcp;
    private readonly IInstanceHookService _hooks;
    private readonly IRobotService _robot;
    private IntegrationGroup _integration;
    private string _integrationTab = "";
    private bool _restoreIntegrationSidebar, _integrationBusy, _integrationsReady;
    private Action? _refreshIntegration;
    private int _integrationGeneration;
    private string? _hookLoadError;

    private void NavigateIntegration(IntegrationGroup group)
    {
        if (_integration == group) return;
        FlushNetworkEdits();
        _refreshIntegration = null;
        _integrationGeneration++;
        if (_integration == IntegrationGroup.None)
        {
            _restoreIntegrationSidebar = !_sidebarCollapsed;
            SetSidebarCollapsed(true);
        }
        _integration = group;
        IntegrationsPage.IsVisible = group != IntegrationGroup.None;
        if (group == IntegrationGroup.None)
        {
            IntegrationBody.Content = null;
            if (_restoreIntegrationSidebar) SetSidebarCollapsed(false);
            _restoreIntegrationSidebar = false;
            return;
        }
        _integrationTab = group == IntegrationGroup.Hooks ? "webhook" : "connection";
        ShowIntegrationPane();
    }

    private void ShowIntegrationPane()
    {
        if (_integration == IntegrationGroup.None) return;
        FlushNetworkEdits();
        var generation = ++_integrationGeneration;
        _refreshIntegration = null;
        IntegrationTabs.Children.Clear();
        IntegrationGroupTitle.Text = _integration switch {
            IntegrationGroup.Mcp => L("MCP 服务器", "MCP server"), IntegrationGroup.Hooks => L("网络钩子", "Webhooks"), _ => L("机器人", "Bots")
        };
        void Tab(string key, string title, LucideIconKind icon)
        {
            var nav = new Button { Classes = { "nav", "settingsNav" }, Content = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 10,
                Children = { new LucideIcon { Kind = icon, Size = 17 }, LabeledText(title) }
            } };
            nav.Classes.Set("active", _integrationTab == key);
            if (_integrationTab == key) IntegrationTitle.Text = title;
            nav.Click += (_, _) => { if (_integrationTab != key) { _integrationTab = key; ShowIntegrationPane(); } };
            IntegrationTabs.Children.Add(nav);
        }
        if (_integration == IntegrationGroup.Hooks)
        {
            Tab("webhook", "Webhook", LucideIconKind.Webhook);
            Tab("smtp", "SMTP", LucideIconKind.Mail);
        }
        else if (_integration == IntegrationGroup.Mcp) Tab("connection", L("连接", "Connection"), LucideIconKind.Plug);
        else Tab("connection", "OneBot", LucideIconKind.Bot);
        Tab("logs", L("日志", "Logs"), LucideIconKind.ScrollText);
        if (_integrationTab == "logs")
        {
            var editor = new LogTextEditor { WordWrap = true, FontSize = 12, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            if (this.FindResource("ConsoleFont") is Avalonia.Media.FontFamily font) editor.FontFamily = font;
            string previous = "";
            _refreshIntegration = () =>
            {
                var lines = _integration switch {
                    IntegrationGroup.Mcp => _mcp.GetLog(), IntegrationGroup.Hooks => _hooks.GetLog(), _ => _robot.GetConsoleLines()
                };
                var text = string.Join(Environment.NewLine, lines.TakeLast(500));
                if (text == previous) return;
                var follow = editor.SelectionLength == 0 && editor.VerticalOffset >= editor.ExtentHeight - editor.ViewportHeight - 1;
                if (previous.Length > 0 && text.StartsWith(previous + Environment.NewLine, StringComparison.Ordinal))
                    editor.Document.Insert(editor.Document.TextLength, text[previous.Length..]);
                else editor.Text = text;
                previous = text;
                if (follow) editor.ScrollToEnd();
            };
            IntegrationBody.Content = editor;
            _refreshIntegration();
            return;
        }
        var page = new StackPanel { Spacing = 12 };
        IntegrationBody.Content = new ScrollViewer { Content = page, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        try
        {
            if (_integration == IntegrationGroup.Mcp) BuildMcpPane(page);
            else if (_integration == IntegrationGroup.Hooks) BuildHookPane(page, _integrationTab == "smtp" ? PushChannel.Smtp : PushChannel.Webhook);
            else _ = BuildOneBotPaneAsync(page, generation);
        }
        catch (Exception ex) { page.Children.Add(LabeledText(ex.Message)); }
    }

    private async Task IntegrationAction(Func<Task> action, string label)
    {
        if (_integrationBusy || _networkClosed) return;
        _integrationBusy = true;
        IntegrationBody.IsEnabled = IntegrationTabs.IsEnabled = false;
        try
        {
            FlushNetworkEdits();
            await action();
        }
        catch (OperationCanceledException) when (_networkClosed) { }
        catch (Exception ex) { Report(label, ex.Message, true); }
        finally
        {
            _integrationBusy = false;
            IntegrationBody.IsEnabled = IntegrationTabs.IsEnabled = true;
            if (!_networkClosed) _refreshIntegration?.Invoke();
        }
    }

    private void ServiceStatus(StackPanel page, string label, Func<bool> running, Func<Task> start, Func<Task> stop, Control fields, Func<string>? activeStatus = null)
    {
        var run = DetailSwitch(running(), label);
        var status = LabeledText("");
        bool painting = false;
        run.IsCheckedChanged += async (_, _) =>
        {
            bool requested = run.IsChecked == true;
            if (!painting && requested != running()) await IntegrationAction(requested ? start : stop, label);
        };
        page.Children.Add(ListHeading(L("运行状态", "Service status"), run));
        page.Children.Add(status);
        _refreshIntegration = () =>
        {
            bool active = running();
            painting = true;
            run.IsChecked = active;
            painting = false;
            fields.IsEnabled = !active;
            status.Text = active ? activeStatus?.Invoke() ?? L("运行中", "Running") : L("已停止", "Stopped");
        };
        _refreshIntegration();
    }

    private void ChangePreferences(Action<LauncherPreferences> change)
    {
        var prefs = _preferencesService.Load();
        change(prefs);
        _preferencesService.Save(prefs);
    }

    private McpSettings McpConnection()
    {
        var prefs = _preferencesService.Load();
        if (string.IsNullOrEmpty(prefs.Mcp.Token))
        {
            prefs.Mcp.Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _preferencesService.Save(prefs);
        }
        return prefs.Mcp;
    }

    private void BuildMcpPane(StackPanel page)
    {
        var settings = McpConnection();
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = settings.Port, FormatString = "0" };
        var endpoint = new TextBox { Text = settings.Endpoint, IsReadOnly = true };
        var token = new TextBox { Text = settings.Token, IsReadOnly = true, PasswordChar = '●' };
        port.ValueChanged += (_, _) =>
        {
            if (port.Value is not { } n || (int)n == settings.Port) return;
            ChangePreferences(p => p.Mcp.Port = (int)n);
            settings.Port = (int)n;
            endpoint.Text = settings.Endpoint;
        };
        var field = Caption(L("本机端口", "Local port"), port);
        ServiceStatus(page, L("启停 MCP 服务器", "Start / stop MCP server"), () => _mcp.IsRunning,
            () => _mcp.StartAsync(McpConnection(), _networkLifetime.Token), () => _mcp.StopAsync(), field);
        page.Children.Add(CheckOption(L("随启动器启动", "Start with launcher"), settings.StartOnLaunch, v => ChangePreferences(p => p.Mcp.StartOnLaunch = v)));
        page.Children.Add(EasyFields(2, 220, field, ShareField(L("连接地址", "Endpoint"), endpoint)));
        page.Children.Add(ShareField(L("Bearer 令牌", "Bearer token"), token));
        page.Children.Add(ListHeading(L("可用工具", "Available tools")));
        var table = CreateDetailTable((L("名称", "Name"), 150), (L("功能", "Description"), 220));
        AddDetailRow(table, LabeledText("list_instances"), LabeledText(L("列出实例和启停状态", "List instances and running states")));
        AddDetailRow(table, LabeledText("instance_status"), LabeledText(L("查询实例资源占用和在线玩家", "Read resource use and online players")));
        AddDetailRow(table, LabeledText("list_mods"), LabeledText(L("查询实例的模组和版本", "List installed mods and versions")));
        page.Children.Add(EditTable(table, 1));
    }

    private async Task OpenHooksAsync(string workspace)
    {
        try { await _hooks.OpenWorkspaceAsync(workspace); _hookLoadError = null; }
        catch (Exception ex) { _hookLoadError = ex.Message; Report(L("网络钩子", "Webhooks"), ex.Message, true); }
    }

    private async Task InitializeIntegrationsAsync(LauncherPreferences prefs)
    {
        await OpenHooksAsync(prefs.WorkspaceRoot);
        _integrationsReady = true;
        if (_networkClosed) return;
        if (_integration == IntegrationGroup.Hooks) ShowIntegrationPane();
        if (prefs.Mcp.StartOnLaunch) await RunAction("MCP", () => _mcp.StartAsync(McpConnection(), _networkLifetime.Token));
        if (!_networkClosed && prefs.AutoStartRobotOnLaunch)
            await RunAction("OneBot", async () => await _robot.StartAsync(await _robot.LoadSettingsAsync(_networkLifetime.Token), _networkLifetime.Token));
    }

    private Button FormAction(string label, Func<Task> action, bool primary = false)
    {
        var button = new Button { Content = label, MinWidth = 72 };
        if (primary) button.Theme = (ControlTheme)this.FindResource("PrimaryActionButton")!;
        button.Click += async (_, _) => await IntegrationAction(action, label);
        return button;
    }
}
