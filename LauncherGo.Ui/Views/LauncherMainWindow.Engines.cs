using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.PluginSdk;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private IStratumService Stratum => ServiceLocator.GetRequiredService<IStratumService>();
    private IReadOnlyList<StratumBuildInfo> _stratumBuilds = [];

    private string EngineLabel(InstanceProfile profile) => profile.Engine == ServerEngine.Stratum
        ? "Stratum " + profile.StratumBuild : L("原版 ", "Vanilla ") + profile.Version;

    private void RefreshCreateVersions()
    {
        var selected = InstalledVersionsComboBox.SelectedItem as string;
        var versions = CreateEngine.SelectedIndex == 1 ? _stratumBuilds.Select(b => b.Build).ToArray()
            : _profileService.GetInstalledVersions();
        InstalledVersionsComboBox.ItemsSource = versions;
        InstalledVersionsComboBox.SelectedItem = versions.FirstOrDefault(v => v == selected) ?? versions.FirstOrDefault();
    }

    private void OnCreateEngineChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (InstalledVersionsComboBox != null) RefreshCreateVersions();
    }

    private (ServerEngine Engine, string Version, string Build) SelectedCreateVersion()
    {
        var version = InstalledVersionsComboBox.SelectedItem as string ?? "";
        if (CreateEngine.SelectedIndex != 1) return (ServerEngine.Vanilla, version, "");
        var selected = _stratumBuilds.FirstOrDefault(b => b.Build == version);
        return (ServerEngine.Stratum, selected?.BaseVersion ?? "", selected?.Build ?? "");
    }

    private async void OnInstallStratumZip(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = L("导入 Stratum 发行包", "Import Stratum release"), FileTypeFilter = [new("Stratum ZIP") { Patterns = ["*.zip"] }]
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } file) await InstallStratum(file);
    }

    private async void OnInstallStratumFolder(object? sender, RoutedEventArgs e)
    {
        var result = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            { Title = L("选择 Stratum 发行目录或源码目录", "Select a Stratum release folder or source checkout") });
        if (result.FirstOrDefault()?.TryGetLocalPath() is { } path) await InstallStratum(path);
    }

    private Task InstallStratum(string source) => RunDownloadAsync(StratumImportKey, "Stratum · " + Path.GetFileName(Path.TrimEndingDirectorySeparator(source)), async progress =>
    {
        await Task.Run(() => Stratum.InstallAsync(source, _networkLifetime.Token, progress));
        RefreshVersions();
    }, L("导入中", "Importing"));

    private sealed record EngineOption(ServerEngine Engine, string Version, string Build, string Label)
    {
        public override string ToString() => Label;
    }

    private void OpenEngineSettings(InstanceProfile profile)
    {
        bool Compatible(ServerEngine engine, string version) => engine == profile.Engine || profile.Version.Length == 0 || profile.Version == version;
        var choices = _profileService.GetInstalledVersions().Where(v => Compatible(ServerEngine.Vanilla, v))
            .Select(v => new EngineOption(ServerEngine.Vanilla, v, "", L("原版 ", "Vanilla ") + v))
            .Concat(Stratum.GetBuilds().Where(b => Compatible(ServerEngine.Stratum, b.BaseVersion))
                .Select(b => new EngineOption(ServerEngine.Stratum, b.BaseVersion, b.Build, "Stratum " + b.Build))).ToList();
        var current = new EngineOption(profile.Engine, profile.Version, profile.StratumBuild, EngineLabel(profile));
        if (!choices.Contains(current)) choices.Insert(0, current);
        var name = new TextBox { Text = profile.Name };
        var running = _serverProcessService.GetCurrentStatus(profile.Id).IsRunning;
        var selector = new ComboBox { ItemsSource = choices, SelectedItem = current, HorizontalAlignment = HorizontalAlignment.Stretch, IsEnabled = !running };
        var banner = DetailSwitch(profile.HideStratumBanner, L("隐藏 Stratum 启动横幅", "Hide Stratum startup banner"));
        var bannerRow = ExtensionLayout.Caption(L("隐藏启动横幅", "Hide startup banner"), banner);
        banner.IsEnabled = !running;
        var versionWarning = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap, Text = L(
            "更改游戏版本前请备份存档。", "Back up the world before changing its game version.") };
        var apply = new Button { Content = L("应用", "Apply") };
        void Update()
        {
            var next = selector.SelectedItem as EngineOption;
            bannerRow.IsVisible = next?.Engine == ServerEngine.Stratum;
            versionWarning.IsVisible = next != null && next.Version != profile.Version;
            apply.IsEnabled = !string.IsNullOrWhiteSpace(name.Text) && next != null && (name.Text.Trim() != profile.Name ||
                next != current || bannerRow.IsVisible && banner.IsChecked != profile.HideStratumBanner);
        }
        name.TextChanged += (_, _) => Update();
        selector.SelectionChanged += (_, _) => Update();
        banner.IsCheckedChanged += (_, _) => Update();
        apply.Click += async (_, _) =>
        {
            if (selector.SelectedItem is not EngineOption next) return;
            var hide = next.Engine == ServerEngine.Stratum && banner.IsChecked == true;
            await RunAction(L("实例设置", "Instance settings"), async () =>
            {
                var updated = await Stratum.SwitchAsync(profile.Id, next.Engine, next.Version, next.Build, hide, _networkLifetime.Token, name.Text?.Trim());
                RefreshProfiles(updated.Id);
                CloseAdministrationDrawer();
            }, apply);
        };
        var content = ExtensionLayout.Page(ExtensionLayout.Caption(L("实例名称", "Instance name"), name),
            ExtensionLayout.Caption(L("服务端类型与构建", "Server engine and build"), selector), bannerRow, versionWarning,
            new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap, Text = L(
                "更改服务端需先停服。切换原版与 Stratum 时，两个构建的基础游戏版本须一致。",
                "Stop the instance to change the server. Switching between vanilla and Stratum requires the same base game version.") });
        OpenAdministrationDrawer(L("实例设置", "Instance settings") + " · " + profile.Name, content, apply);
        Update();
    }
}
