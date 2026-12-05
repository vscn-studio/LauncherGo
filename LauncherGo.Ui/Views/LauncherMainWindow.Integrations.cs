using LauncherGo.PluginSdk.Hosting;
using System.Security.Cryptography;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private enum IntegrationGroup { None, Mcp, Hooks }
    private readonly IMcpService _mcp;
    private readonly IInstanceHookService _hooks;
    private IntegrationGroup _integration;
    private string _integrationTab = "";
    private bool _restoreIntegrationSidebar, _integrationBusy, _integrationsReady;
    private TaskCompletionSource? _integrationIdle;
    private Action? _refreshIntegration;
    private LogBrowserView? _integrationLogView;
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
            _integrationLogView?.Close();
            _integrationLogView = null;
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
        _integrationLogView?.Close();
        _integrationLogView = null;
        IntegrationTabs.Children.Clear();
        IntegrationGroupTitle.Text = _integration switch
        {
            IntegrationGroup.Mcp => L("MCP 服务器", "MCP server"),
            IntegrationGroup.Hooks => L("网络钩子", "Webhooks"),
            _ => ""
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
        else if (_integration == IntegrationGroup.Mcp)
        {
            Tab("connection", L("连接", "Connection"), LucideIconKind.Plug);
            Tab("tools", L("工具", "Tools"), LucideIconKind.Wrench);
        }
        Tab("logs", L("日志", "Logs"), LucideIconKind.ScrollText);
        if (_integrationTab == "logs")
        {
            string title = _integration == IntegrationGroup.Mcp ? "MCP" : L("网络钩子", "Webhooks");
            var view = new LogBrowserView();
            _integrationLogView = view;
            IntegrationBody.Content = view;
            view.StartScoped([], _ => ReadIntegrationLog(title), includeLauncher: false);
            return;
        }
        var page = new StackPanel { Spacing = 12 };
        IntegrationBody.Content = new ScrollViewer { Content = page, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        try
        {
            if (_integration == IntegrationGroup.Mcp && _integrationTab == "tools") BuildMcpTools(page);
            else if (_integration == IntegrationGroup.Mcp) BuildMcpPane(page);
            else if (_integration == IntegrationGroup.Hooks) BuildHookPane(page, _integrationTab == "smtp" ? PushChannel.Smtp : PushChannel.Webhook);
        }
        catch (Exception ex) { page.Children.Add(LabeledText(ex.Message)); }
    }

    private async Task IntegrationAction(Func<Task> action, string label)
    {
        if (_integrationBusy || _networkClosed || _extensionClosePending) return;
        _integrationBusy = true;
        _integrationIdle = new(TaskCreationOptions.RunContinuationsAsynchronously);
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
            _integrationIdle.SetResult();
            _integrationIdle = null;
            IntegrationBody.IsEnabled = IntegrationTabs.IsEnabled = true;
            if (!_networkClosed) _refreshIntegration?.Invoke();
        }
    }

    private void ServiceStatus(StackPanel page, string label, Func<bool> running, Func<Task> start, Func<Task> stop, Control? fields, Func<string>? activeStatus = null)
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
            if (fields != null) fields.IsEnabled = !active;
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
        var manage = CheckOption(L("允许管理操作", "Allow management operations"), settings.AllowManagement,
            value => ChangePreferences(p => p.Mcp.AllowManagement = value));
        var connection = new StackPanel { Spacing = 8, Children = { field, manage } };
        ServiceStatus(page, L("启停 MCP 服务器", "Start / stop MCP server"), () => _mcp.IsRunning,
            () => _mcp.StartAsync(McpConnection(), _networkLifetime.Token), () => _mcp.StopAsync(), connection);
        page.Children.Add(CheckOption(L("随启动器启动", "Start with launcher"), settings.StartOnLaunch, v => ChangePreferences(p => p.Mcp.StartOnLaunch = v)));
        page.Children.Add(connection);
        page.Children.Add(ShareField(L("连接地址", "Endpoint"), endpoint));
        page.Children.Add(ShareField(L("Bearer 令牌", "Bearer token"), token));
        page.Children.Add(LabeledText(L("调整权限或端口前请先停止 MCP 服务。", "Stop MCP before changing its permissions or port.")));
    }

    private void BuildMcpTools(StackPanel page)
    {
        bool management = McpConnection().AllowManagement;
        var available = _mcp.Tools.Count(t => t.ReadOnly || management);
        page.Children.Add(ListHeading(string.Format(L("可用工具 {0} / {1}", "Available tools {0} / {1}"), available, _mcp.Tools.Count)));
        var table = CreateDetailTable((L("名称", "Name"), 225), (L("功能", "Description"), 235), (L("权限", "Access"), 120));
        foreach (var tool in _mcp.Tools)
        {
            var access = tool.ReadOnly ? L("只读", "Read only") : !management ? L("管理 · 已关闭", "Management · off") :
                tool.Destructive ? L("管理 · 变更数据", "Management · modifies data") : L("管理", "Management");
            AddDetailRow(table, tool.Name, L(tool.DescriptionZh, tool.Description), access);
        }
        page.Children.Add(EditTable(table, 1));
    }

    private async Task OpenHooksAsync(string workspace)
    {
        try { await _hooks.OpenWorkspaceAsync(workspace); _hookLoadError = null; }
        catch (Exception ex) { _hookLoadError = ex.Message; Report(L("网络钩子", "Webhooks"), ex.Message, true); }
    }

    private async Task InitializeIntegrationsAsync(LauncherPreferences prefs, LauncherRestartState? restart)
    {
        await OpenHooksAsync(prefs.WorkspaceRoot);
        _integrationsReady = true;
        if (_networkClosed) return;
        if (_integration == IntegrationGroup.Hooks) ShowIntegrationPane();
        if (restart?.Mcp ?? prefs.Mcp.StartOnLaunch) await RunAction("MCP", () => _mcp.StartAsync(McpConnection(), _networkLifetime.Token));
    }

    private IReadOnlyList<LogEntry> ReadIntegrationLog(string source)
    {
        var lines = source == "MCP" ? _mcp.GetLog() : _hooks.GetLog();
        var path = "integration://" + (source == "MCP" ? "mcp" : "webhooks");
        var entries = new List<LogEntry>(lines.Count);
        for (int index = 0; index < lines.Count; index++)
        {
            string raw = lines[index];
            var parts = raw.Split(']', 3, StringSplitOptions.None);
            DateTime timestamp = DateTime.Now;
            if (parts.Length > 0 && parts[0].StartsWith('[') &&
                TimeSpan.TryParseExact(parts[0][1..], "hh\\:mm\\:ss", CultureInfo.InvariantCulture, out var time))
                timestamp = DateTime.Today.Add(time);
            string levelText = parts.Length > 1 ? parts[1].Trim().TrimStart('[') : "";
            string message = parts.Length > 2 ? parts[2].TrimStart() : raw;
            var level = LogSeverityParser.FromLabel(levelText);
            entries.Add(new(timestamp, level, source, "Integration", null, null, message, null, raw, path, index));
        }
        return entries;
    }

    private Button FormAction(string label, Func<Task> action)
    {
        var button = new Button { Content = label, MinWidth = 72 };
        button.Click += async (_, _) => await IntegrationAction(action, label);
        return button;
    }
}
