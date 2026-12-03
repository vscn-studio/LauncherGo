using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.ServerMap.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerMap.Views;

internal static class MapPage
{
    public static Control Build(ILauncherGoExtensionApi api, MapService map, ILauncherGoExtensionUi ui)
    {
        var profiles = api.Instances.GetProfiles();
        var picker = new ComboBox { ItemsSource = profiles, SelectedIndex = profiles.Count > 0 ? 0 : -1, HorizontalAlignment = HorizontalAlignment.Stretch };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var url = new TextBox { IsReadOnly = true };
        var addressField = Caption("地图地址", url);
        var players = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 160 };
        var logs = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 140 };
        var body = new StackPanel { Spacing = 12 };
        var refresh = ui.AddPageAction("RefreshCw", "刷新");
        var configure = ui.AddPageAction("Settings", "配置地图服务");
        var start = ui.AddPageAction("Play", "启动地图服务");
        var stop = ui.AddPageAction("Square", "停止地图服务");

        InstanceProfile? Selected() => picker.SelectedItem as InstanceProfile;
        async Task RenderAsync()
        {
            var profile = Selected();
            configure.IsEnabled = profile != null;
            var running = map.ActiveProfileId is not null;
            start.IsEnabled = !running && profile is not null;
            stop.IsEnabled = running;
            if (profile is null)
            {
                body.Children.Clear();
                status.Text = "没有可用实例。";
                body.Children.Add(Message("请先创建或导入实例。"));
                return;
            }
            var settings = await map.LoadSettingsAsync(profile);
            if (Selected() != profile) return;
            body.Children.Clear();
            status.Text = running && map.ActiveProfileId?.Equals(profile.Id, StringComparison.OrdinalIgnoreCase) == true
                ? $"{profile.Name} · 运行中 · {settings.GetUrl()}"
                : $"{profile.Name} · 已停止 · 监听 {settings.ListenAddress}:{settings.ListenPort}";
            url.Text = settings.GetUrl();
            var snapshot = api.Servers.GetOnlinePlayers().Where(x => x.ProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
            players.Text = snapshot.Length == 0 ? "当前没有在线玩家。" : string.Join(Environment.NewLine, snapshot.Select(x => $"{x.PlayerName}  {FormatPosition(x)}  Ping {x.PingMilliseconds?.ToString() ?? "-"}ms"));
            logs.Text = map.GetLogText();
            body.Children.Add(Heading("运行状态", null));
            body.Children.Add(addressField);
            body.Children.Add(Heading("在线玩家", null));
            body.Children.Add(players);
            body.Children.Add(Heading("运行日志", null));
            body.Children.Add(logs);
        }

        start.Click += async (_, _) =>
        {
            if (Selected() is not { } profile) return;
            start.IsEnabled = false;
            try { await map.StartAsync(profile, await map.LoadSettingsAsync(profile)); }
            catch (Exception ex) { status.Text = ex.Message; map.Log(ex.Message, "Error"); }
            finally { await RenderAsync(); }
        };
        stop.Click += async (_, _) => { stop.IsEnabled = false; await map.StopAsync(); await RenderAsync(); };
        refresh.Click += async (_, _) => await RenderAsync();
        picker.SelectionChanged += async (_, _) => await RenderAsync();
        configure.Click += (_, _) => { if (Selected() is { } profile) _ = MapSettingsDrawer.OpenAsync(profile, map, ui, status, RenderAsync); };
        _ = RenderAsync();
        return Page(Caption("实例", picker), status, body);
    }

    private static string FormatPosition(ServerOnlinePlayerInfo player) => player.X.HasValue ? $"({player.X:0}, {player.Y:0}, {player.Z:0})" : "位置未知";

    private static TextBlock Message(string text) => new() { Text = text, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap };
}
