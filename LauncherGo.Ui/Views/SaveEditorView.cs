using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.SaveEditor;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

internal sealed partial class SaveEditorView : UserControl
{
    private static readonly (string Name, LucideIconKind Icon)[] Modules =
    [
        ("Overview", LucideIconKind.LayoutDashboard), ("Browser", LucideIconKind.Database), ("Console", LucideIconKind.Terminal),
        ("Players", LucideIconKind.Users), ("World", LucideIconKind.Globe), ("Chunks", LucideIconKind.Boxes),
        ("Analyzer", LucideIconKind.Map), ("Repair", LucideIconKind.Wrench), ("Compare", LucideIconKind.GitCompare),
        ("Backups", LucideIconKind.Archive)
    ];
    private readonly Window _owner;
    private readonly SaveSession _save;
    private readonly string _instance;
    private readonly ILocalizationService _language;
    private readonly Action _instances;
    private readonly Func<Task> _saves;
    private readonly CancellationTokenSource _life = new();
    private CancellationTokenSource? _operation;
    private int _module;
    private SaveResult? _result;
    private DataGrid? _table;
    private Action<object?[]>? _select;
    private Bitmap? _image;
    private int _generation;
    private bool _closed;
    private string? _exportTable;
    private string _exportFilter = "";

    internal SaveEditorView(Window owner, SaveSession save, string instance, ILocalizationService language,
        Action instances, Func<Task> saves)
    {
        _owner = owner; _save = save; _instance = instance; _language = language;
        _instances = instances; _saves = saves;
        InitializeComponent();
        FileTitle.Text = Path.GetFileName(save.Source);
        ToolTip.SetTip(FileTitle, save.Source);
        CancelWork.Click += (_, _) => _operation?.Cancel();
        SizeChanged += (_, e) =>
        {
            bool compact = e.NewSize.Width < 720;
            Grid.SetRow(FileActions, compact ? 1 : 0);
            Grid.SetColumn(FileActions, compact ? 0 : 1);
            Grid.SetColumnSpan(FileActions, compact ? 2 : 1);
            FileActions.HorizontalAlignment = compact ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            EditorHeader.RowSpacing = compact ? 6 : 0;
        };
        ModuleTabs.SelectionChanged += (_, e) =>
        {
            if (e.Source == ModuleTabs && ModuleTabs.SelectedIndex >= 0 && ModuleTabs.SelectedIndex != _module)
            { _module = ModuleTabs.SelectedIndex; ShowModule(); }
        };
        ApplyLanguage();
    }

    private static WrapPanel Bar() => new() { Classes = { "saveTools" } };
    private string T(string key) => _language["SaveIde" + key];
    private string L(string zh, string en) => _language.Resolve(zh, en);
    private static TControl Named<TControl>(TControl control, string name) where TControl : Control
    { AutomationProperties.SetName(control, name); return control; }

    internal void ApplyLanguage()
    {
        int selected = _module;
        Breadcrumb.Children.Clear();
        void Link(string title, Func<Task> action)
        {
            var link = Named(new HyperlinkButton { Content = title, Padding = new Thickness(2) }, title);
            link.Click += async (_, _) => await action();
            Breadcrumb.Children.Add(link);
            Breadcrumb.Children.Add(new TextBlock { Text = "/", VerticalAlignment = VerticalAlignment.Center });
        }
        Link(L("实例", "Instances"), () => { _instances(); return Task.CompletedTask; });
        Breadcrumb.Children.Add(new TextBlock { Text = _instance, MaxWidth = 230, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
        Breadcrumb.Children.Add(new TextBlock { Text = "/", VerticalAlignment = VerticalAlignment.Center });
        Link(L("存档", "Saves"), _saves);
        Breadcrumb.Children.Add(new TextBlock { Text = L("编辑", "Edit"), VerticalAlignment = VerticalAlignment.Center });
        CancelWork.Content = L("取消", "Cancel");
        ModuleTabs.ItemsSource = Modules.Select(m =>
        {
            var label = T(m.Name);
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            panel.Children.Add(new LucideIcon { Kind = m.Icon, Size = 16, Classes = { "tabIcon" } });
            panel.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Classes = { "tabLabel" } });
            return Named(new TabItem { Header = panel, Classes = { "saveModule" } }, label);
        }).ToArray();
        ModuleTabs.SelectedIndex = selected;
        ShowModule();
    }

    internal void Close()
    {
        _closed = true; _life.Cancel(); _operation?.Cancel(); _life.Dispose();
        _image?.Dispose(); _image = null;
    }

    private Button Action(Panel bar, string title, Func<Task> click, bool enabled = true)
    {
        var button = Named(new Button { Content = title, IsEnabled = enabled }, title);
        button.Click += async (_, _) =>
        {
            try { await click(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { if (!_closed) ResultStatus.Text = ex.Message; }
        };
        bar.Children.Add(button);
        if (title is "‹" or "›")
        {
            var label = T(title == "‹" ? "Previous" : "Next");
            AutomationProperties.SetName(button, label);
            ToolTip.SetTip(button, label);
            button.Content = new LucideIcon { Kind = title == "‹" ? LucideIconKind.ChevronLeft : LucideIconKind.ChevronRight, Size = 16 };
        }
        return button;
    }
    private TextBox Input(Panel bar, string title, string value = "", double width = 155)
    {
        var box = Named(new TextBox { PlaceholderText = title, Text = value, Width = width }, title);
        bar.Children.Add(box);
        return box;
    }
    private ComboBox Choices(Panel bar, string title, string[] values, int index = 0)
    {
        var list = Named(new ComboBox { ItemsSource = values, SelectedIndex = values.Length == 0 ? -1 : index, MaxWidth = 235 }, title);
        bar.Children.Add(list); return list;
    }

    private async Task Work<TValue>(Func<CancellationToken, TValue> action, Action<TValue> show)
    {
        if (_closed || _operation != null) return;
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(_life.Token);
        int generation = _generation;
        _operation = operation; CancelWork.IsVisible = true;
        FileActions.IsEnabled = ModuleTools.IsEnabled = ModuleInput.IsEnabled = Inspector.IsEnabled = ResultActions.IsEnabled = false;
        ResultStatus.Text = T("Working");
        try
        {
            var value = await Task.Run(() => action(operation.Token), operation.Token);
            if (!_closed && generation == _generation && !operation.IsCancellationRequested)
            {
                ResultStatus.Text = "";
                show(value);
            }
        }
        catch (Exception) when (operation.IsCancellationRequested) { if (!_closed && generation == _generation) ResultStatus.Text = L("已取消", "Canceled"); }
        catch (Exception ex) { if (!_closed && generation == _generation) ResultStatus.Text = ex.Message; }
        finally
        {
            if (_operation == operation)
            {
                _operation = null; CancelWork.IsVisible = false;
                FileActions.IsEnabled = ModuleTools.IsEnabled = ModuleInput.IsEnabled = Inspector.IsEnabled = ResultActions.IsEnabled = true;
                if (!_closed) GlobalActions();
            }
        }
    }
    private Task Run(Func<CancellationToken, SaveResult> query) => Work(query, ShowResult);
    private Task Change(Action<CancellationToken> edit, Func<CancellationToken, SaveResult> refresh) =>
        Run(t => { edit(t); return refresh(t); });

    private void GlobalActions()
    {
        FileActions.Children.Clear();
        EditMode.Text = T(_save.Editing ? "Editing" : "ReadOnly");
        Button primary;
        if (!_save.Editing)
            primary = Action(FileActions, T("EditCopy"), () => Work(t => _save.BeginEdit(t), _ => ShowModule()));
        else
        {
            Action(FileActions, T("Undo"), () => Work(_ => { _save.Undo(); return true; }, _ => ShowModule()), _save.CanUndo);
            Action(FileActions, T("Redo"), () => Work(_ => { _save.Redo(); return true; }, _ => ShowModule()), _save.CanRedo);
            Action(FileActions, T("History"), () =>
            {
                var log = _save.History();
                var history = new TextBox { IsReadOnly = true, AcceptsReturn = true, Height = 115,
                    Text = string.Join(Environment.NewLine, log.Rows.Select(r => string.Join("   ", r.Select(SaveResult.Display)))) };
                Named(history, T("History"));
                var previous = ModuleInput.Content;
                var panel = new DockPanel(); var close = new Button { Content = L("关闭", "Close") };
                close.Click += (_, _) => ModuleInput.Content = previous;
                DockPanel.SetDock(close, Dock.Right); panel.Children.Add(close); panel.Children.Add(history);
                ModuleInput.Content = panel;
                return Task.CompletedTask;
            });
            primary = Action(FileActions, T("Publish"), async () =>
            {
                var path = await Destination("vcdbs", Path.GetFileNameWithoutExtension(_save.Source) + " (edited)");
                if (path != null) await Work(t => { _save.Publish(path, t); return path; }, p => ResultStatus.Text = p);
            });
        }
        primary.Classes.Add("savePrimary");
    }

    private void ShowModule()
    {
        if (_closed) return;
        _generation++; _operation?.Cancel(); _operation = null;
        CancelWork.IsVisible = false; FileActions.IsEnabled = ModuleTools.IsEnabled = ModuleInput.IsEnabled = Inspector.IsEnabled = ResultActions.IsEnabled = true;
        ResultActions.Children.Clear();
        ResultStatus.Text = ""; ModuleTools.Children.Clear(); ModuleInput.Content = ModuleOutput.Content = Inspector.Content = null;
        _result = null; _table = null; _select = null; _exportTable = null;
        _image?.Dispose(); _image = null;
        GlobalActions();
        switch (_module)
        {
            case 0:
                Action(ModuleTools, T("Integrity"), () => Run(t => _save.Sql("PRAGMA integrity_check", t)));
                Action(ModuleTools, T("Statistics"), () => Run(_save.Stats));
                Action(ModuleTools, T("Schema"), () => Run(t => _save.Schema(t)));
                AddExport();
                _ = Work(_save.Overview, ShowOverview);
                break;
            case 1: BrowserPage(); break;
            case 2: ConsolePage(); break;
            case 3: PlayersPage(); break;
            case 4: WorldPage(); break;
            case 5: ChunksPage(); break;
            case 6: AnalyzerPage(); break;
            case 7: RepairPage(); break;
            case 8: ComparePage(); break;
            case 9: BackupsPage(); break;
        }
    }

    private sealed class GridRow(object?[] values, Func<object?[], string[]> display)
    {
        public object?[] Values { get; } = values;
        public string[] Cells { get; } = display(values);
    }
    private string ColumnLabel(string name)
    {
        string key = "SaveIdeCol" + name.Replace(" ", "");
        string label = _language[key];
        return label == key ? name : label;
    }
    private void ShowResult(SaveResult result)
    {
        _result = result;
        if (ResultActions.Children.OfType<Button>().FirstOrDefault(b => b.Flyout is MenuFlyout) is { } export)
            export.IsEnabled = true;
        string[] Cells(object?[] row)
        {
            var text = row.Select(SaveResult.Display).ToArray();
            if (_module is 0 or 4 && result.Columns[0] == "Field" && row[0] is string field)
            {
                string prefix = field is "Bytes" or "File" ? "Col" : "";
                string key = "SaveIde" + prefix + field;
                if (!field.StartsWith("config.", StringComparison.Ordinal) && _language[key] is { } label && label != key) text[0] = label;
            }
            return text;
        }
        var table = _table = new DataGrid
        {
            IsReadOnly = true, AutoGenerateColumns = false, CanUserResizeColumns = true, CanUserReorderColumns = false,
            CanUserSortColumns = false, HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, RowHeight = 32, ColumnHeaderHeight = 34,
            ItemsSource = result.Rows.Select(r => new GridRow(r, Cells)).ToArray()
        };
        for (int i = 0; i < result.Columns.Length; i++)
        {
            var name = result.Columns[i];
            bool compact = name is "X" or "Y" or "Z" or "ms" or "Dimension" or "Count" or "Bytes";
            double weight = name is "Value" or "Finding" or "sql" or "After" or "Before" or "data" ? 2.4 : compact ? .8 : 1.4;
            table.Columns.Add(new DataGridTextColumn { Header = ColumnLabel(name), Binding = new Binding($"Cells[{i}]"),
                Width = new DataGridLength(weight, DataGridLengthUnitType.Star), MinWidth = compact ? 58 : 94 });
        }
        table.SelectionChanged += (_, _) => { if (table.SelectedItem is GridRow row) _select?.Invoke(row.Values); };
        ModuleOutput.Content = table;
        ResultStatus.Text = _language.Format("SaveIdeRows", result.Rows.Count) + (result.Truncated ? " · " + T("Limited") : "");
    }

    private void AddExport()
    {
        var menu = new MenuFlyout();
        foreach (var format in new[] { "json", "csv", "txt", "sql" })
        {
            var item = new MenuItem { Header = format.ToUpperInvariant() };
            item.Click += async (_, _) =>
            {
                try { await Export(format); }
                catch (Exception ex) { if (!_closed) ResultStatus.Text = ex.Message; }
            };
            menu.Items.Add(item);
        }
        var export = Named(new Button { Content = L("导出", "Export"), Flyout = menu, IsEnabled = _result != null }, T("Format"));
        ResultActions.Children.Add(export);

        async Task Export(string format)
        {
            if (_result == null) return;
            var result = _result; var table = _exportTable; var filter = _exportFilter;
            var path = await Destination(format, Modules[_module].Name);
            if (path != null) await Work(t =>
            {
                WriteNew(path, stream =>
                {
                    if (table != null) _save.ExportTable(table, filter, format, stream, t);
                    else result.Export(stream, format);
                });
                return path;
            }, p => ResultStatus.Text = p);
        }
    }
    private Task<bool> Confirm(string title, string message) => ConfirmationWindow.Ask(_owner, title, message, L("应用", "Apply"), true);
    private async Task<string?> Pick(string extension)
    {
        var type = new FilePickerFileType(extension.ToUpperInvariant()) { Patterns = ["*." + extension] };
        var selection = await _owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = [type], AllowMultiple = false });
        return selection.FirstOrDefault()?.TryGetLocalPath();
    }
    private async Task<string?> Destination(string extension, string suggested)
    {
        var file = await _owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = suggested + "." + extension, DefaultExtension = extension,
            FileTypeChoices = [new FilePickerFileType(extension.ToUpperInvariant()) { Patterns = ["*." + extension] }]
        });
        return file?.TryGetLocalPath();
    }
    private static void WriteNew(string path, Action<Stream> write)
    {
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { using (var file = new FileStream(tmp, FileMode.CreateNew)) write(file); File.Move(tmp, path); }
        finally { File.Delete(tmp); }
    }
}
