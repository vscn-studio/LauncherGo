using System.Globalization;
using System.Text.Json;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private async Task BuildOneBotPaneAsync(StackPanel page, int generation)
    {
        try
        {
            var saved = await _robot.LoadSettingsAsync(_networkLifetime.Token);
            if (generation != _integrationGeneration || _networkClosed) return;
            var fields = new StackPanel { Spacing = 10 };
            var url = new TextBox { Text = saved.OneBotWsUrl };
            var token = new TextBox { Text = saved.AccessToken ?? "", PasswordChar = '●' };
            var reconnect = new NumericUpDown { Minimum = 1, Maximum = 120, Value = saved.ReconnectIntervalSec, FormatString = "0" };
            var groups = new TextBox { Text = string.Join(", ", saved.BoundGroupIds) };
            var admins = new TextBox { Text = string.Join(", ", saved.SuperUsers) };
            var relay = new CheckBox { Content = L("转发群聊到服务器", "Relay group chat to server"), IsChecked = saved.RelayGroupChatToServer };
            fields.Children.Add(ListHeading(L("连接配置", "Connection settings")));
            fields.Children.Add(EasyFields(2, 215, Caption(L("WebSocket 地址", "WebSocket URL"), url),
                Caption(L("访问令牌", "Access token"), token), Caption(L("重连间隔（秒）", "Reconnect interval (seconds)"), reconnect)));
            fields.Children.Add(ListHeading(L("访问与转发", "Access and relay")));
            fields.Children.Add(EasyFields(2, 215, Caption(L("全局群号（逗号分隔）", "Global group IDs (comma separated)"), groups),
                Caption(L("全局管理员 QQ（逗号分隔）", "Global administrator IDs (comma separated)"), admins)));
            fields.Children.Add(relay);

            var tableHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
            var bindings = saved.ProfileBindings.Select(b => new RobotProfileBinding { ProfileId = b.ProfileId, GroupId = b.GroupId, SuperUserId = b.SuperUserId }).ToList();
            string Signature() => JsonSerializer.Serialize(new { url.Text, Token = token.Text ?? "", reconnect.Value,
                Groups = groups.Text, Admins = admins.Text, Relay = relay.IsChecked, Bindings = bindings });
            var baseline = Signature();
            RobotSettings Draft()
            {
                if (!Uri.TryCreate(url.Text?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("ws" or "wss") ||
                    string.IsNullOrEmpty(uri.Host) || uri.UserInfo.Length > 0 || uri.Fragment.Length > 0)
                    throw new ArgumentException(L("请输入 ws:// 或 wss:// 连接地址。", "Enter a ws:// or wss:// endpoint."));
                long Id(string value) => long.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long id) && id > 0 ? id :
                    throw new ArgumentException(L("群号和 QQ 号必须为正整数。", "Group and QQ IDs must be positive integers."));
                long[] Ids(string? value) => (value ?? "").Split([',', '，', ';', '；', ' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(Id).Distinct().ToArray();
                foreach (var binding in bindings)
                {
                    if (binding.ProfileId.Length == 0 || (binding.GroupId.Length == 0 && binding.SuperUserId.Length == 0))
                        throw new ArgumentException(L("每条绑定都需要选择实例，并填写群号或管理员 QQ。", "Each binding requires an instance and a group or administrator ID."));
                    if (binding.GroupId.Length > 0) Id(binding.GroupId);
                    if (binding.SuperUserId.Length > 0) Id(binding.SuperUserId);
                }
                return saved with { OneBotWsUrl = uri.AbsoluteUri, AccessToken = token.Text?.Trim(), ReconnectIntervalSec = (int)(reconnect.Value ?? 5),
                    BoundGroupIds = Ids(groups.Text), SuperUsers = Ids(admins.Text), ProfileBindings = bindings,
                    RelayGroupChatToServer = relay.IsChecked == true };
            }

            var save = FormAction(L("保存", "Save"), async () =>
            {
                await _robot.SaveSettingsAsync(Draft(), _networkLifetime.Token);
                if (generation == _integrationGeneration) ShowIntegrationPane();
            }, primary: true);
            void Update() => save.IsEnabled = Signature() != baseline;
            void Rows()
            {
                var table = CreateDetailTable((L("实例", "Instance"), 130), (L("群号", "Group ID"), 110),
                    (L("管理员 QQ", "Administrator"), 112), (L("操作", "Actions"), 54));
                foreach (var binding in bindings)
                {
                    var profile = ProfilePicker(binding.ProfileId, L("选择实例", "Select an instance"));
                    var group = new TextBox { Text = binding.GroupId };
                    var admin = new TextBox { Text = binding.SuperUserId };
                    AutomationProperties.SetName(profile, L("绑定实例", "Bound instance"));
                    AutomationProperties.SetName(group, L("绑定群号", "Bound group ID"));
                    AutomationProperties.SetName(admin, L("绑定管理员 QQ", "Bound administrator ID"));
                    profile.SelectionChanged += (_, _) => { binding.ProfileId = (profile.SelectedItem as ProfileChoice)?.Id ?? ""; Update(); };
                    group.TextChanging += (_, _) => { binding.GroupId = group.Text?.Trim() ?? ""; Update(); };
                    admin.TextChanging += (_, _) => { binding.SuperUserId = admin.Text?.Trim() ?? ""; Update(); };
                    var remove = RemoveDraftButton(L("移除绑定", "Remove binding"),
                        () => string.Join(" · ", new[] { profile.SelectedItem?.ToString(), binding.GroupId, binding.SuperUserId }.Where(s => !string.IsNullOrEmpty(s))),
                        () => { bindings.Remove(binding); Rows(); Update(); });
                    AddDetailRow(table, profile, group, admin, remove);
                }
                if (bindings.Count == 0) AddTableMessage(table, L("暂无实例绑定", "No instance bindings"));
                tableHost.Content = EditTable(table, 0);
            }
            fields.Children.Add(ListHeading(L("实例绑定", "Instance bindings"), AddListButton(L("添加绑定", "Add binding"),
                () => { bindings.Add(new()); Rows(); Update(); })));
            Rows();
            fields.Children.Add(tableHost);
            var cancel = new Button { Content = L("取消", "Cancel"), MinWidth = 72 };
            cancel.Click += (_, _) => ShowIntegrationPane();
            var buttons = Actions(cancel, save);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            fields.Children.Add(buttons);
            ObserveFormEditors(fields, Update);
            Update();

            ServiceStatus(page, L("启停 OneBot", "Start / stop OneBot"), () => _robot.GetCurrentStatus().IsRunning,
                async () =>
                {
                    // Starting uses and saves the visible configuration, including any unsaved edits.
                    await _robot.StartAsync(Draft(), _networkLifetime.Token);
                    if (generation == _integrationGeneration) { baseline = Signature(); Update(); }
                }, () => _robot.StopAsync(NetworkStopTimeout), fields, () => _robot.GetCurrentStatus().IsConnected
                    ? L("已连接", "Connected") : L("正在连接", "Connecting"));
            page.Children.Add(CheckOption(L("随启动器启动", "Start with launcher"), _preferencesService.Load().AutoStartRobotOnLaunch,
                v => ChangePreferences(p => p.AutoStartRobotOnLaunch = v)));
            page.Children.Add(fields);
        }
        catch (OperationCanceledException) when (_networkClosed) { }
        catch (Exception ex)
        {
            if (generation == _integrationGeneration) page.Children.Add(LabeledText(ex.Message));
        }
    }
}
