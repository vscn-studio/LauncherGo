using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Ui.Controls;
using LauncherGo.Ui.Views;
using Xunit;

namespace LauncherGo.Tests;

[Collection("Localization")]
public sealed class InstanceTableMemoryTests
{
    [Fact]
    public async Task ReplacedAndClosedSelectionTablesAreCollectedWhileWindowStaysOpen()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var host = new ContentControl();
            var window = new Window { Width = 600, Height = 400, Content = new ScrollViewer { Content = host } };
            window.Show();
            try
            {
                var tables = new List<WeakReference>();
                for (int i = 0; i < 10; i++)
                {
                    tables.Add(ShowTable(window, host));
                    tables.Add(ShowTable(window, host));
                    host.Content = null;
                    window.UpdateLayout();
                    AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
                    Dispatcher.UIThread.RunJobs();
                }

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Assert.Equal(0, tables.Count(table => table.IsAlive));
            }
            finally { window.Close(); }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task KeyboardFocusHintTracksAppearanceWhileCheckBoxIsFocused()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(() =>
        {
            var original = LauncherAppearance.Current;
            var box = new CheckBox();
            var window = new Window { Content = box };
            window.Show();
            try
            {
                Assert.True(box.Focus(NavigationMethod.Tab));
                foreach (var enabled in new[] { true, false, true })
                {
                    LauncherAppearance.Apply(new() { Appearance = original with { StrongFocus = enabled } });
                    window.UpdateLayout();
                    var layer = AdornerLayer.GetAdornerLayer(box)!;
                    Assert.Equal(enabled, layer.Children.OfType<Border>().Any(b => b.IsVisible));
                }
            }
            finally
            {
                window.Close();
                LauncherAppearance.Apply(new() { Appearance = original });
            }
        }, CancellationToken.None);
    }

    // Keep the JIT from extending the lifetime of the last table into the GC check.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowTable(Window window, ContentControl host)
    {
        var table = LauncherMainWindow.CreateMetricTable("Sort", (new CheckBox { IsChecked = null }, 40), ("Name", 180));
        for (int i = 0; i < 4; i++)
            LauncherMainWindow.AddDetailRow(table, new CheckBox { IsChecked = i == 0 }, $"Mod {i}");
        host.Content = table;
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(5, table.GetVisualDescendants().OfType<CheckBox>().Count());
        return new WeakReference(table);
    }
}
