using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Enums;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

public partial class WorkspaceSetupWindow : Window
{
    public sealed record Selection(string Workspace, string Language, ThemeMode Theme, AppearanceSettings Appearance)
    {
        public void WriteTo(LauncherPreferences preferences)
        {
            preferences.WorkspaceRoot = Workspace;
            preferences.Language = Language;
            preferences.ThemeMode = Theme;
            preferences.Appearance = Appearance;
            preferences.IsOnboardingCompleted = true;
            preferences.ResumeSetupAfterReset = false;
        }
    }

    private enum Step { Welcome, Appearance, Workspace, Packages, Review }
    private readonly ILocalizationService _localization = null!;
    private readonly Func<Window, string, Task<bool>> _apply = null!;
    private readonly bool _reset;
    private Step _step;
    private bool _saving;

    public WorkspaceSetupWindow() => InitializeComponent();

    internal static async Task ShowResetAndGuideAsync(Window owner, string workspace, ILocalizationService localization,
        IServerPackageService packages, Func<LauncherPreferences> load, Func<Window, string, Task<bool>> reset,
        Func<Window, Selection, Task<bool>> finish)
    {
        var confirmation = new WorkspaceSetupWindow(workspace, localization, reset);
        if (!await confirmation.ShowDialog<bool>(owner)) return;

        var defaults = load();
        var guide = new WorkspaceSetupWindow(defaults, localization, packages, finish)
        {
            CanMinimize = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        if (await guide.ShowDialog<bool>(owner)) return;
        localization.SetLanguage(defaults.Language);
        LauncherAppearance.Apply(defaults);
    }

    private WorkspaceSetupWindow(string workspace, ILocalizationService localization, Func<Window, string, Task<bool>> reset)
        : this(workspace, localization, true)
    {
        _apply = reset;
        Width *= LauncherAppearance.Current.InterfaceScale / 100d;
        CanResize = false;
        CanMinimize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowStep(Step.Workspace);
    }

    public WorkspaceSetupWindow(LauncherPreferences preferences, ILocalizationService localization,
        IServerPackageService packages, Func<Window, Selection, Task<bool>> finish)
        : this(preferences.WorkspaceRoot, localization, false)
    {
        SizeToContent = SizeToContent.Manual;
        Width = 640;
        Height = 460;
        MinWidth = 400;
        MinHeight = 350;
        _packages = packages;
        LanguageChoice.ItemsSource = SupportedLanguages.All.Select(language => language.NativeName).ToArray();
        LanguageChoice.SelectedIndex = SupportedLanguages.FindIndex(localization.CurrentCulture.Name);
        ThemeChoice.SelectedIndex = (int)preferences.ThemeMode;
        PaletteChoice.SelectedIndex = (int)preferences.Appearance.Preset;
        AppearanceSettings SelectedAppearance() =>
            preferences.Appearance with { Preset = (ThemePreset)PaletteChoice.SelectedIndex };
        void Preview() => LauncherAppearance.Apply(new LauncherPreferences
        {
            ThemeMode = (ThemeMode)ThemeChoice.SelectedIndex, Appearance = SelectedAppearance()
        });
        ThemeChoice.SelectionChanged += (_, _) => Preview();
        PaletteChoice.SelectionChanged += (_, _) => Preview();
        LanguageChoice.SelectionChanged += (_, _) =>
        {
            if (LanguageChoice.SelectedIndex < 0) return;
            _localization.SetLanguage(SupportedLanguages.All[LanguageChoice.SelectedIndex].Code);
            Localize();
            ShowStep(_step);
        };
        VersionSearch.TextChanged += (_, _) => FilterCatalog();
        _apply = (owner, path) => finish(owner, new Selection(path, localization.CurrentCulture.Name,
            (ThemeMode)ThemeChoice.SelectedIndex, SelectedAppearance()));
        ShowStep(Step.Welcome);
    }

    private WorkspaceSetupWindow(string workspace, ILocalizationService localization, bool reset) : this()
    {
        _localization = localization;
        _reset = reset;
        WorkspacePath.Text = workspace;
        Localize();
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || _saving) return;
            e.Handled = true;
            if (_transfer != null) _transfer.Cancel();
            else Close();
        };
        Opened += (_, _) => FocusStep();
        Closing += (_, e) =>
        {
            if (_saving || _transfer != null) e.Cancel = true;
            if (_transfer != null)
            {
                _closeAfterTransfer = true;
                _transfer.Cancel();
            }
        };
        Closed += (_, _) => _catalogRequest?.Cancel();
    }

    private void Localize()
    {
        foreach (var key in new[] { "GuideTitle", "GuideWelcome", "GuidePrevious", "GuideReview", "GuidePackagesHint",
                     "LanguageButtonText", "ThemesButtonText", "ShellAppearance", "ShellFollowSystem", "LightThemeName",
                     "DarkThemeName", "ShellPalette", "ShellDefaultPalette", "ShellForest", "ShellOcean", "ShellGraphite",
                     "WorkspaceSetupTitle", "ShellWorkspace", "ShellChooseFolder", "ShellDownloads", "ShellSearchVersions",
                     "CommonRefreshButtonText", "CommonImportButtonText", "ShellImportServerPackage", "VersionsDownloaded",
                     "VersionsDownloadServerPackage", "CommonCancelButtonText" })
            Resources[key] = _localization[key];
        Title = _localization[_reset ? "ShellResetLauncherSettings" : "GuideTitle"];
        Description.Text = _localization[_reset ? "WorkspaceResetDescription" : "WorkspaceSetupDescription"];
    }

    private void ShowStep(Step step)
    {
        _step = step;
        Welcome.IsVisible = step == Step.Welcome;
        Appearance.IsVisible = step == Step.Appearance;
        DirectoryPage.IsVisible = step == Step.Workspace;
        DirectoryTitle.IsVisible = StepProgress.IsVisible = StepNumber.IsVisible = !_reset;
        Packages.IsVisible = step == Step.Packages;
        Review.IsVisible = step == Step.Review;
        ErrorText.IsVisible = false;
        StepProgress.Value = (int)step + 1;
        StepNumber.Text = $"{StepProgress.Value} / {StepProgress.Maximum}";
        Previous.IsVisible = !_reset && step != Step.Welcome;
        ApplyAction.Content = _localization[_reset ? "WorkspaceResetApply" :
            step == Step.Review ? "WorkspaceSetupOpen" : "GuideNext"];
        if (step == Step.Review)
            AppearanceSummary.Text = $"{((ComboBoxItem)ThemeChoice.SelectedItem!).Content} · {((ComboBoxItem)PaletteChoice.SelectedItem!).Content}";
        if (step == Step.Packages)
        {
            TransferStatus.Text = "";
            if (_catalog == null) _ = LoadCatalogAsync();
            else RenderCatalog();
        }
        else _catalogRequest?.Cancel();
        if (IsVisible && !_saving) FocusStep();
    }

    private void FocusStep()
    {
        Control target = _step switch
        {
            Step.Welcome => LanguageChoice, Step.Appearance => ThemeChoice,
            Step.Workspace => WorkspacePath, Step.Packages => VersionSearch, _ => ApplyAction
        };
        target.Focus();
    }

    private void OnPrevious(object? sender, RoutedEventArgs e) => ShowStep(_step - 1);

    private async void OnNext(object? sender, RoutedEventArgs e)
    {
        if (_saving || _transfer != null) return;
        if (_step is not (Step.Workspace or Step.Review))
        {
            ShowStep(_step + 1);
            return;
        }
        bool applied = false;
        try
        {
            _saving = true;
            Form.IsEnabled = false;
            ErrorText.IsVisible = false;
            string path = WorkspacePath.Text?.Trim() ?? "";
            if (!Path.IsPathFullyQualified(path))
                throw new ArgumentException(_localization["WorkspacePathAbsolute"]);
            path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            await Task.Run(() =>
            {
                Directory.CreateDirectory(path);
                using var probe = new FileStream(Path.Combine(path, Path.GetRandomFileName()), FileMode.CreateNew,
                    FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            });
            WorkspacePath.Text = path;
            if (_reset || _step == Step.Review) applied = await _apply(this, path);
            else ShowStep(Step.Packages);
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally { _saving = false; Form.IsEnabled = true; }
        if (applied) Close(true);
        else FocusStep();
    }

    private async void OnBrowse(object? sender, RoutedEventArgs e)
    {
        try
        {
            var current = WorkspacePath.Text?.Trim();
            using var start = Directory.Exists(current) ? await StorageProvider.TryGetFolderFromPathAsync(Path.GetFullPath(current)) : null;
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title = _localization["ShellWorkspace"], SuggestedStartLocation = start });
            using var selected = folders.FirstOrDefault();
            if (selected?.TryGetLocalPath() is { } path) WorkspacePath.Text = path;
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }
}
