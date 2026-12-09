using Avalonia.Controls;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services.I18n;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly ILocalizationService _localization = ServiceLocator.GetRequiredService<ILocalizationService>();

    private void ApplyLanguage()
    {
        Resources["ShellAppearance"] = L("外观", "Appearance");
        Resources["ShellSearchSettings"] = L("搜索设置", "Search settings");
        Resources["ShellInstance"] = L("实例", "Instance");
        Resources["ShellDiskPending"] = L("磁盘", "Disk") + " --";
        Resources["ShellAccessibility"] = L("无障碍", "Accessibility");
        Resources["ShellPalette"] = L("主题预设", "Theme preset");
        Resources["ShellDefaultPalette"] = L("默认", "Default");
        Resources["ShellForest"] = L("森林", "Forest");
        Resources["ShellOcean"] = L("海洋", "Ocean");
        Resources["ShellGraphite"] = L("石墨", "Graphite");
        Resources["ShellAccent"] = L("强调色", "Accent color");
        Resources["ShellCanvas"] = L("背景色", "Background color");
        Resources["ShellWallpaper"] = L("背景图片", "Background image");
        Resources["ShellChooseWallpaper"] = L("选择背景图片", "Choose background image");
        Resources["ShellRemoveWallpaper"] = L("移除背景图片", "Remove background image");
        Resources["ShellOpacity"] = L("背景不透明度", "Background opacity");
        Resources["ShellResetAppearance"] = L("恢复默认外观", "Restore default appearance");
        Resources["ShellResetLauncherSettings"] = _localization["ShellResetLauncherSettings"];
        Resources["ShellInterfaceScale"] = L("界面缩放", "Interface scale");
        Resources["ShellFontSize"] = L("正文字号", "Body text size");
        Resources["ShellHighContrast"] = L("高对比度", "High contrast");
        Resources["ShellReduceMotion"] = L("减少动态效果", "Reduce motion");
        Resources["ShellStrongFocus"] = L("增强键盘焦点提示", "Highlight keyboard focus");
        Resources["ShellReleasePage"] = L("打开发行页", "Open release page");
        Resources["ShellInstallRestart"] = L("安装并重启", "Install and restart");
        Resources["ShellStoppedStatus"] = L("服务器已停止", "Server stopped");
        Resources["ShellStartAll"] = L("启动所有服务器", "Start all servers");
        Resources["ShellServerEngine"] = L("服务端类型", "Server engine");
        Resources["ShellVanillaServer"] = L("Vintage Story 原版", "Vintage Story (vanilla)");
        Resources["ShellVanillaTab"] = L("原版", "Vanilla");
        Resources["ShellInstanceSettings"] = L("实例设置", "Instance settings");
        Resources["ShellStratumFolder"] = L("导入发行目录或源码目录", "Import release folder or checkout");
        Resources["ShellStratumZip"] = L("导入 Stratum ZIP", "Import Stratum ZIP");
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
        Resources["ShellCompareMods"] = L("对比开服模组版本", "Compare mod versions at startup");
        Resources["ShellModCompareFrom"] = L("起始开服时间", "Compare from startup");
        Resources["ShellModCompareTo"] = L("目标开服时间或当前清单", "Compare to startup or current mods");
        Resources["ShellModFromInventory"] = L("起始清单", "From inventory");
        Resources["ShellModToInventory"] = L("目标清单", "To inventory");
        Resources["ShellChooseModInventory"] = L("选择开服记录", "Choose a startup");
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
        Resources["ShellMcp"] = L("MCP 服务器", "MCP server");
        Resources["ShellHooks"] = L("网络钩子", "Webhooks");
        Resources["ShellExtensions"] = L("扩展", "Extensions");
        Resources["InstanceOverviewCount"] = L("运行实例", "Running instances");
        Resources["InstanceOverviewPlayers"] = L("在线玩家", "Players online");
        Resources["InstanceOverviewTicks"] = _localization["InstanceOverviewTicks"];
        Resources["InstanceOverviewApp"] = _localization["InstanceOverviewApp"];
        Resources["InstanceOverviewHost"] = L("主机处理器", "Host processors");
        Resources["ShellNetworkServices"] = L("网络服务", "Network services");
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
        Resources["ShellMinimizeToTrayOnClose"] = _localization.Resolve("关闭窗口时最小化到托盘", "Minimize to tray on close");
        Resources["ShellStartWithWindows"] = _localization.Resolve("随 Windows 启动", "Start with Windows");
        Resources["ShellStartInTray"] = _localization.Resolve("启动时隐藏到托盘", "Start in tray");
        Resources["ShellRestartServerAfterACrash"] = _localization.Resolve("服务器异常退出后自动重启", "Restart server after a crash");
        Resources["ShellStartSelectedServersAtLaunch"] = _localization.Resolve("启动时自动启动所选服务器", "Start selected servers at launch");
        Resources["ShellWorkspace"] = L("工作区", "Workspace");
        Resources["ShellBackupCompression"] = L("备份压缩", "Backup compression");
        Resources["ShellCompressionMode"] = L("归档模式", "Archive mode");
        Resources["ShellCompressBackups"] = _localization.Resolve("启用备份压缩", "Compress backups");
        Resources["ShellCompressionLevel"] = _localization.Resolve("压缩等级", "Compression level");
        Resources["ShellCompressionDirectory"] = _localization.Resolve("压缩目录", "Compression directory");
        Resources["ShellUpdateAndAdd"] = _localization.Resolve("更新并添加", "Update and add");
        Resources["ShellAddAndReplace"] = _localization.Resolve("添加并替换", "Add and replace");
        Resources["ShellDeleteOriginalBackupAfterCompression"] = _localization.Resolve("压缩成功后删除原始备份", "Delete original backup after compression");
        Resources["ShellSaveServerSettings"] = _localization.Resolve("保存服务器设置", "Save server settings");
        Resources["ShellCompressExistingBackups"] = _localization.Resolve("压缩已有备份", "Compress existing backups");
        Resources["ShellAppearance"] = _localization.Resolve("外观", "Appearance");
        Resources["ShellLanguage"] = _localization.Resolve("语言", "Language");
        Resources["ShellTheme"] = _localization.Resolve("主题", "Theme");
        Resources["ShellFollowSystem"] = _localization.Resolve("跟随系统", "Follow system");
        Resources["ShellLight"] = _localization.Resolve("浅色", "Light");
        Resources["ShellDark"] = _localization.Resolve("深色", "Dark");
        Resources["ShellNetwork"] = _localization.Resolve("网络", "Network");
        Resources["ShellDownloads"] = L("服务端下载", "Server downloads");
        Resources["ShellSoftwareUpdates"] = L("软件更新", "Software updates");
        Resources["ShellServerCatalogURL"] = _localization.Resolve("服务端版本目录 URL", "Server catalog URL");
        Resources["ShellGitHubProxy"] = _localization.Resolve("GitHub 代理", "GitHub proxy");
        Resources["ShellCheckForUpdatesAtStartup"] = _localization.Resolve("启动时检查软件更新", "Check for updates at startup");
        Resources["ShellUseSegmentedDownloads"] = _localization.Resolve("启用分片下载", "Use segmented downloads");
        Resources["ShellSegmentCount"] = _localization.Resolve("分片数量", "Segment count");
        Resources["ShellDownloadThreads"] = _localization.Resolve("下载线程数", "Download threads");
        Resources["ShellSaveNetworkSettings"] = _localization.Resolve("保存网络设置", "Save network settings");
        Resources["ShellCheckForUpdatesIncludingPrereleases"] = _localization.Resolve("检查更新（含预发布）", "Check for updates (including prereleases)");
        Resources["ShellAbout"] = _localization.Resolve("关于", "About");
        Resources["ShellGeneral"] = L("通用", "General");
        Resources["ShellInterface"] = L("语言与主题", "Language and theme");
        Resources["ShellLauncherStartup"] = L("启动与托盘", "Startup and tray");
        Resources["ShellServerInstances"] = L("服务器实例", "Server instances");
        Resources["ShellInstanceStartup"] = L("实例启停", "Instance startup and recovery");
        Resources["ShellBackups"] = L("存档与备份", "Saves and backups");
        Resources["ShellDownloadsUpdates"] = L("下载与更新", "Downloads and updates");
        Resources["ShellChooseFolder"] = L("选择目录", "Choose folder");
        Resources["ShellRuntime"] = L("运行环境", "Environment");
        Resources["ShellOperatingSystem"] = L("操作系统", "Operating system");
        Resources["ShellProjectResources"] = L("项目与支持", "Project and support");
        Resources["ShellReleases"] = L("发行记录", "Release history");
        Resources["ShellReportIssue"] = L("问题反馈", "Report an issue");
        Resources["ShellLicenses"] = L("开源许可与声明", "Licenses and notices");
        Resources["ShellCopyrightNotices"] = L("版权声明", "Copyright notice");
        Resources["ShellThirdPartyNotices"] = L("第三方组件", "Third-party notices");
        Resources["ShellTargetHint"] = L("选择需要排查的服务器实例。", "Choose the server instance to inspect.");
        Resources["ShellCheckInstance"] = L("实例诊断", "Instance diagnostics");
        Resources["ShellCheckInstanceHint"] = L("检查服务端版本、数据目录、配置文件和本机端口监听状态。", "Check the server version, data directory, configuration file and local listening port.");
        Resources["ShellRunChecks"] = L("运行检查", "Run checks");
        Resources["ShellServerLogs"] = L("服务器日志", "Server logs");
        Resources["ShellServerLogsHint"] = L("查看所选实例的启动过程、错误和异常堆栈。", "Inspect startup messages, errors and stack traces for the selected instance.");
        Resources["ShellViewLogs"] = L("查看日志", "View logs");
        Resources["ShellRestartServerHint"] = L("停止并重新启动所选实例。在线玩家的连接会断开。", "Stop and restart the selected instance. Connected players will be disconnected.");
        Resources["ShellRestart"] = L("重启", "Restart");
        Resources["ShellDiagnosticReport"] = L("诊断报告", "Diagnostic report");
        Resources["ShellDiagnosticReportHint"] = L("导出运行环境、工作区状态、进程占用和所选实例的检查结果。", "Export the environment, workspace status, process usage and checks for the selected instance.");
        Resources["ShellExportReport"] = L("导出报告", "Export report");
        Resources["ShellPerformanceReport"] = L("性能诊断", "Performance diagnostics");
        Resources["ShellPerformanceReportHint"] = L("采集启动器、.NET GC、服务端实例和主机进程的内存、CPU、线程及句柄明细，并在下方显示。", "Collect and show memory, CPU, thread and handle details for the launcher, .NET GC, server instances and host processes.");
        Resources["ShellCollectPerformanceReport"] = L("采集性能报告", "Collect performance report");
        Resources["ShellLauncherLogs"] = L("启动器日志", "Launcher logs");
        Resources["ShellLauncherLogsHint"] = L("查看 LauncherGo 的运行记录和错误详情。", "Inspect runtime messages and errors from LauncherGo.");
        Resources["ShellRestartLauncherHint"] = L("关闭并重新打开 LauncherGo，重新加载启动器设置。", "Close and reopen LauncherGo to reload its settings.");
        Resources["ShellClearCacheHint"] = L("删除工作区中下载的服务端安装包，保留已解压的服务端和实例。", "Delete downloaded server archives. Extracted servers and instances are kept.");
        Resources["ShellClearCacheAction"] = L("清理缓存", "Clear cache");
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

    private void OnLanguageChanged(object? sender, LanguageChangedEventArgs change)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => OnLanguageChanged(sender, change));
            return;
        }
        if (!Equals(change.NewCulture, _localization.CurrentCulture)) return;
        ApplyLanguage();
        foreach (var notification in _modCheckNotifications) notification.Refresh();
        if (_metricDetails is { } details)
        {
            AdministrationDrawerTitle.Text = MetricTitle(details.Metric);
            details.ApplyLanguage(AdministrationDrawerTitle.Text);
        }
        LogsPage.ApplyLanguage();
        UpdateAdministrationLanguage();
        RenderServerPackageTable();
        RenderProfileRows();
        if (_instancePage is { } page)
        {
            UpdateInstancePageLabels(page);
            if (page.ComparingMods) SetModTimeChoices(page);
            page.Editor?.ApplyLanguage();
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
        if (NetworkPage.IsVisible) ShowNetworkPane();
        if (IntegrationsPage.IsVisible) ShowIntegrationPane();
        if (ExtensionsPage.IsVisible) ShowExtensions();
        UtilityTitle.Text = SettingsLayout.IsVisible ? (string?)Resources["ShellSettings"] : (string?)Resources["ShellTroubleshooting"];
        UpdateStatus();
    }
}
