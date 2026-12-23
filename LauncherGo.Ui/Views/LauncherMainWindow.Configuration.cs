using Avalonia;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private sealed record ConfigData(ServerCommonSettings Server, WorldSettings World,
        WorldConfigurationOptions Options, IReadOnlyList<SaveFileEntry> Saves, List<ModConfigurationFile> ModFiles);

    private sealed record ConfigChoice(string Value, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed class ConfigForm(ConfigData data)
    {
        public ConfigData Data { get; } = data;
        public List<WorldRuleValue> ChangedRules { get; } = [];
        public List<Action> Collect { get; } = [];
        public List<Control> CreationFields { get; } = [];
        public List<Control> Fields { get; } = [];
        public string? Baseline { get; set; }
        public StratumSettingsDraft? Stratum { get; set; }
        public bool ShowingStratum { get; set; }
        public BridgeSettingsDraft? Bridge { get; set; }
        public Action UpdateWorldLock { get; set; } = null!;
        public Action<string> Filter { get; set; } = null!;
        public DetailGrid? FileTable { get; set; }

        public void CollectValues()
        {
            ChangedRules.Clear();
            foreach (var collect in Collect) collect();
        }
    }

    private sealed record ConfigSection(string Key, string[] Names, Grid Table, Button Navigation)
    {
        private (GridLength Width, double Maximum)? _labelWidth;
        public string Title => Names[0];
        public List<(string Terms, Border[] Cells)> Fields { get; } = [];

        public void Filter(string query, string categoryQuery, bool showValues)
        {
            if (!showValues && _labelWidth == null)
            {
                _labelWidth = (Table.ColumnDefinitions[0].Width, Table.ColumnDefinitions[0].MaxWidth);
                Table.ColumnDefinitions[0].MaxWidth = double.PositiveInfinity;
                Table.ColumnDefinitions[0].Width = GridLength.Star;
            }
            else if (showValues && _labelWidth is { } width)
            {
                Table.ColumnDefinitions[0].MaxWidth = width.Maximum;
                Table.ColumnDefinitions[0].Width = width.Width;
                _labelWidth = null;
            }
            Table.ColumnDefinitions[1].MaxWidth = showValues ? double.PositiveInfinity : 0;
            Table.ColumnDefinitions[1].Width = showValues ? GridLength.Star : new GridLength(0);
            foreach (var header in Table.Children.TakeWhile(c => Grid.GetRow(c) == 0))
                if (Grid.GetColumn(header) == 1 || header is Avalonia.Controls.Primitives.Thumb) header.IsVisible = showValues;
            bool sectionMatches = Names.Any(name => name.Contains(query, StringComparison.OrdinalIgnoreCase))
                || Names.Contains(categoryQuery, StringComparer.OrdinalIgnoreCase);
            bool any = false;
            foreach (var (terms, cells) in Fields)
            {
                bool show = sectionMatches || terms.Contains(query, StringComparison.OrdinalIgnoreCase);
                var row = Table.RowDefinitions[Grid.GetRow(cells[0])];
                row.MinHeight = show ? 40 : 0;
                foreach (var cell in cells) cell.IsVisible = show && (showValues || Grid.GetColumn(cell) == 0);
                any |= show;
            }
            Navigation.IsVisible = any;
        }
    }

    private ConfigForm? _configForm;

    private static string ConfigSignature(ConfigForm form) => JsonSerializer.Serialize(form.Fields.Select(control => control switch
        {
            NumericUpDown number => number.Value?.ToString(CultureInfo.InvariantCulture),
            TextBox text => text.Text,
            ComboBox choice => choice.SelectedItem is ConfigChoice value ? value.Value : choice.SelectedItem?.ToString(),
            Avalonia.Controls.Primitives.ToggleButton toggle => toggle.IsChecked?.ToString(),
            _ => null
        }).ToArray());

    private void UpdateConfigActions()
    {
        var form = _configForm;
        SaveConfigButton.IsEnabled = _instancePage is { Writing: false } && form?.Baseline != null &&
            (ConfigSignature(form) != form.Baseline || form.Bridge?.HasChanges == true || form.Stratum?.HasChanges == true);
    }
    private async Task<ConfigData> LoadConfigData(InstanceProfile profile, CancellationToken token)
    {
        var server = await _configService.LoadServerSettingsAsync(profile, token);
        var world = await _configService.LoadWorldSettingsAsync(profile, token);
        var options = await _configService.LoadWorldOptionsAsync(profile, token);
        var saves = await _saves.GetSavesAsync(profile, token);
        var files = await _mods.GetConfigurationFilesAsync(profile, token);
        token.ThrowIfCancellationRequested();
        return new ConfigData(server, world, options, saves, files.ToList());
    }

    private void SetConfigForm(ConfigForm? form)
    {
        ConfigCategoryItems.Children.Clear();
        _configForm = form;
        SaveConfigButton.IsEnabled = false;
        ConfigMessage.Text = "";
    }

    private Grid SettingTable(double labelWidth = 190)
    {
        var grid = CreateDetailTable((L("配置项", "Setting"), labelWidth), (L("值", "Value"), 350));
        grid.ColumnDefinitions[0].Width = new GridLength(0.65, GridUnitType.Star);
        grid.ColumnDefinitions[0].MaxWidth = labelWidth;
        grid.ColumnDefinitions[1].Width = GridLength.Star;
        return grid;
    }

    private static Button CategoryButton(string label, LucideIconKind icon)
    {
        var caption = new DockPanel();
        caption.Children.Add(new LucideIcon { Kind = icon, Size = 17,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        caption.Children.Add(new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
        var button = new Button { Content = caption, Classes = { "nav", "settingsNav" } };
        AutomationProperties.SetName(button, label);
        return button;
    }

    private void BuildConfigForm(InstancePage page, ConfigData data, IReadOnlyDictionary<string, string?>? editedRules = null)
    {
        var form = new ConfigForm(data) { Stratum = editedRules == null ? null : _configForm?.Stratum };
        string GameText(string key, string chinese, string english) =>
            data.Options.TranslatedAsset(_localization.CurrentCulture.Name, key) ?? L(chinese, english);
        var groups = new StackPanel { Spacing = 10 };
        var sections = new List<ConfigSection>();
        var presetFields = new List<Action<WorldPlayStyle?>>();
        Border lastInfo = null!;
        Grid table = null!;
        SetConfigForm(form);
        void Section(string key, string label, LucideIconKind icon, params string[] aliases)
        {
            table = SettingTable();
            groups.Children.Add(table);
            var button = CategoryButton(label, icon);
            button.Click += (_, _) =>
            {
                page.ConfigCategory = key;
                page.ConfigCategoryChosenForSearch = true;
                form.Filter(ConfigSearch.Text?.Trim() ?? "");
            };
            ConfigCategoryItems.Children.Add(button);
            sections.Add(new ConfigSection(key, [label, .. aliases], table, button));
        }
        void Field(string key, string label, Control input, Action collect, bool creationOnly = false, string? help = null, string? searchNames = null)
        {
            AutomationProperties.SetName(input, label);
            form.Fields.AddRange(input.GetLogicalDescendants().OfType<Control>().Prepend(input)
                .Where(control => control is NumericUpDown or TextBox or ComboBox or Avalonia.Controls.Primitives.ToggleButton));
            input.VerticalAlignment = VerticalAlignment.Center;
            help ??= ServerSettingHelp(key);
            var caption = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
            var info = new Border { Background = Brushes.Transparent, Padding = new Thickness(4), VerticalAlignment = VerticalAlignment.Center,
                Child = new LucideIcon { Kind = LucideIconKind.Info, Size = 14, Opacity = 0.7 } };
            DockPanel.SetDock(info, Dock.Right);
            caption.Children.Add(info);
            caption.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            lastInfo = info;
            ButtonToolTips.SetCustomTip(info, help);
            AutomationProperties.SetHelpText(input, help);
            var cells = AddDetailRow(table, caption, input);
            sections[^1].Fields.Add((string.Join('\n', label, key, help, searchNames), cells));
            if (creationOnly) form.CreationFields.Add(input);
            form.Collect.Add(() => { if (input.IsEnabled) collect(); });
        }
        void Text(string key, string label, string? value, Action<string> assign, bool multiline = false,
            bool secret = false, bool creationOnly = false)
        {
            var input = new TextBox { Text = value, AcceptsReturn = multiline,
                TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap, PasswordChar = secret ? '●' : '\0' };
            Field(key, label, input, () => assign(input.Text ?? ""), creationOnly);
        }
        void Number(string key, string label, int value, int min, int max, Action<int> assign, bool creationOnly = false)
        {
            var input = new NumericUpDown { Minimum = min, Maximum = Math.Max(value, max), Value = value,
                Increment = 1, FormatString = "0" };
            Field(key, label, input, () => assign((int)(input.Value ?? value)), creationOnly);
        }
        void Toggle(string key, string label, bool value, Action<bool> assign, bool creationOnly = false)
        {
            var input = DetailSwitch(value, label);
            Field(key, label, input, () => assign(input.IsChecked == true), creationOnly);
        }
        static ComboBox ChoiceInput(string value, IEnumerable<ConfigChoice> choices)
        {
            var items = choices.ToList();
            var current = items.Find(o => o.Value.Equals(value, StringComparison.OrdinalIgnoreCase));
            if (current == null) items.Add(current = new ConfigChoice(value, value));
            return new ComboBox { ItemsSource = items, SelectedItem = current, HorizontalAlignment = HorizontalAlignment.Stretch };
        }
        ComboBox Choice(string key, string label, string value, IEnumerable<ConfigChoice> choices, Action<string> assign, bool creationOnly = false)
        {
            var input = ChoiceInput(value, choices);
            Field(key, label, input, () => assign(((ConfigChoice)input.SelectedItem!).Value), creationOnly);
            return input;
        }

        var s = data.Server;
        Section("basic", L("基础信息", "Basic information"), LucideIconKind.Server);
        Text(nameof(s.ServerName), L("服务器名称", "Server name"), s.ServerName, v => s.ServerName = v);
        var languages = "en ar be cs da de es-es fr hu is it ja ko nl no pl pt-br pt-pt ru sr zh-cn zh-tw".Split(' ');
        Choice(nameof(s.ServerLanguage), L("服务器语言", "Server language"), s.ServerLanguage, languages.Select(l => new ConfigChoice(l, l)), v => s.ServerLanguage = v);
        var role = new TextBox { Text = s.DefaultRoleCode };
        var roles = new ComboBox { ItemsSource = new[] { "suplayer", "sumod", "suadmin", "crplayer", "crmod", "cradmin" },
            PlaceholderText = L("预设角色", "Preset role") };
        AutomationProperties.SetName(roles, roles.PlaceholderText);
        AutomationProperties.SetName(role, L("默认角色代码", "Default role code"));
        roles.SelectionChanged += (_, _) => { if (roles.SelectedItem is string code) role.Text = code; };
        var roleField = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 6 };
        Grid.SetColumn(role, 1);
        roleField.Children.Add(roles);
        roleField.Children.Add(role);
        if (page.Profile.Engine == ServerEngine.Vanilla)
            Field(nameof(s.DefaultRoleCode), L("默认角色代码", "Default role code"), roleField, () => s.DefaultRoleCode = role.Text ?? "");
        Text(nameof(s.ServerDescription), L("服务器描述", "Server description"), s.ServerDescription, v => s.ServerDescription = v, multiline: true);
        Text(nameof(s.WelcomeMessage), L("进服提示", "Welcome message"), s.WelcomeMessage, v => s.WelcomeMessage = v, multiline: true);

        Section("network", L("网络与公开", "Network and visibility"), LucideIconKind.Network);
        Text(nameof(s.Ip), "IP", s.Ip, v => s.Ip = v);
        Number(nameof(s.Port), L("端口", "Port"), s.Port, 1, 65535, v => s.Port = v);
        Number(nameof(s.MaxClients), L("最大玩家数", "Maximum players"), s.MaxClients, 1, 200, v => s.MaxClients = v);
        Number(nameof(s.MaxClientsInQueue), L("排队人数上限", "Maximum queued players"), s.MaxClientsInQueue, 0, 200, v => s.MaxClientsInQueue = v);
        Text(nameof(s.ServerUrl), L("服务器网址", "Server URL"), s.ServerUrl, v => s.ServerUrl = v);
        Toggle(nameof(s.AdvertiseServer), L("公开到服务器列表", "List server publicly"), s.AdvertiseServer, v => s.AdvertiseServer = v);
        Toggle(nameof(s.Upnp), L("启用 UPnP 自动端口映射", "UPnP port mapping"), s.Upnp, v => s.Upnp = v);

        Section("security", L("安全与维护", "Security and maintenance"), LucideIconKind.Shield);
        Text(nameof(s.Password), L("加入密码", "Join password"), s.Password, v => s.Password = v, secret: true);
        Choice(nameof(s.WhitelistMode), L("白名单模式", "Whitelist mode"), s.WhitelistMode.ToString(),
            [new("0", L("默认", "Default")), new("1", L("关闭", "Off")), new("2", L("开启", "On"))], v => s.WhitelistMode = int.Parse(v));
        Number(nameof(s.WarnClientsAfterAfkSeconds), L("挂机警告时间（秒）", "AFK warning (seconds)"), s.WarnClientsAfterAfkSeconds, 0, int.MaxValue, v => s.WarnClientsAfterAfkSeconds = v);
        Number(nameof(s.KickClientsAfterAfkSeconds), L("挂机踢出时间（秒）", "AFK kick (seconds)"), s.KickClientsAfterAfkSeconds, 0, int.MaxValue, v => s.KickClientsAfterAfkSeconds = v);
        Number(nameof(s.ClientConnectionTimeout), L("连接超时（秒）", "Connection timeout (seconds)"), s.ClientConnectionTimeout, 1, int.MaxValue, v => s.ClientConnectionTimeout = v);
        Number(nameof(s.MaxChunkRadius), L("最大区块半径", "Maximum chunk radius"), s.MaxChunkRadius, 1, int.MaxValue, v => s.MaxChunkRadius = v);
        Number(nameof(s.DieBelowDiskSpaceMb), L("最低剩余磁盘空间（MB）", "Minimum free disk space (MB)"), s.DieBelowDiskSpaceMb, -1, int.MaxValue, v => s.DieBelowDiskSpaceMb = v);
        Number(nameof(s.LogArchiveRetentionDays), L("日志存档保留天数（0 为永久）", "Log archive days (0 keeps all)"), s.LogArchiveRetentionDays, 0, int.MaxValue, v => s.LogArchiveRetentionDays = v);
        Toggle(nameof(s.VerifyPlayerAuth), L("验证玩家身份", "Verify player authentication"), s.VerifyPlayerAuth, v => s.VerifyPlayerAuth = v);
        Toggle(nameof(s.AllowPvP), L("允许 PvP", "Allow PvP"), s.AllowPvP, v => s.AllowPvP = v);
        Toggle(nameof(s.AllowFireSpread), L("允许火焰蔓延", "Allow fire spread"), s.AllowFireSpread, v => s.AllowFireSpread = v);
        Toggle(nameof(s.AllowFallingBlocks), L("允许掉落方块", "Allow falling blocks"), s.AllowFallingBlocks, v => s.AllowFallingBlocks = v);
        Toggle(nameof(s.PassTimeWhenEmpty), L("无人在线时继续流逝时间", "Pass time when empty"), s.PassTimeWhenEmpty, v => s.PassTimeWhenEmpty = v);
        Toggle(nameof(s.CorruptionProtection), L("启用存档损坏保护", "Corruption protection"), s.CorruptionProtection, v => s.CorruptionProtection = v);
        Toggle(nameof(s.RegenerateCorruptChunks), L("重新生成损坏区块", "Regenerate corrupt chunks"), s.RegenerateCorruptChunks, v => s.RegenerateCorruptChunks = v);
        Text(nameof(s.StartupCommands), L("启动后执行命令", "Startup commands"), s.StartupCommands, v => s.StartupCommands = v, multiline: true);

        var w = data.World;
        Section("world", L("世界", "World"), LucideIconKind.Globe);
        var worldTables = new List<Grid> { table };
        var currentSave = string.IsNullOrWhiteSpace(w.SaveFileLocation) ? page.Profile.ActiveSaveFile : w.SaveFileLocation;
        var save = Choice(nameof(w.SaveFileLocation), L("存档文件", "Save file"), currentSave,
            data.Saves.Select(f => new ConfigChoice(f.FullPath, f.FileName)), v => w.SaveFileLocation =
                string.IsNullOrWhiteSpace(v) ? v : Path.GetFullPath(v, page.Profile.DirectoryPath));
        Text(nameof(w.WorldName), L("世界名称", "World name"), w.WorldName, v => w.WorldName = v);
        Text(nameof(w.Seed), L("种子", "Seed"), w.Seed, v => w.Seed = v, creationOnly: true);
        var playStyle = Choice(nameof(w.PlayStyle), L("游戏风格", "Play style"), w.PlayStyle,
            data.Options.PlayStyles.Select(p => new ConfigChoice(p.Code, GameText("playstyle-" + p.LanguageKey, p.LabelZh, p.LabelEn))),
            v => w.PlayStyle = v, true);
        var playStyleInfo = lastInfo;
        var worldType = Choice(nameof(w.WorldType), L("世界类型", "World type"), w.WorldType, [new("standard", L("标准地形", "Standard")),
            new("superflat", L("超平坦", "Superflat"))], v => w.WorldType = v, true);
        Number(nameof(w.WorldHeight), L("世界高度", "World height"), w.WorldHeight ?? 256, 64, 2048, v => w.WorldHeight = v, true);
        var notice = new TextBlock { Opacity = 0.72, TextWrapping = TextWrapping.Wrap, Text = L(
            "此存档已生成，建档参数已锁定。这里的世界规则用于新世界，现有世界的可调规则可在终端通过 /worldconfig 修改。",
            "This save already exists. Generation settings are locked. These rules apply to new worlds. Use /worldconfig in the terminal to change supported rules in this world.") };
        groups.Children.Insert(0, notice);

        foreach (var category in data.Options.GetRuleCategories())
        {
            var group = category.Rules[0].Definition;
            var icon = group.Category.ToLowerInvariant() switch
            {
                "gamemode" => LucideIconKind.Gamepad2,
                "spawnndeath" => LucideIconKind.HeartPulse,
                "worldgen" => LucideIconKind.Mountain,
                "survivalchallenges" => LucideIconKind.Swords,
                "temporalstability" => LucideIconKind.Hourglass,
                "multiplayer" => LucideIconKind.Users,
                _ => category.IsModCategory ? LucideIconKind.Puzzle : LucideIconKind.SlidersHorizontal
            };
            Section("rule:" + group.Category, GameText("worldconfig-category-" + group.Category, group.CategoryZh, group.CategoryEn), icon, category.SearchNames);
            worldTables.Add(table);
            foreach (var rule in category.Rules)
            {
                var d = rule.Definition;
                var value = editedRules?.GetValueOrDefault(d.Key) ?? rule.Value ?? d.DefaultValue ?? "";
                var label = GameText("worldattribute-" + d.Key, d.LabelZh, d.LabelEn);
                void RuleField(Control input, Func<string> read, Action<string> write)
                {
                    var initial = read();
                    string? applied = null;
                    Field(d.Key, label, input, () =>
                    {
                        var current = read();
                        if (current != initial || applied != null || editedRules?.ContainsKey(d.Key) == true)
                            form.ChangedRules.Add(new WorldRuleValue { Definition = d, Value = current });
                    }, d.OnlyDuringWorldCreate, WorldRuleHelp(d, GameText), string.Join('\n', d.LabelZh, d.LabelEn, d.SourceModName, d.SourceModId));
                    presetFields.Add(preset =>
                    {
                        var next = preset?.Defaults?[d.Key] is JsonValue presetValue ? presetValue.ToString() : d.DefaultValue;
                        if (preset == null) next = null;
                        if (next != null) write(next);
                        else if (applied != null && read() == applied) write(initial);
                        applied = next != null ? read() : null;
                    });
                }
                if (d.Type == WorldRuleType.Boolean)
                {
                    var input = DetailSwitch(bool.TryParse(value, out var on) && on, label);
                    RuleField(input, () => input.IsChecked == true ? "true" : "false",
                        v => input.IsChecked = bool.TryParse(v, out var enabled) && enabled);
                }
                else if (d.Type == WorldRuleType.Choice)
                {
                    var input = ChoiceInput(value, d.Choices.Select((v, i) => {
                        var en = d.ChoiceNames.ElementAtOrDefault(i) ?? v;
                        var key = $"worldconfig-{d.Key}-{d.ChoiceLanguageKeys.ElementAtOrDefault(i) ?? en}";
                        return new ConfigChoice(v, GameText(key, d.ChoiceNamesZh.ElementAtOrDefault(i) ?? en, en));
                    }));
                    RuleField(input, () => ((ConfigChoice)input.SelectedItem!).Value, v => SelectConfigValue(input, v));
                }
                else if (d.Type is WorldRuleType.Number or WorldRuleType.Decimal &&
                         decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var numeric))
                {
                    bool integral = d.Type == WorldRuleType.Number;
                    var input = new NumericUpDown
                    {
                        Minimum = Math.Min(d.Minimum ?? (integral ? long.MinValue : decimal.MinValue), numeric),
                        Maximum = Math.Max(d.Maximum ?? (integral ? long.MaxValue : decimal.MaxValue), numeric),
                        Value = numeric, Increment = d.Step is > 0 ? d.Step.Value : integral ? 1 : 0.1m,
                        FormatString = integral ? "0" : "0.############################"
                    };
                    RuleField(input, () => input.Value?.ToString(CultureInfo.InvariantCulture) ?? "",
                        v => { if (decimal.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) input.Value = n; });
                }
                else
                {
                    var input = new TextBox { Text = value };
                    RuleField(input, () => input.Text ?? "", v => input.Text = v);
                }
            }
        }
        void SetPreset(bool apply)
        {
            var preset = data.Options.PlayStyles.FirstOrDefault(p => p.Code == (playStyle.SelectedItem as ConfigChoice)?.Value);
            var description = GameText("playstyle-desc-" + preset?.LanguageKey, preset?.DescriptionZh ?? "", preset?.DescriptionEn ?? "");
            var help = description.Length > 0 ? description : ServerSettingHelp(nameof(w.PlayStyle));
            ButtonToolTips.SetCustomTip(playStyleInfo, help);
            AutomationProperties.SetHelpText(playStyle, help);
            if (!apply || !playStyle.IsEnabled) return;
            w.AppliedPreset = preset;
            if (preset != null) SelectConfigValue(worldType, preset.WorldType);
            foreach (var applyPreset in presetFields) applyPreset(preset);
        }
        SetPreset(false);
        playStyle.SelectionChanged += (_, _) => SetPreset(true);
        var fileHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        groups.Children.Add(fileHost);
        var filesTitle = L("模组配置文件", "Mod configuration files");
        var fileButton = CategoryButton(filesTitle, LucideIconKind.FileCog);
        fileButton.Click += (_, _) =>
        {
            page.ConfigCategory = "modfiles";
            page.ConfigCategoryChosenForSearch = true;
            form.Filter(ConfigSearch.Text?.Trim() ?? "");
        };
        ConfigCategoryItems.Children.Add(fileButton);
        form.UpdateWorldLock = () =>
        {
            var path = (save.SelectedItem as ConfigChoice)?.Value;
            bool generated = !string.IsNullOrEmpty(path) && new FileInfo(Path.GetFullPath(path, page.Profile.DirectoryPath)) is { Exists: true, Length: > 0 };
            notice.IsVisible = generated && worldTables.Any(t => t.IsVisible);
            foreach (var field in form.CreationFields) field.IsEnabled = !generated;
            if (generated && w.AppliedPreset != null)
            {
                w.AppliedPreset = null;
                SelectConfigValue(playStyle, w.PlayStyle);
                SelectConfigValue(worldType, w.WorldType);
                foreach (var resetPreset in presetFields) resetPreset(null);
            }
        };
        save.SelectionChanged += (_, _) => form.UpdateWorldLock();
        var noMatches = CreateProfileText(L("没有匹配的配置项", "No matching settings"), 0.72);
        groups.Children.Add(noMatches);
        if (data.Options.ReadErrors.Count > 0)
            groups.Children.Add(new Expander { Header = L("未能读取的模组配置", "Configuration sources that could not be read"),
                Content = new SelectableTextBlock { Text = string.Join(Environment.NewLine, data.Options.ReadErrors), TextWrapping = TextWrapping.Wrap } });
        var bridgeTitle = L("服务器桥接", "Server Bridge");
        var bridgeButton = CategoryButton(bridgeTitle, LucideIconKind.Waypoints);
        var bridgeHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        ConfigCategoryItems.Children.Add(bridgeButton);
        groups.Children.Add(bridgeHost);
        bridgeButton.Click += (_, _) =>
        {
            page.ConfigCategory = "serverbridge";
            page.ConfigCategoryChosenForSearch = true;
            form.Filter(ConfigSearch.Text?.Trim() ?? "");
        };
        var forkTitle = L("Stratum 专属配置", "Stratum settings");
        var forkButton = CategoryButton(forkTitle, LucideIconKind.SlidersHorizontal);
        var forkHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        if (page.Profile.Engine == ServerEngine.Stratum)
        {
            ConfigCategoryItems.Children.Add(forkButton);
            groups.Children.Add(forkHost);
            forkButton.Click += (_, _) =>
            {
                page.ConfigCategory = "stratum";
                page.ConfigCategoryChosenForSearch = true;
                form.Filter(ConfigSearch.Text?.Trim() ?? "");
            };
        }
        if (page.ConfigCategory is not ("modfiles" or "serverbridge" or "stratum") && !sections.Any(section => section.Key == page.ConfigCategory))
            page.ConfigCategory = sections[0].Key;
        form.Filter = query =>
        {
            bool useExactMatch = query.Length > 0 && !page.ConfigCategoryChosenForSearch;
            var categoryQuery = query.Length > 2 && query.EndsWith("模组", StringComparison.Ordinal) ? query[..^2].TrimEnd() : query;
            foreach (var section in sections) section.Filter(query, categoryQuery, page.ShowConfigValues);
            var visible = sections.Where(s => s.Navigation.IsVisible).ToArray();
            bool matchAllFiles = filesTitle.Contains(query, StringComparison.OrdinalIgnoreCase);
            var matches = data.ModFiles.Where(f => matchAllFiles || new[] { f.RelativePath, f.Owner?.Name, f.Owner?.ModId }
                .Any(term => term?.Contains(query, StringComparison.OrdinalIgnoreCase) == true)).ToArray();
            bool filesMatch = matchAllFiles || matches.Length > 0;
            bool bridgeMatches = bridgeTitle.Contains(query, StringComparison.OrdinalIgnoreCase)
                || "serverbridge".Contains(query, StringComparison.OrdinalIgnoreCase);
            bool showBridge = bridgeMatches && (page.ConfigCategory == "serverbridge" ||
                visible.Length == 0 && (!filesMatch || query.Equals(bridgeTitle, StringComparison.OrdinalIgnoreCase)));
            bool showFiles = !showBridge && filesMatch && (page.ConfigCategory == "modfiles" || visible.Length == 0);
            var selected = useExactMatch ? visible.FirstOrDefault(s => s.Names.Contains(categoryQuery, StringComparer.OrdinalIgnoreCase)) : null;
            if (selected != null) showFiles = false;
            if (!showFiles && !showBridge) selected ??= visible.FirstOrDefault(s => s.Key == page.ConfigCategory) ?? visible.FirstOrDefault();
            bool forkMatches = page.Profile.Engine == ServerEngine.Stratum && (forkTitle.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                StratumFileNames.Any(f => f.Contains(query, StringComparison.OrdinalIgnoreCase)));
            bool showFork = forkMatches && (page.ConfigCategory == "stratum" || !showBridge && !showFiles && selected == null);
            forkButton.IsVisible = forkMatches;
            forkButton.Classes.Set("active", showFork);
            forkHost.IsVisible = showFork;
            form.ShowingStratum = showFork;
            if (showFork)
            {
                showBridge = showFiles = false;
                forkHost.Content ??= BuildStratumSettings(page, form);
            }
            ConfigPathText.Text = Path.Combine(page.Profile.DirectoryPath, showFork ? form.Stratum!.SelectedFile : "serverconfig.json");
            if (showBridge || showFork) selected = null;
            ConfigScroll.HorizontalScrollBarVisibility = showFiles
                ? Avalonia.Controls.Primitives.ScrollBarVisibility.Auto : Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
            bridgeButton.IsVisible = bridgeMatches;
            bridgeButton.Classes.Set("active", showBridge);
            bridgeHost.IsVisible = showBridge;
            if (showBridge && bridgeHost.Content == null) bridgeHost.Content = BuildServerBridgeSettings(page, form);
            fileButton.IsVisible = filesMatch;
            fileButton.Classes.Set("active", showFiles);
            fileHost.IsVisible = showFiles;
            form.FileTable = showFiles ? ConfigFileTable(page, matches, page.TableLayout,
                () => RefreshConfigFiles(page, form)) : null;
            fileHost.Content = form.FileTable;
            foreach (var section in sections)
            {
                section.Table.IsVisible = section == selected;
                section.Navigation.Classes.Set("active", section == selected);
            }
            ConfigSectionTitle.Text = showFork ? forkTitle : showBridge ? bridgeTitle : showFiles ? filesTitle : selected?.Title;
            ConfigSectionTitle.IsVisible = selected != null || showFiles || showBridge || showFork;
            noMatches.IsVisible = selected == null && !showFiles && !showBridge && !showFork;
            form.UpdateWorldLock();
            ConfigScroll.ScrollToHome();
        };
        form.Filter(ConfigSearch.Text?.Trim() ?? "");
        ConfigFormHost.Content = groups;
        form.Baseline = ConfigSignature(form);
        ObserveFormEditors(groups, () => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (_configForm == form) UpdateConfigActions();
        }));
        UpdateConfigActions();
    }

    private void OnConfigSearch(object? sender, TextChangedEventArgs e)
    {
        if (_instancePage is { } page) page.ConfigCategoryChosenForSearch = false;
        _configForm?.Filter(ConfigSearch.Text?.Trim() ?? "");
    }

    private static void SelectConfigValue(ComboBox input, string value)
    {
        if (input.ItemsSource is not List<ConfigChoice> items) return;
        var item = items.FirstOrDefault(c => c.Value.Equals(value, StringComparison.OrdinalIgnoreCase));
        if (item == null)
        {
            item = new ConfigChoice(value, value);
            input.ItemsSource = items.Append(item).ToList();
        }
        input.SelectedItem = item;
    }

    private async void OnImportConfigClick(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { Section: InstanceSection.Configuration } page) return;
        var label = L("导入 JSON", "Import JSON");
        await RunAction(label, async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title = label, FileTypeFilter = [new("JSON") { Patterns = ["*.json"] }] });
            if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path || _instancePage != page) return;
            if (_configForm is { ShowingStratum: true, Stratum: { } fork })
            {
                var draft = fork.Files[fork.SelectedFile];
                draft.ReplaceJson(await File.ReadAllTextAsync(path, page.Lifetime.Token));
                fork.RefreshEditor?.Invoke();
                UpdateConfigActions();
            }
            else await ChangeInstancePage(page, () => _configService.ImportRawJsonAsync(page.Profile, path), reloadOnFailure: false);
        });
    }

    private async void OnEditRawConfig(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { Section: InstanceSection.Configuration } page) return;
        await RunAction(L("编辑原始 JSON", "Edit raw JSON"), async () =>
        {
            if (_configForm is { ShowingStratum: true, Stratum: { } fork })
            {
                var draft = fork.Files[fork.SelectedFile];
                var forkEditor = new ModConfigEditorWindow(Path.Combine(page.Profile.DirectoryPath, fork.SelectedFile),
                    _localization.CurrentCulture.TwoLetterISOLanguageName == "zh", text =>
                    {
                        draft.ReplaceJson(text);
                        return Task.CompletedTask;
                    }, draft.EditorJson);
                await forkEditor.ShowDialog(this);
                if (forkEditor.WasSaved) { fork.RefreshEditor?.Invoke(); UpdateConfigActions(); }
                return;
            }
            var editor = new ModConfigEditorWindow(Path.Combine(page.Profile.DirectoryPath, "serverconfig.json"),
                _localization.CurrentCulture.TwoLetterISOLanguageName == "zh", json => _configService.SaveRawJsonAsync(page.Profile, json),
                page.Profile.Engine == ServerEngine.Stratum ? await _configService.LoadRawJsonAsync(page.Profile) : null);
            await editor.ShowDialog(this);
            if (editor.WasSaved) await ReadInstancePage(page);
        });
    }

    private async void OnSaveConfigClick(object? sender, RoutedEventArgs e)
    {
        if (!SaveConfigButton.IsEnabled || _instancePage is not { Section: InstanceSection.Configuration } page || _configForm is not { } form) return;
        await RunAction(L("应用配置", "Apply configuration") + " · " + page.Profile.Name, () => ChangeInstancePage(page, async () =>
        {
            if (form.Stratum is { HasChanges: true } fork) fork.Save(Stratum, page.Profile);
            if (ConfigSignature(form) != form.Baseline)
            {
                form.UpdateWorldLock();
                form.CollectValues();
                var data = form.Data;
                await _configService.SaveSettingsAsync(page.Profile, data.Server, data.World, form.ChangedRules);
                if (!string.IsNullOrWhiteSpace(data.World.SaveFileLocation) &&
                    !string.Equals(page.Profile.ActiveSaveFile, data.World.SaveFileLocation, StringComparison.OrdinalIgnoreCase))
                {
                    page.Profile.ActiveSaveFile = data.World.SaveFileLocation;
                    page.Profile.SaveDirectory = Path.GetDirectoryName(data.World.SaveFileLocation) ?? page.Profile.SaveDirectory;
                    page.Profile.LastUpdatedUtc = DateTimeOffset.UtcNow;
                    _profileService.UpdateProfile(page.Profile);
                }
                form.Baseline = ConfigSignature(form);
            }
            if (form.Bridge is { HasChanges: true } bridge) await bridge.Save();
        }, reloadOnFailure: false));
        UpdateConfigActions();
    }

    private async void OnCancelConfigClick(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is { Section: InstanceSection.Configuration, Writing: false } page)
            await ReadInstancePage(page);
    }
}
