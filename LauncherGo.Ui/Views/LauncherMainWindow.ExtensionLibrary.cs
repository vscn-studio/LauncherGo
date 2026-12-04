using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using LauncherGo.PluginSdk;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private bool _showAvailableExtensions;
    private ExtensionCatalogResult? _onlineCatalog;
    private CancellationTokenSource? _catalogRequest;

    private async Task ShowAvailableExtensionsAsync(ContentControl host, bool refresh)
    {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(_networkLifetime.Token);
        _catalogRequest = request;
        try
        {
            var fallback = _onlineCatalog?.Entries ?? _extensions.GetBundledCatalog();
            bool fetch = refresh || _onlineCatalog is not { IsPartial: false };
            var panel = new DockPanel();
            var status = LabeledText(fetch ? L("正在更新扩展列表…", "Updating extension list…") : "");
            status.Margin = new Thickness(0, 0, 0, 10);
            status.IsVisible = fetch;
            DockPanel.SetDock(status, Dock.Top);
            panel.Children.Add(status);
            var cards = new UniformGrid { Columns = 1, ColumnSpacing = 12, RowSpacing = 12, VerticalAlignment = VerticalAlignment.Top };
            cards.SizeChanged += (_, e) => cards.Columns = Math.Max(1, (int)((e.NewSize.Width + 12) / 308));
            panel.Children.Add(new ScrollViewer { Content = cards, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            var empty = new TextBlock { Text = L("暂无可安装的扩展", "No extensions available to install"),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            host.Content = new Panel { Children = { panel, empty } };
            void Render(IReadOnlyList<ExtensionCatalogEntry> entries)
            {
                var installed = _extensions.GetInstalled().Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
                cards.Children.Clear();
                foreach (var entry in entries.Where(item => !installed.Contains(item.Id)))
                    cards.Children.Add(CreateExtensionCard(entry));
                empty.IsVisible = cards.Children.Count == 0;
            }
            Render(fallback);
            if (!fetch) return;
            try
            {
                var updated = await _extensions.GetOnlineCatalogAsync(request.Token);
                if (request.IsCancellationRequested) return;
                _onlineCatalog = updated;
                Render(updated.Entries);
                status.Text = L("部分在线清单暂不可用。", "Some online manifests are unavailable.");
                status.IsVisible = updated.IsPartial;
            }
            catch (Exception ex) when (!request.IsCancellationRequested)
            {
                status.Text = _onlineCatalog == null
                    ? L("在线列表暂不可用，正在显示内置列表。", "Online list unavailable. Showing the bundled list.")
                    : L("在线列表暂不可用，正在显示上次获取的列表。", "Online list unavailable. Showing the last loaded list.");
                ToolTip.SetTip(status, ex.Message);
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally { if (_catalogRequest == request) _catalogRequest = null; }
    }

    private Border CreateExtensionCard(ExtensionCatalogEntry entry)
    {
        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("52,*"), ColumnSpacing = 14,
            RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 8 };
        var icon = new ExtensionIcon(entry.Icon, 52) { VerticalAlignment = VerticalAlignment.Top };
        Grid.SetRowSpan(icon, 2);
        layout.Children.Add(icon);
        var name = new TextBlock { Text = entry.Name, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        var meta = LabeledText(string.Join("  ·  ", new[] { entry.Version, entry.Author }.Where(s => !string.IsNullOrWhiteSpace(s))));
        meta.Classes.Add("extensionMeta");
        meta.TextWrapping = TextWrapping.Wrap;
        var heading = new StackPanel { Spacing = 3, Children = { name, meta } };
        Grid.SetColumn(heading, 1);
        layout.Children.Add(heading);
        var description = new TextBlock { Text = entry.Description, TextWrapping = TextWrapping.Wrap };
        Grid.SetRow(description, 1);
        Grid.SetColumn(description, 1);
        layout.Children.Add(description);

        var label = new TextBlock { Text = L("安装", "Install"), VerticalAlignment = VerticalAlignment.Center };
        var install = new Button { Theme = (ControlTheme)this.FindResource("PrimaryActionButton")!,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = {
                new LucideIcon { Kind = LucideIconKind.Download, Size = 15, VerticalAlignment = VerticalAlignment.Center }, label } } };
        AutomationProperties.SetName(install, L("安装", "Install") + " · " + entry.Name);
        var key = "extension:" + entry.Id;
        WatchDownloadButton(install, key, showText: true);
        install.Click += async (_, _) =>
        {
            await RunDownloadAsync(key, entry.Name, _ => _extensions.InstallFromCatalogAsync(entry, _networkLifetime.Token), L("安装中", "Installing"));
            if (_selectedExtensionPage == null && _extensionSection == "library") ShowExtensions();
        };
        var details = new Button { Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = {
            new LucideIcon { Kind = LucideIconKind.Info, Size = 15, VerticalAlignment = VerticalAlignment.Center },
            new TextBlock { Text = L("详情", "Details"), VerticalAlignment = VerticalAlignment.Center } } } };
        AutomationProperties.SetName(details, L("详情", "Details") + " · " + entry.Name);
        details.Click += async (_, _) => await ShowExtensionDetailsAsync(entry);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right, Children = { details, install } };
        Grid.SetRow(actions, 2);
        Grid.SetColumnSpan(actions, 2);
        layout.Children.Add(actions);
        return new Border { Classes = { "extensionCard" }, Child = layout };
    }
}
