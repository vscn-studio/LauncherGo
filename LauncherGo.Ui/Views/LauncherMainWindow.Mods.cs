using System.IO.Compression;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IInstanceModService _mods;
    private readonly IModUpdateService _modUpdates;
    private readonly Dictionary<(string Workspace, string Profile), InstanceModChecks> _modChecks = [];
    private CancellationTokenSource? _detailLoad;
    private Bitmap? _detailBitmap;

    private async void OnImportModZips(object? sender, RoutedEventArgs e) => await ImportMods(false);
    private async void OnImportModFolders(object? sender, RoutedEventArgs e) => await ImportMods(true);

    private async Task ImportMods(bool folders)
    {
        if (_instancePage is not { Section: InstanceSection.Mods } page) return;
        var label = L("导入模组", "Import mods");
        await RunAction(label, async () =>
        {
            IReadOnlyList<IStorageItem> items = folders
                ? await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = label, AllowMultiple = true })
                : await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = label, AllowMultiple = true,
                    FileTypeFilter = [new("ZIP") { Patterns = ["*.zip"] }] });
            var paths = items.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
            if (paths.Length == 0) return;
            await ChangeInstancePage(page, async () =>
            {
                var imported = await Task.Run(() => _mods.ImportModsAsync(page.Profile, paths));
                if (imported.Count == 0) throw new InvalidDataException(L("所选文件没有可导入的模组。", "No importable mods in the selected files."));
            });
        });
    }

    private void RenderMods(InstancePage page)
    {
        page.ModRows.Clear();
        var selection = new TableSelection(page.SelectedFiles, L("选择全部模组", "Select all mods"));
        var layout = page.ComparingMods ? _modComparisonLayout : page.TableLayout;
        var table = (DetailGrid)CreateDetailTable(layout, 3, (selection.Header, 40), (L("名称", "Name"), 180), (L("模组 ID", "Mod ID"), 124),
            (L("版本", "Version"), page.ComparingMods ? 174 : 152), (L("添加于", "Added"), 138), (L("更新于", "Updated"), 138),
            (L("大小", "Size"), 82), (L("端", "Side"), 86), (L("依赖", "Dependencies"), 132),
            (L("问题", "Issues"), 148), (L("操作", "Actions"), 178));
        var query = InstanceFileSearch.Text?.Trim() ?? "";
        bool Matches(string name, string id) => name.Contains(query, StringComparison.OrdinalIgnoreCase) || id.Contains(query, StringComparison.OrdinalIgnoreCase);
        if (page.ComparingMods)
            AddModComparisonRows(page, table, selection, Matches);
        else
        {
            table.PrioritizeRow = cells => cells[1].Child!.Classes.Contains("modUpdateAvailable");
            foreach (var mod in page.Mods.Where(m => Matches(m.Name, m.ModId)))
            {
                var update = DetailButton(LucideIconKind.Download, L("更新模组", "Update mod"), () => OpenModUpdate(page, mod));
                var version = CreateProfileText(mod.Version);
                version.Tag = mod.Version;
                var name = AddInstalledModRow(page, table, selection, mod, version, update);
                WrapPanel? badge = null;
                void ShowCheck(ModUpdateCheckCacheEntry? entry)
                {
                    PaintModVersion(version, mod, entry);
                    bool available = entry?.Result?.IsUpdateAvailable == true;
                    update.IsEnabled = available;
                    name.Classes.Set("modUpdateAvailable", available);
                    if (available && badge == null)
                    {
                        badge = Tags([(L("可更新", "Update available"), 0)]);
                        DockPanel.SetDock(badge, Dock.Bottom);
                        name.Children.Insert(0, badge);
                    }
                    if (badge != null) badge.IsVisible = available;
                }
                var key = InstanceModChecks.Key(mod.ModId, mod.Version);
                if (!page.ModRows.TryGetValue(key, out var rows)) page.ModRows[key] = rows = [];
                rows.Add(ShowCheck);
                ShowCheck(page.ModChecks!.Find(mod));
            }
        }
        selection.UpdateHeader();
        if (table.RowDefinitions.Count == 1)
            AddTableMessage(table, page.ComparingMods && page.ModPeriods.Count == 0
                ? L("首次开服后可对比模组版本。", "Start the instance once to compare mod versions.")
                : query.Length == 0 ? L("暂无模组", "No installed mods") : L("没有匹配的模组", "No matching mods"));
        InstanceFilesTableHost.Content = table;
        UpdateModCheckButton(page);
    }

    private DockPanel AddInstalledModRow(InstancePage page, Grid table, TableSelection selection, ModEntry mod, Control version, Button update)
    {
        var edit = DetailButton(LucideIconKind.Pencil, L("编辑模组", "Edit mod"), () => OpenModDetails(page, mod));
        var delete = DeleteButton(L("删除模组", "Delete mod"), mod.Name + Environment.NewLine + mod.FilePath, () => ChangeInstancePage(page,
            () => _mods.DeleteModsAsync(page.Profile, [mod])));
        var enabled = DetailSwitch(!mod.IsDisabled, L("启用模组", "Enable mod"));
        enabled.IsEnabled = mod.ModId.Length > 0;
        enabled.Click += async (_, _) => await RunAction(L("切换模组", "Toggle mod") + " · " + mod.Name,
            () => ChangeInstancePage(page, () => _mods.SetModEnabledAsync(page.Profile, mod.ModId, mod.Version, enabled.IsChecked == true)), enabled);
        var name = CopyCell(CreateProfileText(mod.Name), L("复制模组名称", "Copy mod name"));
        var id = CopyCell(CreateProfileText(mod.ModId), L("复制模组 ID", "Copy mod ID"));
        var issues = CreateProfileText(ModIssues(mod));
        bool hasIssues = mod.Status == "InvalidMetadata" || mod.DependencyIssues.Count > 0;
        issues.Classes.Set("modIssue", hasIssues);
        var problemCell = hasIssues ? (Control)CopyCell(issues, L("复制问题", "Copy issues")) : issues;
        AddDetailRow(table, selection.Add(mod.FilePath, mod.Name), name, id, version, mod.AddedAt, mod.UpdatedAt,
            mod.SizeBytes, ModSide(mod), mod.DependenciesText, problemCell, Actions(edit, delete, update, enabled));
        return name;
    }

    private string ModSide(ModEntry mod) => mod.Side switch
    {
        "Server" => L("服务端", "Server"), "Client" => L("客户端", "Client"), "Universal" => L("通用", "Universal"), _ => mod.Side
    };

    private string ModIssues(ModEntry mod) => mod.Status == "InvalidMetadata"
        ? L("清单无效", "Invalid manifest") : mod.IssuesText;

    private void PaintModVersion(TextBlock text, ModEntry mod, ModUpdateCheckCacheEntry? entry)
    {
        text.Inlines!.Clear();
        text.Text = mod.Version;
        if (entry == null) return;
        bool failed = entry.Status == "Failed";
        if (entry.Result is { IsUpdateAvailable: true } result)
        {
            text.Text = null;
            text.Inlines!.Add(new Run(mod.Version + " → "));
            text.Inlines.Add(new Run(result.LatestVersion) { Classes = { "modUpdate" } });
            if (failed) text.Inlines.Add(new Run(L("（复查失败）", " (recheck failed)")));
        }
        else text.Text += failed ? L("（检查失败）", " (check failed)") :
            string.IsNullOrWhiteSpace(entry.Result?.LatestVersion) ? L("（暂无版本数据）", " (no release data)") : L("（最新）", " (current)");
        ToolTip.SetTip(text, string.Join(Environment.NewLine, new[] {
            text.Text ?? text.Inlines!.Text, entry.CheckedAtUtc.ToLocalTime().ToString("g"), entry.Error }.Where(s => !string.IsNullOrEmpty(s))));
    }

    private void AttachModChecks(InstancePage page)
    {
        string workspace = _activeWorkspace ?? _preferencesService.Load().WorkspaceRoot;
        var key = (workspace, page.Profile.Id);
        foreach (var other in _modChecks.Where(pair => pair.Key != key && pair.Value.CanUnload).ToArray())
            _modChecks.Remove(other.Key);
        if (!_modChecks.TryGetValue(key, out var checks))
            _modChecks[key] = checks = new(workspace, page.Profile.Id, _modUpdates, _preferencesService.Load);
        page.ModChecks = checks;
        page.ModCheckChanged = entry =>
        {
            if (_instancePage != page) return;
            if (entry != null && page.ModRows.TryGetValue(InstanceModChecks.Key(entry.ModId, entry.CurrentVersion), out var rows))
                foreach (var paint in rows) paint(entry);
            if (entry == null && !checks.IsChecking && !page.ComparingMods && InstanceFilesTableHost.Content is DetailGrid table)
                table.SortRows();
            UpdateModCheckButton(page);
        };
        checks.Changed += page.ModCheckChanged;
    }

    private async void OnCheckModVersions(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { ModChecks: { } checks } page) return;
        if (checks.IsChecking) { checks.Cancel(); return; }
        await RunAction(L("检查模组版本", "Check mod versions") + " · " + page.Profile.Name,
            () => RunModCheckWithNotification(page.Profile.Name, checks, page.Mods), checks);
    }

    private void UpdateModCheckButton(InstancePage page)
    {
        var checks = page.ModChecks;
        bool showCurrent = checks != null && (!page.ComparingMods || page.ToPeriod == 0);
        ImportModsButton.IsVisible = CheckModVersionsButton.IsVisible = showCurrent;
        if (!showCurrent || checks == null) return;
        bool running = checks.IsChecking;
        var label = running ? L("取消检查", "Cancel check") : L("检查模组更新", "Check mod updates");
        AutomationProperties.SetName(CheckModVersionsButton, label);
        ModCheckIcon.Kind = running ? LucideIconKind.X : LucideIconKind.ListChecks;
        CheckModVersionsButton.IsEnabled = running ? !checks.CancelRequested && checks.Completed < checks.Total : page.Mods.Any(InstanceModChecks.CanCheck);
        if (running)
        {
            ToolTip.SetTip(CheckModVersionsButton, label);
            AutomationProperties.SetHelpText(CheckModVersionsButton, null);
            return;
        }
        var eligible = page.Mods.Where(InstanceModChecks.CanCheck).ToArray();
        var known = eligible.Select(checks.Find).OfType<ModUpdateCheckCacheEntry>().ToArray();
        int skipped = page.Mods.Count - eligible.Length;
        var summary = new List<string>();
        if (checks.WasCancelled)
            summary.Add(string.Format(L("已取消 {0}/{1}", "Cancelled at {0}/{1}"), checks.Completed, checks.Total));
        if (known.Length > 0) summary.Add(string.Format(
            L("上次检查 {0:g} · 已查 {1}/{2} · 可更新 {3} · 失败 {4}", "Last checked {0:g} · {1}/{2} checked · {3} updates · {4} failed"),
            known.Max(e => e.CheckedAtUtc).ToLocalTime(), known.Length, eligible.Length,
            known.Count(e => e.Result?.IsUpdateAvailable == true), known.Count(e => e.Status == "Failed")));
        if (skipped > 0) summary.Add(string.Format(L("{0} 个缺少 ID 或版本", "{0} missing an ID or version"), skipped));
        if (checks.StorageError != null) summary.Add(L("无法读写检查记录", "Cannot access saved checks") + " · " + checks.StorageError);
        var details = string.Join(Environment.NewLine, summary);
        ToolTip.SetTip(CheckModVersionsButton, summary.Count == 0 ? label : label + Environment.NewLine + details);
        AutomationProperties.SetHelpText(CheckModVersionsButton, details);
    }

    private async Task OpenModDetails(InstancePage page, ModEntry mod)
    {
        if (_instancePage != page) return;
        CloseInstanceDrawers();
        using var load = CancellationTokenSource.CreateLinkedTokenSource(page.Lifetime.Token);
        _detailLoad = load;
        NotificationPanel.IsVisible = false;
        ModDetailOverlay.IsVisible = true;
        ModDetailScroll.ScrollToHome();
        ModDetailTitle.Text = mod.Name;
        ModManifest.Text = mod.MetadataJson.Length == 0 ? L("清单不可用", "Manifest unavailable") : mod.MetadataJson;
        ModDetailInfo.Text = string.Join(Environment.NewLine,
            $"{mod.ModId}   {mod.Version}   {ModSide(mod)}",
            L("添加于", "Added") + "  " + DateLabel(mod.AddedAt) + "    " + L("更新于", "Updated") + "  " + DateLabel(mod.UpdatedAt),
            L("大小", "Size") + "  " + (mod.SizeBytes is { } size ? FileSizeLabel(size) : "—"),
            L("依赖", "Dependencies") + "  " + mod.DependenciesText,
            L("问题", "Issues") + "  " + ModIssues(mod),
            mod.IsDisabled ? L("已停用", "Disabled") : L("已启用", "Enabled"));
        ModInstallPath.Text = mod.FilePath;
        ModFolderButton.Tag = Directory.Exists(mod.FilePath) ? mod.FilePath : Path.GetDirectoryName(mod.FilePath);
        var releases = CreateDetailTable(new DetailLayout(), (L("名称", "Name"), 224), (L("模组 ID", "Mod ID"), 140),
            (L("版本号", "Version"), 145), (L("操作", "Actions"), 78));
        var fileLayout = new DetailLayout { Hidden = { 1 } };
        ModConfigTableHost.Content = null;
        async Task LoadFiles()
        {
            var files = await _mods.GetConfigurationFilesAsync(page.Profile, page.Lifetime.Token);
            if (!load.IsCancellationRequested && ReleaseTableHost.Content == releases)
                ModConfigTableHost.Content = ConfigFileTable(page, files.Where(f => f.Owner?.FilePath == mod.FilePath), fileLayout, LoadFiles);
        }
        ReleaseTableHost.Content = releases;
        ModReleaseStatus.Text = L("正在获取版本…", "Loading releases…");
        ModReleaseStatus.IsVisible = true;
        try
        {
            await LoadFiles();
            if (load.IsCancellationRequested) return;
            var icon = mod.IconAssetPath is { } path ? await Task.Run(() => ReadModIcon(mod.FilePath, 112, path), load.Token) : null;
            if (load.IsCancellationRequested) { icon?.Dispose(); return; }
            _detailBitmap = icon;
            ModDetailIcon.Source = icon;
            ModFallbackIcon.IsVisible = icon == null;
            var result = await page.ModChecks!.ReleasesAsync(mod, load.Token);
            if (load.IsCancellationRequested) return;
            foreach (var release in result.Releases)
            {
                bool available = !release.IsInstalledVersion && !string.IsNullOrWhiteSpace(release.DownloadUrl) &&
                    !string.Equals(release.Version, mod.Version, StringComparison.OrdinalIgnoreCase);
                var replace = DetailButton(LucideIconKind.Replace, L("替换版本", "Replace version"),
                    available ? () => OpenModUpdate(page, mod, release) : null);
                AddDetailRow(releases, string.IsNullOrWhiteSpace(release.FileName) ? mod.Name : release.FileName,
                    mod.ModId, release.Version, replace);
            }
            ModReleaseStatus.IsVisible = result.Releases.Count == 0;
            ModReleaseStatus.Text = L("暂无可用版本", "No releases available");
            ((DetailGrid)releases).SortRows();
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!load.IsCancellationRequested) ModReleaseStatus.Text = L("版本加载失败", "Release lookup failed") + " · " + ex.Message;
        }
        finally { if (_detailLoad == load) _detailLoad = null; }
    }

    private Button ModDownloadButton(InstancePage page, ModEntry mod, ModRelease release, bool available,
        LucideIconKind icon, string label, bool showText = false, Action? completed = null)
    {
        var button = TableIconButton(icon, label);
        if (showText) button.Content = label;
        button.IsEnabled = available && !string.IsNullOrWhiteSpace(release.Version) && !string.IsNullOrWhiteSpace(release.DownloadUrl);
        if (!button.IsEnabled) return button;
        var key = $"mod:{page.Profile.Id}:{mod.FilePath}:{release.Version}";
        var package = string.IsNullOrWhiteSpace(release.FileName) ? $"{mod.Name} {release.Version}" : release.FileName;
        WatchDownloadButton(button, key, showText);
        button.Click += async (_, _) =>
        {
            if (page.Writing || _instancePage != page) return;
            if (await RunDownloadAsync(key, $"{page.Profile.Name} · {package}", progress =>
                    ChangeInstancePage(page, () => _mods.UpdateModAsync(page.Profile, mod, release, _networkLifetime.Token, progress))))
                completed?.Invoke();
        };
        return button;
    }

    private static Bitmap? ReadModIcon(string packagePath, int pixelWidth, string assetPath)
    {
        try
        {
            if (Directory.Exists(packagePath))
            {
                using var file = File.OpenRead(Path.Combine(packagePath, assetPath));
                return Bitmap.DecodeToWidth(file, pixelWidth);
            }
            using var zip = ZipFile.OpenRead(packagePath);
            var icon = zip.GetEntry(assetPath);
            if (icon == null) return null;
            using var stream = icon.Open();
            using var image = new MemoryStream();
            stream.CopyTo(image);
            image.Position = 0;
            return Bitmap.DecodeToWidth(image, pixelWidth);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            return null;
        }
    }

    private void OnCloseModDetail(object? sender, RoutedEventArgs e) => CloseModDetails();

    private void CloseModDetails()
    {
        _detailLoad?.Cancel();
        _detailLoad = null;
        ModDetailOverlay.IsVisible = false;
        ModDetailIcon.Source = null;
        _detailBitmap?.Dispose();
        _detailBitmap = null;
        ModFallbackIcon.IsVisible = true;
        ReleaseTableHost.Content = ModConfigTableHost.Content = null;
    }
}
