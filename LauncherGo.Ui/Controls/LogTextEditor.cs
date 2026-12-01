using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;

namespace LauncherGo.Ui.Controls;

public sealed class LogTextEditor : TextEditor
{
    private ScrollViewer? _viewer;
    private IPointer? _pointer;
    private bool _followOutput;

    protected override Type StyleKeyOverride => typeof(TextEditor);

    public LogTextEditor()
    {
        IsReadOnly = true;
        WordWrap = true;
        Options.AllowScrollBelowDocument = false;
        TextArea.CaretBrush = Brushes.Transparent;
        TextArea.Bind(TextArea.SelectionBrushProperty, this.GetResourceObservable("TextBlockSelectionBackground"));
        TextArea.Bind(TextArea.SelectionForegroundProperty, this.GetResourceObservable("TextBlockSelectionForeground"));
        AddHandler(PointerPressedEvent, (_, e) => _pointer = e.Pointer, RoutingStrategies.Tunnel);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_viewer != null) _viewer.ScrollChanged -= OnScrollChanged;
        base.OnApplyTemplate(e);
        SearchPanel.Classes.Add("logSearch");
        _viewer = e.NameScope.Get<ScrollViewer>("PART_ScrollViewer");
        _viewer.ScrollChanged += OnScrollChanged;
    }

    private bool IsSelecting => SelectionLength > 0 ||
        (_pointer?.Captured is Visual target && this.IsVisualAncestorOf(target));

    private bool IsAtBottom => _viewer == null || _viewer.Offset.Y >= _viewer.ScrollBarMaximum.Y - 1;

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (_viewer == null || !_followOutput) return;
        if (e.ExtentDelta.Y != 0 || e.ViewportDelta.Y != 0)
        {
            if (!IsSelecting) _viewer.Offset = new Vector(_viewer.Offset.X, _viewer.ScrollBarMaximum.Y);
        }
        else if (e.OffsetDelta.Y != 0)
        {
            _followOutput = IsAtBottom;
        }
    }

    public void AppendLine(string line)
    {
        const int maxLines = 1200;
        _followOutput = !IsSelecting && IsAtBottom;
        var document = Document;
        using (document.RunUpdate())
        {
            var text = document.TextLength == 0 ? line : Environment.NewLine + line;
            document.Insert(document.TextLength, text, AnchorMovementType.BeforeInsertion);
            if (document.LineCount <= maxLines) return;

            int firstRetained = document.LineCount - maxLines + 1;
            if (!_followOutput && _viewer != null)
            {
                double removedHeight = TextArea.TextView.GetVisualTopByDocumentLine(firstRetained);
                _viewer.Offset = new Vector(_viewer.Offset.X, Math.Max(0, _viewer.Offset.Y - removedHeight));
            }
            document.Remove(0, document.GetLineByNumber(firstRetained).Offset);
        }
    }
}
