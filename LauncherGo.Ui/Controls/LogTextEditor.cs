using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Document;

namespace LauncherGo.Ui.Controls;

public sealed class LogTextEditor : SearchableTextEditor
{
    internal const int MaxLines = 1200;
    private ScrollViewer? _viewer;
    private IPointer? _pointer;
    private bool _followOutput;

    public LogTextEditor()
    {
        Classes.Add("logEditor");
        TextArea.TextView.LineTransformers.Insert(0, new LogLevelColorizer());
        ActualThemeVariantChanged += (_, _) => TextArea.TextView.Redraw();
        IsReadOnly = true;
        TextArea.CaretBrush = Brushes.Transparent;
        AddHandler(PointerPressedEvent, (_, e) => _pointer = e.Pointer, RoutingStrategies.Tunnel);
    }

    protected override void OnDocumentChanged(DocumentChangedEventArgs e)
    {
        // Undo records would keep pruned console output alive.
        if (Document is { } document) document.UndoStack.SizeLimit = 0;
        base.OnDocumentChanged(e);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_viewer != null) _viewer.ScrollChanged -= OnScrollChanged;
        base.OnApplyTemplate(e);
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

    public void AppendLine(string line) => AppendLines([line]);

    internal void AppendLines(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0) return;
        _followOutput = !IsSelecting && IsAtBottom;
        var document = Document;
        using (document.RunUpdate())
        {
            var text = string.Join(Environment.NewLine, lines);
            if (document.TextLength > 0) text = Environment.NewLine + text;
            document.Insert(document.TextLength, text, AnchorMovementType.BeforeInsertion);
            if (document.LineCount <= MaxLines) return;

            int firstRetained = document.LineCount - MaxLines + 1;
            if (!_followOutput && _viewer != null)
            {
                double removedHeight = TextArea.TextView.GetVisualTopByDocumentLine(firstRetained);
                _viewer.Offset = new Vector(_viewer.Offset.X, Math.Max(0, _viewer.Offset.Y - removedHeight));
            }
            document.Remove(0, document.GetLineByNumber(firstRetained).Offset);
        }
    }
}
