using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;

namespace SimNdeso.Engine.Rendering;

/// <summary>
/// Software pixel-art micro-canvas used strictly once at startup to bake crisp, richly shaded
/// isometric 2D sprites into Blitz.Net Texture2D assets (zero per-frame allocation!).
/// </summary>
internal sealed class IsoSpriteCanvas
{
    public readonly int Width;
    public readonly int Height;
    private readonly Color[] _pixels;

    public IsoSpriteCanvas(int width, int height)
    {
        Width = width;
        Height = height;
        _pixels = new Color[width * height];
    }

    public void Clear() => Array.Clear(_pixels);

    public void SetPixel(int x, int y, Color c)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height || c.A == 0) return;
        int idx = y * Width + x;
        if (c.A == 255 || _pixels[idx].A == 0)
        {
            _pixels[idx] = c;
            return;
        }
        // Straight alpha over composite
        var dst = _pixels[idx];
        float sa = c.A / 255f;
        float da = dst.A / 255f;
        float oa = sa + da * (1f - sa);
        if (oa <= 0.001f) return;
        byte r = (byte)Math.Clamp((c.R * sa + dst.R * da * (1f - sa)) / oa, 0f, 255f);
        byte g = (byte)Math.Clamp((c.G * sa + dst.G * da * (1f - sa)) / oa, 0f, 255f);
        byte b = (byte)Math.Clamp((c.B * sa + dst.B * da * (1f - sa)) / oa, 0f, 255f);
        byte a = (byte)Math.Clamp(oa * 255f, 0f, 255f);
        _pixels[idx] = new Color(r, g, b, a);
    }

    public void FillRect(int x, int y, int w, int h, Color c)
    {
        int x1 = Math.Max(0, x);
        int y1 = Math.Max(0, y);
        int x2 = Math.Min(Width, x + w);
        int y2 = Math.Min(Height, y + h);
        for (int py = y1; py < y2; py++)
            for (int px = x1; px < x2; px++)
                SetPixel(px, py, c);
    }

    public void DrawLine(int x0, int y0, int x1, int y1, Color c, int thickness = 1)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (thickness <= 1) SetPixel(x0, y0, c);
            else FillRect(x0 - thickness / 2, y0 - thickness / 2, thickness, thickness, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    public void FillCircle(int cx, int cy, int r, Color c)
    {
        int r2 = r * r;
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (dx * dx + dy * dy <= r2)
                    SetPixel(cx + dx, cy + dy, c);
    }

    public void FillEllipse(int cx, int cy, int rx, int ry, Color c)
    {
        if (rx <= 0 || ry <= 0) return;
        for (int dy = -ry; dy <= ry; dy++)
        {
            float ny = (float)dy / ry;
            for (int dx = -rx; dx <= rx; dx++)
            {
                float nx = (float)dx / rx;
                if (nx * nx + ny * ny <= 1f)
                    SetPixel(cx + dx, cy + dy, c);
            }
        }
    }

    public void FillTriangle(float ax, float ay, float bx, float by, float cx, float cy, Color color)
    {
        int minX = Math.Max(0, (int)MathF.Floor(MathF.Min(ax, MathF.Min(bx, cx))));
        int maxX = Math.Min(Width - 1, (int)MathF.Ceiling(MathF.Max(ax, MathF.Max(bx, cx))));
        int minY = Math.Max(0, (int)MathF.Floor(MathF.Min(ay, MathF.Min(by, cy))));
        int maxY = Math.Min(Height - 1, (int)MathF.Ceiling(MathF.Max(ay, MathF.Max(by, cy))));

        float area = Edge(ax, ay, bx, by, cx, cy);
        if (MathF.Abs(area) < 0.001f) return;
        bool ccw = area > 0;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float w0 = Edge(bx, by, cx, cy, px, py);
                float w1 = Edge(cx, cy, ax, ay, px, py);
                float w2 = Edge(ax, ay, bx, by, px, py);
                if (ccw ? (w0 >= 0 && w1 >= 0 && w2 >= 0) : (w0 <= 0 && w1 <= 0 && w2 <= 0))
                    SetPixel(x, y, color);
            }
        }
    }

    public void FillQuad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color color)
    {
        FillTriangle(x0, y0, x1, y1, x2, y2, color);
        FillTriangle(x0, y0, x2, y2, x3, y3, color);
    }

    /// <summary>Draws an isometric diamond centered at (cx, cy) with half-widths (hw, hh) plus optional subtle texture.</summary>
    public void FillIsoDiamond(int cx, int cy, int hw, int hh, Color baseColor, int seed = 0, float noiseStrength = 0f, Color? rimColor = null)
    {
        for (int dy = -hh; dy <= hh; dy++)
        {
            float frac = 1f - MathF.Abs(dy) / (float)hh;
            int span = (int)MathF.Round(hw * frac);
            for (int dx = -span; dx <= span; dx++)
            {
                Color c = baseColor;
                if (noiseStrength > 0f)
                {
                    int h = Hash(cx + dx + seed * 31, cy + dy + seed * 17);
                    float n = ((h & 255) / 255f - 0.5f) * 2f * noiseStrength;
                    c = Shade(c, 1f + n);
                }
                if (rimColor.HasValue && (Math.Abs(dx) >= span - 1 || Math.Abs(dy) == hh))
                    c = rimColor.Value;
                SetPixel(cx + dx, cy + dy, c);
            }
        }
    }

    /// <summary>Draws a shaded 3D isometric prism grounded at diamond center (cx, baseY).</summary>
    public void FillIsoBox(int cx, int baseY, int hw, int hh, int height, Color topColor, Color leftColor, Color rightColor, bool outline = true)
    {
        // Left face
        FillQuad(
            cx - hw, baseY - height,
            cx, baseY + hh - height,
            cx, baseY + hh,
            cx - hw, baseY,
            leftColor);

        // Right face
        FillQuad(
            cx, baseY + hh - height,
            cx + hw, baseY - height,
            cx + hw, baseY,
            cx, baseY + hh,
            rightColor);

        // Top face
        FillIsoDiamond(cx, baseY - height, hw, hh, topColor);

        if (outline)
        {
            var edge = Shade(rightColor, 0.62f);
            DrawLine(cx - hw, baseY, cx, baseY + hh, edge);
            DrawLine(cx, baseY + hh, cx + hw, baseY, edge);
            DrawLine(cx, baseY + hh - height, cx, baseY + hh, Shade(leftColor, 0.8f));
        }
    }

    /// <summary>Draws a traditional Javanese Joglo / Limasan pitched terracotta roof.</summary>
    public void FillIsoPyramidRoof(int cx, int baseY, int hw, int hh, int peakHeight, Color leftSlope, Color rightSlope, Color backSlope, Color ridgeColor)
    {
        float apexX = cx;
        float apexY = baseY - peakHeight;

        // Back slopes (subtle top edge)
        FillTriangle(cx - hw, baseY, cx, baseY - hh, apexX, apexY, backSlope);
        FillTriangle(cx, baseY - hh, cx + hw, baseY, apexX, apexY, Shade(backSlope, 0.9f));

        // Front left & right slopes
        FillTriangle(cx - hw, baseY, cx, baseY + hh, apexX, apexY, leftSlope);
        FillTriangle(cx, baseY + hh, cx + hw, baseY, apexX, apexY, rightSlope);

        // Ridge highlight
        DrawLine(cx, baseY + hh, (int)apexX, (int)apexY, ridgeColor);
        DrawLine(cx - hw, baseY, (int)apexX, (int)apexY, Shade(leftSlope, 1.15f));
        DrawLine(cx + hw, baseY, (int)apexX, (int)apexY, Shade(rightSlope, 0.82f));
    }

    /// <summary>Draws a layered tropical Nusantara tree canopy (banyan, palm, frangipani).</summary>
    public void DrawLushTree(int cx, int baseY, int trunkH, int crownR, Color trunkColor, Color leafDark, Color leafMid, Color leafHi)
    {
        // Ground shadow
        FillEllipse(cx + 2, baseY + 1, crownR, Math.Max(3, crownR / 2), new Color(18, 22, 16, 110));
        // Trunk
        FillRect(cx - 2, baseY - trunkH, 4, trunkH + 1, trunkColor);
        FillRect(cx - 1, baseY - trunkH, 1, trunkH, Shade(trunkColor, 1.25f));
        // Layered foliage clusters
        FillCircle(cx - crownR / 2, baseY - trunkH - 1, crownR * 3 / 4, leafDark);
        FillCircle(cx + crownR / 2, baseY - trunkH, crownR * 3 / 4, leafDark);
        FillCircle(cx, baseY - trunkH - crownR / 2, crownR, leafMid);
        FillCircle(cx - crownR / 3, baseY - trunkH - crownR / 2 - 2, crownR * 2 / 3, leafHi);
    }

    /// <summary>Draws an onion/emerald mosque dome with crescent finial.</summary>
    public void DrawMosqueDome(int cx, int baseY, int rx, int ry, Color domeDark, Color domeMid, Color domeLight, Color gold)
    {
        FillEllipse(cx, baseY, rx, ry, domeDark);
        FillEllipse(cx - 1, baseY - 1, rx - 1, ry - 1, domeMid);
        FillEllipse(cx - rx / 3, baseY - ry / 3, Math.Max(2, rx / 2), Math.Max(2, ry / 2), domeLight);
        // Gold finial spire & crescent
        DrawLine(cx, baseY - ry - 5, cx, baseY - ry + 1, gold);
        SetPixel(cx - 1, baseY - ry - 5, gold);
        SetPixel(cx + 1, baseY - ry - 5, gold);
        SetPixel(cx, baseY - ry - 6, gold);
    }

    public Texture2D ToTexture(string name)
    {
        var tex = new Texture2D(Width, Height) { Name = name };
        for (int y = 0; y < Height; y++)
        {
            int row = y * Width;
            for (int x = 0; x < Width; x++)
            {
                tex.Pixels[row + x] = _pixels[row + x].Premultiplied();
            }
        }
        tex.MarkDirty();
        return tex;
    }

    public static Color Shade(Color c, float factor) => new(
        (byte)Math.Clamp((int)(c.R * factor), 0, 255),
        (byte)Math.Clamp((int)(c.G * factor), 0, 255),
        (byte)Math.Clamp((int)(c.B * factor), 0, 255),
        c.A);

    private static float Edge(float ax, float ay, float bx, float by, float cx, float cy)
        => (cx - ax) * (by - ay) - (cy - ay) * (bx - ax);

    private static int Hash(int x, int y)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
}
