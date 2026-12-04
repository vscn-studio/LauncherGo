using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IExtensionManager _extensions;
    private string _extensionSection = "library";
    private ExtensionPageLink? _selectedExtensionPage;
    private LogBrowserView? _extensionLogView;
    private bool _restoreExtensionSidebar;
    private bool _extensionClosePending, _extensionCloseComplete;

    private void NavigateExtensions(bool open)
    {
        if (open == ExtensionsPage.IsVisible) return;

        if (open)
        {
            _restoreExtensionSidebar = !_sidebarCollapsed;
            SetSidebarCollapsed(true);
            ExtensionsPage.IsVisible = true;
            ShowExtensions();
            return;
        }

        CloseExtensionPage();
        ExtensionsPage.IsVisible = false;
        ExtensionBody.Content = null;
        if (_restoreExtensionSidebar) SetSidebarCollapsed(false);
        _restoreExtensionSidebar = false;
    }

    private void CloseExtensionPage()
    {
        _catalogRequest?.Cancel();
        _extensionLogView?.Close();
        _extensionLogView = null;
        ExtensionPageActions.Children.Clear();
        ExtensionLibraryLocation.IsVisible = false;
    }

    private void ShowExtensions()
    {
        if (!ExtensionsPage.IsVisible) return;
        CloseExtensionPage();
        ExtensionTabs.Children.Clear();
        ExtensionContributionTabs.Children.Clear();

        var pages = _extensions.GetPages();
        if (_selectedExtensionPage is { } previous)
            _selectedExtensionPage = pages.FirstOrDefault(link => link.ExtensionId == previous.ExtensionId && link.Page.Id == previous.Page.Id);
        void AddTab(StackPanel host, string title, LucideIconKind icon, bool selected, Action select)
        {
            var button = CategoryButton(title, icon);
            button.Classes.Add("extensionNav");
            button.Classes.Set("active", selected);
            button.Click += (_, _) =>
            {
                if (selected) return;
                select();
                ShowExtensions();
            };
            host.Children.Add(button);
        }

        void Section(string key, string title, LucideIconKind icon) =>
            AddTab(ExtensionTabs, title, icon, _selectedExtensionPage == null && _extensionSection == key,
                () => { _extensionSection = key; _selectedExtensionPage = null; });

        Section("library", L("扩展库", "Extension library"), LucideIconKind.PackageSearch);
        Section("logs", L("日志", "Logs"), LucideIconKind.ScrollText);
        ExtensionContributionsTitle.Text = L("扩展页面", "Extension pages");
        ExtensionContributionsTitle.IsVisible = pages.Count > 0;
        foreach (var page in pages)
        {
            var icon = Enum.TryParse(page.Page.Icon, true, out LucideIconKind parsed) ? parsed : LucideIconKind.Puzzle;
            AddTab(ExtensionContributionTabs, page.Page.Title, icon, _selectedExtensionPage == page, () => _selectedExtensionPage = page);
        }

        if (_selectedExtensionPage is { } selectedPage)
        {
            ExtensionTitle.Text = selectedPage.Page.Title;
            try
            {
                var ui = new ExtensionUi(this, selectedPage.ExtensionId);
                var content = _extensions.CreatePage(selectedPage.ExtensionId, selectedPage.Page.Id, ui);
                content.Classes.Add("extensionForm");
                ExtensionBody.Content = content;
                foreach (var action in ui.Actions) ExtensionPageActions.Children.Add(action);
            }
            catch (Exception ex) { ExtensionBody.Content = LabeledText(ex.Message); }
            return;
        }

        bool logs = _extensionSection == "logs";
        ExtensionTitle.Text = logs ? L("日志", "Logs") : L("扩展库", "Extension library");
        if (logs) BuildExtensionLogs();
        else BuildExtensionLibrary();
    }

    private void BuildExtensionLibrary()
    {
        var git = TableIconButton(LucideIconKind.GitBranch, L("从 Git 安装", "Install from Git"));
        git.Click += (_, _) => OpenExtensionGitInstall();
        var local = TableIconButton(LucideIconKind.Import, L("从本地目录安装", "Install from local folder"));
        local.Click += async (_, _) => await InstallLocalExtensionAsync();
        ExtensionPageActions.Children.Add(git);
        ExtensionPageActions.Children.Add(local);
        ExtensionInstallPath.Text = _extensions.InstallDirectory;
        ExtensionFolderButton.Tag = _extensions.InstallDirectory;
        ExtensionLibraryLocation.IsVisible = true;
        var refresh = TableIconButton(LucideIconKind.RefreshCw, L("刷新扩展", "Refresh extensions"));
        ExtensionPageActions.Children.Add(refresh);
        var installed = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var available = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var tabs = ExtensionLayout.IconTabs((L("已安装", "Installed"), "PackageCheck", installed),
            (L("可安装", "Available"), "PackagePlus", available));
        tabs.SelectedIndex = _showAvailableExtensions ? 1 : 0;
        void SelectTab(bool refreshCatalog)
        {
            _showAvailableExtensions = tabs.SelectedIndex == 1;
            _catalogRequest?.Cancel();
            if (_showAvailableExtensions) _ = ShowAvailableExtensionsAsync(available, refreshCatalog);
            else installed.Content = BuildInstalledExtensions();
        }
        tabs.SelectionChanged += (_, e) => { if (e.Source == tabs) SelectTab(false); };
        refresh.Click += (_, _) => SelectTab(true);
        ExtensionBody.Content = tabs;
        SelectTab(false);
    }

    private ScrollViewer BuildInstalledExtensions()
    {
        var installed = _extensions.GetInstalled();
        var table = CreateDetailTable((L("名称", "Name"), 160), (L("版本", "Version"), 75),
            (L("来源", "Source"), 180), (L("状态", "Status"), 110), (L("启用", "Enabled"), 58), (L("操作", "Actions"), 90));
        foreach (var extension in installed)
        {
            var enabled = DetailSwitch(extension.Enabled, L("启用扩展", "Enable extension") + " · " + extension.Name);
            enabled.Click += async (_, _) =>
            {
                bool requested = enabled.IsChecked == true;
                enabled.IsEnabled = false;
                bool success = await RunExtensionAction(extension.Name, () => _extensions.SetEnabledAsync(extension.Id, requested));
                if (!success) enabled.IsChecked = extension.Enabled;
                ShowExtensions();
            };
            var restart = TableIconButton(LucideIconKind.RotateCw, L("重启扩展", "Restart extension"));
            restart.IsEnabled = extension.Enabled;
            restart.Click += async (_, _) =>
            {
                if (await RunExtensionAction(extension.Name, () => _extensions.RestartAsync(extension.Id))) ShowExtensions();
            };
            var remove = DeleteButton(L("卸载扩展", "Uninstall extension"), extension.Name, async () =>
            {
                await _extensions.RemoveAsync(extension.Id);
                ShowExtensions();
            });
            string status = extension.Error != null ? L("启动失败", "Failed") : extension.IsRunning
                ? L("运行中", "Running") : extension.Enabled ? L("已启用", "Enabled") : L("已停用", "Disabled");
            var statusText = CreateProfileText(status);
            if (extension.Error != null) ToolTip.SetTip(statusText, extension.Error);
            var name = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8 };
            var title = CreateProfileText(extension.Name);
            Grid.SetColumn(title, 1);
            name.Children.Add(new ExtensionIcon(extension.Icon, 24));
            name.Children.Add(title);
            AddDetailRow(table, name, CreateProfileText(extension.Version),
                CreateProfileText(extension.Source), statusText, enabled, Actions(restart, remove));
        }
        if (installed.Count == 0) AddTableMessage(table, L("尚未安装扩展", "No extensions installed"));
        return new ScrollViewer { Content = EditTable(table, 2),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private void BuildExtensionLogs()
    {
        var view = new LogBrowserView();
        _extensionLogView = view;
        ExtensionBody.Content = view;
        StartExtensionLog(view);
    }

    private void StartExtensionLog(LogBrowserView view, string? extensionId = null)
    {
        view.StartScoped([], _ => _extensions.GetLogs().Where(entry => extensionId == null || entry.ExtensionId == extensionId).Select((entry, index) =>
        {
            var level = LogSeverityParser.FromLabel(entry.Level);
            string raw = $"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{entry.Level}] [{entry.ExtensionId}] {entry.Message}";
            return new LogEntry(entry.Timestamp.LocalDateTime, level, entry.ExtensionId, "Extension", entry.ExtensionId,
                null, entry.Message, null, raw, "extension://runtime", index);
        }).ToArray(), includeLauncher: false);
    }

    private void OpenExtensionGitInstall()
    {
        var repository = new TextBox { PlaceholderText = "https://github.com/owner/repository.git" };
        var branch = new TextBox { PlaceholderText = L("默认分支", "Default branch") };
        var fields = new StackPanel { Spacing = 12 };
        fields.Children.Add(Caption(L("Git 仓库", "Git repository"), repository));
        fields.Children.Add(Caption(L("分支", "Branch"), branch));
        var install = new Button { Content = L("安装", "Install") };
        const string key = "extension:git";
        WatchDownloadButton(install, key, showText: true);
        install.Click += async (_, _) =>
        {
            bool success = await RunDownloadAsync(key, L("从 Git 安装扩展", "Install extension from Git"),
                _ => _extensions.InstallFromGitAsync(repository.Text ?? "", branch.Text, _networkLifetime.Token), L("安装中", "Installing"));
            if (!success || AdministrationDrawerPrimary.Content != install) return;
            CloseAdministrationDrawer();
            _showAvailableExtensions = false;
            ShowExtensions();
        };
        OpenAdministrationDrawer(L("从 Git 安装扩展", "Install extension from Git"), fields, install);
    }

    private async Task InstallLocalExtensionAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = L("选择扩展目录", "Select extension directory"),
            AllowMultiple = false
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not { } directory) return;
        if (await RunExtensionAction(L("安装扩展", "Install extension"),
                () => Task.Run(() => _extensions.InstallFromDirectoryAsync(directory))))
        {
            _showAvailableExtensions = false;
            ShowExtensions();
        }
    }

    private async Task<bool> RunExtensionAction(string label, Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (Exception ex)
        {
            Report(label, ex.Message, true);
            return false;
        }
    }

    private sealed class ExtensionUi(LauncherMainWindow window, string extensionId) : ILauncherGoExtensionUi
    {
        public List<Button> Actions { get; } = [];

        public Control LogView()
        {
            var view = new LogBrowserView();
            view.AttachedToVisualTree += (_, _) => window.StartExtensionLog(view, extensionId);
            view.DetachedFromVisualTree += (_, _) => view.Close();
            return view;
        }

        public Button AddPageAction(string icon, string label, Func<Task> action)
        {
            var button = IconButton(icon, label, action);
            Actions.Add(button);
            return button;
        }

        public Button IconButton(string icon, string label, Func<Task> action) =>
            window.DetailButton(Enum.TryParse<LucideIconKind>(icon, true, out var kind) ? kind : LucideIconKind.Puzzle, label, action);

        public Button MenuButton(string label, params (string Icon, string Label, Func<Task> Run)[] actions)
        {
            var button = window.TableIconButton(LucideIconKind.Ellipsis, label);
            var menu = new MenuFlyout();
            foreach (var (icon, title, action) in actions)
            {
                var item = new MenuItem { Header = title };
                if (Enum.TryParse<LucideIconKind>(icon, true, out var kind)) item.Icon = new LucideIcon { Kind = kind, Size = 16 };
                item.Click += async (_, _) => await window.RunAction(title, action, item);
                menu.Items.Add(item);
            }
            button.Flyout = menu;
            return button;
        }

        public Control Table((string Title, double Width)[] columns, IEnumerable<object?[]> rows, int fillColumn, string emptyMessage)
        {
            var table = window.CreateDetailTable(columns.Select(c => ((object)c.Title, c.Width)).ToArray());
            foreach (var row in rows) AddDetailRow(table, row);
            if (table.RowDefinitions.Count == 1) AddTableMessage(table, emptyMessage);
            return EditTable(table, fillColumn);
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept, bool destructive = false) =>
            ConfirmationWindow.Ask(window, title, message, accept, destructive);

        public async Task<string?> PickPathAsync(string title, bool directory = false) => directory
            ? (await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title })).FirstOrDefault()?.TryGetLocalPath()
            : (await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title })).FirstOrDefault()?.TryGetLocalPath();

        public Button AddPageAction(string icon, string label)
        {
            var kind = Enum.TryParse<LucideIconKind>(icon, true, out var parsed) ? parsed : LucideIconKind.Puzzle;
            var button = window.TableIconButton(kind, label);
            Actions.Add(button);
            return button;
        }

        public void OpenDrawer(string title, Control content) => OpenDrawer(title, content, null);

        public void OpenDrawer(string title, Control content, Button? primaryAction)
        {
            var drawerContent = content as ScrollViewer ?? new ScrollViewer
            {
                Content = content,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            drawerContent.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            drawerContent.Classes.Add("extensionForm");
            window.OpenAdministrationDrawer(title, drawerContent, primaryAction);
        }

        public void CloseDrawer() => window.CloseAdministrationDrawer();
    }
}
