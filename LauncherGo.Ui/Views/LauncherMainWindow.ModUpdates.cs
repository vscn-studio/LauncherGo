using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private async Task OpenModUpdate(InstancePage page, ModEntry mod, ModRelease? preferredRelease = null,
        string? replaceVersion = null, bool replacing = false)
    {
        if (_instancePage != page) return;
        var icon = new Image { Stretch = Stretch.Uniform };
        var fallback = new LucideIcon { Kind = LucideIconKind.Puzzle, Size = 32 };
        var identity = new Grid { ColumnDefinitions = new ColumnDefinitions("56,*"), ColumnSpacing = 12 };
        identity.Children.Add(new Panel { Width = 56, Height = 56, Children = { fallback, icon } });
        var heading = new StackPanel { Spacing = 4, Children =
        {
            new SelectableTextBlock { Text = mod.Name, FontSize = 20, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            new SelectableTextBlock { Text = $"{mod.ModId}  ·  {ModSide(mod)}", TextWrapping = TextWrapping.Wrap, Opacity = 0.75 }
        } };
        Grid.SetColumn(heading, 1);
        identity.Children.Add(heading);

        var versions = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, MinWidth = 0, IsEnabled = false };
        AutomationProperties.SetName(versions, L("目标模组版本", "Target mod version"));
        var installHost = new ContentControl();
        var selection = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto"), ColumnSpacing = 10 };
        selection.Children.Add(new SelectableTextBlock { Text = mod.Version, VerticalAlignment = VerticalAlignment.Center });
        var arrow = new LucideIcon { Kind = LucideIconKind.ArrowRight, Size = 18, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(arrow, 1);
        Grid.SetColumn(versions, 2);
        Grid.SetColumn(installHost, 3);
        selection.Children.Add(arrow);
        selection.Children.Add(versions);
        selection.Children.Add(installHost);

        var metadata = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        var changelog = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        var notes = new ScrollViewer { Content = changelog, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var status = new TextBlock { Text = L("正在获取版本…", "Loading releases…"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        var drawer = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,*"), RowSpacing = 12 };
        var sources = new DockPanel { LastChildFill = true };
        if (replacing && replaceVersion != null && !replaceVersion.Equals(mod.Version, StringComparison.OrdinalIgnoreCase))
        {
            string label = string.Format(L("从本地 ZIP 安装 {0}…", "Install {0} from a local ZIP…"), replaceVersion);
            var local = new Button { Content = label, Margin = new Thickness(8, 0, 0, 0) };
            local.Click += async (_, _) => await RunAction(label, async () =>
            {
                if (_instancePage != page || page.Writing) return;
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = label,
                    FileTypeFilter = [new("ZIP") { Patterns = ["*.zip"] }] });
                if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path || _instancePage != page ||
                    page.Writing || AdministrationDrawerContent.Content != drawer) return;
                var token = page.Lifetime.Token;
                await ChangeInstancePage(page, () => Task.Run(() => _mods.ReplaceModFromZipAsync(page.Profile, mod, path, replaceVersion, token), token));
                if (AdministrationDrawerContent.Content == drawer) CloseAdministrationDrawer();
            }, local);
            DockPanel.SetDock(local, Dock.Right);
            sources.Children.Add(local);
        }
        sources.Children.Add(status);
        Control[] sections = [identity, selection, sources, metadata,
            new TextBlock { Text = L("更新日志", "Changelog"), FontWeight = FontWeight.SemiBold }, notes];
        for (var row = 0; row < sections.Length; row++)
        {
            Grid.SetRow(sections[row], row);
            drawer.Children.Add(sections[row]);
        }
        OpenAdministrationDrawer(replacing ? L("替换版本", "Replace version") : L("更新模组", "Update mod"), drawer);

        using var load = CancellationTokenSource.CreateLinkedTokenSource(page.Lifetime.Token);
        void Cancel(object? sender, VisualTreeAttachmentEventArgs args) => load.Cancel();
        drawer.DetachedFromVisualTree += Cancel;
        Bitmap? bitmap = null;
        icon.DetachedFromVisualTree += (_, _) => { icon.Source = null; bitmap?.Dispose(); bitmap = null; };
        try
        {
            var result = await page.ModChecks!.ReleasesAsync(mod, load.Token);
            if (load.IsCancellationRequested || AdministrationDrawerContent.Content != drawer) return;
            var duplicateVersions = result.Releases.GroupBy(release => release.Version, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var choices = result.Releases.Select(release => new ComboBoxItem { Tag = release,
                Content = duplicateVersions.Contains(release.Version) ? $"{release.Version} · {release.FileName}" : release.Version }).ToArray();
            versions.ItemsSource = choices;
            var installedReleases = replacing ? ModRelease.ForVersion(result.Releases, mod.Version) : [];
            versions.IsEnabled = choices.Length > 0;
            status.IsVisible = choices.Length == 0;
            status.Text = L("暂无可用版本", "No releases available");
            versions.SelectionChanged += (_, _) =>
            {
                if (versions.SelectedItem is not ComboBoxItem { Tag: ModRelease release }) return;
                status.IsVisible = false;
                notes.ScrollToHome();
                metadata.Text = string.Join(Environment.NewLine,
                    L("兼容游戏版本", "Compatible game versions") + "  " + (release.GameVersions.Count > 0
                        ? string.Join(", ", release.GameVersions) : L("作者未标注", "Not specified by the author")),
                    L("发布时间", "Released") + "  " + (release.Created.Length > 0 ? release.Created : "—"),
                    L("文件", "File") + "  " + (release.FileName.Length > 0 ? release.FileName : "—"));
                changelog.Text = release.Changelog.Length > 0 ? release.Changelog : L("作者未提供更新日志。", "The author has not provided a changelog.");
                var installed = replacing ? installedReleases.Contains(release) : release.IsInstalledVersion ||
                    string.Equals(release.Version, mod.Version, StringComparison.OrdinalIgnoreCase);
                var install = ModDownloadButton(page, mod, release.Version, release.DownloadUrl, !installed,
                    LucideIconKind.Download, installed ? L("已安装", "Installed") : L("安装此版本", "Install version"), showText: true,
                    completed: () => { if (AdministrationDrawerContent.Content == drawer) CloseAdministrationDrawer(); });
                install.Theme = (ControlTheme)this.FindResource("PrimaryActionButton")!;
                install.MinWidth = 92;
                install.Height = 32;
                installHost.Content = install;
            };
            if (replacing)
            {
                var targets = ModRelease.ForVersion(result.Releases, replaceVersion);
                versions.SelectedItem = targets.Length == 1 ? choices.First(c => ReferenceEquals(c.Tag, targets[0])) : null;
                if (versions.SelectedItem == null && (choices.Length > 0 || replaceVersion != null))
                {
                    status.IsVisible = true;
                    status.Text = replaceVersion == null ? L("请选择要安装的版本。", "Choose a version to install.") :
                        targets.Length == 0 ? string.Format(L("ModDB 未提供历史版本 {0}。", "ModDB does not list version {0}."), replaceVersion) :
                        string.Format(L("历史版本 {0} 有多个发布文件，请选择对应文件。", "Version {0} has multiple releases. Choose the matching file."), replaceVersion);
                }
            }
            else
            {
                var selected = preferredRelease ?? result.Releases.FirstOrDefault(release => release.Version == result.LatestVersion && release.DownloadUrl == result.DownloadUrl);
                versions.SelectedItem = choices.FirstOrDefault(choice => choice.Tag is ModRelease release &&
                    release.Version == selected?.Version && release.DownloadUrl == selected?.DownloadUrl) ?? choices.FirstOrDefault();
            }

            if (mod.IconAssetPath is { } asset)
            {
                var loaded = await Task.Run(() => ReadModIcon(mod.FilePath, 112, asset), load.Token);
                if (load.IsCancellationRequested || AdministrationDrawerContent.Content != drawer) { loaded?.Dispose(); return; }
                bitmap = loaded;
                icon.Source = loaded;
                fallback.IsVisible = loaded == null;
            }
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (load.IsCancellationRequested || AdministrationDrawerContent.Content != drawer) return;
            status.IsVisible = true;
            status.Text = L("版本加载失败", "Release lookup failed") + " · " + ex.Message;
        }
        finally { drawer.DetachedFromVisualTree -= Cancel; }
    }
}
