using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Xunit;

namespace LauncherGo.Tests;

public sealed class ToolTipTypographyTests
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App.App>()
        .UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    [Fact]
    public async Task StatusDetailsAndButtonHintsRenderTheSameTextAtTheSameSize()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            const string firstLine = "服务器 CPU 12%";
            var status = new TextBlock { Text = "CPU 12%", FontSize = 11, LineHeight = 16, MaxLines = 1 };
            ButtonToolTips.SetCustomTip(status, firstLine + "\n服务器 RAM 256 MB");
            var button = new Button { Content = new Border(), FontSize = 11 };
            AutomationProperties.SetName(button, firstLine);
            var headerButton = new Button { Content = new Border() };
            AutomationProperties.SetName(headerButton, firstLine);
            var header = new Grid { Classes = { "profileHeader" }, Children = { headerButton } };
            var scaled = new LayoutTransformControl { Child = new StackPanel { Children = { status, button, header } } };
            var window = new Window { Width = 600, Height = 400, Content = scaled };
            window.Styles.Add(new Style(s => s.OfType<Grid>().Class("profileHeader").Descendant().OfType<TextBlock>())
                { Setters = { new Setter(TextBlock.FontSizeProperty, 13d) } });
            window.Show();
            try
            {
                foreach (var (size, scale) in new[] { (14, 100), (18, 125), (14, 75), (22, 150) })
                {
                    LauncherAppearance.Apply(new LauncherPreferences { Appearance = new() { FontSize = size, InterfaceScale = scale } });
                    scaled.LayoutTransform = new ScaleTransform(scale / 100d, scale / 100d);
                    window.UpdateLayout();
                    var expectedSize = size * scale / 100d;
                    var statusHeight = LineHeight(status, expectedSize, 2);
                    Assert.Equal(statusHeight, LineHeight(button, expectedSize, 1), 2);
                    Assert.Equal(statusHeight, LineHeight(headerButton, expectedSize, 1), 2);
                }
            }
            finally { window.Close(); }

            double LineHeight(Control owner, double expectedSize, int minimumLines)
            {
                ToolTip.SetIsOpen(owner, true);
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    var tip = Assert.Single(window.GetVisualDescendants().OfType<ToolTip>());
                    var text = Assert.Single(tip.GetVisualDescendants().OfType<TextBlock>(),
                        b => b.Text?.StartsWith(firstLine, StringComparison.Ordinal) == true);
                    Assert.Equal(window.FindResource("LauncherUiFont"), text.FontFamily);
                    Assert.True(text.TextLayout.TextLines.Count >= minimumLines);
                    Assert.DoesNotContain(text.TextLayout.TextLines, line => line.HasCollapsed);
                    var first = text.TextLayout.TextLines[0];
                    var runs = first.TextRuns.OfType<ShapedTextRun>().ToArray();
                    Assert.NotEmpty(runs);
                    var transform = text.TransformToVisual(window)!.Value;
                    Assert.All(runs, run => Assert.Equal(expectedSize, run.GlyphRun.FontRenderingEmSize * transform.M22, 2));
                    Assert.True(first.Height >= expectedSize);
                    return first.Height;
                }
                finally { ToolTip.SetIsOpen(owner, false); }
            }
        }, CancellationToken.None);
    }
}
