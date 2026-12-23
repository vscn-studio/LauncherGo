using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerAuth.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerAuth.Views;

internal static class ServerAuthPage
{
    // Both SDK revisions ship as 3.0.0. Bind against the running host even when
    // NuGet restored an older copy of the interface during installation.
    internal static Func<InstanceProfile, string, CancellationToken, Task<bool>>? BindUnlink(IServerAuthService service) =>
        typeof(IServerAuthService).GetMethod("UnbindAccountsAsync",
            [typeof(InstanceProfile), typeof(string), typeof(CancellationToken)])
            ?.CreateDelegate<Func<InstanceProfile, string, CancellationToken, Task<bool>>>(service);

    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        var unlink = BindUnlink(api.Authentication);
        var unlinkNotice = Text(L("解绑外部账号需要 LauncherGo 3.0.5-pre.3 或更高版本。请更新并重启启动器。",
            "Unlinking accounts requires LauncherGo 3.0.5-pre.3 or later. Update and restart the launcher."));
        unlinkNotice.IsVisible = unlink is null;
        var profiles = api.Instances.GetProfiles();
        var checkedIds = new HashSet<string>();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var instances = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var playerTable = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var search = new TextBox { PlaceholderText = L("搜索玩家、UID 或外部账号", "Search player, UID, or external account") };
        var selected = profiles.FirstOrDefault();
        IReadOnlyList<ServerAuthPlayerSummary> players = [];
        InstanceProfile? playersProfile = null;
        var picker = Choice(profiles.Select(p => (p.Name, p)), selected, p => selected = p);
        picker.MinWidth = 110;
        picker.MaxWidth = 200;
        var filter = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8 };
        filter.Children.Add(picker);
        Grid.SetColumn(search, 1);
        filter.Children.Add(search);
        int reads = 0;
        Button clear = null!;
        clear = ui.IconButton("Trash", L("清空选中实例的认证配置", "Clear authentication settings for the selected instance"), async () =>
        {
            var targets = profiles.Where(p => checkedIds.Contains(p.Id)).ToList();
            if (!await ui.ConfirmAsync(L("清空认证配置", "Clear authentication settings"), string.Join("、", targets.Select(p => p.Name)), L("清空", "Clear"), true)) return;
            foreach (var target in targets)
            {
                await api.Authentication.SaveSettingsAsync(target, new ServerAuthSettings { RememberSessionMinutes = 0 });
                await ServerAuthReload.ReloadAsync(api.Servers, target.Id);
            }
            await Refresh();
        });
        clear.IsEnabled = false;
        async Task ReadPlayers()
        {
            int read = ++reads;
            var target = selected;
            if (playersProfile?.Id != target?.Id)
            {
                players = [];
                ShowPlayers();
            }
            var list = target == null ? [] : await api.Authentication.GetPlayersAsync(target);
            if (read != reads) return;
            players = list;
            playersProfile = target;
            ShowPlayers();
        }
        void ShowPlayers()
        {
            string query = search.Text?.Trim() ?? "";
            var target = playersProfile;
            playerTable.Content = ui.Table([(L("玩家", "Player"),150),("UID",170),(L("外部账号", "External account"),190),(L("最近登录", "Last login"),150),(L("状态", "Status"),100),(L("操作", "Actions"),ActionWidth(unlink is null ? 2 : 3))],
                players.Where(p => new[] {p.PlayerName,p.PlayerUid,p.DiscourseUsername,p.OAuth2Username}.Any(s => s.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .Select(p =>
                {
                    var reset = ui.IconButton("KeyRound", L("清除玩家密码", "Clear player password"), async () =>
                    {
                        if (target == null || !await ui.ConfirmAsync(L("清除玩家密码", "Clear player password"), $"{target.Name} · {p.PlayerName} ({p.PlayerUid})", L("清除", "Clear"), true)) return;
                        await api.Authentication.ClearPasswordAsync(target, p.PlayerUid);
                        await ServerAuthReload.ReloadAsync(api.Servers, target.Id);
                        await ReadPlayers();
                    });
                    reset.IsEnabled = p.HasPassword;
                    var unbind = unlink is null ? null : ui.IconButton("Unlink", L("解绑外部账号", "Unlink external accounts"), async () =>
                    {
                        if (target == null || !await ui.ConfirmAsync(L("解绑外部账号", "Unlink external accounts"),
                                L($"将移除 {p.PlayerName} 的 Discourse 和 OAuth2/OIDC 绑定，并清除记住的会话。", $"This removes {p.PlayerName}'s Discourse and OAuth2/OIDC links and clears remembered sessions."),
                                L("解绑", "Unlink"), true)) return;
                        if (await unlink(target, p.PlayerUid, CancellationToken.None))
                            await ServerAuthReload.ReloadAsync(api.Servers, target.Id);
                        await ReadPlayers();
                    });
                    if (unbind != null)
                        unbind.IsEnabled = !string.IsNullOrWhiteSpace(p.DiscourseExternalId) || !string.IsNullOrWhiteSpace(p.OAuth2Subject);
                    var info = ui.IconButton("Info", L("玩家认证详情", "Player authentication details"), () =>
                    {
                        ui.OpenDrawer(p.PlayerName, Fields(("UID", Text(p.PlayerUid)), (L("注册时间", "Registered at"), Text(p.RegisteredAtUtc.ToLocalTime().ToString("g"))),
                            (L("注册 IP", "Registration IP"), Text(p.RegisteredIp)), (L("最近 IP", "Last IP"), Text(p.LastIp)), ("Discourse", Text(p.DiscourseUsername)),
                            ("OAuth2 / OIDC", Text(p.OAuth2DisplayName)), (L("外部用户 ID", "External user ID"),Text(p.OAuth2Subject))));
                        return Task.CompletedTask;
                    });
                    return new object?[]{p.PlayerName,p.PlayerUid,string.Join(" / ", new[]{p.DiscourseUsername,p.OAuth2Username}.Where(v => v.Length > 0)),
                        p.LastLoginAtUtc?.ToLocalTime().ToString("g"),p.PasswordResetRequired ? L("待重置", "Reset pending") : p.HasPassword ? L("已注册", "Registered") : L("无密码", "No password"),
                        unbind == null ? RowActions(info, reset) : RowActions(info, reset, unbind)};
                }), 0, L("没有匹配的玩家", "No matching players"));
        }
        async Task Refresh()
        {
            var rows = new List<object?[]>();
            foreach (var p in profiles)
            {
                var config = await api.Authentication.LoadSettingsAsync(p);
                var enabled = await api.Authentication.GetAuthModEnabledAsync(p);
                var deploy = ui.IconButton("Package", L("部署并启用认证模组", "Deploy and enable authentication mod"), async () =>
                {
                    status.Text = "";
                    await api.Authentication.EnsureAuthModDeployedAsync(p, enableMod: true);
                    var mod = (await api.Mods.GetModsAsync(p)).FirstOrDefault(m =>
                        string.Equals(m.ModId, "launchergoauth", StringComparison.OrdinalIgnoreCase));
                    status.Text = string.IsNullOrWhiteSpace(mod?.Version)
                        ? L("部署后未能读取认证模组版本。", "Could not read the deployed authentication mod version.")
                        : string.Format(L("实例 {0} 已部署启动器内置的 ServerAuth {1}。重启服务端后生效。",
                            "Deployed ServerAuth {1} bundled with the launcher to {0}. Restart the server to load it."), p.Name, mod.Version);
                    await Refresh();
                });
                var edit = ui.IconButton("Settings",L("认证设置", "Authentication settings"), () => ServerAuthSettingsDrawer.OpenAsync(p,api,ui,Refresh));
                rows.Add([SelectRow(p.Name,p.Id,checkedIds, () => clear.IsEnabled = checkedIds.Count > 0),p.Name,config.Enabled ? L("已启用", "Enabled") : L("已停用", "Disabled"),
                    string.Join(" / ", new[] {config.Discourse.Enabled ? "Discourse" : "",config.OAuth2.Enabled ? "OAuth2 / OIDC" : ""}.Where(s => s.Length > 0)),
                    Switch(L("启用认证模组 · ", "Enable authentication mod · ") + p.Name,enabled, async v => { await api.Authentication.SetAuthModEnabledAsync(p,v); await Refresh(); }, ex => status.Text = ex.Message),
                    RowActions(edit, deploy)]);
            }
            instances.Content = ui.Table([("",40),(L("实例", "Instance"),115),(L("认证", "Authentication"),64),(L("认证方式", "Authentication method"),120),(L("模组", "Mod"),58),(L("操作", "Actions"),ActionWidth(2))],rows,1,L("暂无实例", "No instances"));
            await ReadPlayers();
        }
        search.TextChanged += (_,_) => ShowPlayers();
        picker.SelectionChanged += async (_,_) => { try { await ReadPlayers(); } catch(Exception ex) { status.Text = ex.Message; } };
        ui.AddPageAction("RefreshCw",L("刷新", "Refresh"),Refresh);
        var page = IconTabs((L("实例", "Instance"), "Server", Page(Heading(L("认证配置", "Authentication configuration"),clear),instances,status)),
            (L("玩家", "Players"), "Users", Page(filter, unlinkNotice, playerTable)), (L("日志", "Logs"), "ScrollText", ui.LogView()));
        page.AttachedToVisualTree += async (_,_) => { try { await Refresh(); } catch(Exception ex) { status.Text = ex.Message; } };
        return page;
    }

    // Reserve the host cell padding and border in addition to the icon buttons.
    private static double ActionWidth(int count) => 24 + count * 32 + (count - 1) * 4;

    private static Control RowActions(params Button[] buttons)
    {
        var row = Actions(buttons);
        row.HorizontalAlignment = HorizontalAlignment.Center;
        row.VerticalAlignment = VerticalAlignment.Center;
        return row;
    }

    private static SelectableTextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };
}
