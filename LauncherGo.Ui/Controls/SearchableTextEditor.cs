using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Search;

namespace LauncherGo.Ui.Controls;

public class SearchableTextEditor : TextEditor
{
    private SearchPanel? _styledPanel;
    protected override Type StyleKeyOverride => typeof(TextEditor);

    public SearchableTextEditor()
    {
        Classes.Add("searchableEditor");
        WordWrap = true;
        Options.AllowScrollBelowDocument = false;
        TextArea.SelectionChanged += (_, _) =>
        {
            if (SearchPanel is { IsOpened: true, IsKeyboardFocusWithin: true })
                TextArea.Classes.Set("searchSelection", !TextArea.Selection.IsEmpty);
        };
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.Source is Visual hit && SearchPanel?.IsVisualAncestorOf(hit) != true)
                TextArea.Classes.Remove("searchSelection");
        }, RoutingStrategies.Tunnel);
        TextArea.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Source != TextArea || SearchPanel?.IsOpened != true) return;
            if (SearchCommands.FindNext.Gesture.Matches(e) || SearchCommands.FindPrevious.Gesture.Matches(e))
                TextArea.Classes.Add("searchSelection");
            else if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) || ApplicationCommands.SelectAll.Gesture.Matches(e))
                TextArea.Classes.Remove("searchSelection");
        }, RoutingStrategies.Tunnel);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (SearchPanel == _styledPanel) return;
        if (_styledPanel != null)
        {
            _styledPanel.SearchOptionsChanged -= OnSearchChanged;
            _styledPanel.DetachedFromVisualTree -= OnSearchClosed;
        }
        _styledPanel = SearchPanel;
        _styledPanel.Classes.Add("logSearch");
        _styledPanel.SearchOptionsChanged += OnSearchChanged;
        _styledPanel.DetachedFromVisualTree += OnSearchClosed;
    }

    private void OnSearchChanged(object? sender, SearchOptionsChangedEventArgs e) =>
        TextArea.Classes.Set("searchSelection", SearchPanel.IsOpened && !string.IsNullOrEmpty(e.SearchPattern));
    private void OnSearchClosed(object? sender, VisualTreeAttachmentEventArgs e) => TextArea.Classes.Remove("searchSelection");
}
