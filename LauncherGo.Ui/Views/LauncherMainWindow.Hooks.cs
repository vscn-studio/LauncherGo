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

    private string[] HookConditionFieldLabels() =>
        [L("玩家名称", "Player name"), L("消息内容", "Message"), L("事件 ID", "Event ID"), L("实例 ID", "Instance ID"), L("实例名称", "Instance name")];

    private string[] HookConditionComparisonLabels() =>
        [L("等于", "Equals"), L("不等于", "Does not equal"), L("包含", "Contains"), L("开头为", "Starts with"), L("结尾为", "Ends with")];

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
            (L("触发条件", "Conditions"), 140), (L("启用", "Enabled"), 60), (L("操作", "Actions"), 98));
        var rules = _hooks.GetRules().Where(r => r.Channel == channel).ToArray();
        foreach (var initial in rules)
        {
            var rule = initial;
            var enabled = DetailSwitch(rule.Enabled, L("启用规则", "Enable rule") + " · " + rule.Name);
            enabled.Click += async (_, _) =>
            {
                enabled.IsEnabled = false;
                try
                {
                    var next = rule with { Enabled = enabled.IsChecked == true };
                    await SaveAvailableHookAsync(next);
                    rule = next;
                }
                catch (Exception ex) { enabled.IsChecked = rule.Enabled; Report(rule.Name, ex.Message, true); }
                finally { enabled.IsEnabled = true; }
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
            var events = string.Join(" · ", EventChoices().Where(e => rule.Events.HasFlag(e.Kind)).Select(e => e.Label)
                .Concat(rule.AdditionalEvents.Select(id => _hookEventTitles.GetValueOrDefault(id, id))));
            var conditions = rule.Conditions.Count == 0 ? L("无", "None") : string.Join(" · ", rule.Conditions.Select(c =>
                $"{HookConditionFieldLabels()[(int)c.Field]} {HookConditionComparisonLabels()[(int)c.Comparison]} {c.Value}"));
            AddDetailRow(table, CreateProfileText(rule.Name), CreateProfileText(instance), CreateProfileText(events),
                CreateProfileText(conditions), enabled, Actions(edit, test, delete));
        }
        if (rules.Length == 0) AddTableMessage(table, L("暂无推送规则", "No delivery rules"));
        page.Children.Add(EditTable(table, 2));
    }

    private readonly Dictionary<string, string> _hookEventTitles = new(StringComparer.Ordinal);

    private async Task SaveAvailableHookAsync(InstanceHook rule)
    {
        if (rule.Enabled && rule.AdditionalEvents.Count > 0)
        {
            var supported = await _hooks.GetAvailableEventsAsync(rule.ProfileId, _networkLifetime.Token);
            if (rule.AdditionalEvents.Except(supported.Select(item => item.Id)).Any())
                throw new InvalidOperationException(L("所选实例目前不支持其中一个事件。请检查桥接设置或启用对应扩展。", "The selected instance lacks support for an event. Check its bridge settings or enable the corresponding extension."));
        }
        _hooks.Save(rule);
    }

    private void EditHook(InstanceHook rule, bool creating)
    {
        var editor = new StackPanel { Spacing = 10 };
        var content = new ScrollViewer { Content = editor, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var name = new TextBox { Text = rule.Name };
        var instance = ProfilePicker(rule.ProfileId, L("全部实例", "All instances"));
        editor.Children.Add(EasyFields(2, 190, Caption(L("名称", "Name"), name), Caption(L("实例", "Instance"), instance)));
        var choices = EventChoices().Select(e => (e.Kind, Check: new CheckBox { Content = e.Label, IsChecked = rule.Events.HasFlag(e.Kind) })).ToArray();
        editor.Children.Add(EasyFields(4, 115, choices.Select(e => (Control)e.Check).ToArray()));
        var additional = new StackPanel { Spacing = 4 };
        var selected = rule.AdditionalEvents.ToHashSet(StringComparer.Ordinal);
        var supported = new HashSet<string>(StringComparer.Ordinal);
        int refreshNumber = 0;
        editor.Children.Add(additional);
        var conditionRows = new StackPanel { Spacing = 12 };
        var conditionEditors = new List<Func<InstanceHookCondition>>();
        editor.Children.Add(conditionRows);
        Func<InstanceHook> destination;
        if (rule.Channel == PushChannel.Webhook)
        {
            var url = new TextBox { Text = rule.Url, PlaceholderText = "https://…" };
            var method = new ComboBox { ItemsSource = new[] { "POST", "PUT", "PATCH" }, SelectedItem = rule.Method };
            var token = new TextBox { Text = rule.BearerToken, PasswordChar = '●' };
            editor.Children.Add(Caption(L("接收地址", "Destination URL"), url));
            editor.Children.Add(EasyFields(2, 150, Caption(L("请求方法", "HTTP method"), method),
                Caption("Bearer Token", token)));
            destination = () => rule with { Url = url.Text?.Trim() ?? "", Method = method.SelectedItem as string ?? "POST", BearerToken = token.Text?.Trim() ?? "" };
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
            var subject = new TextBox { Text = rule.Subject, PlaceholderText = "LauncherGo" };
            editor.Children.Add(EasyFields(2, 190, Caption(L("SMTP 主机", "SMTP host"), mailHost), Caption(L("端口", "Port"), port),
                Caption(L("用户名", "Username"), user), Caption(L("密码", "Password"), password),
                Caption(L("发件人", "From"), from), Caption(L("收件人", "To"), to)));
            editor.Children.Add(tls);
            editor.Children.Add(Caption(L("邮件主题", "Email subject"), subject));
            destination = () => rule with { MailHost = mailHost.Text?.Trim() ?? "", MailPort = (int)(port.Value ?? 587), StartTls = tls.IsChecked == true,
                Username = user.Text?.Trim() ?? "", Password = password.Text ?? "", From = from.Text?.Trim() ?? "", To = to.Text?.Trim() ?? "", Subject = subject.Text?.Trim() ?? "" };
        }
        InstanceHook Draft() => destination() with { Name = name.Text?.Trim() ?? "", ProfileId = ((ProfileChoice)instance.SelectedItem!).Id,
            Events = choices.Where(o => o.Check.IsChecked == true).Aggregate(InstanceEventKind.None, (flags, o) => flags | o.Kind),
            AdditionalEvents = selected.Order(StringComparer.Ordinal).ToArray(),
            Conditions = conditionEditors.Select(read => read()).ToArray() };
        var save = FormAction(L("保存", "Save"), async () =>
        {
            var draft = Draft();
            var current = _hooks.GetRules().FirstOrDefault(r => r.Id == rule.Id);
            await SaveAvailableHookAsync(draft with { Enabled = current?.Enabled ?? draft.Enabled });
            CloseAdministrationDrawer();
            ShowIntegrationPane();
        });
        bool loading = true;
        void Update()
        {
            var draft = Draft();
            save.IsEnabled = !loading && !string.IsNullOrWhiteSpace(name.Text) &&
                (draft.Events != InstanceEventKind.None || selected.Count > 0) &&
                draft.Conditions.All(c => !string.IsNullOrWhiteSpace(c.Value)) &&
                (!draft.Enabled || selected.IsSubsetOf(supported));
        }
        void AddCondition(InstanceHookCondition condition)
        {
            var field = new ComboBox { ItemsSource = HookConditionFieldLabels(), SelectedIndex = (int)condition.Field,
                HorizontalAlignment = HorizontalAlignment.Stretch };
            var comparison = new ComboBox { ItemsSource = HookConditionComparisonLabels(), SelectedIndex = (int)condition.Comparison,
                HorizontalAlignment = HorizontalAlignment.Stretch };
            var value = new TextBox { Text = condition.Value };
            var ignoreCase = new CheckBox { Content = L("忽略大小写", "Ignore case"), IsChecked = condition.IgnoreCase };
            var remove = TableIconButton(LucideIconKind.Trash, L("删除条件", "Remove condition"));
            var row = new StackPanel { Spacing = 4 };
            row.Children.Add(EasyFields(3, 125, Caption(L("字段", "Field"), field),
                Caption(L("比较方式", "Comparison"), comparison), Caption(L("值", "Value"), value)));
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            actions.Children.Add(ignoreCase);
            actions.Children.Add(remove);
            row.Children.Add(actions);
            InstanceHookCondition Read() => new() { Field = (InstanceHookField)field.SelectedIndex,
                Comparison = (InstanceHookComparison)comparison.SelectedIndex, Value = value.Text ?? "", IgnoreCase = ignoreCase.IsChecked == true };
            conditionEditors.Add(Read);
            remove.Click += (_, _) => { conditionEditors.Remove(Read); conditionRows.Children.Remove(row); Update(); };
            conditionRows.Children.Add(row);
            Update();
        }
        async Task LoadEvents()
        {
            int request = ++refreshNumber;
            loading = true;
            Update();
            additional.Children.Clear();
            additional.Children.Add(LabeledText(L("正在读取可用事件…", "Loading available events…")));
            IReadOnlyList<InstanceHookEvent> available = [];
            string? error = null;
            try { available = await _hooks.GetAvailableEventsAsync(Draft().ProfileId, _networkLifetime.Token); }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { error = ex.Message; }
            if (request != refreshNumber) return;
            loading = false;
            supported = available.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
            additional.Children.Clear();
            foreach (var item in available) _hookEventTitles[item.Id] = L(item.TitleZh, item.Title);
            var options = supported.Union(selected).Select(id =>
            {
                var label = _hookEventTitles.GetValueOrDefault(id, id);
                if (!supported.Contains(id)) label += " · " + L("当前不可用", "Unavailable");
                var check = new CheckBox { Content = label, IsChecked = selected.Contains(id) };
                check.Click += (_, _) =>
                {
                    if (check.IsChecked == true && supported.Contains(id)) selected.Add(id);
                    else { selected.Remove(id); check.IsChecked = false; }
                    Update();
                };
                return (Control)check;
            }).ToArray();
            if (options.Length > 0) additional.Children.Add(EasyFields(3, 135, options));
            if (error != null) additional.Children.Add(LabeledText(error));
            Update();
        }
        ObserveFormEditors(editor, Update);
        conditionRows.Children.Add(ListHeading(L("触发条件（全部满足）", "Conditions (all must match)"),
            AddListButton(L("添加条件", "Add condition"), () => AddCondition(new()))));
        foreach (var condition in rule.Conditions) AddCondition(condition);
        instance.SelectionChanged += async (_, _) => await LoadEvents();
        Update();
        OpenAdministrationDrawer(creating ? L("添加推送规则", "Add delivery rule") : L("编辑推送规则", "Edit delivery rule"), content, save);
        _ = LoadEvents();
        name.Focus();
    }
}
