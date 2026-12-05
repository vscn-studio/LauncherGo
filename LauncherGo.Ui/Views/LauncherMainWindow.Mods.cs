using System.IO.Compression;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IInstanceModService _mods;
    private readonly IModUpdateService _modUpdates;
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
                page.VersionChecks.Clear();
            });
        });
    }

    private void RenderMods(InstancePage page)
    {
        var selection = new TableSelection(page.SelectedFiles, L("选择全部模组", "Select all mods"));
        var table = CreateDetailTable(page.TableLayout, (selection.Header, 40), (L("名称", "Name"), 160), (L("模组 ID", "Mod ID"), 124),
            (L("版本", "Version"), 110), (L("添加于", "Added"), 138), (L("更新于", "Updated"), 138),
            (L("大小", "Size"), 82), (L("端", "Side"), 86), (L("依赖", "Dependencies"), 132),
            (L("问题", "Issues"), 148), (L("操作", "Actions"), 178));
        var query = InstanceFileSearch.Text?.Trim() ?? "";
        foreach (var mod in page.Mods.Where(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                                              || m.ModId.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            bool hasId = !string.IsNullOrEmpty(mod.ModId);
            var edit = DetailButton(LucideIconKind.Pencil, L("编辑模组", "Edit mod"), () => OpenModDetails(page, mod));
            var delete = DeleteButton(L("删除模组", "Delete mod"), mod.Name + Environment.NewLine + mod.FilePath, () => ChangeInstancePage(page,
                () => _mods.DeleteModsAsync(page.Profile, [mod])));
            var result = page.VersionChecks.GetValueOrDefault((mod.FilePath, mod.Version));
            var update = DetailButton(LucideIconKind.Download, L("更新模组", "Update mod"),
                result is { IsUpdateAvailable: true } ? () => OpenModUpdate(page, mod) : null);
            var enabled = DetailSwitch(!mod.IsDisabled, L("启用模组", "Enable mod"));
            enabled.IsEnabled = hasId;
            enabled.Click += async (_, _) => await RunAction(L("切换模组", "Toggle mod") + " · " + mod.Name,
                () => ChangeInstancePage(page, () => _mods.SetModEnabledAsync(page.Profile, mod.ModId, mod.Version, enabled.IsChecked == true)), enabled);
            var name = CopyCell(CreateProfileText(mod.Name), L("复制模组名称", "Copy mod name"));
            var id = CopyCell(CreateProfileText(mod.ModId), L("复制模组 ID", "Copy mod ID"));
            var issues = CreateProfileText(ModIssues(mod));
            bool hasIssues = mod.Status == "InvalidMetadata" || mod.DependencyIssues.Count > 0;
            issues.Classes.Set("modIssue", hasIssues);
            var problemCell = hasIssues ? (Control)CopyCell(issues, L("复制问题", "Copy issues")) : issues;
            AddDetailRow(table, selection.Add(mod.FilePath, mod.Name), name, id, ModVersionCell(page, mod), mod.AddedAt, mod.UpdatedAt,
                mod.SizeBytes, ModSide(mod), mod.DependenciesText, problemCell,
                Actions(edit, delete, update, enabled));
        }
        selection.UpdateHeader();
        if (table.RowDefinitions.Count == 1)
            AddTableMessage(table, query.Length == 0 ? L("暂无模组", "No installed mods") : L("没有匹配的模组", "No matching mods"));
        InstanceFilesTableHost.Content = table;
    }

    private string ModSide(ModEntry mod) => mod.Side switch
    {
        "Server" => L("服务端", "Server"), "Client" => L("客户端", "Client"), "Universal" => L("通用", "Universal"), _ => mod.Side
    };

    private string ModIssues(ModEntry mod) => mod.Status == "InvalidMetadata"
        ? L("清单无效", "Invalid manifest") : mod.IssuesText;

    private TextBlock ModVersionCell(InstancePage page, ModEntry mod)
    {
        var text = CreateProfileText(mod.Version);
        text.Tag = mod.Version;
        if (!page.VersionChecks.TryGetValue((mod.FilePath, mod.Version), out var result)) return text;
        if (result is { IsUpdateAvailable: true })
        {
            text.Text = null;
            text.Inlines!.Add(new Run(mod.Version + " → "));
            text.Inlines.Add(new Run(result.LatestVersion) { Classes = { "modUpdate" } });
        }
        else text.Text += result == null ? L("（检查失败）", " (check failed)") :
            string.IsNullOrWhiteSpace(result.LatestVersion) ? L("（暂无版本数据）", " (no release data)") : L("（最新）", " (current)");
        return text;
    }

    private async void OnCheckModVersions(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { Section: InstanceSection.Mods, CheckingVersions: false } page) return;
        var token = page.Lifetime.Token;
        var label = L("检查模组版本", "Check mod versions") + " · " + page.Profile.Name;
        page.CheckingVersions = true;
        UpdateModCheckButton(page);
        try
        {
            await RunAction(label, async () =>
            {
                var failures = new List<string>();
                foreach (var mod in page.Mods.Where(m => !string.IsNullOrEmpty(m.ModId)))
                {
                    try
                    {
                        var result = await _modUpdates.CheckAsync(mod, token);
                        if (_instancePage != page) return;
                        page.VersionChecks[(mod.FilePath, mod.Version)] = result;
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
                    catch (Exception ex)
                    {
                        if (_instancePage != page) return;
                        page.VersionChecks[(mod.FilePath, mod.Version)] = null;
                        failures.Add($"{mod.Name} · {ex.Message}");
                    }
                }
                RenderMods(page);
                if (failures.Count > 0)
                    Report(label, string.Format(L("{0} 个模组检查失败", "Checks failed for {0} mods"), failures.Count) + " · " + failures[0], true);
            }, page);
        }
        finally
        {
            page.CheckingVersions = false;
            if (_instancePage == page) UpdateModCheckButton(page);
        }
    }

    private void UpdateModCheckButton(InstancePage page)
    {
        CheckModVersionsButton.IsEnabled = !page.CheckingVersions;
        ModCheckIcon.Kind = page.CheckingVersions ? LucideIconKind.LoaderCircle : LucideIconKind.ListChecks;
        ModCheckIcon.Classes.Set("spinning", page.CheckingVersions);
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
        var fileLayout = new DetailLayout();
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
            var result = await _modUpdates.CheckAsync(mod, load.Token);
            if (load.IsCancellationRequested) return;
            page.VersionChecks[(mod.FilePath, mod.Version)] = result;
            RenderMods(page);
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

    private Button ModDownloadButton(InstancePage page, ModEntry mod, string? version, string? url, bool available,
        LucideIconKind icon, string label, bool showText = false, Action? completed = null)
    {
        var button = TableIconButton(icon, label);
        if (showText) button.Content = label;
        button.IsEnabled = available && !string.IsNullOrWhiteSpace(version) && !string.IsNullOrWhiteSpace(url);
        if (!button.IsEnabled) return button;
        var key = $"mod:{page.Profile.Id}:{mod.FilePath}:{version}";
        WatchDownloadButton(button, key, showText);
        button.Click += async (_, _) =>
        {
            if (page.Writing || _instancePage != page) return;
            if (await RunDownloadAsync(key, $"{page.Profile.Name} · {mod.Name} {version}", progress =>
                    ChangeInstancePage(page, () => _mods.UpdateModAsync(page.Profile, mod, url!, _networkLifetime.Token, version, progress))))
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
