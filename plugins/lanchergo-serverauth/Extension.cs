using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;

namespace LauncherGo.ServerAuth;

public sealed class ServerAuthExtension : ILauncherGoExtension
{
    private ILauncherGoExtensionApi? _api;

    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("serverauth", "ServerAuth", "ShieldCheck")];

    public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        _api = api;
        api.Log("ServerAuth 扩展已启动。");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _api?.Log("ServerAuth 扩展已停止。");
        _api = null;
        return Task.CompletedTask;
    }

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        if (pageId != "serverauth") throw new ArgumentException($"未知页面：{pageId}", nameof(pageId));

        var profiles = api.Instances.GetProfiles();
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 14 };
        var profilePicker = new ComboBox
        {
            ItemsSource = profiles,
            SelectedIndex = profiles.Count > 0 ? 0 : -1,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var body = new StackPanel { Spacing = 12 };
        var reload = new Button { Content = "刷新", MinWidth = 72 };
        var settings = new Button { Content = "配置", MinWidth = 72 };
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8 };
        heading.Children.Add(new TextBlock { Text = "ServerAuth", FontSize = 22, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(reload, 1);
        Grid.SetColumn(settings, 2);
        heading.Children.Add(reload);
        heading.Children.Add(settings);

        var header = new StackPanel { Spacing = 8, Children =
        {
            heading,
            Caption("实例", profilePicker),
            status
        }};
        root.Children.Add(header);
        Grid.SetRow(body, 1);
        root.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });

        InstanceProfile? Selected() => profilePicker.SelectedItem as InstanceProfile;

        async Task RenderAsync()
        {
            body.Children.Clear();
            var profile = Selected();
            if (profile is null)
            {
                status.Text = "没有可用实例。";
                body.Children.Add(Message("请先在启动器的实例页面创建或导入实例。"));
                return;
            }

            try
            {
                var auth = api.Authentication;
                var saved = await auth.LoadSettingsAsync(profile);
                var enabled = await auth.GetAuthModEnabledAsync(profile);
                var players = await auth.GetPlayersAsync(profile);
                status.Text = $"{profile.Name} · {(enabled ? "模组已启用" : "模组未启用")} · 玩家 {players.Count}";

                var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                var deploy = new Button { Content = enabled ? "重新部署" : "部署并启用", MinWidth = 110 };
                deploy.Click += async (_, _) =>
                {
                    deploy.IsEnabled = false;
                    try
                    {
                        await auth.EnsureAuthModDeployedAsync(profile, enableMod: true);
                        api.Log($"已为实例 {profile.Name} 部署并启用 ServerAuth。", "Information");
                        await RenderAsync();
                    }
                    catch (Exception ex) { status.Text = ex.Message; api.Log(ex.Message, "Error"); }
                    finally { deploy.IsEnabled = true; }
                };
                var toggle = new CheckBox { Content = "启用模组", IsChecked = enabled, VerticalAlignment = VerticalAlignment.Center };
                toggle.IsCheckedChanged += async (_, _) =>
                {
                    try
                    {
                        await auth.SetAuthModEnabledAsync(profile, toggle.IsChecked == true);
                        await RenderAsync();
                    }
                    catch (Exception ex) { status.Text = ex.Message; toggle.IsChecked = enabled; }
                };
                actions.Children.Add(deploy);
                actions.Children.Add(toggle);
                body.Children.Add(Heading("运行状态", actions));

                body.Children.Add(Heading("认证配置", new TextBlock { Text = saved.Enabled ? "已启用" : "未启用", VerticalAlignment = VerticalAlignment.Center }));
                body.Children.Add(new TextBlock
                {
                    Text = $"Discourse {(saved.Discourse.Enabled ? "已启用" : "未启用")} · OAuth2/OIDC {(saved.OAuth2.Enabled ? "已启用" : "未启用")} · 登录超时 {saved.LoginTimeoutSeconds}s · 会话 {saved.RememberSessionMinutes}min",
                    TextWrapping = TextWrapping.Wrap
                });
                body.Children.Add(Heading("认证玩家", null));
                body.Children.Add(BuildPlayersTable(profile, players, auth, status, RenderAsync));
            }
            catch (Exception ex)
            {
                status.Text = ex.Message;
                body.Children.Add(Message("读取 ServerAuth 数据失败。"));
                api.Log($"读取实例 {profile.Name} 的 ServerAuth 数据失败：{ex.Message}", "Error");
            }
        }

        settings.Click += (_, _) =>
        {
            if (Selected() is { } profile)
                _ = OpenSettingsAsync(profile, api, ui, status, RenderAsync);
        };
        reload.Click += async (_, _) => await RenderAsync();
        profilePicker.SelectionChanged += async (_, _) => await RenderAsync();
        _ = RenderAsync();
        return root;
    }

    private static async Task OpenSettingsAsync(InstanceProfile profile, ILauncherGoExtensionApi api,
        ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var service = api.Authentication;
        var saved = await service.LoadSettingsAsync(profile);
        var enabled = new CheckBox { Content = "启用 ServerAuth", IsChecked = saved.Enabled };
        var loginTimeout = Number(saved.LoginTimeoutSeconds, 5, 3600);
        var remember = Number(saved.RememberSessionMinutes, 1, 10080);
        var discourseEnabled = new CheckBox { Content = "启用 Discourse", IsChecked = saved.Discourse.Enabled };
        var discourseBase = new TextBox { Text = saved.Discourse.BaseUrl };
        var discourseSecret = Secret(saved.Discourse.SharedSecret);
        var discoursePublic = new TextBox { Text = saved.Discourse.PublicCallbackBaseUrl };
        var discourseListen = new TextBox { Text = saved.Discourse.ListenPrefix };
        var oauthEnabled = new CheckBox { Content = "启用 OAuth2/OIDC", IsChecked = saved.OAuth2.Enabled };
        var discovery = new TextBox { Text = saved.OAuth2.DiscoveryUrl };
        var authorization = new TextBox { Text = saved.OAuth2.AuthorizationEndpoint };
        var token = new TextBox { Text = saved.OAuth2.TokenEndpoint };
        var userInfo = new TextBox { Text = saved.OAuth2.UserInfoEndpoint };
        var clientId = new TextBox { Text = saved.OAuth2.ClientId };
        var clientSecret = Secret(saved.OAuth2.ClientSecret);
        var scope = new TextBox { Text = saved.OAuth2.Scope };
        var oauthPublic = new TextBox { Text = saved.OAuth2.PublicCallbackBaseUrl };
        var oauthListen = new TextBox { Text = saved.OAuth2.ListenPrefix };
        var userIdClaim = new TextBox { Text = saved.OAuth2.UserIdClaim };
        var usernameClaim = new TextBox { Text = saved.OAuth2.UsernameClaim };
        var displayNameClaim = new TextBox { Text = saved.OAuth2.DisplayNameClaim };
        var emailClaim = new TextBox { Text = saved.OAuth2.EmailClaim };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("基础设置", null));
        form.Children.Add(enabled);
        form.Children.Add(Fields(("登录超时（秒）", loginTimeout), ("记住会话（分钟）", remember)));
        form.Children.Add(Heading("Discourse", null));
        form.Children.Add(discourseEnabled);
        form.Children.Add(Fields(("站点地址", discourseBase), ("共享密钥", discourseSecret), ("公开回调地址", discoursePublic), ("监听地址", discourseListen)));
        form.Children.Add(Heading("OAuth2 / OIDC", null));
        form.Children.Add(oauthEnabled);
        form.Children.Add(Fields(("Discovery 地址", discovery), ("授权端点", authorization), ("令牌端点", token), ("用户信息端点", userInfo),
            ("客户端 ID", clientId), ("客户端密钥", clientSecret), ("Scope", scope), ("公开回调地址", oauthPublic), ("监听地址", oauthListen),
            ("用户 ID Claim", userIdClaim), ("用户名 Claim", usernameClaim), ("显示名 Claim", displayNameClaim), ("邮箱 Claim", emailClaim)));
        var save = new Button { Content = "保存", MinWidth = 88 };
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var settings = new ServerAuthSettings
                {
                    Enabled = enabled.IsChecked == true,
                    LoginTimeoutSeconds = (int)(loginTimeout.Value ?? 60),
                    RememberSessionMinutes = (int)(remember.Value ?? 30),
                    Discourse = new ServerAuthDiscourseSettings
                    {
                        Enabled = discourseEnabled.IsChecked == true, BaseUrl = Text(discourseBase), SharedSecret = Text(discourseSecret),
                        PublicCallbackBaseUrl = Text(discoursePublic), ListenPrefix = Text(discourseListen)
                    },
                    OAuth2 = new ServerAuthOAuth2Settings
                    {
                        Enabled = oauthEnabled.IsChecked == true, DiscoveryUrl = Text(discovery), AuthorizationEndpoint = Text(authorization),
                        TokenEndpoint = Text(token), UserInfoEndpoint = Text(userInfo), ClientId = Text(clientId), ClientSecret = Text(clientSecret),
                        Scope = Text(scope), PublicCallbackBaseUrl = Text(oauthPublic), ListenPrefix = Text(oauthListen), UserIdClaim = Text(userIdClaim),
                        UsernameClaim = Text(usernameClaim), DisplayNameClaim = Text(displayNameClaim), EmailClaim = Text(emailClaim)
                    }
                };
                await service.SaveSettingsAsync(profile, settings);
                api.Log($"已保存实例 {profile.Name} 的 ServerAuth 配置。", "Information");
                ui.CloseDrawer();
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; api.Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        var cancel = new Button { Content = "取消", MinWidth = 72 };
        cancel.Click += (_, _) => ui.CloseDrawer();
        form.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { cancel, save } });
        ui.OpenDrawer($"ServerAuth · {profile.Name}", new ScrollViewer { Content = form, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
    }

    private static Control BuildPlayersTable(InstanceProfile profile, IReadOnlyList<ServerAuthPlayerSummary> players,
        LauncherGo.Abstractions.Services.IServerAuthService auth, TextBlock status, Func<Task> reload)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("1.4*,1.1*,1.4*,Auto"), RowSpacing = 6, ColumnSpacing = 10 };
        AddCell(grid, "玩家", 0, 0, true); AddCell(grid, "UID", 1, 0, true); AddCell(grid, "最近登录", 2, 0, true); AddCell(grid, "操作", 3, 0, true);
        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            int row = i + 1;
            AddCell(grid, string.IsNullOrWhiteSpace(player.PlayerName) ? "未命名" : player.PlayerName, 0, row);
            AddCell(grid, player.PlayerUid, 1, row);
            AddCell(grid, player.LastLoginAtUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "从未登录", 2, row);
            var clear = new Button { Content = "清除密码", MinWidth = 82, IsEnabled = player.HasPassword };
            clear.Click += async (_, _) =>
            {
                clear.IsEnabled = false;
                try
                {
                    if (await auth.ClearPasswordAsync(profile, player.PlayerUid)) await reload();
                    else status.Text = "未找到玩家记录。";
                }
                catch (Exception ex) { status.Text = ex.Message; }
                finally { clear.IsEnabled = true; }
            };
            Grid.SetColumn(clear, 3); Grid.SetRow(clear, row); grid.Children.Add(clear);
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }
        if (players.Count == 0) AddCell(grid, "暂无认证玩家", 0, 1);
        return new ScrollViewer { Content = grid, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private static NumericUpDown Number(int value, double min, double max) =>
        new() { Minimum = (decimal)min, Maximum = (decimal)max, Value = value, FormatString = "0", Width = 140 };

    private static TextBox Secret(string value) => new() { Text = value, PasswordChar = '●' };

    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;

    private static StackPanel Caption(string title, Control control) => new()
    {
        Spacing = 4,
        Children = { new TextBlock { Text = title, Foreground = Brushes.Gray }, control }
    };

    private static StackPanel Fields(params (string Label, Control Control)[] fields)
    {
        var stack = new StackPanel { Spacing = 8 };
        foreach (var field in fields) stack.Children.Add(Caption(field.Label, field.Control));
        return stack;
    }

    private static DockPanel Heading(string title, Control? trailing)
    {
        var panel = new DockPanel { LastChildFill = true };
        if (trailing is not null) { DockPanel.SetDock(trailing, Dock.Right); panel.Children.Add(trailing); }
        panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        return panel;
    }

    private static TextBlock Message(string text) => new() { Text = text, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap };

    private static void AddCell(Grid grid, string text, int column, int row, bool header = false)
    {
        var cell = new TextBlock { Text = text, FontWeight = header ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(cell, column); Grid.SetRow(cell, row); grid.Children.Add(cell);
        while (grid.RowDefinitions.Count <= row) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
    }
}
