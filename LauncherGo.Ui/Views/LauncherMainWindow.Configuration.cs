using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private sealed record ConfigData(ServerCommonSettings Server, WorldSettings World,
        IReadOnlyList<WorldRuleValue> Rules, IReadOnlyList<SaveFileEntry> Saves);

    private sealed record ConfigChoice(string Value, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed class ConfigForm(ConfigData data)
    {
        public ConfigData Data { get; } = data;
        public List<Action> Collect { get; } = [];
        public List<Control> CreationFields { get; } = [];
        public Action UpdateWorldLock { get; set; } = null!;
        public Action<string> Filter { get; set; } = null!;
    }

    private sealed class ConfigSection(string title, Grid table)
    {
        public List<(string Terms, Border[] Cells)> Fields { get; } = [];

        public void Filter(string query)
        {
            bool sectionMatches = title.Contains(query, StringComparison.OrdinalIgnoreCase);
            bool any = false;
            foreach (var (terms, cells) in Fields)
            {
                bool show = sectionMatches || terms.Contains(query, StringComparison.OrdinalIgnoreCase);
                var row = table.RowDefinitions[Grid.GetRow(cells[0])];
                row.MinHeight = show ? 40 : 0;
                foreach (var cell in cells) cell.IsVisible = show;
                any |= show;
            }
            table.IsVisible = any;
        }
    }

    private ConfigForm? _configForm;
    private static readonly HashSet<string> CreationRuleKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "startingClimate", "graceTimer", "worldClimate", "landcover", "oceanscale", "upheavelCommonness",
        "geologicActivity", "landformScale", "worldWidth", "worldLength", "polarEquatorDistance",
        "storyStructuresDistScaling", "globalTemperature", "globalPrecipitation", "globalForestation"
    };

    private async Task<ConfigData> LoadConfigData(InstanceProfile profile, CancellationToken token)
    {
        var server = await _configService.LoadServerSettingsAsync(profile, token);
        var world = await _configService.LoadWorldSettingsAsync(profile, token);
        var rules = await _configService.LoadWorldRulesAsync(profile, token);
        return new ConfigData(server, world, rules, await _saves.GetSavesAsync(profile, token));
    }

    private void BuildConfigForm(InstancePage page, ConfigData data)
    {
        var form = new ConfigForm(data);
        var groups = new StackPanel { Spacing = 10 };
        var sections = new List<ConfigSection>();
        Grid table = null!;
        void Section(string label)
        {
            table = CreateDetailTable((label, 218), (L("值", "Value"), 350));
            table.ColumnDefinitions[1].Width = GridLength.Star;
            table.ColumnDefinitions[1].MinWidth = 210;
            groups.Children.Add(table);
            sections.Add(new ConfigSection(label, table));
        }
        void Field(string key, string label, Control input, Action collect, bool creationOnly = false)
        {
            AutomationProperties.SetName(input, label);
            input.VerticalAlignment = VerticalAlignment.Center;
            input.Margin = new Thickness(0, 3);
            var cells = AddDetailRow(table, label, input);
            sections[^1].Fields.Add((label + "\n" + key, cells));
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
        ComboBox Choice(string key, string label, string value, IEnumerable<ConfigChoice> choices, Action<string> assign, bool creationOnly = false)
        {
            var items = choices.ToList();
            var current = items.Find(o => o.Value.Equals(value, StringComparison.OrdinalIgnoreCase));
            if (current == null) items.Add(current = new ConfigChoice(value, value));
            var input = new ComboBox { ItemsSource = items, SelectedItem = current, HorizontalAlignment = HorizontalAlignment.Stretch,
                Classes = { "instanceConfigDropdown" } };
            Field(key, label, input, () => assign(((ConfigChoice)input.SelectedItem!).Value), creationOnly);
            return input;
        }

        var s = data.Server;
        Section(L("基础信息", "Basic information"));
        Text(nameof(s.ServerName), L("服务器名称", "Server name"), s.ServerName, v => s.ServerName = v);
        var languages = "en ar be cs da de es-es fr hu is it ja ko nl no pl pt-br pt-pt ru sr zh-cn zh-tw".Split(' ');
        Choice(nameof(s.ServerLanguage), L("服务器语言", "Server language"), s.ServerLanguage, languages.Select(l => new ConfigChoice(l, l)), v => s.ServerLanguage = v);
        var role = new TextBox { Text = s.DefaultRoleCode };
        var roles = new ComboBox { ItemsSource = new[] { "suplayer", "sumod", "suadmin", "crplayer", "crmod", "cradmin" },
            PlaceholderText = L("预设角色", "Preset role"), Classes = { "instanceConfigDropdown" } };
        roles.SelectionChanged += (_, _) => { if (roles.SelectedItem is string code) role.Text = code; };
        var roleField = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 6 };
        Grid.SetColumn(role, 1);
        roleField.Children.Add(roles);
        roleField.Children.Add(role);
        Field(nameof(s.DefaultRoleCode), L("默认角色代码", "Default role code"), roleField, () => s.DefaultRoleCode = role.Text ?? "");
        Text(nameof(s.ServerDescription), L("服务器描述", "Server description"), s.ServerDescription, v => s.ServerDescription = v, multiline: true);
        Text(nameof(s.WelcomeMessage), L("进服提示", "Welcome message"), s.WelcomeMessage, v => s.WelcomeMessage = v, multiline: true);

        Section(L("网络与公开", "Network and visibility"));
        Text(nameof(s.Ip), "IP", s.Ip, v => s.Ip = v);
        Number(nameof(s.Port), L("端口", "Port"), s.Port, 1, 65535, v => s.Port = v);
        Number(nameof(s.MaxClients), L("最大玩家数", "Maximum players"), s.MaxClients, 1, 200, v => s.MaxClients = v);
        Number(nameof(s.MaxClientsInQueue), L("排队人数上限", "Maximum queued players"), s.MaxClientsInQueue, 0, 200, v => s.MaxClientsInQueue = v);
        Text(nameof(s.ServerUrl), L("服务器网址", "Server URL"), s.ServerUrl, v => s.ServerUrl = v);
        Toggle(nameof(s.AdvertiseServer), L("公开到服务器列表", "List server publicly"), s.AdvertiseServer, v => s.AdvertiseServer = v);
        Toggle(nameof(s.Upnp), L("启用 UPnP 自动端口映射", "UPnP port mapping"), s.Upnp, v => s.Upnp = v);

        Section(L("安全与维护", "Security and maintenance"));
        Text(nameof(s.Password), L("加入密码", "Join password"), s.Password, v => s.Password = v, secret: true);
        Choice(nameof(s.WhitelistMode), L("白名单模式", "Whitelist mode"), s.WhitelistMode.ToString(),
            [new("0", L("默认", "Default")), new("1", L("关闭", "Off")), new("2", L("开启", "On"))], v => s.WhitelistMode = int.Parse(v));
        Number(nameof(s.WarnClientsAfterAfkSeconds), L("挂机警告时间（秒）", "AFK warning (seconds)"), s.WarnClientsAfterAfkSeconds, 0, int.MaxValue, v => s.WarnClientsAfterAfkSeconds = v);
        Number(nameof(s.KickClientsAfterAfkSeconds), L("挂机踢出时间（秒）", "AFK kick (seconds)"), s.KickClientsAfterAfkSeconds, 0, int.MaxValue, v => s.KickClientsAfterAfkSeconds = v);
        Number(nameof(s.ClientConnectionTimeout), L("连接超时（秒）", "Connection timeout (seconds)"), s.ClientConnectionTimeout, 1, int.MaxValue, v => s.ClientConnectionTimeout = v);
        Number(nameof(s.MaxChunkRadius), L("最大区块半径", "Maximum chunk radius"), s.MaxChunkRadius, 1, int.MaxValue, v => s.MaxChunkRadius = v);
        Number(nameof(s.DieBelowDiskSpaceMb), L("最低剩余磁盘空间（MB）", "Minimum free disk space (MB)"), s.DieBelowDiskSpaceMb, -1, int.MaxValue, v => s.DieBelowDiskSpaceMb = v);
        Toggle(nameof(s.VerifyPlayerAuth), L("验证玩家身份", "Verify player authentication"), s.VerifyPlayerAuth, v => s.VerifyPlayerAuth = v);
        Toggle(nameof(s.AllowPvP), L("允许 PvP", "Allow PvP"), s.AllowPvP, v => s.AllowPvP = v);
        Toggle(nameof(s.AllowFireSpread), L("允许火焰蔓延", "Allow fire spread"), s.AllowFireSpread, v => s.AllowFireSpread = v);
        Toggle(nameof(s.AllowFallingBlocks), L("允许掉落方块", "Allow falling blocks"), s.AllowFallingBlocks, v => s.AllowFallingBlocks = v);
        Toggle(nameof(s.PassTimeWhenEmpty), L("无人在线时继续流逝时间", "Pass time when empty"), s.PassTimeWhenEmpty, v => s.PassTimeWhenEmpty = v);
        Toggle(nameof(s.CorruptionProtection), L("启用存档损坏保护", "Corruption protection"), s.CorruptionProtection, v => s.CorruptionProtection = v);
        Toggle(nameof(s.RegenerateCorruptChunks), L("重新生成损坏区块", "Regenerate corrupt chunks"), s.RegenerateCorruptChunks, v => s.RegenerateCorruptChunks = v);
        Text(nameof(s.StartupCommands), L("启动后执行命令", "Startup commands"), s.StartupCommands, v => s.StartupCommands = v, multiline: true);

        var w = data.World;
        Section(L("世界", "World"));
        var worldTable = table;
        var currentSave = string.IsNullOrWhiteSpace(w.SaveFileLocation) ? page.Profile.ActiveSaveFile : w.SaveFileLocation;
        var save = Choice(nameof(w.SaveFileLocation), L("存档文件", "Save file"), currentSave,
            data.Saves.Select(f => new ConfigChoice(f.FullPath, f.FileName)), v => w.SaveFileLocation = v);
        Text(nameof(w.WorldName), L("世界名称", "World name"), w.WorldName, v => w.WorldName = v);
        Text(nameof(w.Seed), L("种子", "Seed"), w.Seed, v => w.Seed = v, creationOnly: true);
        Choice(nameof(w.PlayStyle), L("游玩风格", "Play style"), w.PlayStyle, [new("surviveandbuild", L("标准", "Standard")),
            new("exploration", L("探索", "Exploration")), new("wildernesssurvival", L("荒野求生", "Wilderness survival")),
            new("homosapiens", L("智人", "Homo sapiens")), new("creativebuilding", L("超平坦创造模式", "Creative building"))],
            v => w.PlayStyle = v, true);
        Choice(nameof(w.WorldType), L("世界类型", "World type"), w.WorldType, [new("standard", L("标准地形", "Standard")),
            new("superflat", L("超平坦", "Superflat"))], v => w.WorldType = v, true);
        Number(nameof(w.WorldHeight), L("世界高度", "World height"), w.WorldHeight ?? 256, 64, 2048, v => w.WorldHeight = v, true);
        var notice = CreateProfileText(L("当前存档已生成世界，建档参数已锁定。", "World generation settings are locked for this existing save."), 0.72);
        groups.Children.Add(notice);

        Section(L("世界规则", "World rules"));
        foreach (var rule in data.Rules)
        {
            var d = rule.Definition;
            var value = rule.Value ?? d.DefaultValue ?? "";
            var label = L(d.LabelZh, d.LabelEn);
            bool creationOnly = CreationRuleKeys.Contains(d.Key);
            if (d.Type == WorldRuleType.Boolean)
                Toggle(d.Key, label, bool.TryParse(value, out var on) && on, v => rule.Value = v ? "true" : "false", creationOnly);
            else if (d.Type == WorldRuleType.Choice)
                Choice(d.Key, label, value, d.Choices.Select((v, i) => new ConfigChoice(v, d.ChoiceNames.ElementAtOrDefault(i) ?? v)),
                    v => rule.Value = v, creationOnly);
            else if (d.Type == WorldRuleType.Number && int.TryParse(value, out var integer))
                Number(d.Key, label, integer, int.MinValue, int.MaxValue, v => rule.Value = v.ToString(), creationOnly);
            else Text(d.Key, label, value, v => rule.Value = v, creationOnly: creationOnly);
        }
        form.UpdateWorldLock = () =>
        {
            var path = (save.SelectedItem as ConfigChoice)?.Value;
            bool generated = !string.IsNullOrEmpty(path) && new FileInfo(path) is { Exists: true, Length: > 0 };
            notice.IsVisible = generated && worldTable.IsVisible;
            foreach (var field in form.CreationFields) field.IsEnabled = !generated;
        };
        save.SelectionChanged += (_, _) => form.UpdateWorldLock();
        var noMatches = CreateProfileText(L("没有匹配的配置项", "No matching settings"), 0.72);
        groups.Children.Add(noMatches);
        form.Filter = query =>
        {
            foreach (var section in sections) section.Filter(query);
            noMatches.IsVisible = !groups.Children.OfType<Grid>().Any(g => g.IsVisible);
            form.UpdateWorldLock();
        };
        form.Filter(ConfigSearch.Text?.Trim() ?? "");
        _configForm = form;
        ConfigFormHost.Content = groups;
    }

    private void OnConfigSearch(object? sender, TextChangedEventArgs e) =>
        _configForm?.Filter(ConfigSearch.Text?.Trim() ?? "");

    private async void OnReloadConfig(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is { ShowsMods: false } page) await ReadInstancePage(page);
    }

    private async void OnImportConfigClick(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { ShowsMods: false } page) return;
        var label = L("导入 JSON", "Import JSON");
        await RunAction(label, async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title = label, FileTypeFilter = [new("JSON") { Patterns = ["*.json"] }] });
            if (files.FirstOrDefault()?.TryGetLocalPath() is { } path)
                await ChangeInstancePage(page, () => _configService.ImportRawJsonAsync(page.Profile, path), reloadOnFailure: false);
        });
    }

    private async void OnEditRawConfig(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { ShowsMods: false } page) return;
        await RunAction(L("编辑原始 JSON", "Edit raw JSON"), async () =>
        {
            var editor = new ModConfigEditorWindow(Path.Combine(page.Profile.DirectoryPath, "serverconfig.json"),
                _localization.CurrentCulture.TwoLetterISOLanguageName == "zh", json => _configService.SaveRawJsonAsync(page.Profile, json));
            await editor.ShowDialog(this);
            if (editor.WasSaved) await ReadInstancePage(page);
        });
    }

    private async void OnSaveConfigClick(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { ShowsMods: false } page || _configForm is not { } form) return;
        await RunAction(L("保存配置", "Save configuration") + " · " + page.Profile.Name, () => ChangeInstancePage(page, async () =>
        {
            form.UpdateWorldLock();
            foreach (var collect in form.Collect) collect();
            var data = form.Data;
            await _configService.SaveSettingsAsync(page.Profile, data.Server, data.World, data.Rules);
            if (!string.IsNullOrWhiteSpace(data.World.SaveFileLocation) &&
                !string.Equals(page.Profile.ActiveSaveFile, data.World.SaveFileLocation, StringComparison.OrdinalIgnoreCase))
            {
                page.Profile.ActiveSaveFile = data.World.SaveFileLocation;
                page.Profile.SaveDirectory = Path.GetDirectoryName(data.World.SaveFileLocation) ?? page.Profile.SaveDirectory;
                page.Profile.LastUpdatedUtc = DateTimeOffset.UtcNow;
                _profileService.UpdateProfile(page.Profile);
                if (_expandedSaves.TryGetValue(page.Profile.Id, out var expansion))
                    await RefreshSaveExpansion(page.Profile, expansion);
            }
        }, reloadOnFailure: false));
    }
}
