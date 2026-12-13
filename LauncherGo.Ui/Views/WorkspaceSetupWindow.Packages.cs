using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class WorkspaceSetupWindow
{
    private sealed record PackageRow(ServerDownloadEntry Entry, bool Downloaded);

    private readonly IServerPackageService _packages = null!;
    private CancellationTokenSource? _catalogRequest;
    private CancellationTokenSource? _transfer;
    private bool _closeAfterTransfer;
    private PackageRow[] _rows = [];
    private IReadOnlyList<ServerDownloadEntry>? _catalog;
    private string ServerDirectory => Path.Combine(WorkspacePath.Text!, "servers");

    private async void OnRefreshCatalog(object? sender, RoutedEventArgs e) => await LoadCatalogAsync();

    private async Task LoadCatalogAsync()
    {
        using var request = new CancellationTokenSource();
        _catalogRequest = request;
        RefreshCatalog.IsEnabled = false;
        _catalog = null;
        Versions.ItemsSource = null;
        CatalogMessage.Text = _localization["VersionsLoadingServerPackages"];
        try
        {
            var entries = await _packages.GetServerDownloadEntriesAsync(request.Token);
            if (request.IsCancellationRequested) return;
            _catalog = entries.Where(entry => ServerPackageDownloads.IsCompatible(entry.FileName))
                .DistinctBy(entry => entry.FileName, StringComparer.OrdinalIgnoreCase).ToArray();
            RenderCatalog();
        }
        catch (Exception ex)
        {
            if (!request.IsCancellationRequested)
                CatalogMessage.Text = _localization.Format("InstanceDownloadStatusLoadFailedFormat", ex.Message);
        }
        finally
        {
            if (_catalogRequest == request)
            {
                _catalogRequest = null;
                RefreshCatalog.IsEnabled = true;
            }
        }
    }

    private void RenderCatalog()
    {
        if (_catalog == null || _step != Step.Packages) return;
        var directory = ServerDirectory;
        _rows = _catalog.Select(entry => new PackageRow(entry, File.Exists(Path.Combine(directory, entry.FileName)))).ToArray();
        FilterCatalog();
    }

    private void FilterCatalog()
    {
        if (_catalog == null || _step != Step.Packages) return;
        var query = VersionSearch.Text?.Trim() ?? "";
        var rows = _rows.Where(row => row.Entry.Version.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        Versions.ItemsSource = rows;
        CatalogMessage.Text = rows.Length > 0 ? "" :
            _localization[query.Length > 0 ? "VersionsNoMatchingPackages" : "VersionsNoServerPackages"];
    }

    private async void OnDownload(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ServerDownloadEntry entry }) return;
        if (File.Exists(Path.Combine(ServerDirectory, entry.FileName))) { RenderCatalog(); return; }
        await TransferAsync(entry.Version, async token =>
        {
            var progress = new Progress<double>(value =>
            {
                if (_transfer?.Token != token) return;
                TransferProgress.IsIndeterminate = false;
                TransferProgress.Value = value;
                TransferStatus.Text = $"{entry.Version} · {value:P0}";
            });
            await ServerPackageDownloads.DownloadAsync(_packages, _localization, entry, ServerDirectory, token, progress);
        }, import: false);
    }

    private async void OnImportPackage(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = _localization["ShellImportServerPackage"],
                FileTypeFilter = [new(_localization["NavigationServerArchives"]) { Patterns = ["*.zip", "*.tar.gz"] }]
            });
            using var selected = files.FirstOrDefault();
            if (selected == null) return;
            if (selected.TryGetLocalPath() is not { } path || !ServerPackageDownloads.IsCompatible(Path.GetFileName(path)))
                throw new InvalidDataException(_localization.Format("GuidePackagePlatform", ServerDownloadEntry.CurrentPlatform));
            await TransferAsync(Path.GetFileName(path), token => _packages.ImportServerPackageAsync(path, ServerDirectory, token), import: true);
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private void OnCancelTransfer(object? sender, RoutedEventArgs e) => _transfer?.Cancel();

    private async Task TransferAsync(string name, Func<CancellationToken, Task> action, bool import)
    {
        if (_transfer != null) return;
        using var transfer = new CancellationTokenSource();
        _transfer = transfer;
        Previous.IsEnabled = ApplyAction.IsEnabled = PackageActions.IsEnabled = Versions.IsEnabled = false;
        ErrorText.IsVisible = false;
        CancelTransfer.IsVisible = TransferProgress.IsVisible = TransferProgress.IsIndeterminate = true;
        TransferStatus.Text = _localization.Format(import ? "InstanceDownloadStatusImportingFormat" : "InstanceDownloadStatusDownloadingFormat", name);
        try
        {
            await action(transfer.Token);
            TransferStatus.Text = _localization.Format(import ? "InstanceDownloadStatusImportedFormat" : "InstanceDownloadStatusCompletedFormat", name);
            RenderCatalog();
        }
        catch (OperationCanceledException) when (transfer.IsCancellationRequested) { TransferStatus.Text = ""; }
        catch (Exception ex)
        {
            TransferStatus.Text = "";
            ShowError(_localization.Format(import ? "InstanceDownloadStatusImportFailedFormat" : "InstanceDownloadStatusFailedSimpleFormat", ex.Message));
        }
        finally
        {
            _transfer = null;
            Previous.IsEnabled = ApplyAction.IsEnabled = PackageActions.IsEnabled = Versions.IsEnabled = true;
            CancelTransfer.IsVisible = TransferProgress.IsVisible = false;
            if (_closeAfterTransfer) Avalonia.Threading.Dispatcher.UIThread.Post(Close);
        }
    }
}
