using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Controls;

internal sealed record ReportMetric(string Key, string Label, string Unit, Color Color);

internal sealed class MetricTimelineChart : Control
{
    public static readonly StyledProperty<IBrush> ForegroundProperty =
        AvaloniaProperty.Register<MetricTimelineChart, IBrush>(nameof(Foreground), Brushes.Gray);
    public IBrush Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    private PerformanceTier _tier = new();
    private readonly IReadOnlyList<ReportMetric> _metrics;
    private int[] _indices = [];
    private long _start;
    private long _end;
    private readonly bool _logarithmic;
    private readonly bool _compact;
    private readonly long _maxGap;
    private long? _cursor;
    private Rect Plot => _compact ? new(2, 2, Math.Max(1, Bounds.Width - 4), Math.Max(1, Bounds.Height - 4))
        : new(60, 35, Math.Max(1, Bounds.Width - 76), Math.Max(1, Bounds.Height - 64));
    public event Action<long?>? Hovered;
    public event Action? ZoomRequested;

    public MetricTimelineChart(PerformanceTier tier, IReadOnlyList<ReportMetric> metrics, long start, long end, bool logarithmic,
        bool compact = false, long maxGap = long.MaxValue, int? sampleCount = null)
    {
        _metrics = metrics;
        _logarithmic = logarithmic;
        _compact = compact;
        _maxGap = maxGap;
        MinHeight = compact ? 18 : 140;
        Height = compact ? 24 : 215;
        ClipToBounds = true;
        Focusable = !compact;
        IsHitTestVisible = !compact;
        if (!compact) Cursor = new Cursor(StandardCursorType.Hand);
        AutomationProperties.SetName(this, string.Join(", ", metrics.Select(metric => metric.Label)));
        this.Bind(ForegroundProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("SemiColorText2"));
        SetSamples(tier, start, end, sampleCount);
    }

    internal void SetSamples(PerformanceTier tier, long start, long end, int? sampleCount = null)
    {
        _tier = tier;
        _start = start;
        _end = Math.Max(start + 1, end);
        _indices = Enumerable.Range(0, sampleCount ?? tier.Times.Length).Where(i => tier.Times[i] >= start && tier.Times[i] <= end).ToArray();
        if (_cursor < _start || _cursor > _end) _cursor = null;
        InvalidateVisual();
    }

    public void SetCursor(long? time)
    {
        _cursor = time;
        InvalidateVisual();
    }

    internal int NearestIndex(long time)
    {
        if (_indices.Length == 0) return -1;
        int index = Array.BinarySearch(_tier.Times, _indices[0], _indices[^1] - _indices[0] + 1, time);
        if (index < 0)
        {
            index = Math.Clamp(~index, _indices[0], _indices[^1]);
            if (index > _indices[0] && time - _tier.Times[index - 1] <= _tier.Times[index] - time) index--;
        }
        return Math.Clamp(index, _indices[0], _indices[^1]);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var position = e.GetPosition(this);
        if (!Plot.Contains(position)) { Hovered?.Invoke(null); return; }
        var index = NearestIndex(_start + (long)(Math.Clamp((position.X - Plot.X) / Plot.Width, 0, 1) * (_end - _start)));
        Hovered?.Invoke(index >= 0 ? _tier.Times[index] : null);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _indices.Length == 0) return;
        if (e.Key is Key.Enter or Key.Space && ZoomRequested != null)
            ZoomRequested?.Invoke();
        else
        {
            int current = _cursor is { } cursor ? NearestIndex(cursor) : _indices[0] - 1;
            var next = e.Key switch
            {
                Key.Left => Math.Max(_indices[0], current - 1),
                Key.Right => Math.Min(_indices[^1], current + 1),
                Key.Home => _indices[0],
                Key.End => _indices[^1],
                _ => -1
            };
            if (next < 0) return;
            Hovered?.Invoke(_tier.Times[next]);
        }
        e.Handled = true;
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Hovered?.Invoke(null);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left) ZoomRequested?.Invoke();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.DrawRectangle(Brushes.Transparent, null, new Rect(Bounds.Size));
        var plot = Plot;
        var gridBrush = new SolidColorBrush(Colors.Gray, 0.22);
        var values = _metrics.SelectMany(metric => _indices.Select(i => _tier.Value(metric.Key, i)))
            .OfType<double>().Where(value => !_logarithmic || value > 0).ToArray();
        double low = 0, high = 1;
        if (values.Length > 0)
        {
            if (_logarithmic)
            {
                low = Math.Floor(Math.Log10(values.Min()));
                high = Math.Max(low + 1, Math.Ceiling(Math.Log10(values.Max())));
            }
            else if (_compact)
            {
                double padding = Math.Max(.5, (values.Max() - values.Min()) * .12);
                low = Math.Max(0, values.Min() - padding);
                high = Math.Max(low + 1, values.Max() + padding);
            }
            else high = Math.Max(1, values.Max()) * 1.05;
        }
        double Scale(double value) => _logarithmic ? Math.Log10(value) : value;
        double X(long time) => plot.X + (time - _start) / (double)(_end - _start) * plot.Width;
        double Y(double value) => plot.Bottom - (Scale(value) - low) / (high - low) * plot.Height;
        void Text(string value, double x, double y, IBrush? brush = null, double maxWidth = double.PositiveInfinity)
        {
            var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default), 11, brush ?? Foreground) { MaxTextWidth = Math.Max(1, maxWidth), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
            context.DrawText(text, new Point(x, y));
        }
        for (int step = 0; !_compact && step <= 3; step++)
        {
            double value = low + (high - low) * step / 3;
            double y = plot.Bottom - step * plot.Height / 3;
            context.DrawLine(new Pen(gridBrush), new Point(plot.X, y), new Point(plot.Right, y));
            Text((_logarithmic ? Math.Pow(10, value) : value).ToString("0.##", CultureInfo.CurrentCulture), 0, y - 7, maxWidth: 55);
        }
        if (!_compact)
        {
            Text(DateTimeOffset.FromUnixTimeMilliseconds(_start).ToLocalTime().ToString("HH:mm:ss"), plot.X, plot.Bottom + 7);
            Text(DateTimeOffset.FromUnixTimeMilliseconds(_end).ToLocalTime().ToString("HH:mm:ss"), Math.Max(plot.X, plot.Right - 53), plot.Bottom + 7);
        }
        var selected = _cursor.HasValue ? NearestIndex(_cursor.Value) : _indices.LastOrDefault(-1);
        for (int metricIndex = 0; metricIndex < _metrics.Count; metricIndex++)
        {
            var metric = _metrics[metricIndex];
            IBrush brush = _compact ? Foreground : new SolidColorBrush(metric.Color);
            var width = Bounds.Width / _metrics.Count;
            var current = _tier.Value(metric.Key, selected);
            if (!_compact) Text($"{metric.Label}  {(current.HasValue ? current.Value.ToString("0.##") : "—")} {metric.Unit}", metricIndex * width, 5, brush, width - 8);
            var geometry = new StreamGeometry();
            using (var path = geometry.Open())
            {
                bool drawing = false;
                long lastTime = 0;
                foreach (int i in _indices)
                {
                    if (drawing && _tier.Times[i] - lastTime > _maxGap) { path.EndFigure(false); drawing = false; }
                    lastTime = _tier.Times[i];
                    if (_tier.Value(metric.Key, i) is not { } value || _logarithmic && value <= 0)
                    {
                        if (drawing) path.EndFigure(false);
                        drawing = false;
                        continue;
                    }
                    var point = new Point(X(_tier.Times[i]), Y(value));
                    if (!drawing) path.BeginFigure(point, false); else path.LineTo(point);
                    drawing = true;
                }
                if (drawing) path.EndFigure(false);
            }
            context.DrawGeometry(null, new Pen(brush, 1.6), geometry);
            if (selected >= 0 && current is { } cursorValue && (!_logarithmic || cursorValue > 0))
                context.DrawEllipse(brush, null, new Point(X(_tier.Times[selected]), Y(cursorValue)), _compact ? 2 : 3, _compact ? 2 : 3);
        }
        if (_cursor.HasValue && selected >= 0)
            context.DrawLine(new Pen(Foreground, 1, new DashStyle([3, 3], 0)),
                new Point(X(_tier.Times[selected]), plot.Y), new Point(X(_tier.Times[selected]), plot.Bottom));
    }
}
