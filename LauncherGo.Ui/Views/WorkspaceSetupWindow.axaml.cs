using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services.I18n;

namespace LauncherGo.Ui.Views;

public partial class WorkspaceSetupWindow : Window
{
    private readonly ILocalizationService _localization = ServiceLocator.GetRequiredService<ILocalizationService>();
    private bool _saving;

    public WorkspaceSetupWindow() => InitializeComponent();

    public WorkspaceSetupWindow(string workspace, bool reset, Func<Window, string, Task<bool>> apply) : this()
    {
        Title = _localization[reset ? "ShellResetLauncherSettings" : "WorkspaceSetupTitle"];
        Description.Text = _localization[reset ? "WorkspaceResetDescription" : "WorkspaceSetupDescription"];
        DirectoryLabel.Text = _localization["ShellWorkspace"];
        AutomationProperties.SetName(WorkspacePath, DirectoryLabel.Text);
        WorkspacePath.Text = workspace;
        var browseLabel = _localization["ShellChooseFolder"];
        AutomationProperties.SetName(Browse, browseLabel);
        ToolTip.SetTip(Browse, browseLabel);
        CancelAction.Content = _localization["CommonCancelButtonText"];
        ApplyAction.Content = _localization[reset ? "WorkspaceResetApply" : "WorkspaceSetupOpen"];
        ApplyAction.Click += async (_, _) => await ApplyAsync(apply);
        if (reset)
        {
            CanMinimize = false;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        Opened += (_, _) => WorkspacePath.Focus();
        Closing += (_, e) => { if (_saving) e.Cancel = true; };
    }

    private async void OnBrowse(object? sender, RoutedEventArgs e)
    {
        try
        {
            var current = WorkspacePath.Text?.Trim();
            using var start = Directory.Exists(current) ? await StorageProvider.TryGetFolderFromPathAsync(Path.GetFullPath(current)) : null;
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title = DirectoryLabel.Text!, SuggestedStartLocation = start });
            using var selected = folders.FirstOrDefault();
            if (selected?.TryGetLocalPath() is { } path) WorkspacePath.Text = path;
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private async Task ApplyAsync(Func<Window, string, Task<bool>> apply)
    {
        if (_saving) return;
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
            applied = await apply(this, path);
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally { _saving = false; Form.IsEnabled = true; }
        if (applied) Close();
        else WorkspacePath.Focus();
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close();

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }
}
