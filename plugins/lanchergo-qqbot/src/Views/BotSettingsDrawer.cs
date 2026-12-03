using Avalonia.Controls;
using LauncherGo.PluginSdk;
using LauncherGo.QQBot.Configuration;
using LauncherGo.QQBot.Services;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.QQBot.Views;

internal static class BotSettingsDrawer
{
    public static async Task OpenAsync(BotService bot, ILauncherGoExtensionUi ui, TextBlock status, Func<Task> reload)
    {
        var saved = await bot.Settings.LoadAsync();
        var ws = new TextBox { Text = saved.WebSocketUrl };
        var token = new TextBox { Text = saved.AccessToken, PasswordChar = '●' };
        var groups = new TextBox { Text = string.Join(", ", saved.GroupIds), PlaceholderText = "每行或逗号分隔" };
        var admins = new TextBox { Text = string.Join(", ", saved.AdminIds), PlaceholderText = "每行或逗号分隔" };
        var bindings = new TextBox { Text = string.Join(Environment.NewLine, saved.Bindings.Select(x => $"{x.ProfileId}={x.GroupId}")), AcceptsReturn = true, MinHeight = 90 };
        var reconnect = new TextBox { Text = saved.ReconnectIntervalSeconds.ToString() };
        var autoStart = new CheckBox { Content = "扩展启动时自动启动机器人", IsChecked = saved.AutoStart };
        var relayChat = new CheckBox { Content = "转发群聊到服务器", IsChecked = saved.RelayGroupChatToServer };
        var relayEvents = new CheckBox { Content = "转发 ServerBridge 事件到群", IsChecked = saved.RelayServerEvents };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(Heading("OneBot 连接", null));
        form.Children.Add(Fields(("WebSocket 地址", ws), ("Access Token", token), ("重连间隔（秒）", reconnect)));
        form.Children.Add(Heading("权限和实例", null));
        form.Children.Add(Fields(("群号", groups), ("管理员 QQ", admins), ("实例绑定（实例 ID=群号）", bindings)));
        form.Children.Add(new StackPanel { Spacing = 6, Children = { autoStart, relayChat, relayEvents } });
        var save = new Button { Content = "保存" };
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                var next = new BotSettings
                {
                    WebSocketUrl = Text(ws), AccessToken = Text(token), GroupIds = ParseLongs(Text(groups)).ToList(), AdminIds = ParseLongs(Text(admins)).ToList(),
                    Bindings = ParseBindings(Text(bindings)), ReconnectIntervalSeconds = Math.Clamp(int.TryParse(Text(reconnect), out var seconds) ? seconds : 5, 1, 300),
                    AutoStart = autoStart.IsChecked == true, RelayGroupChatToServer = relayChat.IsChecked == true, RelayServerEvents = relayEvents.IsChecked == true
                };
                await bot.Settings.SaveAsync(next);
                ui.CloseDrawer();
                status.Text = "配置已保存。";
                await reload();
            }
            catch (Exception ex) { status.Text = ex.Message; bot.Log(ex.Message, "Error"); }
            finally { save.IsEnabled = true; }
        };
        ui.OpenDrawer("QQ 机器人配置", form, save);
    }

    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
    private static IReadOnlyList<long> ParseLongs(string text) => text.Split([',', '，', ';', '；', '\n', '\r', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => long.TryParse(x, out var id) ? id : 0).Where(x => x > 0).Distinct().ToArray();
    private static List<BindingSetting> ParseBindings(string text) => text.Split(['\n', '\r', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line => line.Split('=', 2)).Where(parts => parts.Length == 2 && long.TryParse(parts[1].Trim(), out var group) && group > 0 && !string.IsNullOrWhiteSpace(parts[0])).Select(parts => new BindingSetting { ProfileId = parts[0].Trim(), GroupId = long.Parse(parts[1].Trim()) }).ToList();
}
