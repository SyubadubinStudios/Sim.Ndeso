using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SimNdeso.Engine;
using SimNdeso.Engine.Rendering;

namespace SimNdeso.Desktop.Controls;

/// <summary>
/// Live interactive village minimap copying Blitz.Net's premultiplied MinimapTexture
/// directly into an Avalonia WriteableBitmap with click/drag-to-pan navigation.
/// </summary>
public sealed class MinimapControl : Control
{
    private readonly SimNdesoGame _game;
    private WriteableBitmap? _bmp;
    private int _lastVersion = -1;
    private bool _dragging;

    public MinimapControl(SimNdesoGame game)
    {
        _game = game;
        Width = 136;
        Height = 136;
        Cursor = new Cursor(StandardCursorType.Hand);
        ClipToBounds = true;
    }

    public void RefreshFromGame()
    {
        if (_game.MinimapTexture.Version != _lastVersion)
            InvalidateVisual();
    }

    public override unsafe void Render(DrawingContext context)
    {
        var tex = _game.MinimapTexture;
        if (_bmp is null || _bmp.PixelSize.Width != tex.Width || _bmp.PixelSize.Height != tex.Height)
        {
            _bmp?.Dispose();
            _bmp = new WriteableBitmap(
                new PixelSize(tex.Width, tex.Height),
                new Vector(96, 96),
                PixelFormat.Rgba8888,
                AlphaFormat.Premul);
            _lastVersion = -1;
        }

        if (_lastVersion != tex.Version)
        {
            using var fb = _bmp.Lock();
            fixed (uint* src = tex.Pixels)
            {
                int rowBytes = tex.Width * 4;
                byte* dstBase = (byte*)fb.Address;
                byte* srcBase = (byte*)src;
                for (int y = 0; y < tex.Height; y++)
                    Buffer.MemoryCopy(srcBase + y * rowBytes, dstBase + y * fb.RowBytes, rowBytes, rowBytes);
            }
            _lastVersion = tex.Version;
        }

        var rect = new Rect(0, 0, Bounds.Width, Bounds.Height);
        context.DrawImage(_bmp, new Rect(0, 0, tex.Width, tex.Height), rect);

        // Subtle RW quadrant divider crosshairs
        var pen = new Pen(new SolidColorBrush(Color.Parse("#F5CE72"), 0.35), 1, DashStyle.Dash);
        context.DrawLine(pen, new Point(Bounds.Width * 0.5, 0), new Point(Bounds.Width * 0.5, Bounds.Height));
        context.DrawLine(pen, new Point(0, Bounds.Height * 0.5), new Point(Bounds.Width, Bounds.Height * 0.5));

        // Camera focus indicator
        var camGrid = IsoMath.WorldToGrid(_game.Camera.Position);
        double cx = Math.Clamp(camGrid.X / _game.Simulation.MapSize, 0.05, 0.95) * Bounds.Width;
        double cy = Math.Clamp(camGrid.Y / _game.Simulation.MapSize, 0.05, 0.95) * Bounds.Height;
        double rw = Math.Clamp(34 / _game.Camera.Zoom, 14, 52);
        double rh = rw * 0.65;
        context.DrawRectangle(null, new Pen(new SolidColorBrush(Color.Parse("#F6D076")), 1.6),
            new Rect(cx - rw * 0.5, cy - rh * 0.5, rw, rh), 3, 3);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        _dragging = true;
        PanTo(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (_dragging)
        {
            PanTo(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        _dragging = false;
        base.OnPointerReleased(e);
    }

    private void PanTo(Point p)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
        float gx = (float)Math.Clamp(p.X / Bounds.Width, 0, 0.99) * _game.Simulation.MapSize;
        float gy = (float)Math.Clamp(p.Y / Bounds.Height, 0, 0.99) * _game.Simulation.MapSize;
        _game.CenterCameraOnTile(gx, gy);
        InvalidateVisual();
    }
}
