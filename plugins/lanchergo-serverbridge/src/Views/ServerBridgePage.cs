using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerBridge.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerBridge.Views;

internal static class ServerBridgePage
{
    public static Control Build(ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui, BridgeSubscriptions subscriptions)
    {
        var service = api.ServerBridge;
        var profiles = api.Instances.GetProfiles();
        var selected = profiles.FirstOrDefault();
        var checkedIds = new HashSet<string>();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var instances = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var result = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        var method = new TextBox { Text = "server.status" };
        var arguments = new TextBox { AcceptsReturn = true, MinHeight = 62, Text = "{}" };
        var command = new TextBox();
        object owner = new();
        string? watching = null;
        bool attached = false;
        var picker = Choice(profiles.Select(p => (p.Name, p)), selected, p => selected = p);
        var query = ui.IconButton("Play","执行查询", async () =>
        {
            if (selected is not { } target) return;
            if (JsonNode.Parse(arguments.Text ?? "{}") is not JsonObject args) throw new InvalidDataException("查询参数需要 JSON 对象。");
            var reply = await service.QueryAsync(target, method.Text?.Trim() ?? "", args);
            if (selected == target) result.Text = reply.Success ? reply.Data?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "{}" : reply.Error;
        });
        var send = ui.IconButton("Send", "发送服务器指令", async () =>
        {
            if (selected is not { } target || string.IsNullOrWhiteSpace(command.Text)) return;
            await service.ExecuteCommandAsync(target, command.Text.Trim());
            command.Clear();
            result.Text = "已发送 · " + target.Name;
        });
        Button watch = null!;
        Button unwatch = null!;
        unwatch = ui.IconButton("Square", "结束订阅", async () =>
        {
            await subscriptions.ReleaseAsync(owner);
            watching = null;
            result.Text = "已结束订阅";
            UpdateActions();
        });
        watch = ui.IconButton("Radio", "订阅实例事件", async () =>
        {
            if (selected is not { } target) return;
            var settings = await service.LoadSettingsAsync(target);
            if (!attached || selected != target) return;
            await subscriptions.WatchAsync(owner,service,target,settings.EventTypes, evt =>
            {
                api.Log($"[{target.Name}] {evt.Event} {evt.Data.ToJsonString()}");
                return Task.CompletedTask;
            });
            if (!attached || selected != target) { await subscriptions.ReleaseAsync(owner); return; }
            watching = target.Id;
            result.Text = "正在订阅 · " + target.Name;
            UpdateActions();
        });
        void UpdateActions()
        {
            query.IsEnabled = send.IsEnabled = selected != null;
            watch.IsEnabled = selected != null && watching == null;
            unwatch.IsEnabled = watching != null;
        }
        var inspect = Page(Caption("实例",picker), Heading("服务器查询",query), Fields(("方法",method),("参数 JSON",arguments)),
            Heading("服务器指令",send),command, Heading("事件订阅", Actions(watch,unwatch)), result);
        Button clear = null!;
        clear = ui.IconButton("Trash","清空选中实例的桥接配置",async () =>
        {
            var targets = profiles.Where(p => checkedIds.Contains(p.Id)).ToList();
            if (!await ui.ConfirmAsync("清空桥接配置",string.Join("、",targets.Select(p => p.Name)),"清空",true)) return;
            foreach (var p in targets) await service.SaveSettingsAsync(p,new ServerBridgeSettings());
            await Refresh();
        });
        clear.IsEnabled = false;
        async Task Refresh()
        {
            var rows = new List<object?[]>();
            foreach (var p in profiles)
            {
                var config = await service.LoadSettingsAsync(p);
                var state = await service.GetRuntimeStatusAsync(p);
                var installed = service.IsServerBridgeModInstalled(p);
                bool enabled = installed && await service.GetServerBridgeModEnabledAsync(p);
                var edit = ui.IconButton("Settings","桥接设置", () => ServerBridgeSettingsDrawer.OpenAsync(p,api,ui,Refresh));
                async Task Deploy() { await service.EnsureServerBridgeModDeployedAsync(p,enableMod:true); await Refresh(); }
                var test = ui.IconButton("Activity","测试连接",async () => { var current = await service.GetRuntimeStatusAsync(p); status.Text = $"{p.Name} · 127.0.0.1:{current.Port} · {current.Message}"; });
                async Task Rotate()
                {
                    if (!await ui.ConfirmAsync("轮换访问令牌",p.Name,"轮换")) return;
                    await service.RotateAccessTokenAsync(p);
                    status.Text = "已轮换访问令牌 · " + p.Name;
                }
                var more = ui.MenuButton("更多桥接操作", ("Package", "部署并启用桥接模组", Deploy), ("KeyRound", "轮换访问令牌", Rotate));
                string stateLabel = state.State switch
                {
                    ServerBridgeRuntimeState.Disabled => "已停用",
                    ServerBridgeRuntimeState.NotDeployed => "未部署",
                    ServerBridgeRuntimeState.Ready => "就绪",
                    _ => "未连接"
                };
                rows.Add([SelectRow(p.Name,p.Id,checkedIds, () => clear.IsEnabled = checkedIds.Count != 0),p.Name,config.Port, stateLabel,
                    Switch("启用桥接模组 · " + p.Name,enabled,async v => { await service.SetServerBridgeModEnabledAsync(p,v); await Refresh(); }, ex => status.Text = ex.Message),
                    Actions(edit,test,more)]);
            }
            instances.Content = ui.Table([("",40),("实例",110),("端口",60),("状态",112),("模组",55),("操作",130)],rows,1,"暂无实例");
            UpdateActions();
        }
        picker.SelectionChanged += async (_,_) =>
        {
            if (watching != null && watching != selected?.Id)
            {
                try { await subscriptions.ReleaseAsync(owner); }
                catch (Exception ex) { api.Log(ex.Message, "Error"); }
                watching = null;
            }
            UpdateActions();
            result.Text = "";
        };
        var page = IconTabs(("实例", "Server", Page(Heading("桥接配置",clear),instances,status)),
            ("查询与指令", "Terminal", inspect), ("日志", "ScrollText", ui.LogView()));
        ui.AddPageAction("RefreshCw","刷新",Refresh);
        page.AttachedToVisualTree += async (_,_) => { attached = true; try { await Refresh(); } catch(Exception ex) { status.Text = ex.Message; } };
        page.DetachedFromVisualTree += async (_,_) =>
        {
            attached = false;
            watching = null;
            try { await subscriptions.ReleaseAsync(owner); }
            catch (Exception ex) { api.Log(ex.Message, "Error"); }
        };
        return page;
    }
}
