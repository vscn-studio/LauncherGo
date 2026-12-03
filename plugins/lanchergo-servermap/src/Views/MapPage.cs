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
        var start = ui.AddPageAction("Play", L("启动地图", "Start map"), async () => { if (profile is { } p) { await map.StartAsync(p); Report(L("已启动地图 · ", "Map started · ") + p.Name); await redraw(); } });
        var stop = ui.AddPageAction("Square", L("停止地图", "Stop map"), async () => { if (profile is { } p) { await map.StopAsync(p); Report(L("已停止地图 · ", "Map stopped · ") + p.Name); await redraw(); } });
        var settings = ui.AddPageAction("Settings", L("地图设置", "Map settings"), async () => { if (profile != null) await MapSettingsDrawer.OpenAsync(profile, map, ui, redraw, Report); });
        var open = ui.IconButton("ExternalLink", L("打开地图", "Open map"), () =>
        {
            if (profile != null && Uri.TryCreate(map.GetStatus(profile).Url, UriKind.Absolute, out var url) && url.Scheme is "http" or "https")
                Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
            return Task.CompletedTask;
        });
        var deploy = ui.IconButton("Package", L("部署地图模组", "Deploy map mod"), async () =>
        {
            if (profile is not { } target) return;
            var preview = await map.InspectMapModAsync(target);
            if (preview.Conflicts.Count > 0) throw new InvalidDataException(L("模组冲突：", "Mod conflict ") + string.Join("、", preview.Conflicts));
            if (preview.IsIdentical) { Report(L("已安装相同版本", "Same version installed") + $" · {target.Name} · {preview.SourceVersion}"); return; }
            if (await ui.ConfirmAsync(L("部署地图模组 · ", "Deploy map mod · ") + target.Name, $"{preview.InstalledVersion} → {preview.SourceVersion}\n{preview.TargetPath}", L("部署", "Deploy")))
            {
                var result = await map.DeployMapModAsync(target, preview);
                Report(L($"已部署 {target.Name} 的地图模组", $"Map mod deployed to {target.Name}") +
                    $" · {preview.SourceVersion}" + (result.BackupPath == null ? "" : L(" · 备份 ", " · Backup ") + result.BackupPath));
                await redraw();
            }
        });
        var reset = ui.IconButton("FolderSync", L("重置地图网页", "Reset map web files"), async () =>
        {
            if (profile is not { } target) return;
            var preview = await map.InspectWebResetAsync(target);
            if (!await ui.ConfirmAsync(L("重置网页 · ", "Reset web files · ") + target.Name, preview.TargetPath ?? L("默认网页将在下次启动时部署。", "The default web files will be deployed on the next start."), L("重置", "Reset"), true)) return;
            var result = await map.ResetWebRootAsync(target, preview);
            Report(result.AppliesOnNextStart ? L("默认网页将在下次启动时部署。", "The default web files will be deployed on the next start.") :
                L($"已重置 {result.FilesChanged} 个网页文件，备份 {result.BackupPath}", $"Reset {result.FilesChanged} web files. Backup {result.BackupPath}") +
                (result.RequiresHostRestart ? L("，重启地图后生效。", ". Restart the map for changes to take effect.") : ""));
            await redraw();
        });
        var rebuild = ui.IconButton("RotateCw", L("重建地图缓存", "Rebuild map cache"), async () =>
        {
            if (profile is not { } target || !await ui.ConfirmAsync(L("重建缓存 · ", "Rebuild cache · ") + target.Name, L("重新生成此实例的地图缓存。", "Regenerate the map cache for this instance."), L("重建", "Rebuild"), true)) return;
            if (requests.ContainsKey(target.Id)) return;
            var info = await map.GetRenderProgressAsync(target);
            if (info is not { CacheProtocol: 1, Rebuilding: false }) throw new InvalidOperationException(L("地图模组尚未就绪或正在重建。", "The map mod is initializing or rebuilding its cache."));
            requests[target.Id] = (info.RebuildId, DateTimeOffset.UtcNow);
            try { await api.Servers.SendCommandAsync(target.Id, "/servermap cache rebuild"); }
            catch { requests.Remove(target.Id); throw; }
            Report(L("已请求重建地图缓存 · ", "Map cache rebuild requested · ") + target.Name);
            await redraw();
        });
        TabControl page = null!;
        var list = MapInstanceList.Build(api, ui, map, target =>
        {
            picker.SelectedIndex = profiles.ToList().FindIndex(p => p.Id == target.Id);
            page.SelectedIndex = 0;
        });
        page = IconTabs((L("地图", "Map"), "Map", Page(Caption(L("实例", "Instance"), picker), Heading(L("地图服务", "Map service"), Actions(open, deploy, reset)), summary, address, mod, notice,
            Heading(L("渲染进度", "Rendering progress"), rebuild), progress, Heading(L("在线玩家", "Players online")), players)), (L("实例", "Instance"), "Server", list), (L("日志", "Logs"), "ScrollText", ui.LogView()));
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
                summary.Text = L("暂无实例", "No instances");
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
            summary.Text = (state.IsRunning ? L("运行中", "Running") + $" · PID {state.ProcessId}" : L("已停止", "Stopped")) +
                (state.Error.Length > 0 ? " · " + state.Error : "");
            address.Text = state.Url;
            if (inspectedProfile != current.Id)
            {
                var deployment = await map.InspectMapModAsync(current);
                if (read != generation) return;
                inspectedProfile = current.Id;
                var installed = deployment.TargetHash == null ? L("无", "None") : deployment.InstalledVersion;
                mod.Text = deployment.Conflicts.Count > 0 ? L("模组冲突 · ", "Mod conflict · ") + string.Join(", ", deployment.Conflicts)
                    : L($"地图模组 · 已安装 {installed}  /  内置 {deployment.SourceVersion}",
                        $"Map mod · Installed {installed}  /  Bundled {deployment.SourceVersion}");
            }
            var online = api.Servers.GetOnlinePlayers().Where(p => p.ProfileId == current.Id);
            players.Content = ui.Table([(L("玩家", "Player"),125),(L("位置", "Position"),130),(L("维度", "Dimension"),76),("Ping",65)], online.Select(p =>
                new object?[] { p.PlayerName, p.X.HasValue ? $"{p.X:0}, {p.Y:0}, {p.Z:0}" : "—", p.Dimension, p.PingMilliseconds }), 0, L("暂无在线玩家", "No players online"));
            if (!server.IsRunning) { progress.Text = L("游戏服务器已停止", "Game server is stopped"); return; }
            try
            {
                var info = await map.GetRenderProgressAsync(current);
                if (read != generation) return;
                if (info is not { CacheProtocol: 1 }) { progress.Text = L("地图模组不可用或需要更新。", "The map mod is unavailable or needs an update."); return; }
                if (requests.TryGetValue(current.Id, out var pending))
                {
                    if (pending.PreviousId != info.RebuildId) requests.Remove(current.Id);
                    else if (DateTimeOffset.UtcNow - pending.Sent > TimeSpan.FromSeconds(15))
                    {
                        requests.Remove(current.Id);
                        Report(L("未收到重建确认，请检查服务器日志 · ", "No rebuild confirmation received. Check the server log · ") + current.Name);
                    }
                }
                rebuild.IsEnabled = server.CanSendCommands && !info.Rebuilding && !requests.ContainsKey(current.Id);
                progress.Text = L($"{info.Phase}  ·  待处理 {info.Pending}  ·  等待保存 {info.AwaitingSave}  ·  已完成 {info.Completed}  ·  失败 {info.Failed}",
                    $"{info.Phase}  ·  Pending {info.Pending}  ·  Awaiting save {info.AwaitingSave}  ·  Completed {info.Completed}  ·  Failed {info.Failed}") +
                    Environment.NewLine + L($"地表 {info.SurfaceExtraction}  ·  着色 {info.Coloring}  ·  缩放 {info.Parents}  ·  传送器端点 {info.TranslocatorCount}  ·  待探索 {info.DeferredGeneration}",
                        $"Surface {info.SurfaceExtraction}  ·  Coloring {info.Coloring}  ·  Zoom {info.Parents}  ·  Translocators {info.TranslocatorCount}  ·  Unexplored {info.DeferredGeneration}") +
                    $"  {info.Error}";
            }
            catch (Exception ex) { if (read == generation) progress.Text = ex.Message; }
        }
        redraw = () => { inspectedProfile = null; return Refresh(); };
        picker.SelectionChanged += async (_, _) => { notice.IsVisible = false; try { await redraw(); } catch (Exception ex) { summary.Text = ex.Message; } };
        var refresh = ui.AddPageAction("RefreshCw", L("刷新", "Refresh"), redraw);
        page.SelectionChanged += (_, e) =>
        {
            if (e.Source == page) start.IsVisible = stop.IsVisible = settings.IsVisible = refresh.IsVisible = page.SelectedIndex == 0;
        };
        RefreshWhileVisible(page, () => page.SelectedIndex == 0 && DateTime.UtcNow >= nextRefresh ? Refresh() : Task.CompletedTask,
            TimeSpan.FromSeconds(2), ex => summary.Text = ex.Message);
        return page;
    }
}
