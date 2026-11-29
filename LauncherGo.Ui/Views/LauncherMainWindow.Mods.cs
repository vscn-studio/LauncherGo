using System.IO.Compression;
using Avalonia.Controls;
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

    private void OnModSearch(object? sender, TextChangedEventArgs e)
    {
        if (_instancePage is { ShowsMods: true } page) RenderMods(page);
    }

    private async void OnRefreshMods(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is { ShowsMods: true } page) await ReadInstancePage(page);
    }

    private async void OnImportModZips(object? sender, RoutedEventArgs e) => await ImportMods(false);
    private async void OnImportModFolders(object? sender, RoutedEventArgs e) => await ImportMods(true);

    private async Task ImportMods(bool folders)
    {
        if (_instancePage is not { ShowsMods: true } page) return;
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
                page.VersionLabels.Clear();
            });
        });
    }

    private void RenderMods(InstancePage page)
    {
        var table = CreateDetailTable(page.ModLayout, (L("名称", "Name"), 160), (L("模组 ID", "Mod ID"), 124),
            (L("版本", "Version"), 110), (L("添加于", "Added"), 138), (L("更新于", "Updated"), 138),
            (L("大小", "Size"), 82), (L("端", "Side"), 86), (L("依赖", "Dependencies"), 132),
            (L("问题", "Issues"), 148), (L("操作", "Actions"), 178));
        var query = ModSearch.Text?.Trim() ?? "";
        foreach (var mod in page.Mods.Where(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                                              || m.ModId.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            bool hasId = !string.IsNullOrEmpty(mod.ModId);
            var edit = DetailButton(LucideIconKind.Pencil, L("编辑模组", "Edit mod"), () => OpenModDetails(page, mod));
            var delete = DetailButton(LucideIconKind.Trash, L("删除模组", "Delete mod"), () => ChangeInstancePage(page,
                () => _mods.DeleteModsAsync(page.Profile, [mod])));
            var update = DetailButton(LucideIconKind.Download, L("更新模组", "Update mod"), hasId ? async () =>
            {
                await ChangeInstancePage(page, async () =>
                {
                    var result = await _modUpdates.CheckAsync(mod, page.Lifetime.Token);
                    page.VersionLabels[(mod.FilePath, mod.Version)] = VersionLabel(mod, result);
                    if (result.IsUpdateAvailable)
                        await _mods.UpdateModAsync(page.Profile, mod, result.DownloadUrl, expectedVersion: result.LatestVersion);
                });
            } : null);
            var enabled = DetailSwitch(!mod.IsDisabled, L("启用模组", "Enable mod"));
            enabled.IsEnabled = hasId;
            enabled.Click += async (_, _) => await RunAction(L("切换模组", "Toggle mod") + " · " + mod.Name,
                () => ChangeInstancePage(page, () => _mods.SetModEnabledAsync(page.Profile, mod.ModId, mod.Version, enabled.IsChecked == true)), enabled);
            var version = page.VersionLabels.GetValueOrDefault((mod.FilePath, mod.Version), mod.Version);
            AddDetailRow(table, mod.Name, mod.ModId, version, mod.AddedAt, mod.UpdatedAt,
                mod.SizeBytes, ModSide(mod), mod.DependenciesText, ModIssues(mod),
                Actions(edit, delete, update, enabled));
        }
        if (table.RowDefinitions.Count == 1)
            AddTableMessage(table, query.Length == 0 ? L("暂无模组", "No installed mods") : L("没有匹配的模组", "No matching mods"));
        ModTableHost.Content = table;
    }

    private string ModSide(ModEntry mod) => mod.Side switch
    {
        "Server" => L("服务端", "Server"), "Client" => L("客户端", "Client"), "Universal" => L("通用", "Universal"), _ => mod.Side
    };

    private string ModIssues(ModEntry mod) => mod.Status == "InvalidMetadata"
        ? L("清单无效", "Invalid manifest") : mod.IssuesText;

    private string VersionLabel(ModEntry mod, ModUpdateCheckResult result) => result.IsUpdateAvailable
        ? $"{mod.Version} → {result.LatestVersion}" : mod.Version + L("（最新）", " (current)");

    private async void OnCheckModVersions(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { ShowsMods: true } page) return;
        var token = page.Lifetime.Token;
        await RunAction(L("检查模组版本", "Check mod versions") + " · " + page.Profile.Name, async () =>
        {
            foreach (var mod in page.Mods.Where(m => !string.IsNullOrEmpty(m.ModId)))
            {
                try
                {
                    var result = await _modUpdates.CheckAsync(mod, token);
                    if (_instancePage != page) return;
                    page.VersionLabels[(mod.FilePath, mod.Version)] = VersionLabel(mod, result);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
                catch (Exception ex)
                {
                    if (_instancePage != page) return;
                    page.VersionLabels[(mod.FilePath, mod.Version)] = mod.Version + L("（检查失败）", " (check failed)");
                    Report(mod.Name, ex.Message);
                }
            }
            if (_instancePage == page) RenderMods(page);
        }, page);
    }

    private async Task OpenModDetails(InstancePage page, ModEntry mod)
    {
        if (_instancePage != page) return;
        CloseInstanceDrawers();
        using var load = CancellationTokenSource.CreateLinkedTokenSource(page.Lifetime.Token);
        _detailLoad = load;
        ModDetailOverlay.IsVisible = true;
        ModDetailTitle.Text = mod.Name;
        ModManifest.Text = mod.MetadataJson.Length == 0 ? L("清单不可用", "Manifest unavailable") : mod.MetadataJson;
        ModDetailInfo.Text = string.Join(Environment.NewLine,
            $"{mod.ModId}   {mod.Version}   {ModSide(mod)}",
            L("添加于", "Added") + "  " + DateLabel(mod.AddedAt) + "    " + L("更新于", "Updated") + "  " + DateLabel(mod.UpdatedAt),
            L("大小", "Size") + "  " + (mod.SizeBytes is { } size ? FileSizeLabel(size) : "—"),
            L("依赖", "Dependencies") + "  " + mod.DependenciesText,
            L("问题", "Issues") + "  " + ModIssues(mod),
            mod.IsDisabled ? L("已停用", "Disabled") : L("已启用", "Enabled"), mod.FilePath);
        var configs = CreateDetailTable(new DetailLayout(), (L("名称", "Name"), 145), (L("模组 ID", "Mod ID"), 100),
            (L("版本", "Version"), 74), (L("路径", "Path"), 204), (L("操作", "Actions"), 64));
        foreach (var path in mod.ConfigFiles)
        {
            var edit = DetailButton(LucideIconKind.Pencil, L("编辑配置文件", "Edit configuration file"),
                () => new ModConfigEditorWindow(path, _localization.CurrentCulture.TwoLetterISOLanguageName == "zh").ShowDialog(this));
            AddDetailRow(configs, Path.GetFileName(path), mod.ModId, mod.Version, path, edit);
        }
        if (mod.ConfigFiles.Count == 0) AddTableMessage(configs, L("暂无配置文件", "No configuration files"));
        ModConfigTableHost.Content = configs;
        var releases = CreateDetailTable(new DetailLayout(), (L("名称", "Name"), 224), (L("模组 ID", "Mod ID"), 140),
            (L("版本号", "Version"), 145), (L("操作", "Actions"), 78));
        ReleaseTableHost.Content = releases;
        ModReleaseStatus.Text = L("正在获取版本…", "Loading releases…");
        ModReleaseStatus.IsVisible = true;
        try
        {
            var icon = await Task.Run(() => ReadModIcon(mod), load.Token);
            if (load.IsCancellationRequested) { icon?.Dispose(); return; }
            _detailBitmap = icon;
            ModDetailIcon.Source = icon;
            ModFallbackIcon.IsVisible = icon == null;
            var result = await _modUpdates.CheckAsync(mod, load.Token);
            if (load.IsCancellationRequested) return;
            foreach (var release in result.Releases)
            {
                bool available = !string.IsNullOrEmpty(release.DownloadUrl) &&
                    !string.Equals(release.Version, mod.Version, StringComparison.OrdinalIgnoreCase);
                var replace = DetailButton(LucideIconKind.Replace, L("替换版本", "Replace version"), available
                    ? () => ChangeInstancePage(page, () => _mods.UpdateModAsync(page.Profile, mod, release.DownloadUrl,
                        expectedVersion: release.Version)) : null);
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

    private static Bitmap? ReadModIcon(ModEntry mod)
    {
        try
        {
            if (Directory.Exists(mod.FilePath))
            {
                using var file = File.OpenRead(Path.Combine(mod.FilePath, "modicon.png"));
                return Bitmap.DecodeToWidth(file, 112);
            }
            using var zip = ZipFile.OpenRead(mod.FilePath);
            var manifest = zip.Entries.FirstOrDefault(e => e.Name.Equals("modinfo.json", StringComparison.OrdinalIgnoreCase));
            if (manifest == null) return null;
            var path = manifest.FullName[..^manifest.Name.Length] + "modicon.png";
            var icon = zip.Entries.FirstOrDefault(e => e.FullName.Equals(path, StringComparison.OrdinalIgnoreCase));
            if (icon == null) return null;
            using var stream = icon.Open();
            using var image = new MemoryStream();
            stream.CopyTo(image);
            image.Position = 0;
            return Bitmap.DecodeToWidth(image, 112);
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
