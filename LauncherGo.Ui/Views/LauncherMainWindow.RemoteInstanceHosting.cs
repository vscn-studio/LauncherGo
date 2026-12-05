using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private Task OpenRemotePackages(RemoteConnection c) => OpenHosting(c, L("服务端安装包", "Server packages"), d =>
    {
        var versions = _remoteInfo?.Versions ?? [];
        d.Body.Children.Add(RemoteText(L("主机可用版本", "Versions available on host") + " · " +
            (versions.Length == 0 ? L("暂无", "None") : string.Join(", ", versions))));
        var catalog = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        var download = d.Button(L("下载到主机", "Download to host"), async () =>
        {
            if (catalog.SelectedItem is not ComboBoxItem { Tag: RemotePackage package }) return;
            await d.Api.DownloadPackageAsync(package.FileName, d.Token);
            await RefreshRemoteAsync(c);
        });
        download.IsEnabled = false;
        catalog.SelectionChanged += (_, _) => download.IsEnabled = catalog.SelectedItem != null;
        var query = d.Button(L("查询可下载版本", "Find downloadable versions"), async () =>
        {
            var entries = await d.Api.PackagesAsync(d.Token);
            catalog.ItemsSource = entries.Select(p => new ComboBoxItem { Content = $"{p.Version} · {p.Size} · {p.FileName}", Tag = p }).ToArray();
            catalog.SelectedIndex = entries.Length > 0 ? 0 : -1;
            if (entries.Length == 0) catalog.PlaceholderText = L("暂无适用于此主机的安装包", "No packages for this host");
        }, false);
        var upload = d.Button(L("上传服务端安装包", "Upload server package"), async () =>
        {
            await PickRemoteUpload(d, L("选择服务端安装包", "Select server package"), ["*.zip", "*.tar.gz"], d.Api.ImportPackageAsync);
            await RefreshRemoteAsync(c);
        });
        d.Body.Children.Add(RemoteActions(query, upload));
        d.Body.Children.Add(catalog);
        d.Body.Children.Add(download);
        return Task.CompletedTask;
    });

    private Task OpenRemoteSettings(RemoteConnection c, RemoteInstance row) => OpenHosting(c, row.Name, async d =>
    {
        var auto = await d.Api.AutoStartAsync(row.Id, d.Token);
        d.Body.Children.Add(ListHeading(L("无人值守开服", "Unattended startup")));
        var start = new CheckBox { Content = L("随主机启动器或 CLI 服务启动", "Start with the host launcher or CLI service"), IsChecked = auto };
        d.Body.Children.Add(start);
        d.Body.Children.Add(RemoteActions(d.Button(L("保存启动设置", "Save startup settings"),
                () => d.Api.SetAutoStartAsync(row.Id, start.IsChecked == true, d.Token)),
            d.Button(L("配置计划任务", "Edit scheduled tasks"), () => OpenScheduleEditorAsync(new InstanceProfile { Id = row.Id, Name = row.Name }, c), false)));
        d.Body.Children.Add(d.Button(L("服务器与世界设置", "Server and world settings"), () => OpenRemoteGameSettings(c, row), false));
        d.Body.Children.Add(d.Button(L("实例名称与服务端版本", "Instance name and server build"), async () =>
        {
            var model = await d.Api.EngineOptionsAsync(row.Id, d.Token);
            if (!d.Current) return;
            ShowEngineEditor(c.Name + " / " + model.Settings.Value.Name, model.Settings.Value, model.Builds, model.Running, async next =>
            {
                await d.Api.SaveEngineAsync(row.Id, model.Settings with { Value = next }, d.Token);
                await RefreshRemoteAsync(c);
            });
        }, false));
        var remove = d.Button(L("移除实例登记", "Unregister instance"), async () =>
        {
            if (!await ConfirmationWindow.Ask(this, c.Name, string.Format(L("从主机的实例列表中移除「{0}」？主机上的文件和存档会保留。",
                "Remove {0} from this host’s instance list? Its files and saves will be kept."), row.Name), L("移除", "Remove"), true) || !d.Current) return;
            await d.Api.UnregisterAsync(row.Id, d.Token);
            if (d.Current) CloseAdministrationDrawer();
            await RefreshRemoteAsync(c);
        }, false);
        remove.IsEnabled = _remoteInfo?.Instances.FirstOrDefault(i => i.Id == row.Id)?.Running == false;
        d.Body.Children.Add(remove);
    });

    private Task OpenRemoteGameSettings(RemoteConnection c, RemoteInstance row) => OpenHosting(c, row.Name + " / " + L("服务器与世界设置", "Server and world settings"), async d =>
    {
        var version = await d.Api.GameSettingsAsync(row.Id, d.Token);
        var config = version.Value;
        var server = new JsonObject();
        var world = new JsonObject();
        var rules = new Dictionary<string, string>();
        var collect = new List<Action>();
        var save = d.Button(L("保存设置", "Save settings"), async () =>
        {
            server.Clear(); world.Clear(); rules.Clear();
            foreach (var read in collect) read();
            if (server.Count + world.Count + rules.Count > 0)
                await d.Api.SaveGameSettingsAsync(row.Id, new(version.Revision, server, world, rules), d.Token);
        });
        d.Body.Children.Add(save);
        void Fields(string title, JsonObject fields, JsonObject changes, bool worldFields)
        {
            var editors = new List<Control>();
            foreach (var (key, original) in fields)
            {
                string value = original?.ToString() ?? "";
                var label = RemoteSettingLabel(key);
                bool locked = worldFields && config.Generated && key is "playStyle" or "seed" or "worldType" or "worldHeight";
                Control input;
                Func<JsonNode?> read;
                if (original?.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
                {
                    var check = new CheckBox { IsChecked = original.GetValue<bool>(), Content = label };
                    read = () => JsonValue.Create(check.IsChecked == true);
                    input = check;
                }
                else if (key == "playStyle")
                {
                    var choice = new ComboBox { ItemsSource = config.PlayStyles.Append(value).Distinct().ToArray(), SelectedItem = value, HorizontalAlignment = HorizontalAlignment.Stretch };
                    input = Caption(label, choice);
                    read = () => JsonValue.Create(choice.SelectedItem as string);
                }
                else if (original?.GetValueKind() == JsonValueKind.Number || key == "worldHeight")
                {
                    var (min, max) = key switch { "port" => (1, 65535), "maxClients" => (1, 200), "maxClientsInQueue" => (0, 200),
                        "worldHeight" => (64, 2048), "whitelistMode" => (0, 2), "dieBelowDiskSpaceMb" => (-1, int.MaxValue), _ => (0, int.MaxValue) };
                    var number = new NumericUpDown { Minimum = Math.Min(min, original?.GetValue<int>() ?? min), Maximum = Math.Max(max, original?.GetValue<int>() ?? max),
                        Value = original?.GetValue<int>(), FormatString = "0" };
                    input = Caption(label, number);
                    read = () => number.Value is decimal n ? JsonValue.Create((int)n) : null;
                }
                else
                {
                    var text = key is "serverDescription" or "welcomeMessage" or "startupCommands" ? RemoteTextEditor(value) : new TextBox { Text = value };
                    if (key == "password") text.PasswordChar = '●';
                    input = Caption(label, text);
                    read = () => string.IsNullOrEmpty(text.Text) && original == null ? null : JsonValue.Create(text.Text ?? "");
                }
                input.IsEnabled = !locked;
                editors.Add(input);
                collect.Add(() => { var next = read(); if (!locked && !JsonNode.DeepEquals(next, original)) changes[key] = next; });
            }
            d.Body.Children.Add(new Expander { Header = title, IsExpanded = !worldFields, Content = EasyFields(2, 190, editors.ToArray()) });
        }
        Fields(L("服务器设置", "Server settings"), config.Server, server, false);
        Fields(L("世界设置", "World settings"), config.World, world, true);
        foreach (var group in config.Rules.GroupBy(r => r.Category))
        {
            var editors = new List<Control>();
            foreach (var r in group)
            {
                var label = L(r.LabelZh, r.LabelEn);
                var choices = r.Type == "Boolean" ? new[] { "true", "false" } : r.Choices;
                Control input;
                Func<string> read;
                if (choices.Count != 0)
                {
                    var select = new ComboBox { ItemsSource = choices.Append(r.Value).Distinct().ToArray(), SelectedItem = r.Value, HorizontalAlignment = HorizontalAlignment.Stretch };
                    input = select;
                    read = () => select.SelectedItem as string ?? r.Value;
                }
                else { var text = new TextBox { Text = r.Value }; input = text; read = () => text.Text ?? ""; }
                input.IsEnabled = !r.CreationOnly || !config.Generated;
                editors.Add(Caption(string.IsNullOrEmpty(label) ? r.Key : label, input));
                collect.Add(() => { var value = read(); if (input.IsEnabled && value != r.Value) rules[r.Key] = value; });
            }
            d.Body.Children.Add(new Expander { Header = L("世界规则", "World rules") + " · " + group.Key, Content = EasyFields(2, 190, editors.ToArray()) });
        }
    }, () => OpenRemoteSettings(c, row));

    private string RemoteSettingLabel(string key) => key switch
    {
        "serverName" => L("服务器名称", "Server name"), "serverDescription" => L("服务器描述", "Description"),
        "serverUrl" => L("服务器网址", "Server URL"), "ip" => "IP", "port" => L("端口", "Port"),
        "maxClients" => L("最大玩家数", "Maximum players"), "maxClientsInQueue" => L("排队人数上限", "Maximum queued players"),
        "password" => L("加入密码", "Join password"), "advertiseServer" => L("公开到服务器列表", "List server publicly"),
        "whitelistMode" => L("白名单模式", "Whitelist mode"), "upnp" => "UPnP", "allowPvP" => L("允许 PvP", "Allow PvP"),
        "allowFireSpread" => L("允许火焰蔓延", "Allow fire spread"), "allowFallingBlocks" => L("允许掉落方块", "Allow falling blocks"),
        "passTimeWhenEmpty" => L("无人在线时继续流逝时间", "Pass time when empty"), "warnClientsAfterAfkSeconds" => L("挂机警告（秒）", "AFK warning (seconds)"),
        "kickClientsAfterAfkSeconds" => L("挂机踢出（秒）", "AFK kick (seconds)"), "clientConnectionTimeout" => L("连接超时（秒）", "Connection timeout (seconds)"),
        "maxChunkRadius" => L("最大区块半径", "Maximum chunk radius"), "dieBelowDiskSpaceMb" => L("最低剩余磁盘空间（MB）", "Minimum free disk space (MB)"),
        "corruptionProtection" => L("存档损坏保护", "Corruption protection"), "regenerateCorruptChunks" => L("重新生成损坏区块", "Regenerate corrupt chunks"),
        "startupCommands" => L("启动后执行命令", "Startup commands"), "verifyPlayerAuth" => L("验证玩家身份", "Verify player authentication"),
        "serverLanguage" => L("服务器语言", "Server language"), "defaultRoleCode" => L("默认角色代码", "Default role"),
        "welcomeMessage" => L("进服提示", "Welcome message"), "seed" => L("种子", "Seed"), "worldName" => L("世界名称", "World name"),
        "playStyle" => L("游戏风格", "Play style"), "worldType" => L("世界类型", "World type"), "worldHeight" => L("世界高度", "World height"), _ => key
    };

    private Task OpenRemoteMods(RemoteConnection c, RemoteInstance row) => OpenHosting(c, row.Name + " / " + L("模组", "Mods"), async d =>
    {
        var mods = await _remote.ModsAsync(c, row.Id, d.Token);
        d.Body.Children.Add(d.Button(L("上传模组 ZIP", "Upload mod ZIP"), () => PickRemoteUpload(d, L("选择模组 ZIP", "Select mod ZIP"), ["*.zip"],
            (name, stream, ct) => d.Api.ImportModAsync(row.Id, name, stream, ct))));
        var table = CreateDetailTable((L("模组", "Mod"), 155), (L("版本", "Version"), 76), (L("状态", "Status"), 70), (L("操作", "Actions"), 125));
        foreach (var m in mods)
        {
            var toggle = d.Icon(m.Enabled ? LucideIconKind.Square : LucideIconKind.Play, m.Enabled ? L("停用", "Disable") : L("启用", "Enable"),
                () => d.Api.ModActionAsync(row.Id, new(m.Enabled ? "disable" : "enable", m.ModId, m.Version), d.Token));
            var releases = d.Icon(LucideIconKind.Replace, L("选择发布版本", "Choose release"), () => OpenRemoteReleases(c, row, m), false);
            var remove = d.Remove(L("删除模组", "Delete mod"), m.Name, () => d.Api.ModActionAsync(row.Id, new("remove", m.ModId, m.Version), d.Token));
            AddDetailRow(table, m.Name + " · " + m.ModId, m.Version, m.Enabled ? L("已启用", "Enabled") : L("已停用", "Disabled"), Actions(toggle, releases, remove));
        }
        if (mods.Length == 0) AddTableMessage(table, L("暂无模组", "No mods"));
        d.Body.Children.Add(EditTable(table, 0));
    });

    private Task OpenRemoteReleases(RemoteConnection c, RemoteInstance row, InstalledModInfo mod) => OpenHosting(c, row.Name + " / " + mod.Name, async d =>
    {
        var releases = await d.Api.ModReleasesAsync(row.Id, mod.ModId, d.Token);
        var versions = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = releases.Select(r => new ComboBoxItem
            { Tag = r, Content = r.Version + " · " + r.FileName }).ToArray() };
        var notes = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        var apply = d.Button(L("安装此版本", "Install version"), async () =>
        {
            if (versions.SelectedItem is not ComboBoxItem { Tag: ModRelease r }) return;
            await d.Api.ModActionAsync(row.Id, new("update", mod.ModId, mod.Version, r.Version, r.FileName), d.Token);
            if (d.Current) await OpenRemoteMods(c, row);
        }, false);
        apply.IsEnabled = false;
        versions.SelectionChanged += (_, _) =>
        {
            if (versions.SelectedItem is not ComboBoxItem { Tag: ModRelease r }) return;
            apply.IsEnabled = !ModRelease.SameVersion(mod.Version, r.Version);
            notes.Text = L("兼容游戏版本", "Compatible game versions") + " · " +
                (r.GameVersions.Count > 0 ? string.Join(", ", r.GameVersions) : L("作者未标注", "Not specified by the author")) +
                Environment.NewLine + r.Created + Environment.NewLine + (r.Changelog.Length == 0 ? L("作者未提供更新日志。", "No changelog supplied.") : r.Changelog);
        };
        d.Body.Children.Add(Caption(mod.Version + " →", versions));
        d.Body.Children.Add(apply);
        d.Body.Children.Add(notes);
        if (releases.Length > 0) versions.SelectedIndex = 0;
        else notes.Text = L("暂无可用版本", "No releases available");
    }, () => OpenRemoteMods(c, row));

    private Task OpenRemoteSaves(RemoteConnection c, RemoteInstance row) => OpenHosting(c, row.Name + " / " + L("存档与备份", "Saves and backups"), async d =>
    {
        var list = await d.Api.SavesAsync(row.Id, d.Token);
        bool stopped = _remoteInfo?.Instances.FirstOrDefault(i => i.Id == row.Id)?.Running == false;
        var name = new TextBox { PlaceholderText = L("新存档名称", "New save name") };
        var create = d.Button(L("创建并启用存档", "Create and select save"), () => d.Api.SaveActionAsync(row.Id, "create", name.Text ?? "", d.Token));
        var upload = d.Button(L("上传存档", "Upload save"), () => PickRemoteUpload(d, L("选择存档", "Select save"), ["*.vcdbs", "*.vcdbs.zst"],
            (file, stream, ct) => d.Api.ImportSaveAsync(row.Id, file, stream, ct)));
        name.IsEnabled = create.IsEnabled = upload.IsEnabled = stopped;
        if (!stopped) d.Body.Children.Add(RemoteText(L("停服后可导入、切换或恢复存档。", "Stop the instance to import, switch or restore saves.")));
        d.Body.Children.Add(name);
        d.Body.Children.Add(RemoteActions(create, upload, d.Button(L("备份当前存档", "Back up active save"), async () =>
        {
            if (await d.Api.SaveActionAsync(row.Id, "backup", "", d.Token) == "queued")
                Report(row.Name, L("游戏已收到备份请求，完成后刷新即可查看。", "Backup requested. Refresh after the game finishes."));
        })));
        var saves = CreateDetailTable((L("存档", "Save"), 170), (L("大小", "Size"), 85), (L("操作", "Actions"), 88));
        foreach (var s in list.Saves)
        {
            var activate = d.Icon(LucideIconKind.Check, L("启用存档", "Select save"), () => d.Api.SaveActionAsync(row.Id, "activate", s.FileName, d.Token));
            var remove = d.Remove(L("删除存档", "Delete save"), s.FileName, () => d.Api.SaveActionAsync(row.Id, "remove", s.FileName, d.Token));
            activate.IsEnabled = remove.IsEnabled = stopped && !s.Active && s.Exists;
            AddDetailRow(saves, s.FileName + (s.Active ? " · " + L("当前", "Active") : ""), s.Exists ? FormatBytes(s.Size) : L("待生成", "Pending"), Actions(activate, remove));
        }
        if (list.Saves.Length == 0) AddTableMessage(saves, L("暂无存档", "No saves"));
        d.Body.Children.Add(EditTable(saves, 0));
        var backups = CreateDetailTable((L("备份", "Backup"), 170), (L("大小", "Size"), 85), (L("操作", "Actions"), 88));
        foreach (var b in list.Backups)
        {
            var restore = d.Icon(LucideIconKind.RotateCcw, L("恢复并启用", "Restore and select"), async () =>
            {
                if (await ConfirmationWindow.Ask(this, row.Name, L("将备份恢复为独立存档并选中它？", "Restore the backup as a separate save and select it?") + Environment.NewLine + b.FileName, L("恢复", "Restore"), true) && d.Current)
                    await d.Api.SaveActionAsync(row.Id, "restore", b.FileName, d.Token);
            });
            restore.IsEnabled = stopped;
            var download = d.Icon(LucideIconKind.Download, L("下载备份", "Download backup"), async () =>
            {
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = L("下载备份", "Download backup"), SuggestedFileName = b.FileName });
                if (file?.TryGetLocalPath() is not { } path || !d.Current) return;
                var temp = path + "." + Guid.NewGuid().ToString("N") + ".part";
                try
                {
                    await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        await d.Api.DownloadBackupAsync(row.Id, b.FileName, output, d.Token);
                    File.Move(temp, path, true);
                }
                finally { File.Delete(temp); }
            }, false);
            AddDetailRow(backups, b.FileName, FormatBytes(b.Size), Actions(restore, download));
        }
        if (list.Backups.Length == 0) AddTableMessage(backups, L("暂无备份", "No backups"));
        d.Body.Children.Add(EditTable(backups, 0));
    });
}
