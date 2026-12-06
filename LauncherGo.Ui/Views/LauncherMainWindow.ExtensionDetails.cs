using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.PluginSdk;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private async Task ShowExtensionDetailsAsync(ExtensionCatalogEntry entry)
    {
        var heading = new StackPanel { Spacing = 4 };
        heading.Children.Add(new SelectableTextBlock { Text = entry.Name, FontSize = 20, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var metadata = L("版本", "Version") + " " + entry.Version;
        if (!string.IsNullOrWhiteSpace(entry.Author)) metadata += "  ·  " + L("作者", "Author") + " " + entry.Author;
        heading.Children.Add(new TextBlock { Text = metadata, Classes = { "extensionMeta" }, TextWrapping = TextWrapping.Wrap });
        var identity = new Grid { ColumnDefinitions = new ColumnDefinitions("52,*"), ColumnSpacing = 14 };
        identity.Children.Add(new ExtensionIcon(entry.Icon, 52) { VerticalAlignment = VerticalAlignment.Top });
        Grid.SetColumn(heading, 1);
        identity.Children.Add(heading);
        var header = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 12), Children = { identity } };
        if (!string.IsNullOrWhiteSpace(entry.Description))
            header.Children.Add(new SelectableTextBlock { Text = entry.Description, TextWrapping = TextWrapping.Wrap });
        header.Children.Add(new SelectableTextBlock { Text = $"{entry.Id}  ·  {entry.Repository}  ·  {entry.Branch}",
            FontSize = 12, Opacity = 0.75, TextWrapping = TextWrapping.Wrap });

        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var tabs = new TabControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var drawer = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        drawer.Children.Add(header);
        DockPanel.SetDock(status, Dock.Top);
        drawer.Children.Add(status);
        drawer.Children.Add(tabs);

        IReadOnlyList<ExtensionCatalogFile> displayed = [];
        void SetFiles(IReadOnlyList<ExtensionCatalogFile> files)
        {
            if (displayed.SequenceEqual(files)) return;
            displayed = files;
            var selected = ((tabs.SelectedItem as TabItem)?.Tag as ExtensionCatalogFile)?.Path;
            var preferredReadme = L("README.md", "README_en.md");
            var orderedFiles = files.OrderByDescending(file =>
                string.Equals(Path.GetFileName(file.Path), preferredReadme, StringComparison.OrdinalIgnoreCase));
            var items = orderedFiles.Select(file =>
            {
                var tab = new TabItem { Header = Path.GetFileName(file.Path), Tag = file, Content = CreateExtensionDocumentView(file) };
                ToolTip.SetTip(tab, file.Path);
                return tab;
            }).ToArray();
            tabs.ItemsSource = items;
            if (items.Length > 0) tabs.SelectedIndex = Math.Max(0, Array.FindIndex(items, item => ((ExtensionCatalogFile)item.Tag!).Path == selected));
        }

        var bundled = _extensions.GetBundledCatalogFiles(entry);
        SetFiles(bundled);
        status.Text = L("正在读取扩展文档…", "Loading extension documents…");
        status.IsVisible = bundled.Count == 0;
        OpenAdministrationDrawer(L("扩展详情", "Extension details"), drawer);

        using var request = CancellationTokenSource.CreateLinkedTokenSource(_networkLifetime.Token);
        void Cancel(object? sender, VisualTreeAttachmentEventArgs args) => request.Cancel();
        drawer.DetachedFromVisualTree += Cancel;
        try
        {
            var result = await _extensions.GetCatalogDocumentsAsync(entry, request.Token);
            if (request.IsCancellationRequested) return;
            var files = result.IsPartial ? result.Files.Concat(bundled).DistinctBy(file => file.Path).ToArray() : result.Files;
            SetFiles(files);
            status.IsVisible = result.IsPartial || files.Count == 0;
            status.Text = result.IsPartial ? L("部分文档暂时无法读取。", "Some documents are unavailable.")
                : L("扩展未提供说明或版权文件。", "No README or license documents are available.");
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (request.IsCancellationRequested) return;
            status.Text = bundled.Count > 0 ? L("在线文档暂不可用，正在显示内置副本。", "Online documents are unavailable. Showing bundled files.")
                : L("暂时无法读取扩展文档。", "Extension documents are unavailable.");
            status.IsVisible = true;
            ToolTip.SetTip(status, ex.Message);
        }
        finally { drawer.DetachedFromVisualTree -= Cancel; }
    }

    private static ScrollViewer CreateExtensionDocumentView(ExtensionCatalogFile file)
    {
        var content = new StackPanel { Spacing = 8, Margin = new Thickness(0, 10, 10, 0) };
        var extension = Path.GetExtension(file.Path);
        if (extension.Equals(".md", StringComparison.OrdinalIgnoreCase) || extension.Equals(".markdown", StringComparison.OrdinalIgnoreCase))
            RenderMarkdown(content, file.Text);
        else
            content.Children.Add(new SelectableTextBlock { Text = file.Text, TextWrapping = TextWrapping.Wrap });
        return new ScrollViewer { Content = content, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
