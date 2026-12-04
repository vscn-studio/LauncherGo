using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private static readonly string[] StratumFileNames = ["stratum.json", "stratum-performance.json", "stratum-commands.json", "serverroles.json"];
    private static readonly JsonSerializerOptions StratumIndented = new() { WriteIndented = true };

    private sealed class StratumFileDraft(StratumConfigFile source)
    {
        public StratumConfigFile Source { get; private set; } = source;
        private JsonObject? replacement;
        public JsonObject Settings => replacement ?? Source.Settings;
        // Paths are JSON-encoded so periods, slashes and other characters in user-defined keys remain literal.
        private readonly Dictionary<string, string> edits = [];
        public bool HasChanges => edits.Count != 0 || replacement != null;
        public string? ReadError => replacement == null ? Source.Error : null;
        public string EditorJson => ReadError == null ? Materialize().Settings.ToJsonString(StratumIndented) : Source.Original!;
        public string Value(string[] path, string original) => edits.GetValueOrDefault(JsonSerializer.Serialize(path), original);

        public void Edit(string[] path, string original, string value)
        {
            var key = JsonSerializer.Serialize(path);
            if (original == value) edits.Remove(key);
            else edits[key] = value;
        }

        public StratumConfigFile Materialize()
        {
            if (ReadError != null) throw new InvalidDataException(ReadError);
            var root = (JsonObject)Settings.DeepClone();
            foreach (var (key, text) in edits)
            {
                var path = JsonSerializer.Deserialize<string[]>(key)!;
                var parent = root;
                foreach (var part in path[..^1]) parent = parent[part]!.AsObject();
                var kind = parent[path[^1]]?.GetValueKind() ?? JsonValueKind.Null;
                if (kind == JsonValueKind.String) parent[path[^1]] = text;
                else
                {
                    try
                    {
                        var node = JsonNode.Parse(text, parent.Options);
                        var nextKind = node?.GetValueKind() ?? JsonValueKind.Null;
                        if (kind != JsonValueKind.Null && (kind is JsonValueKind.True or JsonValueKind.False
                            ? nextKind is not (JsonValueKind.True or JsonValueKind.False) : nextKind != kind))
                            throw new JsonException();
                        parent[path[^1]] = node;
                    }
                    catch (JsonException ex) { throw new InvalidDataException($"{Source.FileName} · {string.Join(".", path)} · Invalid {kind}", ex); }
                }
            }
            return Source with { Settings = root };
        }

        public void Accept(StratumConfigFile result)
        {
            Source = result;
            replacement = null;
            edits.Clear();
        }

        public void ReplaceJson(string json)
        {
            var root = JsonNode.Parse(json, Source.Settings.Options) as JsonObject
                ?? throw new InvalidDataException("配置根节点必须是对象。 / Expected a JSON object.");
            replacement = Source.Error == null && JsonNode.DeepEquals(root, Source.Settings) ? null : root;
            edits.Clear();
        }
    }

    private sealed class StratumSettingsDraft
    {
        public Dictionary<string, StratumFileDraft> Files { get; } = [];
        public string SelectedFile { get; set; } = StratumFileNames[0];
        public Action? RefreshEditor { get; set; }
        public bool HasChanges => Files.Values.Any(f => f.HasChanges);
        public void Save(IStratumService service, InstanceProfile profile)
        {
            var changes = Files.Values.Where(f => f.HasChanges).Select(f => (Draft: f, File: f.Materialize())).ToArray();
            foreach (var (draft, file) in changes) draft.Accept(service.SaveConfig(profile, file));
        }
    }

    private Grid StratumSettingTable()
    {
        var table = SettingTable();
        table.ColumnDefinitions[0].Width = new GridLength(2, GridUnitType.Star);
        table.ColumnDefinitions[0].MaxWidth = 245;
        table.ColumnDefinitions[1].Width = new GridLength(3, GridUnitType.Star);
        table.ColumnDefinitions[1].MinWidth = 0;
        return table;
    }

    private Control BuildStratumSettings(InstancePage page, ConfigForm form)
    {
        var draft = form.Stratum ??= new();
        var fileChoices = new[] { L("玩法与防护", "Gameplay and protection"), L("性能与预生成", "Performance and pregen"),
            L("命令与权限", "Command access"), L("角色", "Roles") };
        var file = new ComboBox { ItemsSource = fileChoices, SelectedIndex = Array.IndexOf(StratumFileNames, draft.SelectedFile), HorizontalAlignment = HorizontalAlignment.Stretch };
        var group = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        var body = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var location = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .76 };
        var controls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
        controls.Children.Add(file);
        Grid.SetColumn(group, 1);
        controls.Children.Add(group);
        AutomationProperties.SetName(file, L("配置文件", "Configuration file"));
        AutomationProperties.SetName(group, L("功能组", "Feature group"));
        StratumFileDraft? active = null;
        string fileName = "";
        bool changing = false;

        void ShowGroup()
        {
            if (changing || active == null || group.SelectedItem is not ConfigChoice selected) return;
            var current = active;
            var settings = current.Settings;
            var table = StratumSettingTable();
            void Add(string[] path, JsonNode? node)
            {
                var kind = node?.GetValueKind() ?? JsonValueKind.Null;
                if (kind == JsonValueKind.Object && node is JsonObject { Count: > 0 } nested && path.Length < 3)
                {
                    foreach (var (key, child) in nested) Add([..path, key], child);
                    return;
                }
                var original = kind == JsonValueKind.String ? node!.GetValue<string>() : node?.ToJsonString(StratumIndented) ?? "null";
                var value = current.Value(path, original);
                void Changed(string next) { current.Edit(path, original, next); UpdateConfigActions(); }
                var keyName = path[^1];
                var label = string.Join(" · ", path.Skip(selected.Value == "" ? 0 : 1).Select(StratumSettingLabel));
                if (label.Length == 0) label = StratumSettingLabel(keyName);
                Control editor;
                if (keyName.Equals("ConfigVersion", StringComparison.OrdinalIgnoreCase) || keyName.Equals("FileEditWarning", StringComparison.OrdinalIgnoreCase))
                    editor = new SelectableTextBlock { Text = original, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
                else if (kind is JsonValueKind.True or JsonValueKind.False)
                {
                    var toggle = DetailSwitch(value == "true", label);
                    toggle.IsCheckedChanged += (_, _) => Changed(toggle.IsChecked == true ? "true" : "false");
                    editor = toggle;
                }
                else if (kind == JsonValueKind.Number && decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n))
                {
                    bool integral = !original.Contains('.') && !original.Contains('e', StringComparison.OrdinalIgnoreCase);
                    var number = new NumericUpDown { Minimum = decimal.MinValue, Maximum = decimal.MaxValue, Value = n,
                        Width = 172, MaxWidth = 212, HorizontalAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center,
                        Increment = integral ? 1 : 0.1m, FormatString = integral ? "0" : "0.############################" };
                    number.ValueChanged += (_, _) => Changed(number.Value == decimal.Parse(original, NumberStyles.Float, CultureInfo.InvariantCulture)
                        ? original : number.Value?.ToString(CultureInfo.InvariantCulture) ?? "");
                    editor = number;
                }
                else
                {
                    bool multiline = kind is JsonValueKind.Array or JsonValueKind.Object || value.Contains('\n');
                    var input = new TextBox { Text = value, AcceptsReturn = multiline, MaxHeight = multiline ? 220 : double.PositiveInfinity,
                        TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap };
                    input.TextChanged += (_, _) => Changed(input.Text ?? "");
                    editor = input;
                }
                AutomationProperties.SetName(editor, label);
                var caption = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
                AddDetailRow(table, caption, editor);
            }

            if (selected.Value.Length == 0)
            {
                foreach (var (key, node) in settings.Where(p => p.Value is not JsonObject)) Add([key], node);
            }
            else foreach (var (key, node) in settings[selected.Value]!.AsObject()) Add([selected.Value, key], node);
            body.Content = table;
        }

        void LoadFile()
        {
            if (file.SelectedIndex < 0) return;
            fileName = draft.SelectedFile = StratumFileNames[file.SelectedIndex];
            ConfigPathText.Text = Path.Combine(page.Profile.DirectoryPath, fileName);
            changing = true;
            try
            {
                if (!draft.Files.TryGetValue(fileName, out active))
                    draft.Files[fileName] = active = new(Stratum.ReadConfig(page.Profile, fileName));
                var groups = active.Settings.Where(p => p.Value is JsonObject).Select(p => new ConfigChoice(p.Key, StratumSettingLabel(p.Key))).ToList();
                if (active.Settings.Any(p => p.Value is not JsonObject)) groups.Insert(0, new("", L("通用", "General")));
                group.ItemsSource = groups;
                group.SelectedIndex = groups.Count == 0 ? -1 : 0;
                location.Text = fileName + " · " + (active.Source.Original == null
                    ? L("首次启动后会生成完整配置。", "The first game start generates the complete settings.")
                    : fileName == "serverroles.json" ? L("请停服后编辑角色，运行中的服务器会保存自己的角色定义。", "Edit roles while stopped. The running server saves its own role definitions.")
                    : L("应用后可从运行管理重新加载，启动时设置需重启。", "Apply, then reload in Operations. Startup-only settings require a restart."));
                body.Content = active.ReadError == null ? null : new TextBlock { Text = active.ReadError, TextWrapping = TextWrapping.Wrap };
            }
            catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or UnauthorizedAccessException)
            {
                active = null;
                group.ItemsSource = null;
                location.Text = fileName;
                body.Content = new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap };
            }
            finally { changing = false; }
            ShowGroup();
        }
        group.SelectionChanged += (_, _) => ShowGroup();
        file.SelectionChanged += (_, _) => LoadFile();
        draft.RefreshEditor = LoadFile;
        LoadFile();
        return new StackPanel { Spacing = 10, Children = { controls, location, body } };
    }

    private string StratumSettingLabel(string key)
    {
        string? zh = key.ToLowerInvariant() switch
        {
            "enabled" => "启用", "backup" => "自动备份", "announcements" => "公告", "mobspawning" => "生物生成",
            "updatechecker" => "更新检查", "serverstats" => "匿名运行统计", "pregen" => "区块预生成",
            "chunksending" => "区块发送", "chunkgeneration" => "区块生成", "entityticking" => "实体更新",
            "homes" => "家", "teleportrequests" => "传送申请", "roles" => "角色定义", "defaultrolecode" => "默认角色",
            "hardening" => "防护", "packetlimits" => "数据包限制", "anticheat" => "反作弊", "pathfinding" => "寻路",
            "loginprotection" => "登录保护", "playerprivacy" => "玩家隐私", "friendlyfire" => "友军伤害", "groups" => "群组",
            "maxradiuschunks" => "最大半径（区块）", "maxcolumnspersecond" => "每秒最大区块列数", "intervalminutes" => "间隔（分钟）",
            "intervalseconds" => "间隔（秒）", "retaincount" => "保留数量", "defaultmaxhomes" => "默认家的数量上限",
            _ => null
        };
        return zh == null ? key : L(zh, key);
    }
}
