using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerAuth.Views;

internal static class ServerAuthPage
{
    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        var profiles = api.Instances.GetProfiles();
        var profilePicker = new ComboBox
        {
            ItemsSource = profiles,
            SelectedIndex = profiles.Count > 0 ? 0 : -1,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var body = new StackPanel { Spacing = 12 };
        var reload = ui.AddPageAction("RefreshCw", "刷新");
        var settings = ui.AddPageAction("Settings", "配置 ServerAuth");

        InstanceProfile? Selected() => profilePicker.SelectedItem as InstanceProfile;

        async Task RenderAsync()
        {
            var profile = Selected();
            settings.IsEnabled = profile != null;
            if (profile is null)
            {
                body.Children.Clear();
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
                if (Selected() != profile) return;
                body.Children.Clear();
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
                _ = ServerAuthSettingsDrawer.OpenAsync(profile, api, ui, status, RenderAsync);
        };
        reload.Click += async (_, _) => await RenderAsync();
        profilePicker.SelectionChanged += async (_, _) => await RenderAsync();
        _ = RenderAsync();
        return Page(Caption("实例", profilePicker), status, body);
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
        }
        if (players.Count == 0) AddCell(grid, "暂无认证玩家", 0, 1);
        return grid;
    }

    private static TextBlock Message(string text) => new() { Text = text, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap };

    private static void AddCell(Grid grid, string text, int column, int row, bool header = false)
    {
        var cell = new TextBlock { Text = text, FontWeight = header ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(cell, column); Grid.SetRow(cell, row); grid.Children.Add(cell);
        while (grid.RowDefinitions.Count <= row) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
    }
}
