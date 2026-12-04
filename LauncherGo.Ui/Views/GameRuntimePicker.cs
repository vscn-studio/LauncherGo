using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using LauncherGo.Abstractions.Services;
using LauncherGo.Abstractions.Services.I18n;

namespace LauncherGo.Ui.Views;

internal sealed class GameRuntimePicker(ILocalizationService localization) : IGameRuntimePicker
{
    private readonly SemaphoreSlim dialogGate = new(1, 1);

    public async Task<string?> ChooseAsync(string serverExecutable, IReadOnlyList<string> versions, CancellationToken cancellationToken)
    {
        await dialogGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
                    throw new InvalidOperationException(localization.Resolve("请打开启动器选择 .NET 运行时。", "Open the launcher to choose a .NET runtime."));
                if (!owner.IsVisible) owner.Show();
                if (owner.WindowState == WindowState.Minimized) owner.WindowState = WindowState.Normal;
                owner.Activate();
                var dialog = new ConfirmationWindow
                {
                    Title = localization.Resolve("选择游戏运行时", "Choose game runtime"),
                    MaxHeight = 360,
                    RequestedThemeVariant = owner.ActualThemeVariant
                };
                var file = Path.GetFileName(Path.ChangeExtension(serverExecutable, ".runtimeconfig.json"));
                dialog.Description.Text = localization.Resolve($"未找到 {file}。请选择本次用于启动服务端的 .NET 版本。\n\n{serverExecutable}",
                    $"{file} is missing. Choose the .NET version for this server launch.\n\n{serverExecutable}");
                dialog.RuntimeVersions.ItemsSource = versions;
                dialog.RuntimeVersions.SelectedIndex = 0;
                dialog.RuntimeVersions.IsVisible = true;
                dialog.AcceptAction.Content = localization.Resolve("使用此版本", "Use this version");
                dialog.CancelAction.Content = localization.Resolve("取消", "Cancel");
                using var registration = cancellationToken.Register(() => Dispatcher.UIThread.Post(() =>
                {
                    if (dialog.IsVisible) dialog.Close(false);
                }));
                return await dialog.ShowDialog<bool>(owner) ? (string?)dialog.RuntimeVersions.SelectedItem : null;
            });
        }
        finally { dialogGate.Release(); }
    }
}
