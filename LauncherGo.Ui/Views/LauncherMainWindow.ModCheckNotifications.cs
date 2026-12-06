using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly ObservableCollection<ModCheckNotification> _modCheckNotifications = [];

    private sealed class ModCheckNotification(string profileName, InstanceModChecks checks, Func<string, string, string> localize)
        : INotifyPropertyChanged
    {
        public InstanceModChecks Checks => checks;
        public bool Dismissed { get; set; }
        public string Title => localize("检查模组更新", "Check mod updates") + " · " + profileName;
        public int Total => Math.Max(1, checks.Total);
        public int Completed => checks.Completed;
        public bool CanCancel => checks.IsChecking && !checks.CancelRequested && checks.Completed < checks.Total;
        public string Counts => string.Format(localize("已查 {0}/{1} · 可更新 {2} · 失败 {3}", "{0}/{1} checked · {2} updates · {3} failed"),
            checks.Completed, checks.Total, checks.Available, checks.Failed);
        public string Activity
        {
            get
            {
                if (checks.CancelRequested) return localize("正在取消…", "Cancelling…");
                if (checks.Total > 0 && checks.Completed == checks.Total) return localize("正在保存检查结果…", "Saving results…");
                var waiting = string.Join(", ", checks.WaitingFor);
                var last = checks.LastMod;
                return string.Join(" · ", new[] {
                    waiting.Length > 0 ? string.Format(localize("等待 {0}", "Waiting for {0}"), waiting) : null,
                    last.Length > 0 ? string.Format(localize("最近完成 {0}", "Last completed {0}"), last) : null
                }.OfType<string>());
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public void Refresh() => PropertyChanged?.Invoke(this, new(null));
    }

    private async Task RunModCheckWithNotification(string profileName, InstanceModChecks checks, IReadOnlyList<ModEntry> mods)
    {
        var notification = new ModCheckNotification(profileName, checks, L);
        void Refresh(ModUpdateCheckCacheEntry? _) => notification.Refresh();
        checks.Changed += Refresh;
        _modCheckNotifications.Insert(0, notification);
        SelectModCheckToast();
        try
        {
            await checks.StartAsync(mods);
            var title = (checks.WasCancelled ? L("模组检查已取消", "Mod check cancelled") : L("模组检查完成", "Mod check complete")) + " · " + profileName;
            var message = notification.Counts;
            int skipped = mods.Count - checks.Total;
            if (skipped > 0) message += " · " + string.Format(L("{0} 个缺少 ID 或版本", "{0} missing an ID or version"), skipped);
            if (checks.StorageError != null) message += Environment.NewLine + L("无法读写检查记录", "Cannot access saved checks") + " · " + checks.StorageError;
            bool error = checks.Failed > 0 || checks.StorageError != null;
            Report(title, message, error, showToast: false);
            if (!notification.Dismissed)
                ShowToast(title, message, error ? ToastSeverity.Error : ToastSeverity.Information);
        }
        finally
        {
            checks.Changed -= Refresh;
            _modCheckNotifications.Remove(notification);
            SelectModCheckToast();
        }
    }

    private void SelectModCheckToast()
    {
        var next = _modCheckNotifications.FirstOrDefault(n => !n.Dismissed);
        ModCheckToastContent.Content = next;
        ModCheckToast.IsVisible = next != null;
    }

    private void OnDismissModCheckToast(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ModCheckNotification notification }) return;
        notification.Dismissed = true;
        SelectModCheckToast();
    }

    private void OnCancelModCheck(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ModCheckNotification notification }) notification.Checks.Cancel();
    }
}
