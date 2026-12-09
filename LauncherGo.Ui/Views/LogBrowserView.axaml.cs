using System.ComponentModel;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LauncherGo.Abstractions.Services;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Models;
using LauncherGo.Ui.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LogBrowserView : UserControl
{
    private const string TimeSortPath = "Entry.Timestamp";
    private readonly ILocalizationService _language = ServiceLocator.GetRequiredService<ILocalizationService>();
    private readonly ILogBrowserSession _session = ServiceLocator.GetRequiredService<ILogBrowserSession>();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CancellationTokenSource _closed = new();
    private readonly Dictionary<string, List<LogTableRow>> _files = [];
    private readonly List<LogTableRow> _rows = [];
    private readonly DataGridCollectionView _view;
    private IReadOnlyList<InstanceProfile> _profiles = [];
    private IPointer? _pointer;
    private bool _refreshPending;
    private long _lastManualScroll;
    private bool _reading, _earlier, _follow = true, _updatingFilters;
    private string? _requestedFile;
    private string _query = "", _readError = "", _searchError = "";
    private Regex? _regex;
    private Func<CancellationToken, IReadOnlyList<LogEntry>>? _readScope;
    private bool _includeLauncher;

    public LogBrowserView()
    {
        _view = new DataGridCollectionView(_rows);
        InitializeComponent();
        var headerTemplate = (IDataTemplate)Resources["LogSortHeader"]!;
        foreach (var column in Table.Columns.OfType<DataGridTextColumn>())
        {
            column.HeaderTemplate = new FuncDataTemplate<object>((label, _) =>
            {
                var header = (ContentControl)headerTemplate.Build(label)!;
                header.Tag = column;
                header.Classes.Set("defaultSort", column.SortMemberPath == TimeSortPath);
                return header;
            });
        }
        _view.Filter = Matches;
        _view.SortDescriptions.Add(DataGridSortDescription.FromPath(TimeSortPath));
        Table.ItemsSource = _view;
        Table.AddHandler(PointerPressedEvent, (_, e) => _pointer = e.Pointer, RoutingStrategies.Tunnel);
        foreach (var surface in new Control[] { Table, Terminal })
        {
            surface.AddHandler(PointerWheelChangedEvent, (_, e) =>
            {
                if (e.Delta.Y != 0 && !e.KeyModifiers.HasFlag(KeyModifiers.Shift)) PauseFollowingForScroll();
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
            surface.AddHandler(PointerPressedEvent, (_, e) =>
            {
                if (e.Source is Visual visual && (visual is ScrollBar || visual.FindAncestorOfType<ScrollBar>() != null))
                    PauseFollowingForScroll();
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
            surface.AddHandler(KeyDownEvent, (_, e) =>
            {
                if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End) PauseFollowingForScroll();
            }, RoutingStrategies.Tunnel, handledEventsToo: true);
        }
        _timer.Tick += async (_, _) => await ReadAsync();
        TableColumnMenu.Attach(ColumnsButton, _language,
            () => Table.Columns.OfType<DataGridTextColumn>().Select(c =>
                new TableColumnOption(Table.Columns.IndexOf(c), c.Header?.ToString() ?? "", c.IsVisible)),
            (indices, show) => { foreach (int i in indices) Table.Columns[i].IsVisible = show; });
        ApplyLanguage();
    }

    private string L(string chinese, string english) => _language.Resolve(chinese, english);

    private void OnSortColumn(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DataGridColumn column })
        {
            column.Sort();
            e.Handled = true;
        }
    }

    internal void ApplyLanguage()
    {
        Resources["LogSearch"] = L("搜索日志（可用 /regex/ 格式输入正则表达式）", "Search logs (supports /regex/)");
        Resources["LogFilters"] = L("筛选日志", "Filter logs");
        Resources["LogCopySelected"] = L("复制勾选的原始日志", "Copy checked raw entries");
        Resources["LogCopyRaw"] = L("复制原始日志", "Copy raw entry");
        Resources["LogFollow"] = L("跟随最新日志", "Follow latest entry");
        Resources["LogEarlier"] = L("加载更早日志", "Load earlier entries");
        Resources["LogDetails"] = L("展开或收起详情", "Expand or collapse details");
        Resources["LogTime"] = L("时间", "Timestamp");
        Resources["LogLevel"] = L("级别", "Level");
        Resources["LogSource"] = L("来源", "Source");
        Resources["LogCategory"] = L("模块", "Category");
        Resources["LogObject"] = L("关联对象", "Object");
        Resources["LogMessage"] = L("消息", "Message");
        Resources["LogRaw"] = L("原始内容", "Raw message");
        Resources["LogFile"] = L("日志文件", "Log file");
        _updatingFilters = true;
        ResetOptions(LevelFilter, L("全部级别", "All levels"), Enum.GetNames<LogSeverity>());
        UpdateSourceFilter();
        UpdateFileFilter();
        _updatingFilters = false;
        RefreshView();
    }

    internal void Start(IReadOnlyList<InstanceProfile> profiles)
    {
        _profiles = profiles;
        _updatingFilters = true;
        UpdateSourceFilter();
        UpdateFileFilter();
        _updatingFilters = false;
        RefreshView();
        _timer.Start();
        _ = ReadAsync();
    }

    internal void Stop() => _timer.Stop();

    internal void ShowSource(string? profileId, string? file = null)
    {
        _updatingFilters = true;
        Search.Clear();
        _requestedFile = file;
        LevelFilter.SelectedIndex = 0;
        SourceFilter.SelectedItem = SourceFilter.Items.OfType<SourceChoice>().Skip(1)
            .FirstOrDefault(source => source.InstanceId == profileId);
        UpdateFileFilter();
        FileFilter.SelectedIndex = file == null ? 0 : FileFilter.Items.IndexOf(file);
        Filters.IsVisible = true;
        FiltersButton.Classes.Add("engaged");
        _updatingFilters = false;
        RefreshView();
    }

    internal void StartScoped(IReadOnlyList<InstanceProfile> profiles, Func<CancellationToken, IReadOnlyList<LogEntry>> read, bool includeLauncher)
    {
        _readScope = read;
        _includeLauncher = includeLauncher;
        PageHeading.IsVisible = false;
        LayoutButton.IsVisible = true;
        SourceFilter.IsVisible = profiles.Count > 1 || includeLauncher;
        _timer.Interval = TimeSpan.FromSeconds(5);
        AutomationProperties.SetName(LayoutButton, L("切换为终端", "Show terminal"));
        Start(profiles);
    }

    private void OnToggleLayout(object? sender, RoutedEventArgs e)
    {
        Terminal.IsVisible = !Terminal.IsVisible;
        Table.IsVisible = ColumnsButton.IsVisible = CopyMarked.IsVisible = !Terminal.IsVisible;
        LayoutIcon.Kind = Terminal.IsVisible ? LucideIconKind.Table : LucideIconKind.Terminal;
        AutomationProperties.SetName(LayoutButton, Terminal.IsVisible ? L("切换为表格", "Show table") : L("切换为终端", "Show terminal"));
        RefreshView();
    }

    internal void Close()
    {
        Stop();
        _closed.Cancel();
    }

    private async Task ReadAsync()
    {
        if (_reading || !IsEffectivelyVisible || _closed.IsCancellationRequested) return;
        _reading = true;
        bool earlier = _earlier;
        _earlier = false;
        var profiles = _profiles;
        try
        {
            if (_readScope is { } read)
            {
                var entries = await Task.Run(() => read(_closed.Token), _closed.Token);
                if (_closed.IsCancellationRequested || IsSelectingText() || Terminal.SelectionLength > 0) return;
                var groups = entries.GroupBy(entry => entry.FilePath).ToDictionary(group => group.Key, group => group.OrderBy(e => e.Offset).ToArray());
                bool changed = false;
                foreach (var path in _files.Keys.Except(groups.Keys).ToArray()) changed |= _files.Remove(path);
                foreach (var (path, records) in groups)
                {
                    if (_files.TryGetValue(path, out var previous) && previous.Select(r => r.Entry).SequenceEqual(records)) continue;
                    Apply(new(path, 0, records));
                    changed = true;
                }
                _readError = "";
                _refreshPending |= changed;
            }
            else
            {
                var result = await Task.Run(() => _session.Read(profiles, earlier, _closed.Token), _closed.Token);
                if (_closed.IsCancellationRequested) return;
                _readError = string.Join(Environment.NewLine, result.Errors.Distinct());
                Earlier.IsVisible = result.HasEarlier;
                foreach (var change in result.Changes) Apply(change);
                _refreshPending |= result.Changes.Count > 0;
            }
            // Refresh recycles the text controls. Keep collecting changes while the reader selects or copies.
            if (!_refreshPending || IsSelectingText() || Environment.TickCount64 - _lastManualScroll < 500)
            {
                ShowFeedback();
                return;
            }
            var anchor = !_follow ? FirstVisibleRow() : null;
            _rows.Clear();
            foreach (var rows in _files.Values) _rows.AddRange(rows);
            _updatingFilters = true;
            UpdateFileFilter();
            _updatingFilters = false;
            RefreshView();
            _refreshPending = false;
            if (anchor != null && _files.TryGetValue(anchor.Entry.FilePath, out var anchorFile) &&
                anchorFile.Find(row => row.Entry.Offset == anchor.Entry.Offset) is { } updatedAnchor &&
                _view.Contains(updatedAnchor))
                Table.ScrollIntoView(updatedAnchor, null);
        }
        catch (OperationCanceledException) when (_closed.IsCancellationRequested) { }
        catch (Exception ex) { _readError = ex.Message; ShowFeedback(); }
        finally { _reading = false; }
    }

    private bool IsSelectingText()
    {
        if (_pointer?.Captured is Visual captured && Table.IsVisualAncestorOf(captured)) return true;
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not Visual focused ||
            !Table.IsVisualAncestorOf(focused)) return false;
        return focused is SelectableTextBlock { CanCopy: true } ||
               focused.FindAncestorOfType<LogTextEditor>() is { SelectionLength: > 0 };
    }

    private void Apply(LogFileChange change)
    {
        if (!_files.TryGetValue(change.FilePath, out var rows)) _files[change.FilePath] = rows = [];
        int start = rows.Count;
        while (start > 0 && rows[start - 1].Entry.Offset >= change.ReplaceFrom) start--;
        var previous = rows.Skip(start).ToDictionary(r => r.Entry.Offset);
        rows.RemoveRange(start, rows.Count - start);
        foreach (var entry in change.Entries)
        {
            previous.TryGetValue(entry.Offset, out var row);
            rows.Add(row?.Entry == entry ? row : new LogTableRow(entry)
            {
                Expanded = row?.Expanded == true && row.Entry.Timestamp == entry.Timestamp,
                Marked = row?.Marked == true && row.Entry.Timestamp == entry.Timestamp
            });
        }
        if (rows.Count == 0) _files.Remove(change.FilePath);
    }

    private LogTableRow? FirstVisibleRow() => Table.GetVisualDescendants().OfType<DataGridRow>()
        .Where(row => row.TranslatePoint(default, Table)?.Y >= 0)
        .MinBy(row => row.TranslatePoint(default, Table)?.Y)?.DataContext as LogTableRow;

    private sealed record SourceChoice(string? InstanceId, string Label)
    {
        public override string ToString() => Label;
    }

    private void UpdateSourceFilter()
    {
        var old = SourceFilter.SelectedIndex > 0 ? SourceFilter.SelectedItem as SourceChoice : null;
        var choices = new List<SourceChoice> { new(null, L("全部来源", "All sources")) };
        if (_readScope == null || _includeLauncher) choices.Add(new(null, "LauncherGo"));
        foreach (var group in _profiles.GroupBy(p => p.ToString(), StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key))
        {
            foreach (var profile in group)
                choices.Add(new(profile.Id, group.Count() > 1 ? $"{profile} · {profile.Id}" : profile.ToString()));
        }
        SourceFilter.ItemsSource = choices;
        SourceFilter.SelectedItem = old == null ? choices[0] : choices.Skip(1).FirstOrDefault(s => s.InstanceId == old.InstanceId) ?? choices[0];
    }

    private bool MatchesSource(LogEntry entry) => SourceFilter.SelectedIndex <= 0 ||
        SourceFilter.SelectedItem is SourceChoice source && source.InstanceId == entry.InstanceId;

    private void UpdateFileFilter() => ResetOptions(FileFilter, L("全部文件", "All files"),
        _files.Where(file => MatchesSource(file.Value[0].Entry)).Select(file => Path.GetFileName(file.Key))
            .Concat(_requestedFile == null ? [] : new[] { _requestedFile }).Distinct().Order(StringComparer.OrdinalIgnoreCase));

    private static void ResetOptions(ComboBox combo, string all, IEnumerable<string> options)
    {
        var items = options.Prepend(all).ToArray();
        if (combo.ItemsSource is string[] old && old.SequenceEqual(items)) return;
        var selected = combo.SelectedIndex > 0 ? combo.SelectedItem as string : null;
        combo.ItemsSource = items;
        combo.SelectedIndex = Math.Max(0, Array.IndexOf(items, selected));
    }

    private void OnFilters(object? sender, RoutedEventArgs e)
    {
        Filters.IsVisible = !Filters.IsVisible;
        FiltersButton.Classes.Set("engaged", Filters.IsVisible || LevelFilter.SelectedIndex > 0 ||
            SourceFilter.SelectedIndex > 0 || FileFilter.SelectedIndex > 0);
    }

    private void OnFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_updatingFilters) return;
        if (sender == FileFilter && FileFilter.SelectedItem as string != _requestedFile) _requestedFile = null;
        if (sender == SourceFilter)
        {
            _requestedFile = null;
            _updatingFilters = true;
            UpdateFileFilter();
            _updatingFilters = false;
        }
        RefreshView();
    }

    private void OnSearch(object? sender, TextChangedEventArgs e)
    {
        _query = Search.Text?.Trim() ?? "";
        _regex = null;
        _searchError = "";
        if (_query.Length >= 2 && _query[0] == '/' && _query[^1] == '/')
        {
            try { _regex = new Regex(_query[1..^1], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50)); }
            catch (ArgumentException ex) { _searchError = L("正则表达式无效", "Invalid regex") + " · " + ex.Message; }
        }
        RefreshView();
    }

    private bool Matches(object obj)
    {
        var row = (LogTableRow)obj;
        var entry = row.Entry;
        if (_searchError.Length > 0 || (LevelFilter.SelectedIndex > 0 && !Equals(LevelFilter.SelectedItem, entry.Level.ToString()))
            || !MatchesSource(entry)
            || (FileFilter.SelectedIndex > 0 && !Equals(FileFilter.SelectedItem, Path.GetFileName(entry.FilePath)))) return false;
        if (_query.Length == 0) return true;
        try { return _regex?.IsMatch(row.SearchText) ?? row.SearchText.Contains(_query, StringComparison.OrdinalIgnoreCase); }
        catch (RegexMatchTimeoutException) { _searchError = L("正则搜索超时", "Regex search timed out"); return false; }
    }

    private void RefreshView()
    {
        _view.Refresh();
        if (Terminal.IsVisible)
        {
            var raw = string.Join(Environment.NewLine, _view.Cast<LogTableRow>().Select(r => r.Entry.RawMessage));
            if (Terminal.Text != raw) Terminal.Text = raw;
        }
        UpdateMarks();
        ShowFeedback();
        if (_follow && IsEffectivelyVisible) ScrollToLatest();
    }

    private void ShowFeedback()
    {
        Feedback.Text = _searchError.Length > 0 ? _searchError : _readError.Length > 0 ? _readError :
            _view.IsEmpty ? L("没有匹配的日志", "No matching entries") : null;
        Feedback.IsVisible = !string.IsNullOrEmpty(Feedback.Text);
    }

    private void OnEarlier(object? sender, RoutedEventArgs e)
    {
        SetFollow(false);
        _earlier = true;
        _ = ReadAsync();
    }

    private void OnFollow(object? sender, RoutedEventArgs e)
    {
        SetFollow(!_follow);
        if (_follow)
        {
            _session.FollowLatest();
            _ = ReadAsync();
            ScrollToLatest();
        }
    }

    private void PauseFollowingForScroll()
    {
        _lastManualScroll = Environment.TickCount64;
        SetFollow(false);
    }

    private void SetFollow(bool follow)
    {
        _follow = follow;
        FollowButton.Classes.Set("engaged", follow);
    }

    private void ScrollToLatest()
    {
        if (Terminal.IsVisible) { Terminal.ScrollToEnd(); return; }
        var latest = _view.Cast<LogTableRow>().MaxBy(r => (r.Entry.Timestamp, r.Entry.Offset));
        if (latest == null) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (_follow && Table.IsEffectivelyVisible && _view.Contains(latest)) Table.ScrollIntoView(latest, null);
        }, DispatcherPriority.Loaded);
    }

    private void OnExpand(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: LogTableRow item } button ||
            button.FindAncestorOfType<DataGridRow>() is not { } row) return;
        if (!item.Expanded) SetFollow(false);
        item.Expanded = !item.Expanded;
        row.AreDetailsVisible = item.Expanded;
    }

    private void OnLoadingRow(object? sender, DataGridRowEventArgs e) =>
        e.Row.AreDetailsVisible = e.Row.DataContext is LogTableRow { Expanded: true };

    private void OnMarkAll(object? sender, RoutedEventArgs e)
    {
        bool mark = _view.Cast<LogTableRow>().Any(row => !row.Marked);
        foreach (LogTableRow row in _view) row.Marked = mark;
        UpdateMarks();
    }

    private void OnMarked(object? sender, RoutedEventArgs e) => UpdateMarks();

    private void UpdateMarks()
    {
        var count = _view.Cast<LogTableRow>().Count(r => r.Marked);
        MarkAll.IsChecked = count == 0 ? false : count == _view.Count ? true : null;
        MarkAll.IsEnabled = !_view.IsEmpty;
        CopyMarked.IsEnabled = count > 0;
    }

    private async void OnCopyRaw(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: LogTableRow row }) await Copy(row.Entry.RawMessage);
    }

    private async void OnCopyMarked(object? sender, RoutedEventArgs e) =>
        await Copy(string.Join(Environment.NewLine, _view.Cast<LogTableRow>().Where(r => r.Marked).Select(r => r.Entry.RawMessage)));

    private async Task Copy(string text)
    {
        try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(text); }
        catch (Exception ex) { _readError = ex.Message; ShowFeedback(); }
    }
}

public sealed class LogTableRow(LogEntry entry) : INotifyPropertyChanged
{
    public LogEntry Entry => entry;
    public AvaloniaEdit.Document.TextDocument RawDocument => new(entry.RawMessage);
    public string TimeText => entry.Timestamp?.ToString("yyyy-MM-dd HH:mm:ss.fff") ?? "";
    public string Preview => entry.Message.Split('\n', 2)[0].TrimEnd('\r');
    private string? _searchText;
    public string SearchText => _searchText ??= string.Join('\n', TimeText, entry.Level, entry.Source, entry.Category,
        entry.Object, entry.EventId, Path.GetFileName(entry.FilePath), entry.RawMessage);
    private bool _expanded, _marked;
    public bool Expanded
    {
        get => _expanded;
        set { _expanded = value; PropertyChanged?.Invoke(this, new(nameof(Chevron))); }
    }
    public LucideIconKind Chevron => Expanded ? LucideIconKind.ChevronUp : LucideIconKind.ChevronDown;
    public bool Marked
    {
        get => _marked;
        set { if (value == _marked) return; _marked = value; PropertyChanged?.Invoke(this, new(nameof(Marked))); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}
