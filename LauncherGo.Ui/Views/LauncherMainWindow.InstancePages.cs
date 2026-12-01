using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private enum InstanceSection { Mods, Saves, Configuration }

    private sealed class InstancePage(InstanceProfile profile, InstanceSection section)
    {
        public InstanceProfile Profile { get; } = profile;
        public InstanceSection Section { get; } = section;
        public CancellationTokenSource Lifetime { get; } = new();
        public int ReadNumber { get; set; }
        public bool Writing { get; set; }
        public string? ConfigCategory { get; set; }
        public bool ConfigCategoryChosenForSearch { get; set; }
        public bool ShowConfigValues { get; set; } = true;
        public bool RestoreSidebarOnLeave { get; set; }
        public IReadOnlyList<ModEntry> Mods { get; set; } = [];
        public Dictionary<string, Bitmap> ModIcons { get; set; } = [];
        public bool CheckingVersions { get; set; }
        public IReadOnlyList<SaveFileEntry> Saves { get; set; } = [];
        public DetailLayout TableLayout { get; } = new();
        public HashSet<string> SelectedFiles { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<(string File, string Version), ModUpdateCheckResult?> VersionChecks { get; } = [];
    }

    private InstancePage? _instancePage;
    private readonly Dictionary<string, SemaphoreSlim> _instanceGates = new(StringComparer.OrdinalIgnoreCase);

    private SemaphoreSlim InstanceGate(InstanceProfile profile)
    {
        if (!_instanceGates.TryGetValue(profile.Id, out var gate))
            _instanceGates.Add(profile.Id, gate = new SemaphoreSlim(1, 1));
        return gate;
    }

    private async Task OpenInstancePage(InstanceProfile profile, InstanceSection section)
    {
        LeaveInstancePage();
        var page = _instancePage = new InstancePage(profile, section);
        InstanceContentTitle.Text = profile.Name;
        UpdateInstancePageLabels(page);
        InstancesPage.IsVisible = false;
        InstanceContentPage.IsVisible = true;
        InstanceConfigPage.IsVisible = section == InstanceSection.Configuration;
        InstanceFilesPage.IsVisible = !InstanceConfigPage.IsVisible;
        ImportModsButton.IsVisible = CheckModVersionsButton.IsVisible = section == InstanceSection.Mods;
        UpdateModCheckButton(page);
        ImportSaveButton.IsVisible = section == InstanceSection.Saves;
        if (section == InstanceSection.Configuration && !_sidebarCollapsed)
        {
            page.RestoreSidebarOnLeave = true;
            SetSidebarCollapsed(true);
        }
        InstanceFilesPage.IsEnabled = InstanceConfigPage.IsEnabled = ModDetailOverlay.IsEnabled = true;
        SaveConfigButton.IsEnabled = false;
        InstanceFileSearch.Clear();
        InstanceFilesScroll.ScrollToHome();
        ConfigSearch.Clear();
        ConfigPathText.Text = Path.Combine(profile.DirectoryPath, "serverconfig.json");
        ConfigFolderButton.Tag = profile.DirectoryPath;
        await ReadInstancePage(page);
    }

    private void UpdateInstancePageLabels(InstancePage page)
    {
        InstanceSectionTitle.Text = (string?)Resources["Shell" + page.Section];
        InstanceFileSearch.PlaceholderText = (string?)Resources[page.Section == InstanceSection.Saves ? "ShellSearchSaves" : "ShellSearchMods"];
    }

    private void OnInstanceFileSearch(object? sender, TextChangedEventArgs e)
    {
        if (_instancePage is { } page && InstanceFilesTableHost.Content is Grid)
            RenderInstanceFiles(page);
    }

    private void RenderInstanceFiles(InstancePage page)
    {
        if (page.Section == InstanceSection.Saves) RenderSaves(page);
        else if (page.Section == InstanceSection.Mods) RenderMods(page);
    }

    private async void OnRefreshInstancePage(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is { } page) await ReadInstancePage(page);
    }

    private void LeaveInstancePage()
    {
        if (_instancePage is not { } page) return;
        _instancePage = null;
        page.Lifetime.Cancel();
        page.Lifetime.Dispose();
        foreach (var icon in page.ModIcons.Values) icon.Dispose();
        page.ModIcons.Clear();
        CloseModDetails();
        if (page.RestoreSidebarOnLeave) SetSidebarCollapsed(false);
        SetConfigForm(null);
        ConfigSectionTitle.IsVisible = false;
        InstanceFilesTableHost.Content = ConfigFormHost.Content = null;
        InstanceContentPage.IsVisible = false;
        InstancesPage.IsVisible = true;
    }

    private async Task ReadInstancePage(InstancePage page)
    {
        if (_instancePage != page) return;
        var token = page.Lifetime.Token;
        int request = ++page.ReadNumber;
        var gate = InstanceGate(page.Profile);
        var host = page.Section == InstanceSection.Configuration ? ConfigFormHost : InstanceFilesTableHost;
        if (host.Content == null) host.Content = CreateProfileText(L("加载中…", "Loading…"));
        try
        {
            await gate.WaitAsync(token);
            try
            {
                if (page.Section == InstanceSection.Mods)
                {
                    var mods = await Task.Run(() => _mods.GetModsAsync(page.Profile, token), token);
                    var icons = await Task.Run(() => LoadModIcons(mods, token), token);
                    if (_instancePage != page || request != page.ReadNumber)
                    {
                        foreach (var icon in icons.Values) icon.Dispose();
                        return;
                    }
                    foreach (var icon in page.ModIcons.Values) icon.Dispose();
                    page.ModIcons = icons;
                    page.Mods = mods;
                    page.SelectedFiles.IntersectWith(mods.Select(m => m.FilePath));
                    RenderMods(page);
                }
                else if (page.Section == InstanceSection.Saves)
                {
                    var entries = await Task.Run(() => _saves.GetSavesAsync(page.Profile, token), token);
                    if (_instancePage != page || request != page.ReadNumber) return;
                    page.Saves = entries.Where(entry => entry.Exists).ToArray();
                    page.SelectedFiles.IntersectWith(page.Saves.Select(entry => entry.FullPath));
                    RenderSaves(page);
                }
                else
                {
                    var data = await LoadConfigData(page.Profile, token);
                    if (_instancePage != page || request != page.ReadNumber)
                    {
                        data.Dispose();
                        return;
                    }
                    BuildConfigForm(page, data);
                }
            }
            finally { gate.Release(); }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (_instancePage != page || request != page.ReadNumber) return;
            host.Content = new TextBlock { Text = ex.Message, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
            if (page.Section == InstanceSection.Configuration)
            {
                SetConfigForm(null);
                ConfigSectionTitle.IsVisible = false;
            }
            Report(L("错误", "Error"), ex.Message);
        }
        finally
        {
            if (_instancePage == page) SaveConfigButton.IsEnabled = _configForm != null && !page.Writing;
        }
    }

    private async Task ChangeInstancePage(InstancePage page, Func<Task> change, bool reloadOnFailure = true)
    {
        if (_instancePage != page || page.Writing) return;
        var gate = InstanceGate(page.Profile);
        var token = page.Lifetime.Token;
        page.Writing = true;
        InstanceFilesPage.IsEnabled = InstanceConfigPage.IsEnabled = ModDetailOverlay.IsEnabled = false;
        bool changed = false;
        try
        {
            await gate.WaitAsync(token);
            try
            {
                token.ThrowIfCancellationRequested();
                await change();
                changed = true;
            }
            finally { gate.Release(); }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            page.Writing = false;
            if (_instancePage == page)
            {
                if (changed && page.Section == InstanceSection.Mods) CloseModDetails();
                if (changed || reloadOnFailure) await ReadInstancePage(page);
                if (_instancePage == page)
                    InstanceFilesPage.IsEnabled = InstanceConfigPage.IsEnabled = ModDetailOverlay.IsEnabled = true;
            }
        }
    }
}
