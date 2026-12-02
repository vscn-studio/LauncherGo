using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private sealed record ProfileChoice(string Id, string Name)
    {
        public override string ToString() => Name;
    }

    private ComboBox ProfilePicker(string selectedId, string emptyLabel)
    {
        var options = _profiles.Select(p => new ProfileChoice(p.Id, p.Name)).Prepend(new("", emptyLabel)).ToList();
        if (!options.Any(p => p.Id == selectedId)) options.Add(new(selectedId, selectedId));
        return new ComboBox { ItemsSource = options, SelectedItem = options.First(p => p.Id == selectedId),
            HorizontalAlignment = HorizontalAlignment.Stretch };
    }

    private (InstanceEventKind Kind, string Label)[] EventChoices() =>
    [
        (InstanceEventKind.ServerStarted, L("服务器启动", "Server started")),
        (InstanceEventKind.ServerStopped, L("服务器停止", "Server stopped")),
        (InstanceEventKind.PlayerJoined, L("玩家加入", "Player joined")),
        (InstanceEventKind.PlayerLeft, L("玩家离开", "Player left"))
    ];

    private void BuildHookPane(StackPanel page, PushChannel channel)
    {
        if (!_integrationsReady) { page.Children.Add(LabeledText(L("正在读取…", "Loading…"))); return; }
        if (_hookLoadError != null)
        {
            page.Children.Add(LabeledText(_hookLoadError));
            page.Children.Add(FormAction(L("重新加载", "Reload"), async () =>
            {
                await OpenHooksAsync(_preferencesService.Load().WorkspaceRoot);
                ShowIntegrationPane();
            }));
            return;
        }
        var add = AddListButton(L("添加推送规则", "Add delivery rule"), () => EditHook(new() { Channel = channel }, true));
        page.Children.Add(ListHeading(L("推送规则", "Delivery rules"), add));
        var table = CreateDetailTable((L("名称", "Name"), 115), (L("实例", "Instance"), 90), (L("事件", "Events"), 120),
            (L("启用", "Enabled"), 60), (L("操作", "Actions"), 98));
        var rules = _hooks.GetRules().Where(r => r.Channel == channel).ToArray();
        foreach (var initial in rules)
        {
            var rule = initial;
            var enabled = DetailSwitch(rule.Enabled, L("启用规则", "Enable rule") + " · " + rule.Name);
            enabled.Click += (_, _) =>
            {
                try { var next = rule with { Enabled = enabled.IsChecked == true }; _hooks.Save(next); rule = next; }
                catch (Exception ex) { enabled.IsChecked = rule.Enabled; Report(rule.Name, ex.Message, true); }
            };
            var edit = TableIconButton(LucideIconKind.Pencil, L("编辑规则", "Edit rule"));
            edit.Click += (_, _) => EditHook(rule, false);
            var test = TableIconButton(LucideIconKind.Send, L("测试推送", "Test delivery"));
            test.Click += async (_, _) => await IntegrationAction(async () =>
            {
                await _hooks.TestAsync(rule.Id, _networkLifetime.Token);
                _integrationTab = "logs";
                ShowIntegrationPane();
            }, rule.Name);
            var delete = DeleteButton(L("删除推送规则", "Delete delivery rule"), rule.Name, () =>
            {
                _hooks.Remove(rule.Id);
                ShowIntegrationPane();
                return Task.CompletedTask;
            });
            string instance = rule.ProfileId.Length == 0 ? L("全部实例", "All instances") : _profiles.FirstOrDefault(p => p.Id == rule.ProfileId)?.Name ?? rule.ProfileId;
            var events = string.Join(" · ", EventChoices().Where(e => rule.Events.HasFlag(e.Kind)).Select(e => e.Label));
            AddDetailRow(table, CreateProfileText(rule.Name), CreateProfileText(instance), CreateProfileText(events), enabled, Actions(edit, test, delete));
        }
        if (rules.Length == 0) AddTableMessage(table, L("暂无推送规则", "No delivery rules"));
        page.Children.Add(EditTable(table, 2));
    }

    private void EditHook(InstanceHook rule, bool creating)
    {
        var editor = new StackPanel { Spacing = 10 };
        var content = new ScrollViewer { Content = editor, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        OpenAdministrationDrawer(creating ? L("添加推送规则", "Add delivery rule") : L("编辑推送规则", "Edit delivery rule"), content);
        editor.Children.Add(ListHeading(creating ? L("添加推送规则", "Add delivery rule") : L("编辑推送规则", "Edit delivery rule")));
        var name = new TextBox { Text = rule.Name };
        var instance = ProfilePicker(rule.ProfileId, L("全部实例", "All instances"));
        editor.Children.Add(EasyFields(2, 190, Caption(L("名称", "Name"), name), Caption(L("实例", "Instance"), instance)));
        var choices = EventChoices().Select(e => (e.Kind, Check: new CheckBox { Content = e.Label, IsChecked = rule.Events.HasFlag(e.Kind) })).ToArray();
        editor.Children.Add(EasyFields(4, 115, choices.Select(e => (Control)e.Check).ToArray()));
        Func<InstanceHook> destination;
        if (rule.Channel == PushChannel.Webhook)
        {
            var url = new TextBox { Text = rule.Url, PlaceholderText = "https://…" };
            editor.Children.Add(Caption(L("接收地址（POST）", "Destination URL (POST)"), url));
            destination = () => rule with { Url = url.Text?.Trim() ?? "" };
        }
        else
        {
            var mailHost = new TextBox { Text = rule.MailHost };
            var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = rule.MailPort, FormatString = "0" };
            var tls = new CheckBox { Content = "STARTTLS", IsChecked = rule.StartTls };
            var user = new TextBox { Text = rule.Username };
            var password = new TextBox { Text = rule.Password, PasswordChar = '●' };
            var from = new TextBox { Text = rule.From };
            var to = new TextBox { Text = rule.To };
            editor.Children.Add(EasyFields(2, 190, Caption(L("SMTP 主机", "SMTP host"), mailHost), Caption(L("端口", "Port"), port),
                Caption(L("用户名", "Username"), user), Caption(L("密码", "Password"), password),
                Caption(L("发件人", "From"), from), Caption(L("收件人", "To"), to)));
            editor.Children.Add(tls);
            destination = () => rule with { MailHost = mailHost.Text?.Trim() ?? "", MailPort = (int)(port.Value ?? 587), StartTls = tls.IsChecked == true,
                Username = user.Text?.Trim() ?? "", Password = password.Text ?? "", From = from.Text?.Trim() ?? "", To = to.Text?.Trim() ?? "" };
        }
        InstanceHook Draft() => destination() with { Name = name.Text?.Trim() ?? "", ProfileId = ((ProfileChoice)instance.SelectedItem!).Id,
            Events = choices.Where(o => o.Check.IsChecked == true).Aggregate(InstanceEventKind.None, (flags, o) => flags | o.Kind) };
        var save = FormAction(L("保存", "Save"), () =>
        {
            var draft = Draft();
            var current = _hooks.GetRules().FirstOrDefault(r => r.Id == rule.Id);
            _hooks.Save(draft with { Enabled = current?.Enabled ?? draft.Enabled });
            CloseAdministrationDrawer();
            ShowIntegrationPane();
            return Task.CompletedTask;
        }, primary: true);
        var cancel = new Button { Content = L("取消", "Cancel") };
        cancel.Click += (_, _) => CloseAdministrationDrawer();
        var buttons = Actions(cancel, save);
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        editor.Children.Add(buttons);
        void Update() => save.IsEnabled = !string.IsNullOrWhiteSpace(name.Text) && (creating || Draft() != rule);
        ObserveFormEditors(editor, Update);
        Update();
        name.Focus();
    }
}
