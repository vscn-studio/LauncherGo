using Avalonia.Controls;
using Avalonia.Interactivity;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private enum InstanceSection { Mods, Saves, Configuration }

    private readonly Dictionary<InstanceSection, DetailLayout> _instanceTableLayouts = new()
    {
        [InstanceSection.Mods] = new() { Hidden = { 4, 5, 6, 8 } }, // Added, updated, size, dependencies
        [InstanceSection.Saves] = new() { Hidden = { 3 } },         // Created
        [InstanceSection.Configuration] = new() { Hidden = { 1 } } // Created
    };
    // Historical inventories contain name, ID and version. Disk-only columns remain available in the column menu.
    private readonly DetailLayout _modComparisonLayout = new() { Hidden = { 4, 5, 6, 7, 8, 9 } };

    private sealed class InstancePage(InstanceProfile profile, InstanceSection section, DetailLayout tableLayout)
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
        public bool OpeningEditor { get; set; }
        public SaveEditorView? Editor { get; set; }
        public IReadOnlyList<ModEntry> Mods { get; set; } = [];
        public bool ComparingMods { get; set; }
        public bool SettingModTimes { get; set; }
        public long? FromPeriod { get; set; }
        public long ToPeriod { get; set; }
        public int ComparisonRequest { get; set; }
        public IReadOnlyList<ModVersionPeriod> ModPeriods { get; set; } = [];
        public IReadOnlyList<ModVersionDifference> ModDifferences { get; set; } = [];
        public InstanceModChecks? ModChecks { get; set; }
        public Action<ModUpdateCheckCacheEntry?>? ModCheckChanged { get; set; }
        public Dictionary<(string Id, string Version), List<Action<ModUpdateCheckCacheEntry?>>> ModRows { get; } = [];
        public IReadOnlyList<SaveFileEntry> Saves { get; set; } = [];
        public DetailLayout TableLayout { get; } = tableLayout;
        public HashSet<string> SelectedFiles { get; } = new(StringComparer.OrdinalIgnoreCase);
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
        var page = _instancePage = new InstancePage(profile, section, _instanceTableLayouts[section]);
        if (section == InstanceSection.Mods)
        {
            AttachModChecks(page);
            SetModTimeChoices(page);
        }
        InstanceContentTitle.Text = profile.Name;
        UpdateInstancePageLabels(page);
        InstancesPage.IsVisible = false;
        InstanceContentPage.IsVisible = true;
        InstanceConfigPage.IsVisible = section == InstanceSection.Configuration;
        InstanceFilesPage.IsVisible = !InstanceConfigPage.IsVisible;
        ModCompareButton.IsVisible = section == InstanceSection.Mods;
        ModCompareButton.Classes.Set("active", false);
        ModCompareBar.IsVisible = false;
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

    private async Task OpenSaveEditor(InstancePage page, SaveFileEntry entry)
    {
        if (_instancePage != page || page.Editor != null || page.OpeningEditor) return;
        page.OpeningEditor = true;
        try
        {
            var confirmed = await ConfirmationWindow.Ask(this, _localization["SaveIdeOpenWarning"],
                _localization.Format("SaveIdeOpenWarningBody", entry.FileName), _localization["SaveIdeOpenReadOnly"]);
            if (!confirmed || _instancePage != page) return;
        }
        finally { page.OpeningEditor = false; }
        var profile = page.Profile;
        var session = new LauncherGo.SaveEditor.SaveSession(entry.FullPath, profile.DirectoryPath,
            () => IsActiveSave(profile, entry.FullPath) && _serverProcessService.GetCurrentStatus(profile.Id).IsRunning);
        var editor = new SaveEditorView(this, session, profile.Name, _localization,
            () => OnCloseInstanceContent(null, new RoutedEventArgs()),
            () => OpenInstancePage(profile, InstanceSection.Saves));
        page.Editor = editor;
        if (!_sidebarCollapsed) { page.RestoreSidebarOnLeave = true; SetSidebarCollapsed(true); }
        InstanceBreadcrumb.IsVisible = InstanceFilesPage.IsVisible = false;
        SaveEditorHost.Content = editor;
        SaveEditorHost.IsVisible = true;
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
        if (page.ModChecks != null) page.ModChecks.Changed -= page.ModCheckChanged;
        page.Editor?.Close();
        SaveEditorHost.Content = null;
        SaveEditorHost.IsVisible = false;
        InstanceBreadcrumb.IsVisible = true;
        page.Lifetime.Cancel();
        page.Lifetime.Dispose();
        CloseInstanceDrawers();
        if (page.RestoreSidebarOnLeave) SetSidebarCollapsed(false);
        SetConfigForm(null);
        ConfigSectionTitle.IsVisible = false;
        InstanceFilesTableHost.Content = ConfigFormHost.Content = null;
        InstanceContentPage.IsVisible = false;
        InstancesPage.IsVisible = true;
    }

    private async Task ReadInstancePage(InstancePage page)
    {
        if (_instancePage != page || page.Editor != null) return;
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
                if (_instancePage != page || request != page.ReadNumber) return;
                if (page.Section == InstanceSection.Mods)
                {
                    if (page.ComparingMods && page.ToPeriod != 0)
                    {
                        await ReadModComparison(page, refreshTimes: true);
                        return;
                    }
                    var checks = page.ModChecks!.LoadAsync();
                    var mods = await Task.Run(() => _mods.GetModsAsync(page.Profile, token), token);
                    await checks;
                    if (_instancePage != page || request != page.ReadNumber) return;
                    page.Mods = mods;
                    page.SelectedFiles.IntersectWith(mods.Select(m => m.FilePath));
                    if (page.ComparingMods) await ReadModComparison(page, refreshTimes: true);
                    else RenderMods(page);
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
                    if (_instancePage != page || request != page.ReadNumber) return;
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
            if (_instancePage == page) UpdateConfigActions();
        }
    }

    private async Task ChangeInstancePage(InstancePage page, Func<Task> change, bool reloadOnFailure = true)
    {
        if (_instancePage != page || page.Writing) return;
        var gate = InstanceGate(page.Profile);
        var token = page.Lifetime.Token;
        page.Writing = true;
        UpdateConfigActions();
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
                UpdateConfigActions();
            }
        }
    }
}
