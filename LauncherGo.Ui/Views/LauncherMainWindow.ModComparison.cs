using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Configuration;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private readonly IModVersionHistory _modHistory;
    private sealed record ModTimeChoice(long Id, string Label, string? EndLabel = null)
    {
        public string Description => EndLabel == null ? Label : Label + Environment.NewLine + EndLabel;
        public override string ToString() => Label;
    }

    private async void OnToggleModComparison(object? sender, RoutedEventArgs e)
    {
        if (_instancePage is not { Section: InstanceSection.Mods } page) return;
        page.ComparingMods = !page.ComparingMods;
        page.ComparisonRequest++;
        page.ModRows.Clear();
        ModCompareButton.Classes.Set("active", page.ComparingMods);
        ModCompareBar.IsVisible = page.ComparingMods;
        UpdateModCheckButton(page);
        page.ModDifferences = [];
        InstanceFilesTableHost.Content = CreateProfileText(L("加载中…", "Loading…"));
        await ReadInstancePage(page);
    }

    private void SetModTimeChoices(InstancePage page)
    {
        string Time(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        var choices = page.ModPeriods.Select(p => new ModTimeChoice(p.Id, Time(p.StartedAtUtc), p.UntilUtc is { } end
            ? string.Format(L("至 {0}", "Until {0}"), Time(end)) : L("至今", "Onward"))).ToArray();
        var current = new ModTimeChoice(0, L("当前（磁盘清单）", "Current (on disk)"));
        page.SettingModTimes = true;
        try
        {
            ModCompareFrom.ItemsSource = choices;
            ModCompareTo.ItemsSource = choices.Prepend(current).ToArray();
            var from = choices.FirstOrDefault(c => c.Id == page.FromPeriod) ?? choices.FirstOrDefault();
            var to = choices.FirstOrDefault(c => c.Id == page.ToPeriod) ?? current;
            ModCompareFrom.SelectedItem = from;
            ModCompareTo.SelectedItem = to;
            page.FromPeriod = from?.Id;
            page.ToPeriod = to.Id;
            ModCompareFrom.IsEnabled = ModCompareTo.IsEnabled = choices.Length != 0;
        }
        finally { page.SettingModTimes = false; }
    }

    private async void OnModComparisonChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_instancePage is not { ComparingMods: true, SettingModTimes: false } page ||
            ModCompareFrom.SelectedItem is not ModTimeChoice from || ModCompareTo.SelectedItem is not ModTimeChoice to) return;
        page.FromPeriod = from.Id;
        page.ToPeriod = to.Id;
        page.ModDifferences = [];
        UpdateModCheckButton(page);
        if (to.Id == 0)
        {
            page.ComparisonRequest++;
            InstanceFilesTableHost.Content = CreateProfileText(L("加载中…", "Loading…"));
            await ReadInstancePage(page);
        }
        else await ReadModComparison(page, refreshTimes: false);
    }

    private async Task ReadModComparison(InstancePage page, bool refreshTimes)
    {
        int request = ++page.ComparisonRequest;
        var token = page.Lifetime.Token;
        bool Active() => _instancePage == page && page.ComparingMods && page.ComparisonRequest == request;
        page.ModDifferences = [];
        InstanceFilesTableHost.Content = CreateProfileText(L("加载中…", "Loading…"));
        try
        {
            if (refreshTimes)
            {
                var periods = await Task.Run(() => _modHistory.List(page.Profile), token);
                if (!Active()) return;
                page.ModPeriods = periods;
                SetModTimeChoices(page);
            }
            var mods = page.Mods;
            long to = page.ToPeriod;
            var differences = page.FromPeriod is not { } from ? [] : await Task.Run(() =>
            {
                var before = _modHistory.Read(page.Profile, from, token);
                var after = to == from ? before : to == 0 ? mods.Select(ModVersionItem.From) : _modHistory.Read(page.Profile, to, token);
                return ModVersionDifference.Compare(before, after);
            }, token);
            if (!Active()) return;
            page.ModDifferences = differences;
            RenderMods(page);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex) { if (Active()) InstanceFilesTableHost.Content = CreateProfileText(ex.Message); }
    }

    private void AddModComparisonRows(InstancePage page, Grid table, TableSelection selection, Func<string, string, bool> matches)
    {
        var installed = page.Mods.ToLookup(m => ModVersionItem.From(m).Key, StringComparer.OrdinalIgnoreCase);
        foreach (var row in page.ModDifferences.Where(r => matches(r.Mod.Name, r.Mod.ModId)))
        {
            string left = row.Before.Length == 0 ? "—" : string.Join(" / ", row.Before);
            string right = row.After.Length == 0 ? "—" : string.Join(" / ", row.After);
            var version = new Grid { ColumnDefinitions = new("*,Auto,*"), ColumnSpacing = 6, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center, Tag = right };
            var arrow = new LucideIcon { Kind = LucideIconKind.ArrowRight, Size = 14, VerticalAlignment = VerticalAlignment.Center };
            var after = CreateProfileText(right);
            after.Classes.Set("modUpdate", row.Change != "unchanged");
            Grid.SetColumn(arrow, 1);
            Grid.SetColumn(after, 2);
            version.Children.Add(CreateProfileText(left));
            version.Children.Add(arrow);
            version.Children.Add(after);
            ToolTip.SetTip(version, $"{left} → {right}");
            AutomationProperties.SetName(version, $"{left} → {right}");
            if (page.ToPeriod == 0 && row.After.Length == 1 && installed[row.Mod.Key].FirstOrDefault() is { } live)
            {
                var target = row.Before is [var prior] && !string.IsNullOrWhiteSpace(prior) &&
                    !prior.Equals("unknown", StringComparison.OrdinalIgnoreCase) ? prior : null;
                var replace = DetailButton(LucideIconKind.Replace, L("替换版本", "Replace version"),
                    InstanceModChecks.CanCheck(live) || target != null && live.ModId.Length > 0
                        ? () => OpenModUpdate(page, live, replaceVersion: target, replacing: true) : null);
                AddInstalledModRow(page, table, selection, live, version, replace);
            }
            else AddDetailRow(table, new Border(), row.Mod.Name, row.Mod.ModId, version, null, null, null, null, null, null, new Border());
        }
    }
}
