using Avalonia.Controls;
using LauncherGo.Abstractions.Services.I18n;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly ILocalizationService _localization = ServiceLocator.GetRequiredService<ILocalizationService>();

    private void ApplyLanguage()
    {
        Resources["ShellTerminal"] = _localization.Resolve("终端", "Terminal");
        Resources["ShellResizeDrawer"] = L("调整面板宽度", "Resize panel");
        Resources["ShellMoveLogSearch"] = L("移动搜索栏", "Move search bar");
        Resources["ShellSearchMods"] = _localization.Resolve("搜索模组名称或 ID", "Search by mod name or ID");
        Resources["ShellSearchInstances"] = L("搜索实例", "Search instances");
        Resources["ShellSearchVersions"] = L("搜索服务端版本", "Search server packages");
        Resources["ShellSearchConfig"] = L("搜索配置项", "Search settings");
        Resources["ShellConfigCategory"] = L("配置分类", "Configuration category");
        Resources["ShellSearchSaves"] = L("搜索存档", "Search saves");
        Resources["ShellImportSave"] = L("导入存档", "Import save");
        Resources["ShellColumns"] = L("列", "Columns");
        Resources["ShellMultiSelect"] = L("多选", "Selection");
        Resources["ShellImportMods"] = _localization.Resolve("导入模组", "Import mods");
        Resources["ShellImportModZip"] = _localization.Resolve("ZIP 文件", "ZIP files");
        Resources["ShellImportModFolder"] = _localization.Resolve("模组文件夹", "Mod folders");
        Resources["ShellCheckVersions"] = _localization.Resolve("检查版本", "Check versions");
        Resources["ShellModReleases"] = _localization.Resolve("版本列表", "Releases");
        Resources["ShellModConfigs"] = _localization.Resolve("配置文件", "Configuration files");
        Resources["ShellTroubleshooting"] = _localization.Resolve("故障排查", "Troubleshooting");
        Resources["ShellNotifications"] = _localization.Resolve("通知", "Notifications");
        Resources["ShellNotificationTimeline"] = _localization.Resolve("时间线", "Timeline");
        Resources["ShellClearNotifications"] = _localization.Resolve("清空全部", "Clear all");
        Resources["ShellDismissNotification"] = _localization.Resolve("关闭通知", "Dismiss notification");
        Resources["ShellSettings"] = _localization.Resolve("设置", "Settings");
        Resources["ShellCancel"] = _localization.Resolve("取消", "Cancel");
        Resources["ShellApply"] = _localization.Resolve("应用", "Apply");
        Resources["ShellMinimize"] = _localization.Resolve("最小化", "Minimize");
        Resources["ShellMaximizeOrRestore"] = _localization.Resolve("最大化或还原", "Maximize or restore");
        Resources["ShellClose"] = _localization.Resolve("关闭", "Close");
        Resources["ShellInstances"] = _localization.Resolve("实例", "Instances");
        Resources["ShellVersions"] = _localization.Resolve("版本", "Versions");
        Resources["ShellLogs"] = _localization.Resolve("日志", "Logs");
        Resources["ShellSchedules"] = L("计划任务", "Scheduled tasks");
        Resources["ShellPlayers"] = L("玩家", "Players");
        Resources["ShellManageInstances"] = _localization.Resolve("管理实例", "Manage instances");
        Resources["ShellInstanceName"] = _localization.Resolve("名称", "Name");
        Resources["ShellInstanceId"] = _localization.Resolve("实例 ID", "Instance ID");
        Resources["ShellPort"] = L("端口", "Port");
        Resources["ShellCreatedAt"] = _localization.Resolve("创建于", "Created");
        Resources["ShellCopyInstanceName"] = _localization.Resolve("复制实例名称", "Copy instance name");
        Resources["ShellCopyInstanceId"] = _localization.Resolve("复制实例 ID", "Copy instance ID");
        Resources["ShellSize"] = _localization.Resolve("大小", "Size");
        Resources["ShellVersion"] = _localization.Resolve("版本", "Version");
        Resources["ShellDirectory"] = _localization.Resolve("目录", "Directory");
        Resources["ShellActions"] = _localization.Resolve("操作", "Actions");
        Resources["ShellToggleServer"] = _localization.Resolve("启动或停止服务器", "Start or stop server");
        Resources["ShellInstanceDirectory"] = _localization.Resolve("实例目录", "Instance directory");
        Resources["ShellAutomaticPath"] = _localization.Resolve("自动生成", "Automatic");
        Resources["ShellBrowse"] = _localization.Resolve("浏览", "Browse");
        Resources["ShellInstanceDataPaths"] = _localization.Resolve("实例数据路径", "Instance data paths");
        Resources["ShellNewInstanceName"] = _localization.Resolve("新实例名称", "New instance name");
        Resources["ShellInstalledServerVersion"] = _localization.Resolve("已安装的服务端版本", "Installed server version");
        Resources["ShellCreateInstance"] = _localization.Resolve("创建实例", "Create instance");
        Resources["ShellImportServerDirectory"] = _localization.Resolve("导入服务端目录", "Import server directory");
        Resources["ShellRemoveInstance"] = _localization.Resolve("移除实例", "Remove instance");
        Resources["ShellSelectInstance"] = _localization.Resolve("选择实例", "Select instance");
        Resources["ShellStopped"] = _localization.Resolve("未启动", "Stopped");
        Resources["ShellStartServer"] = _localization.Resolve("启动服务器", "Start server");
        Resources["ShellConsole"] = _localization.Resolve("控制台", "Console");
        Resources["ShellOpenFolder"] = _localization.Resolve("打开目录", "Open folder");
        Resources["ShellClearView"] = _localization.Resolve("清空视图", "Clear view");
        Resources["ShellQuickCommands"] = _localization.Resolve("快捷命令", "Quick commands");
        Resources["ShellServerCommand"] = _localization.Resolve("服务器命令", "Server command");
        Resources["ShellSend"] = _localization.Resolve("发送", "Send");
        Resources["ShellSaves"] = _localization.Resolve("存档", "Saves");
        Resources["ShellOpenSavesFolder"] = _localization.Resolve("打开存档目录", "Open saves folder");
        Resources["ShellRefresh"] = _localization.Resolve("刷新", "Refresh");
        Resources["ShellBackUpActiveSave"] = _localization.Resolve("备份当前存档", "Back up active save");
        Resources["ShellMods"] = _localization.Resolve("模组", "Mods");
        Resources["ShellOpenModsFolder"] = _localization.Resolve("打开模组目录", "Open mods folder");
        Resources["ShellConfiguration"] = _localization.Resolve("配置", "Configuration");
        Resources["ShellImportJSON"] = _localization.Resolve("导入 JSON", "Import JSON");
        Resources["ShellEditJSON"] = _localization.Resolve("编辑原始 JSON", "Edit raw JSON");
        Resources["ShellSaveConfiguration"] = _localization.Resolve("保存配置", "Save configuration");
        Resources["ShellImportServerPackage"] = _localization.Resolve("导入服务端", "Import server package");
        Resources["ShellCollapseSidebar"] = _localization.Resolve("收起侧栏", "Collapse sidebar");
        Resources["ShellUpdateVersion"] = _localization.Resolve("更新版本", "Update version");
        Resources["ShellClosePage"] = _localization.Resolve("关闭页面", "Close page");
        Resources["ShellServer"] = _localization.Resolve("服务器", "Server");
        Resources["ShellChangeWorkspace"] = _localization.Resolve("更改工作区目录", "Change workspace");
        Resources["ShellMinimizeToTrayOnClose"] = _localization.Resolve("关闭窗口时最小化到托盘", "Minimize to tray on close");
        Resources["ShellStartWithWindows"] = _localization.Resolve("随 Windows 启动", "Start with Windows");
        Resources["ShellStartInTray"] = _localization.Resolve("启动时隐藏到托盘", "Start in tray");
        Resources["ShellRestartServerAfterACrash"] = _localization.Resolve("服务器异常退出后自动重启", "Restart server after a crash");
        Resources["ShellStartSelectedServersAtLaunch"] = _localization.Resolve("启动时自动启动所选服务器", "Start selected servers at launch");
        Resources["ShellQuickCommandsOnePerLine"] = _localization.Resolve("控制台快捷命令（每行一条）", "Quick commands (one per line)");
        Resources["ShellCompressBackups"] = _localization.Resolve("启用备份压缩", "Compress backups");
        Resources["ShellCompressionLevel"] = _localization.Resolve("压缩等级", "Compression level");
        Resources["ShellCompressionDirectory"] = _localization.Resolve("压缩目录", "Compression directory");
        Resources["ShellUpdateAndAdd"] = _localization.Resolve("更新并添加", "Update and add");
        Resources["ShellAddAndReplace"] = _localization.Resolve("添加并替换", "Add and replace");
        Resources["ShellDeleteOriginalBackupAfterCompression"] = _localization.Resolve("压缩成功后删除原始备份", "Delete original backup after compression");
        Resources["ShellConsoleLogFilters"] = _localization.Resolve("控制台日志过滤", "Console log filters");
        Resources["ShellEnableRule"] = _localization.Resolve("启用规则", "Enable rule");
        Resources["ShellContains"] = _localization.Resolve("包含", "Contains");
        Resources["ShellExactMatch"] = _localization.Resolve("完全匹配", "Exact match");
        Resources["ShellRegularExpression"] = _localization.Resolve("正则", "Regular expression");
        Resources["ShellPattern"] = _localization.Resolve("匹配内容", "Pattern");
        Resources["ShellAddRule"] = _localization.Resolve("添加规则", "Add rule");
        Resources["ShellRemoveRule"] = _localization.Resolve("移除规则", "Remove rule");
        Resources["ShellSaveServerSettings"] = _localization.Resolve("保存服务器设置", "Save server settings");
        Resources["ShellCompressExistingBackups"] = _localization.Resolve("压缩已有备份", "Compress existing backups");
        Resources["ShellAppearance"] = _localization.Resolve("外观", "Appearance");
        Resources["ShellLanguage"] = _localization.Resolve("语言", "Language");
        Resources["ShellTheme"] = _localization.Resolve("主题", "Theme");
        Resources["ShellFollowSystem"] = _localization.Resolve("跟随系统", "Follow system");
        Resources["ShellLight"] = _localization.Resolve("浅色", "Light");
        Resources["ShellDark"] = _localization.Resolve("深色", "Dark");
        Resources["ShellNetwork"] = _localization.Resolve("网络", "Network");
        Resources["ShellServerCatalogURL"] = _localization.Resolve("服务端版本目录 URL", "Server catalog URL");
        Resources["ShellGitHubProxy"] = _localization.Resolve("GitHub 代理", "GitHub proxy");
        Resources["ShellCheckForUpdatesAtStartup"] = _localization.Resolve("启动时检查软件更新", "Check for updates at startup");
        Resources["ShellUseSegmentedDownloads"] = _localization.Resolve("启用分片下载", "Use segmented downloads");
        Resources["ShellSegmentCount"] = _localization.Resolve("分片数量", "Segment count");
        Resources["ShellDownloadThreads"] = _localization.Resolve("下载线程数", "Download threads");
        Resources["ShellSaveNetworkSettings"] = _localization.Resolve("保存网络设置", "Save network settings");
        Resources["ShellCheckForUpdatesIncludingPrereleases"] = _localization.Resolve("检查更新（含预发布）", "Check for updates (including prereleases)");
        Resources["ShellAbout"] = _localization.Resolve("关于", "About");
        Resources["ShellVintageStoryServerLauncher"] = _localization.Resolve("Vintage Story 服务端启动器", "Vintage Story server launcher");
        Resources["ShellProjectHomepage"] = _localization.Resolve("项目主页", "Project homepage");
        Resources["ShellRestartServer"] = _localization.Resolve("重启服务器", "Restart server");
        Resources["ShellRestartLauncher"] = _localization.Resolve("重启启动器", "Restart launcher");
        Resources["ShellClearServerDownloadCache"] = _localization.Resolve("清理服务端下载缓存", "Clear server download cache");
        Resources["ShellCloseNotifications"] = _localization.Resolve("关闭通知", "Close notifications");
        Resources["ShellExpandSidebar"] = _localization.Resolve("展开侧栏", "Expand sidebar");
        Resources["ShellStopServer"] = _localization.Resolve("停止服务器", "Stop server");
        Resources["ShellNoInstanceSelected"] = _localization.Resolve("尚未选择实例", "No instance selected");
    }

    private void OnLanguageChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_savingPreferences || LanguageChoice.SelectedItem is not ComboBoxItem { Tag: string code }) return;
        if (!_localization.SetLanguage(code)) return;
        var preferences = _preferencesService.Load();
        preferences.Language = code;
        _preferencesService.Save(preferences);
        ApplyLanguage();
        LogsPage.ApplyLanguage();
        UpdateAdministrationLanguage();
        RenderProfileRows();
        if (_instancePage is { } page)
        {
            UpdateInstancePageLabels(page);
            if (page.Section != InstanceSection.Configuration)
            {
                if (InstanceFilesTableHost.Content is Grid) RenderInstanceFiles(page);
            }
            else if (_configForm is { } form)
            {
                form.CollectValues();
                BuildConfigForm(page, form.Data, form.ChangedRules.ToDictionary(r => r.Definition.Key, r => r.Value));
            }
        }
        RefreshSettingsSearchText();
        UtilityTitle.Text = SettingsLayout.IsVisible ? (string?)Resources["ShellSettings"] : (string?)Resources["ShellTroubleshooting"];
        UpdateStatus();
    }
}
