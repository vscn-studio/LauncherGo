using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly ObservableCollection<DownloadTask> _downloads = [];
    private readonly DispatcherTimer _downloadTimer = new() { Interval = TimeSpan.FromMilliseconds(125) };
    private const string LauncherDownloadKey = "launcher:update";
    private const string StratumImportKey = "stratum:import";

    private sealed class DownloadTask(string key, string title, string pending, string preparing, long? expectedSize) :
        IProgress<DownloadProgress>, INotifyPropertyChanged
    {
        private readonly object gate = new();
        private DownloadProgress latest;
        private DownloadProgress shown;
        public string Key => key;
        public string Title => title;
        public bool Indeterminate => shown.TotalBytes is not > 0;
        public double Percent => shown.TotalBytes is > 0 ? Math.Clamp(100d * shown.BytesReceived / shown.TotalBytes.Value, 0, 100) : 0;
        public string ShortText => Indeterminate ? shown.IsPreparing ? preparing : pending : $"{Percent:0}%";
        public string Status => !Indeterminate ? $"{ShortText} · {FileSizeLabel(shown.BytesReceived)} / {FileSizeLabel(shown.TotalBytes!.Value)}"
            : shown.BytesReceived > 0 ? $"{pending} · {FileSizeLabel(shown.BytesReceived)}" : ShortText;
        public event PropertyChangedEventHandler? PropertyChanged;
        public void Report(DownloadProgress value)
        {
            if (!value.IsPreparing && value.TotalBytes == null && expectedSize is > 0) value = value with { TotalBytes = expectedSize };
            lock (gate) latest = value;
        }
        public void Refresh()
        {
            lock (gate)
            {
                if (shown == latest) return;
                shown = latest;
            }
            PropertyChanged?.Invoke(this, new(null));
        }
    }

    private void InitializeDownloads()
    {
        DownloadItems.ItemsSource = _downloads;
        _downloadTimer.Tick += (_, _) =>
        {
            foreach (var task in _downloads) task.Refresh();
        };
        WatchDownloadButton(InstallUpdateButton, LauncherDownloadKey, showText: true);
        WatchDownloadButton(ImportStratumFolder, StratumImportKey);
        WatchDownloadButton(ImportStratumZip, StratumImportKey);
    }

    private async Task<bool> RunDownloadAsync(string key, string title, Func<IProgress<DownloadProgress>, Task> action,
        string? pending = null, long? expectedSize = null)
    {
        if (_downloads.Any(t => t.Key == key)) return false;
        var task = new DownloadTask(key, title, pending ?? L("下载中", "Downloading"), L("处理中", "Processing"), expectedSize);
        _downloads.Insert(0, task);
        _downloadTimer.Start();
        if (!NotificationPanel.IsVisible) SetUnreadNotifications(_unreadNotifications + 1);
        try
        {
            await action(task);
            Report(L("下载任务完成", "Download task completed"), title);
            return true;
        }
        catch (OperationCanceledException) when (_networkLifetime.IsCancellationRequested)
        {
            Report(L("下载任务已取消", "Download task canceled"), title, showToast: false);
        }
        catch (Exception ex)
        {
            Report(L("下载任务失败", "Download task failed"), title + " · " + ex.Message, isError: true);
        }
        finally
        {
            _downloads.Remove(task);
            if (_downloads.Count == 0) _downloadTimer.Stop();
        }
        return false;
    }

    // Reconnect rebuilt table rows and cards to transfers that outlive their page.
    private void WatchDownloadButton(Button button, string key, bool showText = false, bool percentOnly = false)
    {
        DownloadTask? current = null;
        object? original = null;
        bool wasEnabled = false;
        TextBlock? label = null;
        Control? busyContent = null;
        void Paint(object? sender, PropertyChangedEventArgs? e)
        {
            if (current == null) return;
            if (label != null)
            {
                label.IsVisible = !percentOnly || !current.Indeterminate;
                label.Text = current.ShortText;
            }
            AutomationProperties.SetItemStatus(button, current.Status);
            if (key == LauncherDownloadKey)
            {
                UpdateProgress.IsVisible = UpdateProgressText.IsVisible = true;
                UpdateProgress.IsIndeterminate = current.Indeterminate;
                UpdateProgress.Value = current.Percent;
                UpdateProgressText.Text = current.Status;
            }
        }
        void Disconnect()
        {
            if (current == null) return;
            current.PropertyChanged -= Paint;
            current = null;
            button.Content = original;
            button.IsEnabled = wasEnabled;
            button.ClearValue(AutomationProperties.ItemStatusProperty);
        }
        void Connect(object? sender, NotifyCollectionChangedEventArgs? e)
        {
            var task = _downloads.FirstOrDefault(t => t.Key == key);
            if (current == task) return;
            Disconnect();
            if (task == null) return;
            current = task;
            original = button.Content;
            wasEnabled = button.IsEnabled;
            if (busyContent == null)
            {
                var spinner = new LucideIcon { Kind = LucideIconKind.LoaderCircle, Size = 16,
                    VerticalAlignment = VerticalAlignment.Center, Classes = { "spinning" } };
                busyContent = spinner;
                if (showText)
                {
                    label = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
                    busyContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Children = { spinner, label } };
                }
            }
            button.Content = busyContent;
            button.IsEnabled = false;
            task.PropertyChanged += Paint;
            Paint(null, null);
        }
        void Attach()
        {
            _downloads.CollectionChanged += Connect;
            Connect(null, null);
        }
        button.AttachedToVisualTree += (_, _) => Attach();
        button.DetachedFromVisualTree += (_, _) =>
        {
            _downloads.CollectionChanged -= Connect;
            Disconnect();
        };
        if (button.IsAttachedToVisualTree()) Attach();
    }
}
