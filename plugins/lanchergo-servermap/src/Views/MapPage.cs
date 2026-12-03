using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Configuration;
using LauncherGo.ServerMap.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerMap.Views;

internal static class MapPage
{
    public static Control Build(ILauncherGoExtensionApi api, ServerMapService map, ILauncherGoExtensionUi ui)
    {
        var profiles = api.Instances.GetProfiles();
        var profile = profiles.FirstOrDefault();
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var address = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        var progress = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var mod = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var notice = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
        var requests = new Dictionary<string, (string PreviousId, DateTimeOffset Sent)>();
        var players = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var picker = Choice(profiles.Select(p => (p.Name, p)), profile, value => { profile = value; });
        Func<Task> redraw = null!;
        void Report(string message) { notice.Text = message; notice.IsVisible = true; api.Log(message); }
        var start = ui.AddPageAction("Play", "启动地图", async () => { if (profile is { } p) { await map.StartAsync(p); Report("已启动地图 · " + p.Name); await redraw(); } });
        var stop = ui.AddPageAction("Square", "停止地图", async () => { if (profile is { } p) { await map.StopAsync(p); Report("已停止地图 · " + p.Name); await redraw(); } });
        var settings = ui.AddPageAction("Settings", "地图设置", async () => { if (profile != null) await MapSettingsDrawer.OpenAsync(profile, map, ui, redraw, Report); });
        var open = ui.IconButton("ExternalLink", "打开地图", () =>
        {
            if (profile != null && Uri.TryCreate(map.GetStatus(profile).Url, UriKind.Absolute, out var url) && url.Scheme is "http" or "https")
                Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
            return Task.CompletedTask;
        });
        var deploy = ui.IconButton("Package", "部署地图模组", async () =>
        {
            if (profile is not { } target) return;
            var preview = await map.InspectMapModAsync(target);
            if (preview.Conflicts.Count > 0) throw new InvalidDataException("模组冲突：" + string.Join("、", preview.Conflicts));
            if (preview.IsIdentical) { Report($"已安装相同版本 · {target.Name} · {preview.SourceVersion}"); return; }
            if (await ui.ConfirmAsync("部署地图模组 · " + target.Name, $"{preview.InstalledVersion} → {preview.SourceVersion}\n{preview.TargetPath}", "部署"))
            {
                var result = await map.DeployMapModAsync(target, preview);
                Report($"已部署 {target.Name} 的地图模组 · {preview.SourceVersion}。{(result.BackupPath == null ? "" : "备份：" + result.BackupPath)}");
                await redraw();
            }
        });
        var reset = ui.IconButton("FolderSync", "重置地图网页", async () =>
        {
            if (profile is not { } target) return;
            var preview = await map.InspectWebResetAsync(target);
            if (!await ui.ConfirmAsync("重置网页 · " + target.Name, preview.TargetPath ?? "默认网页将在下次启动时部署。", "重置", true)) return;
            var result = await map.ResetWebRootAsync(target, preview);
            Report(result.AppliesOnNextStart ? "默认网页将在下次启动时部署。" :
                $"已重置 {result.FilesChanged} 个网页文件。备份：{result.BackupPath}" + (result.RequiresHostRestart ? "，重启地图后生效。" : ""));
            await redraw();
        });
        var rebuild = ui.IconButton("RotateCw", "重建地图缓存", async () =>
        {
            if (profile is not { } target || !await ui.ConfirmAsync("重建缓存 · " + target.Name, "重新生成此实例的地图缓存。", "重建", true)) return;
            if (requests.ContainsKey(target.Id)) return;
            var info = await map.GetRenderProgressAsync(target);
            if (info is not { CacheProtocol: 1, Rebuilding: false }) throw new InvalidOperationException("地图模组尚未就绪或正在重建。");
            requests[target.Id] = (info.RebuildId, DateTimeOffset.UtcNow);
            try { await api.Servers.SendCommandAsync(target.Id, "/servermap cache rebuild"); }
            catch { requests.Remove(target.Id); throw; }
            Report("已请求重建地图缓存 · " + target.Name);
            await redraw();
        });
        TabControl page = null!;
        var list = MapInstanceList.Build(api, ui, map, target =>
        {
            picker.SelectedIndex = profiles.ToList().FindIndex(p => p.Id == target.Id);
            page.SelectedIndex = 0;
        });
        page = IconTabs(("地图", "Map", Page(Caption("实例", picker), Heading("地图服务", Actions(open, deploy, reset)), summary, address, mod, notice,
            Heading("渲染进度", rebuild), progress, Heading("在线玩家"), players)), ("实例", "Server", list), ("日志", "ScrollText", ui.LogView()));
        DateTime nextRefresh = DateTime.MinValue;
        int generation = 0;
        string? inspectedProfile = null;
        async Task Refresh()
        {
            int read = ++generation;
            var current = profile;
            if (current == null)
            {
                start.IsEnabled = stop.IsEnabled = open.IsEnabled = deploy.IsEnabled = reset.IsEnabled = settings.IsEnabled = rebuild.IsEnabled = false;
                summary.Text = "暂无实例";
                return;
            }
            var config = await map.LoadSettingsAsync(current);
            if (read != generation) return;
            nextRefresh = DateTime.UtcNow.AddSeconds(config.RefreshSeconds);
            var state = map.GetStatus(current);
            var server = api.Servers.GetCurrentStatus(current.Id);
            start.IsEnabled = !state.IsRunning && config.Enabled;
            stop.IsEnabled = open.IsEnabled = state.IsRunning;
            rebuild.IsEnabled = false;
            summary.Text = (state.IsRunning ? $"运行中 · PID {state.ProcessId}" : "已停止") + (state.Error.Length > 0 ? " · " + state.Error : "");
            address.Text = state.Url;
            if (inspectedProfile != current.Id)
            {
                var deployment = await map.InspectMapModAsync(current);
                if (read != generation) return;
                inspectedProfile = current.Id;
                mod.Text = deployment.Conflicts.Count > 0 ? "模组冲突 · " + string.Join("、", deployment.Conflicts)
                    : $"地图模组 · 已安装 {((deployment.TargetHash == null) ? "无" : deployment.InstalledVersion)}  /  内置 {deployment.SourceVersion}";
            }
            var online = api.Servers.GetOnlinePlayers().Where(p => p.ProfileId == current.Id);
            players.Content = ui.Table([("玩家",125),("位置",130),("维度",76),("Ping",65)], online.Select(p =>
                new object?[] { p.PlayerName, p.X.HasValue ? $"{p.X:0}, {p.Y:0}, {p.Z:0}" : "—", p.Dimension, p.PingMilliseconds }), 0, "暂无在线玩家");
            if (!server.IsRunning) { progress.Text = "游戏服务器已停止"; return; }
            try
            {
                var info = await map.GetRenderProgressAsync(current);
                if (read != generation) return;
                if (info is not { CacheProtocol: 1 }) { progress.Text = "地图模组不可用或需要更新。"; return; }
                if (requests.TryGetValue(current.Id, out var pending))
                {
                    if (pending.PreviousId != info.RebuildId) requests.Remove(current.Id);
                    else if (DateTimeOffset.UtcNow - pending.Sent > TimeSpan.FromSeconds(15))
                    {
                        requests.Remove(current.Id);
                        Report("未收到重建确认，请检查服务器日志 · " + current.Name);
                    }
                }
                rebuild.IsEnabled = server.CanSendCommands && !info.Rebuilding && !requests.ContainsKey(current.Id);
                progress.Text = $"{info.Phase}  ·  待处理 {info.Pending}  ·  等待保存 {info.AwaitingSave}  ·  已完成 {info.Completed}  ·  失败 {info.Failed}\n" +
                    $"地表 {info.SurfaceExtraction}  ·  着色 {info.Coloring}  ·  缩放 {info.Parents}  ·  传送器端点 {info.TranslocatorCount}  ·  待探索 {info.DeferredGeneration}  {info.Error}";
            }
            catch (Exception ex) { if (read == generation) progress.Text = ex.Message; }
        }
        redraw = () => { inspectedProfile = null; return Refresh(); };
        picker.SelectionChanged += async (_, _) => { notice.IsVisible = false; try { await redraw(); } catch (Exception ex) { summary.Text = ex.Message; } };
        var refresh = ui.AddPageAction("RefreshCw", "刷新", redraw);
        page.SelectionChanged += (_, e) =>
        {
            if (e.Source == page) start.IsVisible = stop.IsVisible = settings.IsVisible = refresh.IsVisible = page.SelectedIndex == 0;
        };
        RefreshWhileVisible(page, () => page.SelectedIndex == 0 && DateTime.UtcNow >= nextRefresh ? Refresh() : Task.CompletedTask,
            TimeSpan.FromSeconds(2), ex => summary.Text = ex.Message);
        return page;
    }
}
