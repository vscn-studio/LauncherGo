using Avalonia.Controls;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private sealed class InstancePage(InstanceProfile profile, bool showsMods)
    {
        public InstanceProfile Profile { get; } = profile;
        public bool ShowsMods { get; } = showsMods;
        public CancellationTokenSource Lifetime { get; } = new();
        public int ReadNumber { get; set; }
        public bool Writing { get; set; }
        public string? ConfigCategory { get; set; }
        public IReadOnlyList<ModEntry> Mods { get; set; } = [];
        public DetailLayout ModLayout { get; } = new();
        public HashSet<string> SelectedMods { get; } = new(StringComparer.OrdinalIgnoreCase);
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

    private async Task OpenInstancePage(InstanceProfile profile, bool mods)
    {
        LeaveInstancePage();
        var page = _instancePage = new InstancePage(profile, mods);
        InstanceContentTitle.Text = profile.Name;
        InstanceSectionTitle.Text = (string?)Resources[mods ? "ShellMods" : "ShellConfiguration"];
        InstancesPage.IsVisible = false;
        InstanceContentPage.IsVisible = true;
        InstanceModsPage.IsVisible = mods;
        InstanceConfigPage.IsVisible = !mods;
        InstanceModsPage.IsEnabled = InstanceConfigPage.IsEnabled = ModDetailOverlay.IsEnabled = true;
        SaveConfigButton.IsEnabled = false;
        ModSearch.Clear();
        ConfigSearch.Clear();
        ConfigPathText.Text = Path.Combine(profile.DirectoryPath, "serverconfig.json");
        ConfigFolderButton.Tag = profile.DirectoryPath;
        await ReadInstancePage(page);
    }

    private void LeaveInstancePage()
    {
        if (_instancePage is not { } page) return;
        _instancePage = null;
        page.Lifetime.Cancel();
        page.Lifetime.Dispose();
        CloseModDetails();
        _configForm = null;
        ConfigCategory.ItemsSource = null;
        ModTableHost.Content = ConfigFormHost.Content = null;
        InstanceContentPage.IsVisible = false;
        InstancesPage.IsVisible = true;
    }

    private async Task ReadInstancePage(InstancePage page)
    {
        if (_instancePage != page) return;
        var token = page.Lifetime.Token;
        int request = ++page.ReadNumber;
        var gate = InstanceGate(page.Profile);
        var host = page.ShowsMods ? ModTableHost : ConfigFormHost;
        if (host.Content == null) host.Content = CreateProfileText(L("加载中…", "Loading…"));
        try
        {
            await gate.WaitAsync(token);
            try
            {
                if (page.ShowsMods)
                {
                    var mods = await Task.Run(() => _mods.GetModsAsync(page.Profile, token), token);
                    if (_instancePage != page || request != page.ReadNumber) return;
                    page.Mods = mods;
                    page.SelectedMods.IntersectWith(mods.Select(m => m.FilePath));
                    RenderMods(page);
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
            if (!page.ShowsMods) _configForm = null;
            else page.Mods = [];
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
        InstanceModsPage.IsEnabled = InstanceConfigPage.IsEnabled = ModDetailOverlay.IsEnabled = false;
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
                if (changed && page.ShowsMods) CloseModDetails();
                if (changed || reloadOnFailure) await ReadInstancePage(page);
                if (_instancePage == page)
                    InstanceModsPage.IsEnabled = InstanceConfigPage.IsEnabled = ModDetailOverlay.IsEnabled = true;
            }
        }
    }
}
