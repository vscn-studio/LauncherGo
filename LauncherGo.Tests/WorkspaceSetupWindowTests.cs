using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Abstractions.Services;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui;
using LauncherGo.Ui.Controls;
using LauncherGo.Ui.Services.I18n;
using LauncherGo.Ui.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace LauncherGo.Tests;

[Collection("Localization")]
public sealed class WorkspaceSetupWindowTests
{
    static WorkspaceSetupWindowTests()
    {
        ServiceLocator.Host = new HostBuilder()
            .ConfigureServices(services => services.AddSingleton<ILocalizationService, LocalizationService>()).Build();
    }

    [Fact]
    public async Task FirstLaunchPreviewsSettingsValidatesWorkspaceAndDownloadsBeforeFinishing()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(async () =>
        {
            var root = Directory.CreateTempSubdirectory("launchergo-guide-");
            var language = new LocalizationService();
            language.SetLanguage("en-US");
            var packages = new Packages();
            var workspace = Path.Combine(root.FullName, "selected");
            (string, string, ThemeMode, ThemePreset)? result = null;
            var window = new WorkspaceSetupWindow(new LauncherPreferences { WorkspaceRoot = root.FullName }, language,
                packages, (_, selection) =>
                {
                    result = (selection.Workspace, selection.Language, selection.Theme, selection.Appearance.Preset);
                    return Task.FromResult(true);
                });
            window.Show();
            try
            {
                T Find<T>(string name) where T : Control => window.FindControl<T>(name)!;
                void Next() => Click(Find<Button>("ApplyAction"));
                Find<ComboBox>("LanguageChoice").SelectedIndex = 0;
                Assert.Equal("下一步", Find<Button>("ApplyAction").Content);
                Next();
                Find<ComboBox>("ThemeChoice").SelectedIndex = (int)ThemeMode.Dark;
                Find<ComboBox>("PaletteChoice").SelectedIndex = (int)ThemePreset.Forest;
                Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
                Next();
                Find<TextBox>("WorkspacePath").Text = "relative";
                Next();
                Assert.Equal(language["WorkspacePathAbsolute"], Find<TextBlock>("ErrorText").Text);
                Assert.True(Find<StackPanel>("DirectoryPage").IsVisible);
                Find<TextBox>("WorkspacePath").Text = workspace + Path.DirectorySeparatorChar;
                Next();
                await WaitFor(() => Find<StackPanel>("Packages").IsVisible);
                window.UpdateLayout();
                var versions = Find<ItemsControl>("Versions");
                Assert.Equal(1, versions.ItemCount);
                var download = Assert.Single(versions.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible);
                packages.PauseDownload = true;
                Click(download);
                Assert.False(Find<Button>("ApplyAction").IsEnabled);
                Click(Find<Button>("CancelTransfer"));
                await WaitFor(() => Find<Button>("ApplyAction").IsEnabled);
                Assert.Empty(Directory.GetFiles(Path.Combine(workspace, "servers")));
                packages.PauseDownload = false;
                Click(download);
                Assert.True(File.Exists(Path.Combine(workspace, "servers", Packages.FileName)));
                Assert.False(Directory.Exists(Path.Combine(root.FullName, "servers")));
                Assert.Empty(Directory.GetFiles(Path.Combine(workspace, "servers"), "*.part"));
                Assert.DoesNotContain(versions.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible);
                Click(Find<Button>("Previous"));
                Find<TextBox>("WorkspacePath").Text = root.FullName;
                Next();
                await WaitFor(() => Find<StackPanel>("Packages").IsVisible);
                window.UpdateLayout();
                Assert.Contains(versions.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible);
                Next();
                Assert.True(Find<StackPanel>("Review").IsVisible);
                Assert.Null(result);
                Next();
                await WaitFor(() => !window.IsVisible);
                Assert.Equal((root.FullName, "zh-CN", ThemeMode.Dark, ThemePreset.Forest), result);
            }
            finally { window.Close(); root.Delete(true); }
            return true;
        }, CancellationToken.None);
    }

    [Fact]
    public async Task FirstLaunchAcceptsDefaultsWithTheLinuxSmokeTestKeys()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(async () =>
        {
            var root = Directory.CreateTempSubdirectory("launchergo-keys-");
            var language = new LocalizationService();
            language.SetLanguage("en-US");
            var preferences = new LauncherPreferences { WorkspaceRoot = root.FullName };
            var window = new WorkspaceSetupWindow(preferences, language, new Packages { Offline = true },
                (_, selection) =>
                {
                    selection.WriteTo(preferences);
                    return Task.FromResult(true);
                });
            window.Show();
            try
            {
                Assert.Equal("LauncherGo setup", window.Title);
                void Press(PhysicalKey key)
                {
                    window.KeyPressQwerty(key, RawInputModifiers.None);
                    if (window.IsVisible) window.KeyReleaseQwerty(key, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                }
                Press(PhysicalKey.Tab);
                Press(PhysicalKey.Enter);
                Assert.True(window.FindControl<StackPanel>("Appearance")!.IsVisible);
                Press(PhysicalKey.Tab);
                Press(PhysicalKey.Tab);
                Press(PhysicalKey.Tab);
                Press(PhysicalKey.Enter);
                Assert.True(window.FindControl<StackPanel>("DirectoryPage")!.IsVisible);
                Press(PhysicalKey.Enter);
                await WaitFor(() => window.FindControl<StackPanel>("Packages")!.IsVisible);
                Press(PhysicalKey.Enter);
                Assert.True(window.FindControl<StackPanel>("Review")!.IsVisible);
                Assert.False(preferences.IsOnboardingCompleted);
                Press(PhysicalKey.Enter);
                await WaitFor(() => !window.IsVisible);
                Assert.True(preferences.IsOnboardingCompleted);
                Assert.Equal(root.FullName, preferences.WorkspaceRoot);
            }
            finally { window.Close(); root.Delete(true); }
            return true;
        }, CancellationToken.None);
    }

    [Fact]
    public async Task OfflineSetupCanSkipCatalogAndClosingDoesNotApplySettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(async () =>
        {
            var root = Directory.CreateTempSubdirectory("launchergo-offline-");
            bool saved = false;
            var packages = new Packages { Offline = true };
            var window = new WorkspaceSetupWindow(new LauncherPreferences { WorkspaceRoot = root.FullName },
                new LocalizationService(), packages, (_, _) => Task.FromResult(saved = true));
            window.Show();
            try
            {
                var next = window.FindControl<Button>("ApplyAction")!;
                Click(next);
                Click(next);
                Click(next);
                await WaitFor(() => window.FindControl<StackPanel>("Packages")!.IsVisible);
                Assert.Contains("offline", window.FindControl<TextBlock>("CatalogMessage")!.Text);
                Assert.True(window.FindControl<Button>("ImportPackage")!.IsEffectivelyEnabled);
                Click(next);
                Assert.True(window.FindControl<StackPanel>("Review")!.IsVisible);
                window.Close();
                Assert.False(saved);
                Assert.Empty(root.EnumerateFileSystemInfos());
            }
            finally { window.Close(); root.Delete(true); }
            return true;
        }, CancellationToken.None);
    }

    [Theory]
    [InlineData(100, 14)]
    [InlineData(125, 18)]
    [InlineData(150, 22)]
    public async Task ResetSizesToContentAndOpensGuideOnlyAfterConfirmation(int scale, int fontSize)
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(ToolTipTypographyTests));
        await session.Dispatch(async () =>
        {
            var root = Directory.CreateTempSubdirectory("launchergo-reset-");
            var language = new LocalizationService();
            language.SetLanguage("zh-CN");
            LauncherAppearance.Apply(new LauncherPreferences { Appearance = new() { InterfaceScale = scale, FontSize = fontSize } });
            var owner = new Window { Width = 900, Height = 650 };
            owner.Show();
            string? resetPath = null;
            bool finished = false;
            Task Reset() => WorkspaceSetupWindow.ShowResetAndGuideAsync(owner, root.FullName, language, new Packages(),
                () => new LauncherPreferences { WorkspaceRoot = resetPath!, Language = "zh-CN" }, (_, path) =>
                {
                    resetPath = path;
                    LauncherAppearance.Apply(new LauncherPreferences());
                    return Task.FromResult(true);
                }, (_, _) => Task.FromResult(finished = true));
            WorkspaceSetupWindow Dialog() => Assert.IsType<WorkspaceSetupWindow>(Assert.Single(owner.OwnedWindows));
            try
            {
                var canceled = Reset();
                Dialog().Close();
                await canceled;
                Assert.Null(resetPath);
                Assert.Empty(owner.OwnedWindows);
                var reset = Reset();
                var window = Dialog();
                window.UpdateLayout();
                Assert.InRange(window.ClientSize.Height / (scale / 100d), 150, 320);
                Assert.False(window.FindControl<Button>("Previous")!.IsVisible);
                Assert.True(window.FindControl<TextBox>("WorkspacePath")!.IsEffectivelyVisible);
                Assert.False(window.FindControl<ProgressBar>("StepProgress")!.IsVisible);
                var button = window.FindControl<Button>("ApplyAction")!;
                Assert.Equal("重置并启动引导", button.Content);
                var bounds = button.GetTransformedBounds()!.Value;
                var caption = Assert.Single(button.GetVisualDescendants().OfType<TextBlock>());
                var textPosition = caption.TranslatePoint(default, window);
                var height = window.ClientSize.Height;
                for (int i = 0; i < 6; i++)
                {
                    window.MouseMove(i % 2 == 0 ? bounds.Bounds.Center.Transform(bounds.Transform) : new Point(20, 20));
                    if (i == 0) await Task.Delay(180);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    Assert.Equal(i % 2 == 0, button.IsPointerOver);
                    Assert.Equal(textPosition, caption.TranslatePoint(default, window));
                    Assert.Equal(height, window.ClientSize.Height);
                    Assert.Equal(bounds.Transform, button.GetTransformedBounds()!.Value.Transform);
                }
                Click(button);
                await WaitFor(() => owner.OwnedWindows.OfType<WorkspaceSetupWindow>().Any(w => w != window));
                Assert.Equal(root.FullName, resetPath);
                var guide = Dialog();
                Assert.True(guide.FindControl<StackPanel>("Welcome")!.IsEffectivelyVisible);
                Assert.Equal(root.FullName, guide.FindControl<TextBox>("WorkspacePath")!.Text);
                Assert.Equal(460, guide.ClientSize.Height);
                guide.FindControl<ComboBox>("LanguageChoice")!.SelectedIndex = 1;
                if (scale == 100)
                {
                    var next = guide.FindControl<Button>("ApplyAction")!;
                    Click(next);
                    Click(next);
                    Click(next);
                    await WaitFor(() => guide.FindControl<StackPanel>("Packages")!.IsVisible);
                    Click(next);
                    Click(next);
                    await reset.WaitAsync(TimeSpan.FromSeconds(5));
                    Assert.True(finished);
                    Assert.Equal("en-US", language.CurrentCulture.Name);
                }
                else
                {
                    guide.Close();
                    await reset;
                    Assert.False(finished);
                    Assert.Equal("zh-CN", language.CurrentCulture.Name);
                }
                Assert.Empty(owner.OwnedWindows);
            }
            finally { owner.Close(); LauncherAppearance.Apply(new LauncherPreferences()); root.Delete(true); }
            return true;
        }, CancellationToken.None);
    }

    private static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static async Task WaitFor(Func<bool> ready)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!ready()) await Task.Delay(10, timeout.Token);
    }

    private sealed class Packages : IServerPackageService
    {
        public bool Offline { get; init; }
        public bool PauseDownload { get; set; }
        public static string FileName => $"vs_server_{ServerDownloadEntry.CurrentPlatform}_1.22.7.zip";

        public Task<IReadOnlyList<ServerDownloadEntry>> GetServerDownloadEntriesAsync(CancellationToken cancellationToken = default)
        {
            if (Offline) throw new IOException("offline");
            ServerDownloadEntry Entry(string name) => new()
            {
                Version = "1.22.7", FileName = name, Platform = "server", FileSize = "28 MB", CdnUrl = "test"
            };
            return Task.FromResult<IReadOnlyList<ServerDownloadEntry>>(
                [Entry(FileName), Entry("../" + FileName), Entry("vs_server_other_1.22.7.zip"), Entry(FileName)]);
        }

        public Task DownloadByCdnAsync(string cdnUrl, string targetFilePath, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            File.WriteAllText(targetFilePath, "test");
            return PauseDownload ? Task.Delay(Timeout.Infinite, cancellationToken) : Task.CompletedTask;
        }

        public Task<string> ImportServerPackageAsync(string sourceFilePath, string targetDirectory, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteServerPackageAsync(string serverDirectory, string fileName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> ClearDownloadCacheAsync(string serverDirectory, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
