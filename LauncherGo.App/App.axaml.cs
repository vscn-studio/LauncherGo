using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using LauncherGo.Abstractions.Services;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Ui.Controls;
using LauncherGo.Domains.Enums;
using LauncherGo.Ui;
using LauncherGo.Ui.Views;
using LauncherGo.Services.Paths;
using Serilog;

namespace LauncherGo.App;

public partial class App : Application
{
    public App()
    {
        ShowWindowCommand = new DelegateCommand(ShowMainWindowFromTray);
        ExitCommand = new DelegateCommand(ExitFromTray);
    }

    public ICommand ShowWindowCommand { get; }

    public ICommand ExitCommand { get; }

    public override void Initialize()
    {
        DataContext = this;
        AvaloniaXamlLoader.Load(this);
        ButtonToolTips.Initialize();
        LauncherAppearance.Initialize();
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<ComboBox>((_, e) =>
        {
            // Semi binds the popup's minimum width locally, overriding the content-sized dropdown style.
            if (e.NameScope.Find<Border>("PopupBorder") is { } border)
                BindingOperations.GetBindingExpressionBase(border, Border.MinWidthProperty)?.Dispose();
        });
        InputElement.PointerPressedEvent.AddClassHandler<Window>(OnWindowPointerPressed, RoutingStrategies.Tunnel);
        var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Resources["LauncherVersion"] = version.Split('+', 2)[0];
    }

    private static void OnWindowPointerPressed(Window window, PointerPressedEventArgs e)
    {
        if (window.FocusManager?.GetFocusedElement() is not Visual focused || e.Source is not Visual target)
            return;
        Visual? field = focused.FindLogicalAncestorOfType<ComboBox>(includeSelf: true)
            ?? (Visual?)focused.FindAncestorOfType<ComboBox>(includeSelf: true)
            ?? (Visual?)focused.FindAncestorOfType<NumericUpDown>(includeSelf: true)
            ?? (Visual?)focused.FindAncestorOfType<TextBox>(includeSelf: true)
            ?? focused.FindAncestorOfType<TextEditor>(includeSelf: true);
        if (field == null && focused.FindLogicalAncestorOfType<Button>(includeSelf: true) is { Flyout: MenuFlyout } trigger)
            field = trigger;
        if (field != null && field != target && !field.IsVisualAncestorOf(target) && !field.IsLogicalAncestorOf(target))
            window.FocusManager.Focus(null);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Dispatcher.UIThread.UnhandledException += (_, eventArgs) =>
        {
            Log.Error(eventArgs.Exception, "Unhandled UI dispatcher exception.");
            eventArgs.Handled = true;
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var preferencesService = ServiceLocator.GetRequiredService<ILauncherPreferencesService>();
            var preferences = preferencesService.LoadForStartup();

            var localizationService = ServiceLocator.GetRequiredService<ILocalizationService>();
            localizationService.SetLanguage(preferences.Language);
            void LocalizeApplication()
            {
                Resources["TrayShowWindow"] = localizationService.Resolve("显示窗口", "Show window");
                Resources["TrayExit"] = localizationService.Resolve("退出", "Exit");
                foreach (var key in new[] { "ShellClose", "ShellMinimize", "ShellMaximizeOrRestore" })
                    Resources[key] = localizationService[key];
                if (Styles.OfType<Semi.Avalonia.SemiTheme>().FirstOrDefault() is { } theme)
                    theme.Locale = localizationService.CurrentCulture;
            }
            LocalizeApplication();
            localizationService.LanguageChanged += (_, _) => LocalizeApplication();

            LauncherAppearance.Apply(preferences);

            if (preferences.IsOnboardingCompleted)
                desktop.MainWindow = ServiceLocator.GetRequiredService<LauncherMainWindow>();
            else
                desktop.MainWindow = new WorkspaceSetupWindow(preferences, localizationService,
                    ServiceLocator.GetRequiredService<IServerPackageService>(), (_, selection) =>
                {
                    if (preferences.SaveCompression.CompressionPath == LauncherPathHelper.GetSaveCompressionDirectory(preferences.WorkspaceRoot))
                        preferences.SaveCompression.CompressionPath = LauncherPathHelper.GetSaveCompressionDirectory(selection.Workspace);
                    selection.WriteTo(preferences);
                    preferencesService.Save(preferences);
                    var main = ServiceLocator.GetRequiredService<LauncherMainWindow>();
                    desktop.MainWindow = main;
                    main.Show();
                    return Task.FromResult(true);
                });
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnTrayIconClicked(object? sender, EventArgs e)
    {
        ShowMainWindowFromTray();
    }

    private void ExitFromTray()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        if (desktop.MainWindow is LauncherMainWindow launcherMainWindow)
        {
            launcherMainWindow.RequestExit();
            return;
        }

        desktop.Shutdown();
    }

    private void ShowMainWindowFromTray()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop || desktop.MainWindow is null)
        {
            return;
        }

        desktop.MainWindow.ShowInTaskbar = true;
        desktop.MainWindow.Show();
        desktop.MainWindow.WindowState = WindowState.Normal;
        desktop.MainWindow.Activate();
    }

    private sealed class DelegateCommand(Action execute) : ICommand
    {
        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => execute();

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
