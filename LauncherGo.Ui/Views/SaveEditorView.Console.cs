using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using AvaloniaEdit;
using LauncherGo.SaveEditor;
using LauncherGo.Ui.Controls;

namespace LauncherGo.Ui.Views;

internal sealed partial class SaveEditorView
{
    private sealed class Terminal(int number)
    {
        public int Number { get; } = number;
        public string Script = "save info;";
        public ConsoleMode Mode;
        public SaveResult? Result;
        public readonly List<string> History = [];
        public int Cursor;
        public readonly SaveResult Log = new("Date", "Mode", "Command", "ms", "Result");
    }
    private readonly List<Terminal> _terminals = [new(1)];
    private int _activeTerminal, _nextTerminal = 2;

    private void ConsolePage()
    {
        ModuleTools.Children.Clear(); ResultActions.Children.Clear(); ModuleOutput.Content = null; _result = null;
        _select = null;
        var terminal = _terminals[_activeTerminal];
        RepairIssue? selectedRepair = null;
        var tabs = new TabControl();
        tabs.ItemsSource = _terminals.Select(t => new TabItem { Header = $"{T("Terminal")} {t.Number}" }).ToArray();
        tabs.SelectedIndex = _activeTerminal;
        tabs.SelectionChanged += (_, _) =>
        {
            if (tabs.SelectedIndex >= 0 && tabs.SelectedIndex != _activeTerminal)
            { _activeTerminal = tabs.SelectedIndex; ConsolePage(); }
        };
        var area = new StackPanel { Spacing = 6 };
        area.Children.Add(tabs);
        var editor = Named(new TextEditor { Text = terminal.Script, Height = 78, ShowLineNumbers = true, FontFamily = FontFamily.Parse("monospace") }, T("Console"));
        ConfigSyntaxColorizer.Install(editor, ".scl"); area.Children.Add(editor);
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .8 };
        area.Children.Add(hint); ModuleInput.Content = area;
        var modes = Choices(ModuleTools, T("Mode"), ["Save", "SQL", "Repair"], (int)terminal.Mode);
        var sql = new[] { "SELECT * FROM ", "SELECT count(*) FROM ", "UPDATE ", "INSERT INTO ", "DELETE FROM ", "PRAGMA table_info(", "PRAGMA integrity_check;" };
        string[] Candidates()
        {
            var prefix = editor.Text.TrimStart().TrimEnd(';');
            var choices = terminal.Mode == ConsoleMode.SQL ? sql.AsEnumerable() : SaveSession.Commands.AsEnumerable();
            if (terminal.Mode == ConsoleMode.Repair) choices = choices.Where(x => x.StartsWith("repair "));
            return choices.Where(c => c.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                (c.Contains(' ') && prefix.StartsWith(string.Join(' ', c.Split(' ').Take(2)) + " ", StringComparison.OrdinalIgnoreCase))).Take(5).ToArray();
        }
        void Hints() => hint.Text = "Ctrl+Enter  ·  Tab  ·  Alt+↑/↓   " + string.Join("    ", Candidates());
        modes.SelectionChanged += (_, _) => { terminal.Mode = (ConsoleMode)modes.SelectedIndex; Hints(); };
        editor.TextChanged += (_, _) => { terminal.Script = editor.Text; Hints(); };
        async Task ApplyRepair()
        {
            if (selectedRepair == null) { ResultStatus.Text = T("ChooseRepair"); return; }
            string preview = _save.PreviewRepair(selectedRepair);
            if (!_save.Editing) { ResultStatus.Text = preview; return; }
            if (await Confirm(T("RepairPreview"), preview))
            {
                var issue = selectedRepair;
                await Work(t => _save.ApplyRepair(issue, true, t), result =>
                {
                    selectedRepair = null; _select = null; terminal.Result = result; ShowResult(result);
                    terminal.Log.Add(DateTime.Now.ToString("G"), "Repair", issue.Action, null, "ok");
                });
            }
        }
        async Task Execute()
        {
            string input = editor.Text;
            if (input.Trim().Length == 0) return;
            terminal.History.Add(input); terminal.Cursor = terminal.History.Count;
            var mode = terminal.Mode;
            var timer = Stopwatch.StartNew();
            bool repairCommand = mode != ConsoleMode.SQL && input.Trim().TrimEnd(';').TrimEnd().Equals("repair database", StringComparison.OrdinalIgnoreCase);
            selectedRepair = null; _select = null;
            await Work(t =>
            {
                try { return (Result: _save.Execute(mode, input, t), Error: (string?)null); }
                catch (Exception ex) when (!t.IsCancellationRequested) { return (Result: (SaveResult?)null, Error: ex.Message); }
            }, outcome =>
            {
                terminal.Log.Add(DateTime.Now.ToString("G"), mode.ToString(), input, timer.ElapsedMilliseconds, outcome.Error ?? "ok");
                if (outcome.Result is { } result)
                {
                    terminal.Result = result; ShowResult(result); ResultStatus.Text += $" · {timer.ElapsedMilliseconds} ms";
                    if (repairCommand)
                    {
                        var issues = _save.LastScan().Issues.Where(i => i.Action != null).ToList();
                        if (issues.Count == 1) selectedRepair = issues[0];
                        _select = row => selectedRepair = issues.FirstOrDefault(i => i.Table == row[0]?.ToString() &&
                            i.Key == row[1]?.ToString() && i.Finding == row[2]?.ToString());
                        if (issues.Count > 0) ResultStatus.Text += " · " + T("ChooseRepair");
                    }
                }
                else
                {
                    ResultStatus.Text = outcome.Error;
                    var loc = Regex.Match(outcome.Error ?? "", @"\[(\d+)\]");
                    if (loc.Success && int.TryParse(loc.Groups[1].Value, out int n))
                    { editor.CaretOffset = Math.Clamp(n - 1, 0, editor.Text.Length); editor.TextArea.Focus(); }
                }
            });
        }
        editor.AddHandler(KeyDownEvent, async (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers.HasFlag(KeyModifiers.Control)) { e.Handled = true; await Execute(); }
            else if (e.Key == Key.Tab && e.KeyModifiers == KeyModifiers.None && Candidates().FirstOrDefault() is { } next && editor.Text != next)
            { e.Handled = true; editor.Text = next; editor.CaretOffset = next.Length; }
            else if (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && e.Key is Key.Up or Key.Down && terminal.History.Count > 0)
            {
                e.Handled = true;
                terminal.Cursor = Math.Clamp(terminal.Cursor + (e.Key == Key.Up ? -1 : 1), 0, terminal.History.Count);
                editor.Text = terminal.Cursor == terminal.History.Count ? "" : terminal.History[terminal.Cursor]; editor.CaretOffset = editor.Text.Length;
            }
        }, RoutingStrategies.Tunnel);
        Action(ModuleTools, T("Execute"), Execute);
        Action(ModuleTools, T("RepairPreview"), ApplyRepair);
        Action(ModuleTools, T("NewTerminal"), () => { _terminals.Add(new(_nextTerminal++)); _activeTerminal = _terminals.Count - 1; ConsolePage(); return Task.CompletedTask; });
        Action(ModuleTools, L("关闭", "Close"), () => { _terminals.RemoveAt(_activeTerminal); _activeTerminal = Math.Max(0, _activeTerminal - 1); ConsolePage(); return Task.CompletedTask; }, _terminals.Count > 1);
        Action(ModuleTools, T("History"), () => { ShowResult(terminal.Log); return Task.CompletedTask; });
        AddExport(); Hints();
        if (terminal.Result != null) ShowResult(terminal.Result);
    }
}
