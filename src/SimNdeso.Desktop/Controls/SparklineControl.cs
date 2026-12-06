using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SimNdeso.Desktop.Controls;

/// <summary>
/// Compact GPU-friendly vector sparkline rendering dynamic commodity price histories.
/// </summary>
public sealed class SparklineControl : Control
{
    private long[] _values = [];
    private int _count;
    private Color _strokeColor = Color.Parse("#52AA6A");

    public SparklineControl()
    {
        Width = 84;
        Height = 24;
    }

    public void UpdateData(long[] history, int count, bool positive)
    {
        _values = history;
        _count = count;
        _strokeColor = positive ? Color.Parse("#52AA6A") : Color.Parse("#DF5C3C");
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_count < 2 || Bounds.Width <= 4 || Bounds.Height <= 4) return;

        long min = long.MaxValue, max = long.MinValue;
        for (int i = 0; i < _count; i++)
        {
            if (_values[i] < min) min = _values[i];
            if (_values[i] > max) max = _values[i];
        }
        long range = Math.Max(1, max - min);

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            for (int i = 0; i < _count; i++)
            {
                double x = 2 + (Bounds.Width - 4) * i / (_count - 1.0);
                double norm = (_values[i] - min) / (double)range;
                double y = Bounds.Height - 3 - norm * (Bounds.Height - 6);
                var pt = new Point(x, y);
                if (i == 0) ctx.BeginFigure(pt, isFilled: false);
                else ctx.LineTo(pt);
            }
            ctx.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, new Pen(new SolidColorBrush(_strokeColor), 1.8, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geo);

        // Glowing latest price dot
        double lastNorm = (_values[_count - 1] - min) / (double)range;
        var lastPt = new Point(Bounds.Width - 2, Bounds.Height - 3 - lastNorm * (Bounds.Height - 6));
        context.DrawEllipse(new SolidColorBrush(_strokeColor), null, lastPt, 2.5, 2.5);
    }
}
