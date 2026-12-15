using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;

namespace MonitoringPC365;

internal enum Metric { Disk, Cpu, Ram, MemoryHistory, CacheHistory }

public sealed class TrendChart : FrameworkElement
{
    private static readonly Brush GridColor = ColorBrush("#2A3A51");
    private static readonly Brush TextColor = ColorBrush("#A8B8CF");
    private static readonly Brush ReadColor = ColorBrush("#5EE7C6");
    private static readonly Brush WriteColor = ColorBrush("#FFB467");
    private static readonly Brush CpuColor = ColorBrush("#83BBFF");
    private static readonly Brush RamColor = ColorBrush("#C3A6FF");
    private static readonly Typeface Typeface = new("Segoe UI");
    private Sample[] samples = [];
    private Sample? selected;
    private Sample? intervalStart;
    private long? dragStart;
    private static readonly Brush SelectionColor = ColorBrush("#305EE7C6");
    private Rect plot;
    private double scale;

    internal Metric Metric { get; set; }
    internal string DiskName { get; set; } = DiskStats.All;
    internal event Action<Sample?>? Picked;
    internal event Action<Sample, Sample>? IntervalPicked;

    protected override AutomationPeer? OnCreateAutomationPeer() =>
        Focusable ? new FrameworkElementAutomationPeer(this) : base.OnCreateAutomationPeer();

    protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusedChanged(e);
        InvalidateVisual();
    }

    private static Brush ColorBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    internal void Update(Sample[] values, Sample? selection, Sample? start)
    {
        samples = values;
        selected = selection;
        intervalStart = start;
        InvalidateVisual();
    }

    private double X(Sample sample) => plot.Left + (sample.Tick - samples[0].Tick) * scale;

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        bool disk = Metric == Metric.Disk;
        bool cache = Metric == Metric.CacheHistory;
        bool axes = disk || cache || Metric == Metric.MemoryHistory;
        if (ActualWidth < 105 || ActualHeight < 38)
            return;

        if (IsKeyboardFocused)
            dc.DrawRoundedRectangle(null, new Pen(ReadColor, 2),
                new Rect(1, 1, ActualWidth - 2, ActualHeight - 2), 4, 4);

        plot = axes ? new Rect(78, 10, ActualWidth - 104, ActualHeight - 37)
                    : new Rect(1, 2, ActualWidth - 2, ActualHeight - 4);
        double ceiling = 100;
        if (disk)
        {
            double peak = samples.Select(s => s.Disk(DiskName))
                .Select(d => Math.Max(d.Read ?? 0, d.Written ?? 0)).DefaultIfEmpty().Max();
            ceiling = Math.Max(1024, peak * 1.08);
        }
        else if (cache)
        {
            double peak = samples.Select(s => Math.Max(s.Cache.Resident ?? 0, s.Cache.Standby ?? 0)).DefaultIfEmpty().Max();
            ceiling = Math.Max(1024, peak * 1.08);
        }
        var gridPen = new Pen(GridColor, 1);
        for (int i = 0; i <= 2; i++)
        {
            double y = plot.Top + plot.Height * i / 2;
            dc.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            if (axes)
            {
                double value = ceiling * (2 - i) / 2;
                string label = Metric switch
                {
                    Metric.Disk => Display.Rate(value),
                    Metric.CacheHistory when ceiling >= 1L << 30 => $"{value / 1073741824d:N2} GiB",
                    Metric.CacheHistory => Display.Bytes((long)value),
                    _ => $"{value} %"
                };
                Label(dc, label, 0, y - 8);
            }
        }
        if (samples.Length == 0)
            return;

        scale = plot.Width / Math.Max(1, samples[^1].Tick - samples[0].Tick);
        if (dragStart is long anchor)
            Highlight(dc, X(Nearest(anchor)), Mouse.GetPosition(this).X);
        else if (intervalStart != null && selected != null)
            Highlight(dc, X(intervalStart), X(selected));
        if (axes)
        {
            Label(dc, samples[0].Time.ToString("HH:mm:ss"), plot.Left - 22, plot.Bottom + 7);
            if (samples.Length > 1)
                Label(dc, samples[^1].Time.ToString("HH:mm:ss"), plot.Right - 22, plot.Bottom + 7);
        }
        if (disk)
        {
            DrawSeries(dc, s => s.Disk(DiskName).Written, WriteColor, ceiling);
            DrawSeries(dc, s => s.Disk(DiskName).Read, ReadColor, ceiling);
        }
        else if (cache)
        {
            DrawSeries(dc, s => s.Cache.Standby, WriteColor, ceiling);
            DrawSeries(dc, s => s.Cache.Resident, ReadColor, ceiling);
        }
        else if (Metric == Metric.Cpu)
            DrawSeries(dc, s => s.Cpu, CpuColor, ceiling);
        else
            DrawSeries(dc, s => s.Ram, RamColor, ceiling);

        if (selected is not null)
        {
            double x = X(selected);
            dc.DrawLine(new Pen(Brushes.White, 1), new Point(x, plot.Top), new Point(x, plot.Bottom));
        }
    }

    private void Label(DrawingContext dc, string text, double x, double y)
    {
        var label = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            Typeface, 11, TextColor, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(label, new Point(x, y));
    }

    private void DrawSeries(DrawingContext dc, Func<Sample, double?> value, Brush color, double ceiling)
    {
        var geometry = new StreamGeometry();
        Point? last = null;
        bool isolated = false;
        long lastTick = 0;
        using (var context = geometry.Open())
        {
            foreach (var sample in samples)
            {
                double? reading = value(sample);
                if (last is Point previous && (!reading.HasValue || sample.Tick - lastTick > DiskStats.GapMilliseconds))
                {
                    // A one-point figure has no line to stroke before a gap.
                    if (isolated)
                        dc.DrawEllipse(color, null, previous, 2.5, 2.5);
                    last = null;
                }
                if (reading is not double number)
                    continue;
                var point = new Point(X(sample), plot.Bottom - plot.Height * number / ceiling);
                isolated = last == null;
                if (isolated)
                    context.BeginFigure(point, false, false);
                else
                    context.LineTo(point, true, true);
                last = point;
                lastTick = sample.Tick;
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, new Pen(color, 2), geometry);
        if (last.HasValue)
            dc.DrawEllipse(color, null, last.Value, 2.5, 2.5);
    }

    private void Highlight(DrawingContext dc, double start, double end)
    {
        var area = new Rect(new Point(start, plot.Top), new Point(Math.Clamp(end, plot.Left, plot.Right), plot.Bottom));
        dc.DrawRectangle(SelectionColor, null, area);
    }

    private Sample Nearest(long tick) => samples.MinBy(sample => Math.Abs(sample.Tick - tick))!;

    private Sample At(double x) => samples.MinBy(sample => Math.Abs(X(sample) - x))!;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (Picked == null || samples.Length == 0)
            return;
        Focus();
        if (CaptureMouse())
            dragStart = At(e.GetPosition(this).X).Tick;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragStart != null)
            InvalidateVisual();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        dragStart = null;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (dragStart is not long anchor)
            return;
        ReleaseMouseCapture();
        if (samples.Length == 0)
            return;
        var first = Nearest(anchor);
        var last = At(e.GetPosition(this).X);
        if (first.Tick == last.Tick)
            Picked?.Invoke(last);
        else if (first.Tick < last.Tick)
            IntervalPicked?.Invoke(first, last);
        else
            IntervalPicked?.Invoke(last, first);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (samples.Length == 0 || Picked == null)
            return;
        int index = selected == null ? samples.Length - 1 : Array.IndexOf(samples, selected);
        switch (e.Key)
        {
            case Key.Left: Picked(samples[Math.Max(0, index - 1)]); break;
            case Key.Right: Picked(samples[Math.Min(samples.Length - 1, index + 1)]); break;
            case Key.Escape: Picked(null); break;
            default: return;
        }
        e.Handled = true;
    }
}
