using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;

namespace SimNdeso.Engine.Rendering;

/// <summary>
/// High-craft software illustrated sprite rasterizer used ONCE at startup to bake
/// hand-inked, sunlit-shaded 2D isometric terrain, buildings, characters, ghosts,
/// and vehicles into Blitz.Net Texture2D assets (zero per-frame GC allocation).
/// </summary>
internal sealed class IsoSpriteCanvas
{
    public readonly int Width;
    public readonly int Height;
    private readonly Color[] _pixels;

    public static readonly Color InkDark = new(40, 29, 22, 235);
    public static readonly Color InkSoft = new(56, 42, 32, 185);
    public static readonly Color GroundShadow = new(20, 32, 22, 74);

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
        int x1 = Math.Max(0, x), y1 = Math.Max(0, y);
        int x2 = Math.Min(Width, x + w), y2 = Math.Min(Height, y + h);
        for (int py = y1; py < y2; py++)
            for (int px = x1; px < x2; px++)
                SetPixel(px, py, c);
    }

    public void StrokeRect(int x, int y, int w, int h, Color c)
    {
        DrawLine(x, y, x + w - 1, y, c);
        DrawLine(x + w - 1, y, x + w - 1, y + h - 1, c);
        DrawLine(x + w - 1, y + h - 1, x, y + h - 1, c);
        DrawLine(x, y + h - 1, x, y, c);
    }

    public void DrawLine(int x0, int y0, int x1, int y1, Color c, int thickness = 1)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (thickness <= 1) SetPixel(x0, y0, c);
            else FillCircle(x0, y0, thickness / 2, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    public void FillCircle(int cx, int cy, int r, Color c)
    {
        if (r <= 0) { SetPixel(cx, cy, c); return; }
        int r2 = r * r;
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (dx * dx + dy * dy <= r2)
                    SetPixel(cx + dx, cy + dy, c);
    }

    public void FillEllipse(int cx, int cy, int rx, int ry, Color c)
    {
        if (rx <= 0 || ry <= 0) return;
        float invX = 1f / rx, invY = 1f / ry;
        for (int dy = -ry; dy <= ry; dy++)
        {
            float ny = dy * invY;
            float ny2 = ny * ny;
            for (int dx = -rx; dx <= rx; dx++)
            {
                float nx = dx * invX;
                if (nx * nx + ny2 <= 1f)
                    SetPixel(cx + dx, cy + dy, c);
            }
        }
    }

    public void StrokeEllipse(int cx, int cy, int rx, int ry, Color c)
    {
        int steps = Math.Max(20, (rx + ry) * 3);
        int px = cx + rx, py = cy;
        for (int i = 1; i <= steps; i++)
        {
            float a = i * (MathF.Tau / steps);
            int nx = cx + (int)MathF.Round(MathF.Cos(a) * rx);
            int ny = cy + (int)MathF.Round(MathF.Sin(a) * ry);
            DrawLine(px, py, nx, ny, c);
            px = nx; py = ny;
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

    /// <summary>Draws an isometric diamond with organic painterly tonal dither and optional soft rim.</summary>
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
                    // Gentle organic multi-scale meadow variation (no harsh pixel static)
                    int h1 = Hash((cx + dx) / 2 + seed * 31, (cy + dy) / 2 + seed * 17);
                    int h2 = Hash(cx + dx + seed * 13, cy + dy + seed * 7);
                    float n = (((h1 & 255) / 255f - 0.5f) * 1.4f + ((h2 & 255) / 255f - 0.5f) * 0.6f) * noiseStrength;
                    c = Shade(c, 1f + n);
                }
                if (rimColor.HasValue && (Math.Abs(dx) >= span - 1 || Math.Abs(dy) == hh))
                    c = rimColor.Value;
                SetPixel(cx + dx, cy + dy, c);
            }
        }
    }

    public void StrokeIsoDiamond(int cx, int cy, int hw, int hh, Color col, int thickness = 1)
    {
        DrawLine(cx, cy - hh, cx + hw, cy, col, thickness);
        DrawLine(cx + hw, cy, cx, cy + hh, col, thickness);
        DrawLine(cx, cy + hh, cx - hw, cy, col, thickness);
        DrawLine(cx - hw, cy, cx, cy - hh, col, thickness);
    }

    /// <summary>
    /// Draws a crisp hand-inked 3D isometric architectural volume with warm directional shading,
    /// subtle wall texture, plinth shadow, and optional cast ground shadow (ref5/ref6/ref8 style!).
    /// </summary>
    public void FillIsoBox(int cx, int baseY, int hw, int hh, int height, Color topColor, Color leftColor, Color rightColor, bool inked = true, bool castShadow = false)
    {
        if (castShadow)
        {
            // Soft diagonal ground cast shadow falling to the right-back (consistent warm sunlight from top-left)
            FillQuad(
                cx, baseY + hh,
                cx + hw, baseY,
                cx + hw + Math.Min(18, height / 2 + 4), baseY + 4,
                cx + Math.Min(18, height / 2 + 4), baseY + hh + 4,
                GroundShadow);
        }

        // Left sunlit wall
        FillQuad(cx - hw, baseY - height, cx, baseY + hh - height, cx, baseY + hh, cx - hw, baseY, leftColor);
        // Right shaded wall
        FillQuad(cx, baseY + hh - height, cx + hw, baseY - height, cx + hw, baseY, cx, baseY + hh, rightColor);
        // Subtle vertical ambient occlusion along wall base
        FillQuad(cx - hw, baseY - 3, cx, baseY + hh - 3, cx, baseY + hh, cx - hw, baseY, new Color(36, 28, 22, 42));
        FillQuad(cx, baseY + hh - 3, cx + hw, baseY - 3, cx + hw, baseY, cx, baseY + hh, new Color(26, 20, 18, 55));

        // Top face
        FillIsoDiamond(cx, baseY - height, hw, hh, topColor);

        if (inked)
        {
            DrawLine(cx - hw, baseY - height, cx - hw, baseY, InkDark);
            DrawLine(cx + hw, baseY - height, cx + hw, baseY, InkDark);
            DrawLine(cx, baseY + hh - height, cx, baseY + hh, InkSoft);
            DrawLine(cx - hw, baseY, cx, baseY + hh, InkDark);
            DrawLine(cx, baseY + hh, cx + hw, baseY, InkDark);
            StrokeIsoDiamond(cx, baseY - height, hw, hh, InkSoft);
        }
    }

    /// <summary>
    /// Draws an illustrated Javanese Joglo / Limasan terracotta roof with tile-row ribs,
    /// sunlit eaves highlight, and dark architectural ink contour (ref8 / ref10 craftsmanship!).
    /// </summary>
    public void FillTiledPyramidRoof(int cx, int baseY, int hw, int hh, int peakHeight, Color leftSlope, Color rightSlope, Color backSlope, Color ridgeColor, bool drawTileRows = true)
    {
        float apexX = cx;
        float apexY = baseY - peakHeight;

        // Back faces
        FillTriangle(cx - hw, baseY, cx, baseY - hh, apexX, apexY, backSlope);
        FillTriangle(cx, baseY - hh, cx + hw, baseY, apexX, apexY, Shade(backSlope, 0.88f));

        // Front left (sunlit) & right (shaded) slopes
        FillTriangle(cx - hw, baseY, cx, baseY + hh, apexX, apexY, leftSlope);
        FillTriangle(cx, baseY + hh, cx + hw, baseY, apexX, apexY, rightSlope);

        if (drawTileRows && peakHeight >= 14)
        {
            int rows = Math.Clamp(peakHeight / 5, 3, 7);
            for (int r = 1; r < rows; r++)
            {
                float t = r / (float)rows;
                int lx = (int)MathF.Round(cx - hw * t);
                int ly = (int)MathF.Round(apexY + (baseY - apexY) * t);
                int mx = cx;
                int my = (int)MathF.Round(apexY + (baseY + hh - apexY) * t);
                int rx = (int)MathF.Round(cx + hw * t);
                int ry = ly;

                DrawLine(lx, ly, mx, my, Shade(leftSlope, 0.78f));
                DrawLine(mx, my, rx, ry, Shade(rightSlope, 0.78f));
                DrawLine(lx + 1, ly - 1, mx, my - 1, Shade(leftSlope, 1.12f));
            }
        }

        // Crisp ridge highlight & dark umber ink outline
        DrawLine(cx, baseY + hh, (int)apexX, (int)apexY, ridgeColor, 2);
        DrawLine(cx - hw, baseY, cx, baseY + hh, InkDark);
        DrawLine(cx, baseY + hh, cx + hw, baseY, InkDark);
        DrawLine(cx - hw, baseY, (int)apexX, (int)apexY, InkDark);
        DrawLine(cx + hw, baseY, (int)apexX, (int)apexY, InkDark);
        DrawLine(cx - hw, baseY, cx, baseY - hh, InkSoft);
        DrawLine(cx, baseY - hh, cx + hw, baseY, InkSoft);
    }

    /// <summary>Draws an isometric pitched gable roof (two sloping planes with ridge beam — ref8/ref10 look!).</summary>
    public void FillGableRoof(int cx, int baseY, int hw, int hh, int peakH, Color frontSlope, Color gableWall, Color ridgeColor)
    {
        // Ridge runs along NE-SW axis
        int rx0 = cx - hw / 2, ry0 = baseY - hh / 2 - peakH;
        int rx1 = cx + hw / 2, ry1 = baseY + hh / 2 - peakH;

        // Back roof slope
        FillQuad(cx - hw, baseY, cx, baseY - hh, rx1, ry1, rx0, ry0, Shade(frontSlope, 0.85f));
        // Front sunlit roof slope
        FillQuad(rx0, ry0, rx1, ry1, cx + hw, baseY, cx, baseY + hh, frontSlope);
        // Shingle rows along front slope
        for (int r = 1; r <= 4; r++)
        {
            float t = r / 5f;
            int x0 = (int)(rx0 + (cx - rx0) * t), y0 = (int)(ry0 + (baseY + hh - ry0) * t);
            int x1 = (int)(rx1 + (cx + hw - rx1) * t), y1 = (int)(ry1 + (baseY - ry1) * t);
            DrawLine(x0, y0, x1, y1, Shade(frontSlope, 0.78f));
        }
        // Gable triangular end wall (front-left)
        FillTriangle(cx - hw, baseY, cx, baseY + hh, rx0, ry0, gableWall);
        // Ink & ridge beam
        DrawLine(rx0, ry0, rx1, ry1, ridgeColor, 2);
        DrawLine(cx - hw, baseY, rx0, ry0, InkDark);
        DrawLine(cx, baseY + hh, rx0, ry0, InkDark);
        DrawLine(cx, baseY + hh, cx + hw, baseY, InkDark);
        DrawLine(rx1, ry1, cx + hw, baseY, InkDark);
    }

    /// <summary>Draws a crisp framed window on an isometric left or right building face.</summary>
    public void DrawIsoWindow(int x, int y, int w, int h, bool rightFace, Color glassColor, Color frameColor)
    {
        int dy = rightFace ? -w / 2 : w / 2;
        // Frame
        FillQuad(x - 1, y - 1, x + w + 1, y + dy - 1, x + w + 1, y + dy + h + 1, x - 1, y + h + 1, frameColor);
        // Glass pane
        FillQuad(x, y, x + w, y + dy, x + w, y + dy + h, x, y + h, glassColor);
        // Bright highlight pane corner
        FillQuad(x + 1, y + 1, x + w / 2, y + dy / 2 + 1, x + w / 2, y + dy / 2 + h / 2, x + 1, y + h / 2, Shade(glassColor, 1.24f));
        // Muntin crossbar
        DrawLine(x + w / 2, y + dy / 2, x + w / 2, y + dy / 2 + h, frameColor);
        DrawLine(x, y + h / 2, x + w, y + dy + h / 2, frameColor);
    }

    /// <summary>Draws an isometric doorway with wooden frame and entrance step.</summary>
    public void DrawIsoDoor(int x, int y, int w, int h, bool rightFace, Color doorColor, Color frameColor)
    {
        int dy = rightFace ? -w / 2 : w / 2;
        FillQuad(x - 1, y - 1, x + w + 1, y + dy - 1, x + w + 1, y + dy + h, x - 1, y + h, frameColor);
        FillQuad(x, y, x + w, y + dy, x + w, y + dy + h, x, y + h, doorColor);
        // Door knob highlight
        SetPixel(x + (w * 3) / 4, y + (dy * 3) / 4 + h / 2, new Color(246, 208, 118));
    }

    /// <summary>Draws a lush, sunlit, hand-inked Nusantara shade tree (ref5 / ref10 quality!).</summary>
    public void DrawIllustratedTree(int cx, int baseY, int trunkH, int crownR, Color trunkColor, Color leafDark, Color leafMid, Color leafHi, bool blossoms = false)
    {
        // Soft ground shadow cast to lower-right
        FillEllipse(cx + crownR / 2, baseY + 2, crownR + 2, Math.Max(4, crownR / 2), GroundShadow);

        // Tapered trunk with sunlit left highlight & roots
        int tw = Math.Max(3, crownR / 4);
        FillQuad(cx - tw, baseY + 1, cx + tw, baseY + 1, cx + Math.Max(2, tw - 1), baseY - trunkH, cx - Math.Max(2, tw - 1), baseY - trunkH, trunkColor);
        DrawLine(cx - tw + 1, baseY, cx - tw + 1, baseY - trunkH, Shade(trunkColor, 1.3f));
        DrawLine(cx - tw, baseY, cx - tw + 1, baseY - trunkH, InkSoft);
        DrawLine(cx + tw, baseY, cx + tw - 1, baseY - trunkH, InkSoft);

        int cy = baseY - trunkH - crownR / 2;
        // Dark outer ink silhouette backing for crisp illustrated pop
        FillCircle(cx - crownR / 2, cy + 3, crownR * 3 / 4 + 1, InkSoft);
        FillCircle(cx + crownR / 2, cy + 4, crownR * 3 / 4 + 1, InkSoft);
        FillCircle(cx, cy - 2, crownR + 1, InkSoft);

        // Shaded bottom canopy lobes
        FillCircle(cx - crownR / 2, cy + 3, crownR * 3 / 4, leafDark);
        FillCircle(cx + crownR / 2, cy + 4, crownR * 3 / 4, leafDark);
        // Vibrant emerald mid canopy
        FillCircle(cx - crownR / 4, cy, crownR * 4 / 5, leafMid);
        FillCircle(cx + crownR / 3, cy + 1, crownR * 3 / 4, leafMid);
        FillCircle(cx, cy - 3, crownR * 5 / 6, leafMid);
        // Sunlit warm top-left foliage highlights
        FillCircle(cx - crownR / 3, cy - crownR / 3, crownR * 3 / 5, leafHi);
        FillCircle(cx + crownR / 6, cy - crownR / 2, crownR / 2, Shade(leafHi, 1.08f));

        if (blossoms)
        {
            // White & golden Kamboja (frangipani) blossoms!
            (int bx, int by)[] spots = [(-crownR / 2, 0), (crownR / 3, -2), (-2, -crownR / 2), (crownR / 5, 4), (-crownR / 3, 4)];
            foreach (var (bx, by) in spots)
            {
                FillCircle(cx + bx, cy + by, 2, new Color(255, 250, 232));
                SetPixel(cx + bx, cy + by, new Color(250, 206, 72));
            }
        }
    }

    /// <summary>Draws a tropical Indonesian Coconut Palm tree with curved trunk and arched fronds!</summary>
    public void DrawCoconutPalm(int cx, int baseY, int height, int leanX = 5)
    {
        FillEllipse(cx + 6, baseY + 2, 11, 5, GroundShadow);
        int topX = cx + leanX;
        int topY = baseY - height;
        // Curved segmented trunk
        for (int i = 0; i < height; i++)
        {
            float t = i / (float)height;
            int px = (int)MathF.Round(cx + leanX * t * t);
            int py = baseY - i;
            Color seg = (i % 4 == 0) ? new Color(118, 86, 56) : new Color(156, 118, 76);
            FillRect(px - 2, py, 4, 1, seg);
            SetPixel(px - 2, py, InkSoft);
        }
        // Coconuts cluster
        FillCircle(topX - 2, topY + 2, 2, new Color(102, 72, 36));
        FillCircle(topX + 2, topY + 2, 2, new Color(118, 84, 42));
        // Radiating arched fronds
        (int dx, int dy, Color c)[] fronds =
        [
            (-16, -2, new(48, 128, 56)), (-13, -10, new(72, 158, 66)), (-5, -13, new(104, 184, 78)),
            (16, -1, new(38, 112, 48)), (13, -9, new(64, 148, 60)), (6, -12, new(96, 178, 74)),
            (-10, 7, new(44, 118, 52)), (11, 7, new(38, 108, 46))
        ];
        foreach (var (dx, dy, col) in fronds)
        {
            int mx = topX + dx / 2, my = topY + dy / 2 - 4;
            DrawLine(topX, topY, mx, my, col, 3);
            DrawLine(mx, my, topX + dx, topY + dy, Shade(col, 0.9f), 2);
        }
    }

    /// <summary>Draws a shimmering emerald/gold Nusantara mosque dome with finial &amp; crescent.</summary>
    public void DrawMosqueDome(int cx, int baseY, int rx, int ry, Color domeDark, Color domeMid, Color domeLight, Color gold)
    {
        FillEllipse(cx, baseY, rx + 1, ry + 1, InkDark);
        FillEllipse(cx, baseY, rx, ry, domeDark);
        FillEllipse(cx - 1, baseY - 1, rx - 1, ry - 1, domeMid);
        // Ribbed dome gleam
        FillEllipse(cx - rx / 3, baseY - ry / 3, Math.Max(3, rx / 2), Math.Max(3, ry / 2), domeLight);
        FillEllipse(cx - rx / 2, baseY - ry / 2, Math.Max(2, rx / 4), Math.Max(2, ry / 4), Shade(domeLight, 1.2f));
        // Ornate gold base ring
        DrawLine(cx - rx + 2, baseY + ry - 2, cx + rx - 2, baseY + ry - 2, gold, 2);
        // Gold finial spire & crescent moon
        DrawLine(cx, baseY - ry - 10, cx, baseY - ry + 1, gold, 2);
        FillCircle(cx, baseY - ry - 6, 2, gold);
        FillCircle(cx, baseY - ry - 11, 3, gold);
        FillCircle(cx + 1, baseY - ry - 12, 2, new Color(0, 0, 0, 0));
    }

    /// <summary>Draws colorful wildflowers &amp; lush meadow tufts (ref5.png Wildflower verge).</summary>
    public void DrawWildflowers(int cx, int cy, int seed)
    {
        Color[] petals = [new(252, 214, 72), new(255, 250, 236), new(238, 102, 78), new(246, 178, 224)];
        for (int i = 0; i < 7; i++)
        {
            int h = Hash(seed * 41 + i * 17, seed * 23 + i * 31);
            int dx = ((h & 63) - 32) * 5 / 4;
            int dy = (((h >> 6) & 31) - 16) * 5 / 4;
            // Stay inside diamond
            if (Math.Abs(dx) / 56f + Math.Abs(dy) / 28f > 0.85f) continue;
            Color p = petals[(h >> 12) & 3];
            SetPixel(cx + dx, cy + dy + 1, new Color(56, 118, 48));
            FillCircle(cx + dx, cy + dy, 1, p);
        }
    }

    /// <summary>Draws crisp isometric wooden railing fence segment between two points.</summary>
    public void DrawWoodenFence(int x0, int y0, int x1, int y1, Color woodLight, Color woodDark)
    {
        DrawLine(x0, y0 - 4, x1, y1 - 4, woodLight, 2);
        DrawLine(x0, y0 - 8, x1, y1 - 8, woodLight, 2);
        int posts = 4;
        for (int i = 0; i <= posts; i++)
        {
            float t = i / (float)posts;
            int px = (int)MathF.Round(x0 + (x1 - x0) * t);
            int py = (int)MathF.Round(y0 + (y1 - y0) * t);
            FillRect(px - 1, py - 10, 3, 11, woodDark);
            SetPixel(px - 1, py - 10, woodLight);
        }
    }

    /// <summary>Draws a striped warung awning (iconic red/white or blue/white kampung canopy!).</summary>
    public void DrawStripedAwning(int x0, int y0, int x1, int y1, int depthX, int depthY, Color colA, Color colB, int stripes = 6)
    {
        for (int i = 0; i < stripes; i++)
        {
            float t0 = i / (float)stripes;
            float t1 = (i + 1) / (float)stripes;
            float ax = x0 + (x1 - x0) * t0, ay = y0 + (y1 - y0) * t0;
            float bx = x0 + (x1 - x0) * t1, by = y0 + (y1 - y0) * t1;
            Color c = (i % 2 == 0) ? colA : colB;
            FillQuad(ax, ay, bx, by, bx + depthX, by + depthY, ax + depthX, ay + depthY, c);
        }
        DrawLine(x0 + depthX, y0 + depthY, x1 + depthX, y1 + depthY, InkSoft);
    }

    public Texture2D ToTexture(string name)
    {
        var tex = new Texture2D(Width, Height) { Name = name };
        for (int y = 0; y < Height; y++)
        {
            int row = y * Width;
            for (int x = 0; x < Width; x++)
                tex.Pixels[row + x] = _pixels[row + x].Premultiplied();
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
