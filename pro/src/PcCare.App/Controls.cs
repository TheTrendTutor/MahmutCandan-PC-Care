using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PcCare.App;

/// <summary>Tiny line chart. Draws nothing until it has real samples.</summary>
public sealed class Sparkline : FrameworkElement
{
    readonly List<double> _v = new();
    public int Capacity { get; set; } = 120;
    public Brush Stroke { get; set; } = Brushes.DeepSkyBlue;
    /// <summary>Fixed scale maximum; 0 = scale to the largest sample.</summary>
    public double Max { get; set; } = 100;

    public void Push(double value)
    {
        _v.Add(value);
        if (_v.Count > Capacity) _v.RemoveAt(0);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (_v.Count < 2 || w <= 0 || h <= 0) return;
        double max = Max > 0 ? Max : Math.Max(1, _v.Max());
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            for (int i = 0; i < _v.Count; i++)
            {
                var p = new Point(w * i / (Capacity - 1), (h - 2) - (h - 4) * Math.Min(1, _v[i] / max));
                if (i == 0) c.BeginFigure(p, false, false); else c.LineTo(p, true, true);
            }
        }
        g.Freeze();
        dc.DrawGeometry(null, new Pen(Stroke, 1.8), g);
    }
}

/// <summary>Health ring. A null value is drawn as "?" with an empty ring, never as a number.</summary>
public sealed class Ring : FrameworkElement
{
    int? _value;
    public int? Value { get => _value; set { _value = value; InvalidateVisual(); } }
    public Brush Track { get; set; } = new SolidColorBrush(Color.FromRgb(0x29, 0x39, 0x4C));
    public Brush Fill { get; set; } = Brushes.MediumSpringGreen;
    public Brush TextBrush { get; set; } = Brushes.White;
    public Brush MutedBrush { get; set; } = Brushes.Gray;
    public double Thickness { get; set; } = 12;

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        double r = size / 2 - Thickness / 2;
        dc.DrawEllipse(null, new Pen(Track, Thickness), center, r, r);
        if (_value is int v && v > 0)
        {
            var pen = new Pen(Fill, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (v >= 100) dc.DrawEllipse(null, pen, center, r, r);
            else
            {
                double a = v / 100.0 * 2 * Math.PI;
                var start = new Point(center.X, center.Y - r);
                var end = new Point(center.X + r * Math.Sin(a), center.Y - r * Math.Cos(a));
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(start, false, false);
                    c.ArcTo(end, new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true, true);
                }
                g.Freeze();
                dc.DrawGeometry(null, pen, g);
            }
        }
        double dip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var main = new FormattedText(_value?.ToString() ?? "?", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, face, size * 0.27, TextBrush, dip);
        dc.DrawText(main, new Point(center.X - main.Width / 2, center.Y - main.Height / 2 - size * 0.04));
        var sub = new FormattedText("/ 100", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size * 0.09, MutedBrush, dip);
        dc.DrawText(sub, new Point(center.X - sub.Width / 2, center.Y + main.Height / 2 - size * 0.06));
    }
}
