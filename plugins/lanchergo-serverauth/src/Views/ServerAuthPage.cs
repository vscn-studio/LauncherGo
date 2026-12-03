using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerAuth.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerAuth.Views;

internal static class ServerAuthPage
{
    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        var profiles = api.Instances.GetProfiles();
        var checkedIds = new HashSet<string>();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var instances = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var playerTable = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var search = new TextBox { PlaceholderText = "搜索玩家、UID 或外部账号" };
        var selected = profiles.FirstOrDefault();
        IReadOnlyList<ServerAuthPlayerSummary> players = [];
        InstanceProfile? playersProfile = null;
        var picker = Choice(profiles.Select(p => (p.Name, p)), selected, p => selected = p);
        int reads = 0;
        Button clear = null!;
        clear = ui.IconButton("Trash", "清空选中实例的认证配置", async () =>
        {
            var targets = profiles.Where(p => checkedIds.Contains(p.Id)).ToList();
            if (!await ui.ConfirmAsync("清空认证配置", string.Join("、", targets.Select(p => p.Name)), "清空", true)) return;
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
            playerTable.Content = ui.Table([("玩家",106),("UID",120),("外部账号",100),("最近登录",135),("状态",76),("操作",66)],
                players.Where(p => new[] {p.PlayerName,p.PlayerUid,p.DiscourseUsername,p.OAuth2Username}.Any(s => s.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .Select(p =>
                {
                    var reset = ui.IconButton("KeyRound", "清除玩家密码", async () =>
                    {
                        if (target == null || !await ui.ConfirmAsync("清除玩家密码", $"{target.Name} · {p.PlayerName} ({p.PlayerUid})", "清除", true)) return;
                        await api.Authentication.ClearPasswordAsync(target, p.PlayerUid);
                        await ReadPlayers();
                    });
                    reset.IsEnabled = p.HasPassword;
                    var info = ui.IconButton("Info", "玩家认证详情", () =>
                    {
                        ui.OpenDrawer(p.PlayerName, Fields(("UID", Text(p.PlayerUid)), ("注册时间", Text(p.RegisteredAtUtc.ToLocalTime().ToString("g"))),
                            ("注册 IP", Text(p.RegisteredIp)), ("最近 IP", Text(p.LastIp)), ("Discourse", Text(p.DiscourseUsername)),
                            ("OAuth2 / OIDC", Text(p.OAuth2DisplayName)), ("外部用户 ID",Text(p.OAuth2Subject))));
                        return Task.CompletedTask;
                    });
                    return new object?[]{p.PlayerName,p.PlayerUid,string.Join(" / ", new[]{p.DiscourseUsername,p.OAuth2Username}.Where(v => v.Length > 0)),
                        p.LastLoginAtUtc?.ToLocalTime().ToString("g"),p.PasswordResetRequired ? "待重置" : p.HasPassword ? "已注册" : "无密码",Actions(info,reset)};
                }), 0, "没有匹配的玩家");
        }
        async Task Refresh()
        {
            var rows = new List<object?[]>();
            foreach (var p in profiles)
            {
                var config = await api.Authentication.LoadSettingsAsync(p);
                var enabled = await api.Authentication.GetAuthModEnabledAsync(p);
                var deploy = ui.IconButton("Package", "部署并启用认证模组", async () => { await api.Authentication.EnsureAuthModDeployedAsync(p, enableMod:true); await Refresh(); });
                var edit = ui.IconButton("Settings","认证设置", () => ServerAuthSettingsDrawer.OpenAsync(p,api,ui,Refresh));
                rows.Add([SelectRow(p.Name,p.Id,checkedIds, () => clear.IsEnabled = checkedIds.Count > 0),p.Name,config.Enabled ? "已启用" : "已停用",
                    string.Join(" / ", new[] {config.Discourse.Enabled ? "Discourse" : "",config.OAuth2.Enabled ? "OAuth2 / OIDC" : ""}.Where(s => s.Length > 0)),
                    Switch("启用认证模组 · " + p.Name,enabled, async v => { await api.Authentication.SetAuthModEnabledAsync(p,v); await Refresh(); }, ex => status.Text = ex.Message),
                    Actions(edit,deploy)]);
            }
            instances.Content = ui.Table([("",40),("实例",115),("认证",64),("认证方式",120),("模组",58),("操作",86)],rows,1,"暂无实例");
            await ReadPlayers();
        }
        search.TextChanged += (_,_) => ShowPlayers();
        picker.SelectionChanged += async (_,_) => { try { await ReadPlayers(); } catch(Exception ex) { status.Text = ex.Message; } };
        ui.AddPageAction("RefreshCw","刷新",Refresh);
        var page = IconTabs(("实例", "Server", Page(Heading("认证配置",clear),instances,status)),
            ("玩家", "Users", Page(Caption("实例",picker),search,playerTable)), ("日志", "ScrollText", ui.LogView()));
        page.AttachedToVisualTree += async (_,_) => { try { await Refresh(); } catch(Exception ex) { status.Text = ex.Message; } };
        return page;
    }

    private static SelectableTextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };
}
