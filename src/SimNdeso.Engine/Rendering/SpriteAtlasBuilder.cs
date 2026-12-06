using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using SimNdeso.Core.Models;

namespace SimNdeso.Engine.Rendering;

/// <summary>
/// High-definition 2x pre-baked illustrated isometric sprite atlas (128x96 terrain slabs,
/// 128x168 hand-inked Nusantara buildings, multi-variant organic meadows &amp; woodlands,
/// crosswalked asphalt roads, cobblestone kampung lanes, and wooden river bridges).
/// Inspired by illustrated architectural city-builder art (ref5/ref6/ref8/ref10).
/// </summary>
public sealed class VillageSpriteAtlas
{
    public const int TileTexW = 128;
    public const int TileTexH = 96;
    public const int TileAnchorX = 64;
    public const int TileAnchorY = 32;

    public const int BldgTexW = 144;
    public const int BldgTexH = 176;
    public const int BldgAnchorX = 72;
    public const int BldgAnchorY = 134;

    public const int RiverAnimFrames = 8;
    public const int CanalAnimFrames = 4;

    public readonly Dictionary<TerrainType, Texture2D[]> TerrainVariants = [];
    public readonly Texture2D[,] RiverFrames = new Texture2D[4, RiverAnimFrames];
    public readonly Texture2D[] DirtRoads = new Texture2D[16];
    public readonly Texture2D[] AsphaltRoads = new Texture2D[16];
    public readonly Texture2D[,] IrrigationCanals = new Texture2D[16, CanalAnimFrames];
    public readonly Texture2D[] ForestCanopies = new Texture2D[6];
    public Texture2D? SawahPanen { get; private set; }
    public Texture2D? DecoWildflowers { get; private set; }
    public Texture2D? DecoHibiscus { get; private set; }
    public Texture2D BridgeEW = null!;
    public Texture2D BridgeNS = null!;
    public readonly Dictionary<BuildingType, Texture2D> Buildings = [];

    // Sunlit Nusantara Illustrated Palette (harmonized with ref5/ref8/ref10)
    private static readonly Color TeakDark = new(74, 48, 30);
    private static readonly Color TeakMid = new(126, 84, 48);
    private static readonly Color TeakLight = new(168, 118, 72);
    private static readonly Color BambooLight = new(210, 182, 122);
    private static readonly Color BambooMid = new(178, 148, 92);
    private static readonly Color BambooDark = new(138, 110, 64);
    private static readonly Color WallCream = new(244, 235, 214);
    private static readonly Color WallCreamShade = new(212, 200, 176);
    private static readonly Color RoofSokaL = new(212, 98, 56);
    private static readonly Color RoofSokaR = new(168, 72, 40);
    private static readonly Color RoofSokaBack = new(186, 84, 48);
    private static readonly Color RoofRidge = new(240, 152, 94);
    private static readonly Color LeafDark = new(44, 108, 46);
    private static readonly Color LeafMid = new(74, 154, 62);
    private static readonly Color LeafHi = new(132, 198, 76);
    private static readonly Color GoldBrass = new(242, 196, 76);
    private static readonly Color WaterTop = new(58, 166, 208);
    private static readonly Color WindowWarm = new(255, 218, 122);
    private static readonly Color WindowSky = new(126, 196, 232);
    private static readonly Color StoneLight = new(186, 178, 162);
    private static readonly Color StoneDark = new(138, 130, 116);

    public VillageSpriteAtlas()
    {
        BakeTerrains();
        BakeForestCanopies();
        BakeAutoTilesAndBridges();
        BakeAllBuildings();
    }

    public Texture2D GetTerrainVariant(TerrainType type, int gx, int gy)
    {
        var arr = TerrainVariants[type];
        int h = Math.Abs(gx * 73 + gy * 31 + gx * gy * 7) % arr.Length;
        return arr[h];
    }

    public Texture2D GetRiverFrame(int gx, int gy, int animFrame)
    {
        int v = Math.Abs(gx * 73 + gy * 31 + gx * gy * 7) & 3;
        return RiverFrames[v, animFrame & (RiverAnimFrames - 1)];
    }

    private void BakeTerrains()
    {
        var c = new IsoSpriteCanvas(TileTexW, TileTexH);

        void BakeVariants(TerrainType kind, int count, Color top, Color leftSkirt, Color rightSkirt, float noise, int skirtH, Action<IsoSpriteCanvas, int>? decorate = null)
        {
            var arr = new Texture2D[count];
            for (int v = 0; v < count; v++)
            {
                c.Clear();
                // Earth/rock cliff terrace skirt with natural soil strata
                c.FillQuad(0, 32, 64, 64, 64, 64 + skirtH, 0, 32 + skirtH, leftSkirt);
                c.FillQuad(64, 64, 128, 32, 128, 32 + skirtH, 64, 64 + skirtH, rightSkirt);
                // Soft darker soil bottom band
                c.FillQuad(0, 32 + skirtH - 5, 64, 64 + skirtH - 5, 64, 64 + skirtH, 0, 32 + skirtH, IsoSpriteCanvas.Shade(leftSkirt, 0.82f));
                c.FillQuad(64, 64 + skirtH - 5, 128, 32 + skirtH - 5, 128, 32 + skirtH, 64, 64 + skirtH, IsoSpriteCanvas.Shade(rightSkirt, 0.82f));

                // Seamless sunlit diamond top (NO harsh dark grid border — matches ref5.png!)
                c.FillIsoDiamond(64, 32, 64, 32, top, (int)kind * 19 + v * 7, noise);

                // Soft sunlit grass lip hanging slightly over cliff front edges
                c.DrawLine(2, 33, 64, 64, IsoSpriteCanvas.Shade(top, 0.88f), 2);
                c.DrawLine(64, 64, 126, 33, IsoSpriteCanvas.Shade(top, 0.80f), 2);

                decorate?.Invoke(c, v);
                arr[v] = c.ToTexture($"Terrain_{kind}_{v}");
            }
            TerrainVariants[kind] = arr;
        }

        // Lush sunlit meadow grass (ref5.png vibrant lawn + wildflower verge!)
        BakeVariants(TerrainType.Grass, 4, new(124, 186, 86), new(134, 102, 68), new(102, 76, 48), 0.045f, 20, (cv, v) =>
        {
            if (v == 1) cv.DrawWildflowers(64, 32, 11);
            else if (v == 2)
            {
                cv.DrawWildflowers(56, 30, 29);
                // Small sunlit shrub tuft
                cv.FillEllipse(84, 35, 7, 4, IsoSpriteCanvas.GroundShadow);
                cv.FillCircle(81, 32, 5, LeafDark);
                cv.FillCircle(80, 30, 4, LeafMid);
                cv.FillCircle(79, 28, 2, LeafHi);
            }
            else if (v == 3)
            {
                // Subtle sunlit meadow grass blade strokes
                for (int i = -24; i <= 24; i += 12)
                {
                    cv.DrawLine(64 + i, 32 + (i % 5), 62 + i, 28 + (i % 5), new(148, 206, 100));
                    cv.DrawLine(64 + i, 32 + (i % 5), 66 + i, 29 + (i % 5), new(102, 162, 70));
                }
            }
        });

        // Rich valley fertile soil near Kali Ndeso
        BakeVariants(TerrainType.FertileSoil, 4, new(118, 174, 78), new(116, 88, 56), new(88, 66, 42), 0.055f, 20, (cv, v) =>
        {
            if (v is 1 or 3) cv.DrawWildflowers(64, 32, 43 + v * 9);
        });

        // Forest floor (dense canopies drawn cleanly on top in depth pass!)
        BakeVariants(TerrainType.Forest, 4, new(96, 158, 72), new(108, 84, 54), new(82, 62, 40), 0.06f, 20);

        // Warm riverside sandy shore
        BakeVariants(TerrainType.Sand, 2, new(226, 202, 146), new(166, 140, 96), new(136, 112, 74), 0.06f, 18, (cv, v) =>
        {
            cv.FillCircle(52 + v * 14, 34, 3, StoneLight);
            cv.FillCircle(76 - v * 10, 28, 2, StoneDark);
        });

        // Highland hillside with limestone boulders
        BakeVariants(TerrainType.Highland, 4, new(132, 166, 92), new(136, 126, 106), new(106, 98, 82), 0.07f, 24, (cv, v) =>
        {
            if (v % 2 == 0)
            {
                cv.FillEllipse(64 + (v - 1) * 8, 34, 9, 5, IsoSpriteCanvas.GroundShadow);
                cv.FillEllipse(62 + (v - 1) * 8, 31, 8, 5, StoneDark);
                cv.FillEllipse(60 + (v - 1) * 8, 29, 6, 4, StoneLight);
            }
        });

        // Volcano slope (Mt. Merapi dark basalt cliffs!)
        BakeVariants(TerrainType.VolcanoSlope, 2, new(108, 102, 98), new(86, 78, 74), new(64, 58, 56), 0.09f, 26, (cv, v) =>
        {
            cv.FillTriangle(48, 34, 64, 18, 82, 34, new(88, 82, 78));
            cv.FillTriangle(48, 34, 64, 18, 62, 34, new(126, 118, 112));
            if (v == 1) cv.DrawLine(62, 22, 68, 34, new(236, 108, 48, 175), 2);
        });

        // Sparkling animated turquoise river water (4 spatial variants x 8 seamless downstream frames!)
        var riverVars = new Texture2D[4];
        for (int v = 0; v < 4; v++)
        {
            for (int f = 0; f < RiverAnimFrames; f++)
            {
                c.Clear();
                DrawAnimatedRiverTile(c, v, f);
                var tex = c.ToTexture($"Terrain_River_{v}_f{f}");
                RiverFrames[v, f] = tex;
                if (f == 0) riverVars[v] = tex;
            }
        }
        TerrainVariants[TerrainType.River] = riverVars;
    }

    private static void DrawAnimatedRiverTile(IsoSpriteCanvas c, int variant, int frame)
    {
        float phase = frame / (float)RiverAnimFrames; // 0..0.875 seamless cycle
        const int cx = 64, cy = 38;

        // Recessed water side skirts
        c.FillQuad(0, 38, 64, 70, 64, 82, 0, 50, new(36, 118, 156));
        c.FillQuad(64, 70, 128, 38, 128, 50, 64, 82, new(28, 98, 134));

        // Seamless periodic caustic water surface flowing downstream along +gy (NE -> SW)!
        // Because gxLocal & gyLocal wrap modulo 1.0 across neighboring tiles, waves cross tile seams invisibly!
        for (int dy = -32; dy <= 32; dy++)
        {
            float frac = 1f - MathF.Abs(dy) / 32f;
            int span = (int)MathF.Round(64f * frac);
            for (int dx = -span; dx <= span; dx++)
            {
                float gxL = (dx / 64f + dy / 32f) * 0.5f;
                float gyL = (dy / 32f - dx / 64f) * 0.5f;

                float w1 = MathF.Sin((gyL - phase) * MathF.Tau * 2f + MathF.Sin(gxL * MathF.Tau) * 0.7f);
                float w2 = MathF.Sin((gyL - phase * 2f) * MathF.Tau * 3f - gxL * MathF.Tau * 2f);
                float caustic = w1 * 0.65f + w2 * 0.35f;

                Color col = caustic > 0.52f
                    ? new Color(118, 212, 238)
                    : caustic > 0.15f
                        ? new Color(76, 184, 222)
                        : caustic < -0.45f
                            ? new Color(46, 148, 192)
                            : WaterTop;

                c.SetPixel(cx + dx, cy + dy, col);
            }
        }

        // Drifting sunlit white-cyan water current streaks gliding downstream along (-2, +1)
        for (int s = 0; s < 3; s++)
        {
            float baseU = (s - 1) * 0.28f; // lateral across river
            float t = (phase + s * 0.33f) % 1f;
            float gyStart = -0.36f + t * 0.72f;
            float gyEnd = gyStart + 0.18f;
            if (gyEnd > 0.44f) continue;

            int x0 = cx + (int)MathF.Round((baseU - gyStart) * 64f);
            int y0 = cy + (int)MathF.Round((baseU + gyStart) * 32f);
            int x1 = cx + (int)MathF.Round((baseU - gyEnd) * 64f);
            int y1 = cy + (int)MathF.Round((baseU + gyEnd) * 32f);

            int alpha = (int)(110 + 95 * MathF.Sin(t * MathF.PI));
            c.DrawLine(x0, y0, x1, y1, new Color(214, 246, 255, alpha), 2);
        }

        int bob = (int)MathF.Round(MathF.Sin(phase * MathF.Tau) * 1.3f);
        if (variant == 1)
        {
            // Gently bobbing green lily pads & pink lotus with expanding water ring!
            int ringR = 5 + ((frame + 2) % 6);
            int ringA = Math.Max(25, 130 - ringR * 12);
            c.StrokeEllipse(52, 40, ringR + 4, Math.Max(2, ringR / 2 + 1), new Color(188, 242, 252, ringA));
            c.FillEllipse(48, 38 + bob, 6, 3, new(68, 154, 64));
            c.FillEllipse(58, 42 - bob, 5, 3, new(84, 174, 76));
            c.SetPixel(58, 41 - bob, new(255, 196, 212));
        }
        else if (variant == 2)
        {
            // Cute pair of swimming village ducks gently bobbing with animated V-wake!
            int wakeShift = (frame & 3);
            c.DrawLine(60 + wakeShift, 34, 68 + wakeShift, 32, new Color(214, 248, 255, 150));
            c.DrawLine(60 + wakeShift, 38, 69 + wakeShift, 39, new Color(214, 248, 255, 130));
            DrawDuck(c, 54, 36 + bob);
            DrawDuck(c, 74, 42 - bob);
        }
        else if (variant == 3)
        {
            // Dancing sunlit water sparkles & subtle swimming fish shadow!
            int spX = 48 + ((frame * 7) % 30);
            int spY = 30 + ((frame * 5) % 16);
            c.SetPixel(spX, spY, new(246, 254, 255));
            c.SetPixel(spX - 1, spY, new(196, 242, 255, 180));
            c.SetPixel(spX + 1, spY, new(196, 242, 255, 180));
            c.SetPixel(spX, spY - 1, new(196, 242, 255, 180));
            c.SetPixel(spX, spY + 1, new(196, 242, 255, 180));

            int fx = 76 - frame * 3;
            int fy = 33 + (int)MathF.Round(frame * 1.5f);
            c.FillEllipse(fx, fy, 4, 2, new Color(28, 102, 132, 115));
        }
    }

    private static void DrawDuck(IsoSpriteCanvas c, int x, int y)
    {
        c.DrawLine(x - 6, y + 3, x + 6, y + 3, new(196, 242, 252, 160));
        c.FillEllipse(x, y, 5, 3, new(252, 250, 244));
        c.FillCircle(x + 4, y - 3, 2, new(252, 250, 244));
        c.SetPixel(x + 6, y - 3, new(242, 152, 42));
    }

    /// <summary>Pre-bakes 6 base-free tropical forest canopy compositions &amp; natural meadow accents.</summary>
    private void BakeForestCanopies()
    {
        var c = new IsoSpriteCanvas(BldgTexW, BldgTexH);
        for (int v = 0; v < ForestCanopies.Length; v++)
        {
            if (RodinSpriteLoader.TryLoad($"forest_{v}") is { } painted)
            {
                ForestCanopies[v] = painted;
                continue;
            }
            c.Clear();
            const int cx = BldgAnchorX, cy = BldgAnchorY;
            int mode = v & 3;
            if (mode == 0)
            {
                c.DrawIllustratedTree(cx - 18, cy - 6, 20, 19, TeakDark, LeafDark, LeafMid, LeafHi);
                c.DrawIllustratedTree(cx + 18, cy - 2, 18, 17, TeakDark, new(36, 98, 44), new(64, 144, 58), new(118, 188, 72));
                c.DrawIllustratedTree(cx, cy + 8, 22, 20, TeakMid, LeafDark, LeafMid, LeafHi);
            }
            else if (mode == 1)
            {
                c.DrawCoconutPalm(cx - 16, cy - 2, 44, -7);
                c.DrawIllustratedTree(cx + 14, cy + 4, 20, 20, TeakDark, LeafDark, LeafMid, LeafHi);
            }
            else if (mode == 2)
            {
                c.DrawIllustratedTree(cx - 12, cy - 4, 24, 22, TeakDark, new(32, 92, 42), new(58, 138, 54), new(116, 186, 70));
                c.DrawCoconutPalm(cx + 18, cy + 6, 40, 8);
            }
            else
            {
                c.DrawIllustratedTree(cx, cy - 6, 22, 21, TeakDark, LeafDark, LeafMid, LeafHi, blossoms: true);
                c.DrawIllustratedTree(cx - 20, cy + 6, 16, 15, TeakMid, LeafDark, LeafMid, LeafHi);
                c.DrawIllustratedTree(cx + 22, cy + 5, 16, 15, TeakMid, LeafDark, LeafMid, LeafHi);
            }
            ForestCanopies[v] = c.ToTexture($"ForestCanopy_{v}");
        }

        SawahPanen = RodinSpriteLoader.TryLoad("bldg_SawahPanen");
        DecoWildflowers = RodinSpriteLoader.TryLoad("deco_Wildflowers");
        DecoHibiscus = RodinSpriteLoader.TryLoad("deco_Hibiscus");
    }

    private void BakeAutoTilesAndBridges()
    {
        var c = new IsoSpriteCanvas(BldgTexW, BldgTexH);
        const int cx = BldgAnchorX, cy = BldgAnchorY;

        for (int mask = 0; mask < 16; mask++)
        {
            // 1. Seamless Cobblestone / Warm Earth Kampung Lane (flat isometric joints, zero seam lines!)
            c.Clear();
            DrawAutoRoad(c, cx, cy, mask, new(216, 184, 124), new(168, 136, 86), isAsphalt: false);
            DirtRoads[mask] = c.ToTexture($"RoadDirt_{mask}");

            // 2. Seamless Slate Asphalt with Cream Sidewalks, Dashed Centerlines & Zebra Crosswalks (zero joint seams!)
            c.Clear();
            DrawAutoRoad(c, cx, cy, mask, new(88, 95, 106), new(220, 210, 186), isAsphalt: true);
            AsphaltRoads[mask] = c.ToTexture($"RoadAspal_{mask}");

            // 3. Seamless Stone-Lined Animated Irrigation Canal (4 flowing water frames per bitmask!)
            for (int f = 0; f < CanalAnimFrames; f++)
            {
                c.Clear();
                DrawAutoCanal(c, cx, cy, mask, f);
                IrrigationCanals[mask, f] = c.ToTexture($"Canal_{mask}_f{f}");
            }
        }

        // 4. Illustrated Timber & Stone River Bridges (EW & NS — flush flat-edge join with roads!)
        c.Clear();
        DrawRiverBridge(c, cx, cy, eastWest: true);
        BridgeEW = c.ToTexture("Bridge_EW");

        c.Clear();
        DrawRiverBridge(c, cx, cy, eastWest: false);
        BridgeNS = c.ToTexture("Bridge_NS");
    }

    private static void GetIsoArmBasis(int bit, out float dirX, out float dirY, out float tanX, out float tanY)
    {
        switch (bit)
        {
            case 1: // N (y - 1) -> edge midpoint (+32, -16), shared edge tangent (+1, +0.5)
                dirX = 32f; dirY = -16f; tanX = 1f; tanY = 0.5f; break;
            case 2: // E (x + 1) -> edge midpoint (+32, +16), shared edge tangent (-1, +0.5)
                dirX = 32f; dirY = 16f; tanX = -1f; tanY = 0.5f; break;
            case 4: // S (y + 1) -> edge midpoint (-32, +16), shared edge tangent (+1, +0.5)
                dirX = -32f; dirY = 16f; tanX = 1f; tanY = 0.5f; break;
            default: // 8: W (x - 1) -> edge midpoint (-32, -16), shared edge tangent (-1, +0.5)
                dirX = -32f; dirY = -16f; tanX = -1f; tanY = 0.5f; break;
        }
    }

    /// <summary>
    /// Draws a flat-ended isometric ribbon quad from tile center to exact tile diamond edge (no round end-caps!).
    /// Because the end edge lies strictly flush on the shared tile border, neighboring tiles fuse with zero seam lines.
    /// </summary>
    private static void FillIsoArmRibbon(IsoSpriteCanvas c, float cx, float cy, int bit, float halfSpanU, Color col, float extraPx = 0f, float startT = 0f)
    {
        GetIsoArmBasis(bit, out float dirX, out float dirY, out float tanX, out float tanY);
        float endT = 1f + extraPx / 32f;
        float sx = cx + dirX * startT, sy = cy + dirY * startT;
        float ex = cx + dirX * endT, ey = cy + dirY * endT;
        float tx = tanX * halfSpanU, ty = tanY * halfSpanU;

        c.FillQuad(
            sx - tx, sy - ty,
            ex - tx, ey - ty,
            ex + tx, ey + ty,
            sx + tx, sy + ty,
            col);
    }

    private static void FillIsoArmSegment(IsoSpriteCanvas c, float cx, float cy, int bit, float t0, float t1, float halfSpanU, Color col, float lateralOffsetU = 0f)
    {
        GetIsoArmBasis(bit, out float dirX, out float dirY, out float tanX, out float tanY);
        float ox = tanX * lateralOffsetU, oy = tanY * lateralOffsetU;
        float sx = cx + ox + dirX * t0, sy = cy + oy + dirY * t0;
        float ex = cx + ox + dirX * t1, ey = cy + oy + dirY * t1;
        float tx = tanX * halfSpanU, ty = tanY * halfSpanU;

        c.FillQuad(
            sx - tx, sy - ty,
            ex - tx, ey - ty,
            ex + tx, ey + ty,
            sx + tx, sy + ty,
            col);
    }

    private static void DrawAutoRoad(IsoSpriteCanvas c, int cx, int cy, int mask, Color surface, Color sidewalk, bool isAsphalt)
    {
        int uCurb = isAsphalt ? 16 : 13;
        int uRoad = isAsphalt ? 11 : 9;
        int[] bits = [1, 2, 4, 8];

        // Pass 1: Sidewalk / earth verge (center hub + flat-edge arm ribbons)
        c.FillIsoDiamond(cx, cy, uCurb * 2, uCurb, sidewalk);
        foreach (int bit in bits)
        {
            if ((mask & bit) != 0)
                FillIsoArmRibbon(c, cx, cy, bit, uCurb, sidewalk, extraPx: 0.6f);
        }

        // Subtle outer curb edge bevel along sidewalk flanks ONLY (never across road openings!)
        if (isAsphalt)
        {
            Color curbEdge = new(174, 164, 142);
            foreach (int bit in bits)
            {
                if ((mask & bit) != 0)
                {
                    FillIsoArmSegment(c, cx, cy, bit, 0f, 1.02f, 0.7f, curbEdge, lateralOffsetU: uCurb - 0.5f);
                    FillIsoArmSegment(c, cx, cy, bit, 0f, 1.02f, 0.7f, curbEdge, lateralOffsetU: -(uCurb - 0.5f));
                }
            }
        }

        // Pass 2: Road surface extends +0.8px past Pass 1 strictly within road width,
        // completely overwriting any sidewalk pixels at shared tile borders -> ZERO white seam lines!
        c.FillIsoDiamond(cx, cy, uRoad * 2, uRoad, surface, seed: mask * 13 + (isAsphalt ? 5 : 29), noiseStrength: isAsphalt ? 0.03f : 0.055f);
        foreach (int bit in bits)
        {
            if ((mask & bit) != 0)
                FillIsoArmRibbon(c, cx, cy, bit, uRoad, surface, extraPx: 1.4f);
        }

        // Count connections to detect intersections for Zebra Crosswalks
        int connCount = ((mask & 1) != 0 ? 1 : 0) + ((mask & 2) != 0 ? 1 : 0) + ((mask & 4) != 0 ? 1 : 0) + ((mask & 8) != 0 ? 1 : 0);

        // Pass 3: Crisp road markings (centerlines / zebra crosswalks / kampung pebbles)
        if (isAsphalt)
        {
            Color stripe = new(244, 240, 226);
            foreach (int bit in bits)
            {
                if ((mask & bit) == 0) continue;
                if (connCount >= 3)
                {
                    // Clean isometric zebra crosswalk stripes nicely back from intersection hub
                    for (int s = -3; s <= 3; s += 2)
                        FillIsoArmSegment(c, cx, cy, bit, 0.52f, 0.78f, 0.9f, stripe, lateralOffsetU: s * 2.5f);
                }
                else
                {
                    // Clean white dashed centerline (evenly spaced, never forming a transverse seam!)
                    FillIsoArmSegment(c, cx, cy, bit, 0.24f, 0.72f, 1.0f, stripe);
                }
            }
        }
        else
        {
            // Warm cobblestone speckles strictly inside the lane
            foreach (int bit in bits)
            {
                if ((mask & bit) == 0) continue;
                GetIsoArmBasis(bit, out float dirX, out float dirY, out float tanX, out float tanY);
                for (int k = 1; k <= 3; k++)
                {
                    float t = k * 0.24f;
                    int px = (int)MathF.Round(cx + dirX * t + tanX * (k % 2 == 0 ? 2.5f : -2.5f));
                    int py = (int)MathF.Round(cy + dirY * t + tanY * (k % 2 == 0 ? 2.5f : -2.5f));
                    c.FillEllipse(px, py, 3, 2, new(232, 204, 146));
                    c.FillEllipse(px + 2, py + 1, 2, 1, new(196, 162, 104));
                }
            }
        }
    }

    private static void DrawAutoCanal(IsoSpriteCanvas c, int cx, int cy, int mask, int animFrame)
    {
        const int uBank = 12;
        const int uRim = 9;
        const int uWater = 8;
        int[] bits = [1, 2, 4, 8];

        // Pass 1: Warm river-stone retaining walls
        c.FillIsoDiamond(cx, cy, uBank * 2, uBank, StoneLight);
        foreach (int bit in bits)
        {
            if ((mask & bit) != 0)
            {
                FillIsoArmRibbon(c, cx, cy, bit, uBank, StoneLight, extraPx: 0.5f);
                // Subtle stone bank outer rim
                FillIsoArmSegment(c, cx, cy, bit, 0f, 1.02f, 0.7f, StoneDark, lateralOffsetU: uBank - 0.5f);
                FillIsoArmSegment(c, cx, cy, bit, 0f, 1.02f, 0.7f, StoneDark, lateralOffsetU: -(uBank - 0.5f));
            }
        }

        // Pass 2: Recessed dark water shadow lip + continuous sparkling canal water (overwrites stone seam completely!)
        Color canalShadow = new(38, 120, 154);
        c.FillIsoDiamond(cx, cy, uRim * 2, uRim, canalShadow);
        foreach (int bit in bits)
            if ((mask & bit) != 0)
                FillIsoArmRibbon(c, cx, cy, bit, uRim, canalShadow, extraPx: 1.0f);

        c.FillIsoDiamond(cx, cy, uWater * 2, uWater, WaterTop);
        foreach (int bit in bits)
            if ((mask & bit) != 0)
                FillIsoArmRibbon(c, cx, cy, bit, uWater, WaterTop, extraPx: 1.5f);

        // Pass 3: Animated flowing water current streaks & bright sparkles gliding smoothly along the canal!
        float phase = animFrame / (float)CanalAnimFrames;
        Color shimmerBright = new(196, 244, 255, 205);
        Color shimmerMid = new(132, 224, 246, 170);

        // Gentle pulsing center basin shimmer
        int pulse = (animFrame & 1) == 0 ? 1 : -1;
        c.DrawLine(cx - 5 + pulse, cy, cx + 5 + pulse, cy, shimmerMid, 1);

        foreach (int bit in bits)
        {
            if ((mask & bit) == 0) continue;
            // Flow direction: N/W flow inward toward center, E/S flow outward (consistent NW->SE / NE->SW irrigation!)
            bool reverse = bit is 1 or 8;
            for (int k = 0; k < 2; k++)
            {
                float tBase = ((k * 0.5f) + phase) % 1.0f;
                float t0 = reverse ? (1f - tBase) : tBase;
                float t1 = reverse ? MathF.Max(0.05f, t0 - 0.24f) : MathF.Min(0.98f, t0 + 0.24f);
                if (MathF.Abs(t1 - t0) < 0.08f) continue;
                float a = MathF.Min(t0, t1), b = MathF.Max(t0, t1);
                float lane = (k == 0) ? -2.2f : 2.2f;
                FillIsoArmSegment(c, cx, cy, bit, a, b, 1.1f, k == 0 ? shimmerBright : shimmerMid, lateralOffsetU: lane);
            }
        }
    }

    private static void DrawRiverBridge(IsoSpriteCanvas c, int cx, int cy, bool eastWest)
    {
        int bitA = eastWest ? 8 : 1; // W or N
        int bitB = eastWest ? 2 : 4; // E or S

        // Shadow on water beneath bridge
        FillIsoArmRibbon(c, cx, cy + 9, bitA, 13f, new(18, 56, 78, 110), extraPx: 1.0f);
        FillIsoArmRibbon(c, cx, cy + 9, bitB, 13f, new(18, 56, 78, 110), extraPx: 1.0f);
        c.FillIsoDiamond(cx, cy + 9, 26, 13, new(18, 56, 78, 110));

        // Stone piers
        c.FillIsoBox(cx - 12, cy + 8, 6, 3, 10, StoneLight, StoneLight, StoneDark, inked: true);
        c.FillIsoBox(cx + 12, cy + 8, 6, 3, 10, StoneLight, StoneLight, StoneDark, inked: true);

        // Flush flat-ended timber deck matching asphalt uRoad=11 cleanly!
        c.FillIsoDiamond(cx, cy, 26, 13, TeakDark);
        FillIsoArmRibbon(c, cx, cy, bitA, 13f, TeakDark, extraPx: 1.2f);
        FillIsoArmRibbon(c, cx, cy, bitB, 13f, TeakDark, extraPx: 1.2f);

        c.FillIsoDiamond(cx, cy, 22, 11, TeakLight);
        FillIsoArmRibbon(c, cx, cy, bitA, 11f, TeakLight, extraPx: 1.5f);
        FillIsoArmRibbon(c, cx, cy, bitB, 11f, TeakLight, extraPx: 1.5f);

        // Crisp individual wooden deck planks parallel to tile border
        foreach (int bit in new[] { bitA, bitB })
        {
            GetIsoArmBasis(bit, out float dirX, out float dirY, out float tanX, out float tanY);
            for (int k = 1; k <= 4; k++)
            {
                float t = k * 0.24f;
                float px = cx + dirX * t, py = cy + dirY * t;
                c.DrawLine(
                    (int)MathF.Round(px - tanX * 10.5f), (int)MathF.Round(py - tanY * 10.5f),
                    (int)MathF.Round(px + tanX * 10.5f), (int)MathF.Round(py + tanY * 10.5f),
                    TeakDark);
            }
        }

        // Wooden side railings along both flanks
        GetIsoArmBasis(bitB, out float dx, out float dy, out float tx, out float ty);
        int ox = (int)MathF.Round(tx * 12f), oy = (int)MathF.Round(ty * 12f);
        int ex = (int)MathF.Round(dx), ey = (int)MathF.Round(dy);
        c.DrawWoodenFence(cx - ex + ox, cy - ey + oy, cx + ex + ox, cy + ey + oy, BambooLight, TeakDark);
        c.DrawWoodenFence(cx - ex - ox, cy - ey - oy, cx + ex - ox, cy + ey - oy, BambooLight, TeakDark);
    }

    // ==================== ALL 48 ILLUSTRATED NUSANTARA BUILDINGS ====================

    private void BakeAllBuildings()
    {
        var c = new IsoSpriteCanvas(BldgTexW, BldgTexH);
        const int cx = BldgAnchorX, cy = BldgAnchorY;

        foreach (BuildingType type in Enum.GetValues<BuildingType>())
        {
            if (type is BuildingType.None or BuildingType.JalanTanah or BuildingType.JalanAspal or BuildingType.SaluranIrigasi)
                continue;

            // Load hand-painted Rodin MCP GPT Image Flare sprite first (procedural HD fallback if missing)
            if (RodinSpriteLoader.TryLoad($"bldg_{type}") is { } painted)
            {
                Buildings[type] = painted;
                continue;
            }

            c.Clear();
            DrawBuildingSprite(c, cx, cy, type);
            Buildings[type] = c.ToTexture($"Bldg_{type}");
        }
    }

    private static void DrawBuildingSprite(IsoSpriteCanvas c, int cx, int cy, BuildingType type)
    {
        switch (type)
        {
            // ==================== ZONA PEMUKIMAN ====================
            case BuildingType.GubukBambu:
                c.FillIsoDiamond(cx, cy, 46, 23, new(156, 178, 98, 170));
                c.DrawWoodenFence(cx - 42, cy + 2, cx, cy + 22, BambooLight, TeakDark);
                // Bamboo woven stilt hut
                c.FillIsoBox(cx, cy - 2, 26, 13, 22, BambooLight, BambooLight, BambooDark, inked: true, castShadow: true);
                // Woven gedek pattern
                for (int y = cy - 20; y < cy; y += 5)
                    c.DrawLine(cx - 24, y, cx - 2, y + 11, BambooMid);
                c.DrawIsoDoor(cx - 18, cy - 11, 8, 13, false, TeakDark, TeakMid);
                c.DrawIsoWindow(cx + 8, cy - 12, 9, 8, true, WindowWarm, TeakDark);
                // Layered thatch rumbia roof
                c.FillTiledPyramidRoof(cx, cy - 24, 33, 17, 22, new(176, 144, 82), new(138, 110, 60), new(156, 126, 72), BambooLight);
                c.DrawIllustratedTree(cx + 34, cy - 4, 12, 11, TeakDark, LeafDark, LeafMid, LeafHi);
                break;

            case BuildingType.RumahSederhana:
                // Cozy Javanese courtyard with potted plants & veranda (ref8/ref10!)
                c.FillIsoDiamond(cx, cy, 52, 26, new(158, 182, 108, 185));
                c.FillIsoDiamond(cx - 10, cy + 6, 20, 10, StoneLight); // front walkway
                // Stone foundation plinth + plastered cream walls
                c.FillIsoBox(cx + 2, cy - 2, 32, 16, 6, StoneLight, StoneLight, StoneDark, inked: true, castShadow: true);
                c.FillIsoBox(cx + 2, cy - 8, 30, 15, 24, WallCream, WallCream, WallCreamShade, inked: true);
                // Wooden porch columns & timber trim
                c.DrawIsoDoor(cx - 16, cy - 18, 9, 15, false, TeakMid, TeakDark);
                c.DrawIsoWindow(cx - 26, cy - 22, 8, 9, false, WindowWarm, TeakDark);
                c.DrawIsoWindow(cx + 10, cy - 21, 11, 10, true, WindowWarm, TeakDark);
                // Hand-tiled Genteng Soka Limasan roof!
                c.FillTiledPyramidRoof(cx + 2, cy - 32, 38, 19, 25, RoofSokaL, RoofSokaR, RoofSokaBack, RoofRidge);
                c.DrawIllustratedTree(cx - 38, cy - 4, 11, 10, TeakDark, LeafDark, LeafMid, LeafHi);
                break;

            case BuildingType.RumahPermanen:
                c.FillIsoDiamond(cx, cy, 54, 27, new(192, 188, 174, 220));
                c.DrawWoodenFence(cx - 48, cy + 2, cx, cy + 26, WallCream, StoneDark);
                // 2-story modern Indonesian family home with teal roof
                c.FillIsoBox(cx, cy - 2, 36, 18, 26, new(232, 238, 234), new(238, 242, 236), new(198, 206, 202), inked: true, castShadow: true);
                c.FillIsoBox(cx - 4, cy - 28, 28, 14, 22, new(238, 244, 240), new(226, 234, 230), new(188, 198, 196), inked: true);
                c.DrawIsoDoor(cx - 20, cy - 16, 10, 16, false, TeakDark, StoneDark);
                c.DrawIsoWindow(cx + 8, cy - 18, 12, 11, true, WindowWarm, new(54, 92, 106));
                c.DrawIsoWindow(cx - 22, cy - 42, 10, 10, false, WindowSky, new(54, 92, 106));
                c.DrawIsoWindow(cx + 6, cy - 42, 10, 10, true, WindowWarm, new(54, 92, 106));
                c.FillTiledPyramidRoof(cx - 4, cy - 50, 34, 17, 22, new(62, 134, 152), new(42, 98, 116), new(52, 116, 134), new(132, 202, 218));
                // Little parked scooter outside
                c.FillEllipse(cx + 28, cy + 12, 6, 3, new(218, 56, 48));
                c.FillCircle(cx + 24, cy + 14, 2, IsoSpriteCanvas.InkDark);
                c.FillCircle(cx + 32, cy + 12, 2, IsoSpriteCanvas.InkDark);
                break;

            case BuildingType.RumahMewah:
                // Grand juragan villa with marble yard, gold balcony & parked car!
                c.FillIsoDiamond(cx, cy, 58, 29, new(214, 208, 192));
                c.FillIsoDiamond(cx, cy, 52, 26, new(166, 198, 126));
                c.FillIsoDiamond(cx - 10, cy + 8, 24, 12, new(224, 218, 204));
                c.FillIsoBox(cx + 2, cy - 4, 40, 20, 30, new(252, 248, 238), new(248, 244, 232), new(214, 208, 194), inked: true, castShadow: true);
                c.FillIsoBox(cx + 2, cy - 34, 32, 16, 26, new(252, 248, 240), new(244, 238, 226), new(206, 200, 186), inked: true);
                // Golden classical balcony trim & tall arched windows
                c.DrawLine(cx - 32, cy - 34, cx + 2, cy - 17, GoldBrass, 3);
                c.DrawLine(cx + 2, cy - 17, cx + 36, cy - 34, GoldBrass, 3);
                c.DrawIsoDoor(cx - 16, cy - 18, 12, 18, false, TeakDark, GoldBrass);
                c.DrawIsoWindow(cx + 12, cy - 22, 13, 14, true, WindowWarm, GoldBrass);
                c.DrawIsoWindow(cx - 22, cy - 52, 11, 12, false, WindowWarm, GoldBrass);
                c.DrawIsoWindow(cx + 10, cy - 52, 11, 12, true, WindowWarm, GoldBrass);
                c.FillTiledPyramidRoof(cx + 2, cy - 60, 38, 19, 25, new(56, 92, 158), new(38, 66, 122), new(48, 80, 140), GoldBrass);
                // Parked silver sedan
                c.FillIsoBox(cx - 28, cy + 15, 11, 5, 6, new(218, 224, 232), new(184, 192, 202), new(146, 154, 166));
                c.DrawIllustratedTree(cx + 42, cy + 2, 12, 10, TeakDark, LeafDark, LeafMid, LeafHi);
                break;

            case BuildingType.VillaPensiunan:
                // Balinese/Javanese resort villa with sparkling swimming pool & palm!
                c.FillIsoDiamond(cx, cy, 58, 29, new(126, 184, 96));
                // Turquoise koi/swimming pool with stone coping
                c.FillIsoDiamond(cx + 20, cy + 7, 20, 10, StoneLight);
                c.FillIsoDiamond(cx + 20, cy + 7, 16, 8, new(68, 208, 228));
                c.DrawLine(cx + 12, cy + 6, cx + 26, cy + 6, new(186, 246, 255), 2);
                // Timber-and-cream pavilion
                c.FillIsoBox(cx - 8, cy - 4, 30, 15, 26, TeakLight, WallCream, WallCreamShade, inked: true, castShadow: true);
                c.DrawIsoDoor(cx - 22, cy - 16, 10, 15, false, TeakMid, TeakDark);
                c.DrawIsoWindow(cx + 2, cy - 18, 12, 11, true, WindowWarm, TeakDark);
                c.FillTiledPyramidRoof(cx - 8, cy - 30, 38, 19, 26, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                c.DrawCoconutPalm(cx - 42, cy + 4, 42, -6);
                c.DrawIllustratedTree(cx + 38, cy - 10, 11, 10, TeakDark, LeafDark, LeafMid, LeafHi, blossoms: true);
                break;

            // ==================== ZONA USAHA ====================
            case BuildingType.WarungKopi:
                c.FillIsoDiamond(cx, cy, 52, 26, new(194, 174, 136));
                c.FillIsoBox(cx + 4, cy - 4, 30, 15, 24, TeakMid, TeakLight, TeakDark, inked: true, castShadow: true);
                // Iconic blue-and-white striped Indonesian tarpaulin awning!
                c.DrawStripedAwning(cx - 26, cy - 22, cx + 4, cy - 7, -14, 7, new(44, 122, 212), new(236, 242, 248), 6);
                c.DrawIsoWindow(cx + 12, cy - 18, 12, 10, true, WindowWarm, TeakDark);
                // Wooden coffee bench & steaming counter out front
                c.FillIsoBox(cx - 22, cy + 10, 10, 5, 6, TeakLight, TeakMid, TeakDark);
                c.FillCircle(cx - 8, cy - 12, 4, WindowWarm); // warm hanging bulb
                c.FillTiledPyramidRoof(cx + 4, cy - 28, 36, 18, 20, RoofSokaL, RoofSokaR, RoofSokaBack, RoofRidge);
                break;

            case BuildingType.Kelontong:
                c.FillIsoDiamond(cx, cy, 52, 26, new(196, 188, 172));
                c.FillIsoBox(cx, cy - 2, 34, 17, 28, WallCream, new(108, 176, 224), new(76, 136, 184), inked: true, castShadow: true);
                c.DrawStripedAwning(cx - 34, cy - 18, cx, cy - 1, -10, 6, new(224, 74, 54), WallCream, 6);
                c.DrawIsoWindow(cx - 24, cy - 12, 14, 10, false, WindowWarm, TeakDark);
                c.DrawIsoWindow(cx + 10, cy - 18, 13, 11, true, WindowWarm, TeakDark);
                c.FillTiledPyramidRoof(cx, cy - 30, 38, 19, 20, new(198, 76, 54), new(156, 56, 38), new(176, 66, 46), WallCream);
                break;

            case BuildingType.Warteg:
                c.FillIsoDiamond(cx, cy, 52, 26, new(188, 186, 174));
                c.FillIsoBox(cx, cy - 2, 34, 17, 26, WallCream, new(62, 188, 166), new(42, 148, 132), inked: true, castShadow: true);
                // Iconic glowing glass food vitrine + yellow WARTEG signboard!
                c.DrawIsoWindow(cx - 26, cy - 16, 18, 12, false, new(255, 232, 152), TeakDark);
                c.FillQuad(cx + 4, cy - 26, cx + 30, cy - 39, cx + 30, cy - 30, cx + 4, cy - 17, new(252, 208, 56));
                c.DrawIsoDoor(cx + 10, cy - 14, 9, 14, true, TeakMid, TeakDark);
                c.FillTiledPyramidRoof(cx, cy - 28, 38, 19, 20, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                break;

            case BuildingType.Bengkel:
                c.FillIsoDiamond(cx, cy, 54, 27, new(154, 156, 160));
                c.FillIsoBox(cx - 2, cy - 2, 36, 18, 26, new(156, 164, 174), new(174, 180, 188), new(126, 134, 144), inked: true, castShadow: true);
                // Open dark garage bay + corrugated roof ribs
                c.FillQuad(cx - 30, cy - 20, cx - 6, cy - 8, cx - 6, cy + 8, cx - 30, cy - 4, new(42, 46, 56));
                c.FillQuad(cx - 42, cy - 24, cx - 2, cy - 44, cx + 38, cy - 24, cx - 2, cy - 4, new(134, 148, 166));
                for (int r = -3; r <= 3; r++)
                    c.DrawLine(cx - 2 + r * 8, cy - 40 + Math.Abs(r) * 3, cx - 2 + r * 8, cy - 8 - Math.Abs(r) * 2, new(102, 114, 130));
                // Tire stacks outside!
                c.FillCircle(cx + 26, cy + 12, 6, new(36, 38, 42)); c.FillCircle(cx + 26, cy + 12, 2, StoneLight);
                c.FillCircle(cx + 34, cy + 8, 6, new(36, 38, 42)); c.FillCircle(cx + 34, cy + 8, 2, StoneLight);
                break;

            case BuildingType.KonterHp:
                c.FillIsoDiamond(cx, cy, 52, 26, new(186, 194, 200));
                c.FillIsoBox(cx, cy - 2, 32, 16, 28, new(72, 194, 234), new(54, 162, 212), new(38, 122, 168), inked: true, castShadow: true);
                c.DrawIsoWindow(cx - 24, cy - 16, 15, 11, false, new(255, 240, 112), IsoSpriteCanvas.InkDark);
                c.DrawIsoWindow(cx + 8, cy - 18, 13, 11, true, new(162, 246, 255), IsoSpriteCanvas.InkDark);
                // Roof WiFi / Cellular mini-tower with glowing beacon!
                c.DrawLine(cx, cy - 30, cx, cy - 72, new(216, 224, 232), 3);
                c.DrawLine(cx - 10, cy - 58, cx + 10, cy - 58, new(216, 224, 232), 2);
                c.DrawLine(cx - 7, cy - 66, cx + 7, cy - 66, new(216, 224, 232), 2);
                c.FillCircle(cx, cy - 75, 5, new(86, 246, 224, 130));
                c.FillCircle(cx, cy - 75, 3, new(186, 255, 248));
                break;

            case BuildingType.TokoBangunan:
                c.FillIsoDiamond(cx, cy, 56, 28, new(184, 170, 146));
                c.FillIsoBox(cx - 8, cy - 4, 30, 15, 28, new(206, 132, 82), new(196, 118, 68), new(156, 88, 52), inked: true, castShadow: true);
                c.FillGableRoof(cx - 8, cy - 32, 34, 17, 16, RoofSokaL, WallCream, GoldBrass);
                // Sand mound & red brick stack in yard
                c.FillTriangle(cx + 12, cy + 16, cx + 36, cy + 16, cx + 24, cy - 2, new(208, 182, 132));
                c.FillIsoBox(cx - 34, cy + 8, 10, 5, 9, new(196, 82, 54), new(176, 68, 44), new(142, 52, 34));
                break;

            case BuildingType.BaksoMieAyam:
                c.FillIsoDiamond(cx, cy, 52, 26, new(196, 178, 146));
                c.FillIsoBox(cx + 8, cy - 4, 28, 14, 24, WallCream, new(232, 104, 78), new(188, 72, 54), inked: true, castShadow: true);
                c.FillTiledPyramidRoof(cx + 8, cy - 28, 33, 17, 20, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                // Iconic blue-and-wood Gerobak Bakso cart out front!
                c.FillIsoBox(cx - 22, cy + 8, 12, 6, 14, new(68, 158, 222), TeakLight, TeakMid, inked: true, castShadow: true);
                c.DrawIsoWindow(cx - 31, cy - 3, 9, 7, false, WindowWarm, TeakDark);
                c.FillCircle(cx - 28, cy + 14, 4, IsoSpriteCanvas.InkDark);
                c.FillCircle(cx - 16, cy + 16, 4, IsoSpriteCanvas.InkDark);
                break;

            // ==================== ZONA PERTANIAN ====================
            case BuildingType.Sawah:
                // Iconic Indonesian terraced flooded emerald sawah (ref5.png multifunctional farming!)
                c.FillIsoDiamond(cx, cy, 62, 31, new(118, 162, 76));
                // Reflective turquoise-green paddy water basin + bund ridges
                c.FillIsoDiamond(cx, cy, 54, 27, new(76, 168, 136));
                for (int r = -20; r <= 20; r += 6)
                {
                    int span = 44 - Math.Abs(r) * 2;
                    if (span <= 4) continue;
                    c.DrawLine(cx - span, cy + r, cx + span, cy + r, new(126, 208, 74), 3);
                    c.DrawLine(cx - span, cy + r - 2, cx + span, cy + r - 2, new(166, 226, 92), 1);
                }
                // Charming wooden scarecrow (orang-orangan sawah) with caping hat!
                c.DrawLine(cx + 16, cy - 20, cx + 16, cy + 2, TeakDark, 2);
                c.DrawLine(cx + 8, cy - 13, cx + 24, cy - 13, TeakDark, 2);
                c.FillRect(cx + 13, cy - 15, 6, 8, new(218, 74, 56));
                c.FillTriangle(cx + 9, cy - 20, cx + 23, cy - 20, cx + 16, cy - 28, BambooLight);
                break;

            case BuildingType.Jagung:
                c.FillIsoDiamond(cx, cy, 60, 30, new(142, 108, 62));
                for (int row = -16; row <= 16; row += 8)
                {
                    int sp = 38 - Math.Abs(row) * 2;
                    for (int x = -sp; x <= sp; x += 10)
                    {
                        c.DrawLine(cx + x, cy + row + 3, cx + x, cy + row - 14, LeafMid, 3);
                        c.FillCircle(cx + x + 2, cy + row - 8, 2, GoldBrass);
                        c.SetPixel(cx + x, cy + row - 15, BambooLight);
                    }
                }
                break;

            case BuildingType.Singkong:
                c.FillIsoDiamond(cx, cy, 60, 30, new(134, 102, 64));
                for (int row = -16; row <= 16; row += 8)
                {
                    int sp = 38 - Math.Abs(row) * 2;
                    for (int x = -sp; x <= sp; x += 12)
                    {
                        c.FillCircle(cx + x, cy + row, 6, LeafDark);
                        c.FillCircle(cx + x - 1, cy + row - 2, 5, LeafMid);
                        c.FillCircle(cx + x - 2, cy + row - 3, 2, LeafHi);
                    }
                }
                break;

            case BuildingType.Cabai:
                c.FillIsoDiamond(cx, cy, 60, 30, new(126, 94, 58));
                for (int row = -16; row <= 16; row += 8)
                {
                    int sp = 38 - Math.Abs(row) * 2;
                    for (int x = -sp; x <= sp; x += 11)
                    {
                        c.FillCircle(cx + x, cy + row, 5, LeafDark);
                        c.FillCircle(cx + x - 1, cy + row - 1, 4, LeafMid);
                        // Bright crimson Cabai Rawit clusters!
                        c.FillCircle(cx + x - 2, cy + row, 2, new(244, 48, 38));
                        c.FillCircle(cx + x + 2, cy + row - 1, 2, new(252, 82, 46));
                    }
                }
                break;

            case BuildingType.Bawang:
                c.FillIsoDiamond(cx, cy, 60, 30, new(136, 104, 72));
                for (int row = -16; row <= 16; row += 8)
                {
                    int sp = 38 - Math.Abs(row) * 2;
                    for (int x = -sp; x <= sp; x += 10)
                    {
                        c.FillCircle(cx + x, cy + row + 1, 3, new(192, 76, 134));
                        c.DrawLine(cx + x, cy + row, cx + x - 2, cy + row - 9, LeafHi, 2);
                        c.DrawLine(cx + x, cy + row, cx + x + 2, cy + row - 8, LeafMid, 2);
                    }
                }
                break;

            case BuildingType.Tebu:
                c.FillIsoDiamond(cx, cy, 60, 30, new(124, 108, 64));
                for (int row = -14; row <= 14; row += 7)
                {
                    int sp = 38 - Math.Abs(row) * 2;
                    for (int x = -sp; x <= sp; x += 9)
                    {
                        c.DrawLine(cx + x, cy + row + 3, cx + x - 2, cy + row - 24, new(146, 198, 86), 3);
                        c.DrawLine(cx + x - 2, cy + row - 24, cx + x + 4, cy + row - 29, LeafHi, 2);
                    }
                }
                break;

            // ==================== ZONA PETERNAKAN ====================
            case BuildingType.Sapi:
            case BuildingType.Kambing:
            case BuildingType.Kerbau:
            case BuildingType.AyamKampung:
            case BuildingType.Bebek:
                // Sunlit fenced pasture + timber barn + cute illustrated livestock (ref5.png farm!)
                c.FillIsoDiamond(cx, cy, 58, 29, new(142, 192, 86));
                c.DrawWoodenFence(cx - 50, cy, cx, cy - 25, WallCream, TeakMid);
                c.DrawWoodenFence(cx, cy - 25, cx + 50, cy, WallCream, TeakMid);
                // Timber barn shed in back corner
                c.FillIsoBox(cx - 12, cy - 12, 18, 9, 18, TeakMid, new(156, 72, 48), new(124, 54, 36), inked: true, castShadow: true);
                c.FillTiledPyramidRoof(cx - 12, cy - 30, 22, 11, 14, RoofSokaL, RoofSokaR, RoofSokaBack, BambooLight);
                // Detailed grazing animals
                DrawLivestockCritter(c, cx + 16, cy + 2, type);
                DrawLivestockCritter(c, cx - 6, cy + 12, type);
                DrawLivestockCritter(c, cx + 26, cy - 6, type);
                c.DrawWoodenFence(cx - 50, cy, cx, cy + 25, WallCream, TeakMid);
                c.DrawWoodenFence(cx, cy + 25, cx + 50, cy, WallCream, TeakMid);
                break;

            // ==================== ZONA PERIKANAN ====================
            case BuildingType.EmpangPemancingan:
            case BuildingType.KolamLele:
            case BuildingType.KolamNila:
            case BuildingType.Tambak:
                Color bank = type == BuildingType.Tambak ? new(186, 168, 126) : new(132, 172, 92);
                Color water = type == BuildingType.KolamLele ? new(52, 146, 138) : new(52, 182, 214);
                c.FillIsoDiamond(cx, cy, 60, 30, bank);
                c.FillIsoDiamond(cx, cy, 48, 24, StoneLight);
                c.FillIsoDiamond(cx, cy, 44, 22, water, 17, 0.04f);
                c.DrawLine(cx - 18, cy - 2, cx + 14, cy - 2, new(182, 244, 255, 165), 2);
                c.DrawLine(cx - 8, cy + 7, cx + 22, cy + 7, new(182, 244, 255, 145), 2);
                if (type == BuildingType.EmpangPemancingan)
                {
                    // Bamboo fishing pier & cozy saung gazebo!
                    c.FillIsoBox(cx - 14, cy - 8, 16, 8, 15, BambooLight, BambooLight, BambooDark, inked: true);
                    c.FillTiledPyramidRoof(cx - 14, cy - 23, 20, 10, 14, RoofSokaL, RoofSokaR, RoofSokaBack, BambooLight);
                    c.FillRect(cx + 2, cy - 2, 14, 5, TeakLight); // wooden dock
                    DrawDuck(c, cx + 16, cy + 8);
                }
                break;

            // ==================== ZONA SOSIAL & PEMERINTAHAN ====================
            case BuildingType.KantorKepalaDesa:
                // Grand Javanese Joglo Pendopo Hall (hero landmark!)
                c.FillIsoDiamond(cx, cy, 60, 30, new(206, 194, 168));
                c.FillIsoDiamond(cx, cy, 52, 26, new(224, 214, 190));
                // Stepped stone Pendopo plinth
                c.FillIsoBox(cx, cy - 2, 46, 23, 9, StoneLight, new(216, 206, 186), StoneDark, inked: true, castShadow: true);
                // Open carved teakwood colonnade with warm lantern-lit interior!
                c.FillIsoBox(cx, cy - 11, 38, 19, 22, TeakDark, new(242, 194, 106, 225), new(202, 152, 74, 225), inked: true);
                foreach (int px in new[] { -34, -18, 0, 18, 34 })
                    c.FillRect(cx + px - 2, cy - 32, 4, 22, TeakDark);
                // Iconic two-tiered steep Javanese Joglo terracotta roof with brass crown!
                c.FillTiledPyramidRoof(cx, cy - 33, 50, 25, 20, RoofSokaL, RoofSokaR, RoofSokaBack, RoofRidge);
                c.FillTiledPyramidRoof(cx, cy - 49, 28, 14, 34, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                c.FillCircle(cx, cy - 84, 4, GoldBrass);
                // Tall flagpole (Merah-Putih flag waves dynamically in SimNdesoGame!)
                c.DrawLine(cx + 42, cy + 8, cx + 42, cy - 64, new(236, 236, 236), 3);
                c.FillCircle(cx + 42, cy - 65, 3, GoldBrass);
                break;

            case BuildingType.PosKamling:
                c.FillIsoDiamond(cx, cy, 46, 23, new(176, 168, 142));
                // Raised bamboo night-watch platform + front steps
                c.FillIsoBox(cx, cy - 2, 24, 12, 10, BambooLight, BambooMid, BambooDark, inked: true, castShadow: true);
                // 4 sturdy bamboo posts
                c.FillRect(cx - 21, cy - 34, 4, 24, BambooDark);
                c.FillRect(cx + 17, cy - 34, 4, 24, BambooDark);
                c.FillRect(cx - 2, cy - 22, 4, 22, BambooDark);
                // Hanging wooden Kentongan + glowing brass lantern!
                c.FillRect(cx - 11, cy - 30, 6, 13, TeakMid);
                c.StrokeRect(cx - 11, cy - 30, 6, 13, IsoSpriteCanvas.InkDark);
                c.FillCircle(cx + 5, cy - 26, 6, new(255, 224, 118, 155));
                c.FillCircle(cx + 5, cy - 26, 3, new(255, 248, 204));
                c.FillTiledPyramidRoof(cx, cy - 34, 32, 16, 19, RoofSokaL, RoofSokaR, RoofSokaBack, BambooLight);
                break;

            case BuildingType.BalaiWarga:
                c.FillIsoDiamond(cx, cy, 56, 28, new(196, 188, 168));
                c.FillIsoBox(cx, cy - 2, 42, 21, 26, WallCream, WallCream, WallCreamShade, inked: true, castShadow: true);
                c.DrawIsoDoor(cx - 22, cy - 16, 11, 16, false, TeakMid, TeakDark);
                c.DrawIsoWindow(cx - 34, cy - 18, 9, 10, false, WindowWarm, TeakDark);
                c.DrawIsoWindow(cx + 10, cy - 18, 14, 11, true, WindowWarm, TeakDark);
                c.FillTiledPyramidRoof(cx, cy - 28, 48, 24, 24, new(192, 106, 56), new(152, 82, 42), new(172, 94, 48), GoldBrass);
                break;

            case BuildingType.LapanganBola:
                c.FillIsoDiamond(cx, cy, 62, 31, new(88, 186, 86));
                c.StrokeIsoDiamond(cx, cy, 52, 26, WallCream, 2);
                c.DrawLine(cx - 26, cy + 13, cx + 26, cy - 13, WallCream, 2);
                c.StrokeEllipse(cx, cy, 12, 6, WallCream);
                // Little white goalposts
                c.DrawLine(cx - 42, cy - 5, cx - 42, cy - 14, WallCream, 2);
                c.DrawLine(cx - 36, cy - 8, cx - 36, cy - 17, WallCream, 2);
                c.DrawLine(cx - 42, cy - 14, cx - 36, cy - 17, WallCream, 2);
                c.DrawLine(cx + 42, cy + 5, cx + 42, cy - 4, WallCream, 2);
                c.DrawLine(cx + 36, cy + 8, cx + 36, cy - 1, WallCream, 2);
                c.DrawLine(cx + 42, cy - 4, cx + 36, cy - 1, WallCream, 2);
                break;

            case BuildingType.LapanganVoli:
                c.FillIsoDiamond(cx, cy, 58, 29, new(216, 164, 98));
                c.FillIsoDiamond(cx, cy, 46, 23, new(232, 178, 108));
                c.StrokeIsoDiamond(cx, cy, 44, 22, WallCream, 2);
                // Volleyball net across center
                c.DrawLine(cx - 20, cy + 10, cx - 20, cy - 10, TeakDark, 2);
                c.DrawLine(cx + 20, cy - 10, cx + 20, cy - 30, TeakDark, 2);
                c.FillQuad(cx - 20, cy - 8, cx + 20, cy - 28, cx + 20, cy - 18, cx - 20, cy + 2, new(246, 246, 240, 175));
                break;

            case BuildingType.AlunAlun:
                // Iconic Javanese Alun-Alun square with stone walkways, central monument & twin banyans (ref5 park!)
                c.FillIsoDiamond(cx, cy, 62, 31, new(212, 204, 184));
                c.FillIsoDiamond(cx, cy, 48, 24, new(112, 182, 86));
                c.DrawLine(cx - 46, cy, cx + 46, cy, StoneLight, 6);
                c.DrawLine(cx, cy - 23, cx, cy + 23, StoneLight, 6);
                c.FillIsoDiamond(cx, cy, 18, 9, StoneLight);
                // Ornate brass Nusantara obelisk fountain
                c.FillIsoBox(cx, cy, 10, 5, 34, GoldBrass, WallCream, WallCreamShade, inked: true, castShadow: true);
                c.FillCircle(cx, cy - 38, 5, GoldBrass);
                c.DrawIllustratedTree(cx - 32, cy + 2, 16, 14, TeakDark, LeafDark, LeafMid, LeafHi);
                c.DrawIllustratedTree(cx + 32, cy + 2, 16, 14, TeakDark, LeafDark, LeafMid, LeafHi);
                break;

            // ==================== ZONA PENDIDIKAN & AGAMA ====================
            case BuildingType.Sekolah:
                c.FillIsoDiamond(cx, cy, 58, 29, new(206, 200, 184));
                c.FillIsoBox(cx - 2, cy - 2, 42, 21, 26, WallCream, new(248, 238, 214), new(218, 206, 182), inked: true, castShadow: true);
                c.DrawIsoWindow(cx - 34, cy - 18, 10, 10, false, WindowSky, TeakDark);
                c.DrawIsoWindow(cx - 18, cy - 10, 10, 10, false, WindowSky, TeakDark);
                c.DrawIsoWindow(cx + 10, cy - 16, 11, 10, true, WindowSky, TeakDark);
                c.DrawIsoWindow(cx + 24, cy - 23, 10, 10, true, WindowSky, TeakDark);
                c.FillTiledPyramidRoof(cx - 2, cy - 28, 46, 23, 22, new(218, 74, 56), new(176, 54, 40), new(196, 64, 48), WallCream);
                c.DrawLine(cx + 42, cy + 6, cx + 42, cy - 52, WallCream, 2);
                break;

            case BuildingType.Pesantren:
                c.FillIsoDiamond(cx, cy, 58, 29, new(192, 208, 184));
                c.FillIsoBox(cx - 4, cy - 2, 40, 20, 30, WallCream, new(234, 246, 234), new(196, 218, 202), inked: true, castShadow: true);
                c.DrawIsoDoor(cx - 20, cy - 16, 10, 16, false, new(42, 148, 86), GoldBrass);
                c.DrawIsoWindow(cx + 8, cy - 20, 12, 11, true, WindowWarm, new(42, 148, 86));
                c.FillTiledPyramidRoof(cx - 4, cy - 32, 44, 22, 18, new(48, 158, 94), new(32, 122, 72), new(40, 140, 84), GoldBrass);
                c.DrawMosqueDome(cx - 4, cy - 54, 15, 13, new(28, 132, 78), new(52, 184, 108), new(108, 226, 148), GoldBrass);
                break;

            case BuildingType.Musholla:
                c.FillIsoDiamond(cx, cy, 50, 25, new(194, 204, 184));
                c.FillIsoBox(cx, cy - 2, 28, 14, 24, WallCream, new(240, 248, 238), new(204, 218, 204), inked: true, castShadow: true);
                c.DrawIsoDoor(cx - 16, cy - 15, 9, 14, false, new(46, 152, 92), GoldBrass);
                c.DrawIsoWindow(cx + 8, cy - 16, 10, 9, true, WindowWarm, new(46, 152, 92));
                // Traditional two-tiered Tajug roof!
                c.FillTiledPyramidRoof(cx, cy - 26, 34, 17, 18, new(52, 162, 98), new(36, 124, 74), new(44, 142, 86), GoldBrass);
                c.FillTiledPyramidRoof(cx, cy - 42, 20, 10, 18, new(52, 162, 98), new(36, 124, 74), new(44, 142, 86), GoldBrass);
                c.FillCircle(cx, cy - 62, 3, GoldBrass);
                break;

            case BuildingType.Masjid:
                // Grand Village Mosque with gleaming emerald dome, arches & tall minaret!
                c.FillIsoDiamond(cx, cy, 60, 30, new(218, 222, 212));
                c.FillIsoBox(cx - 6, cy - 2, 40, 20, 32, WallCream, new(248, 252, 246), new(210, 220, 210), inked: true, castShadow: true);
                // Arched glowing colonnade windows
                c.DrawIsoWindow(cx - 34, cy - 18, 10, 14, false, WindowWarm, new(36, 146, 86));
                c.DrawIsoWindow(cx - 18, cy - 10, 10, 14, false, WindowWarm, new(36, 146, 86));
                c.DrawIsoWindow(cx + 6, cy - 14, 12, 14, true, WindowWarm, new(36, 146, 86));
                // Emerald central dome + gold trim
                c.DrawMosqueDome(cx - 6, cy - 42, 24, 21, new(24, 134, 78), new(48, 188, 112), new(112, 232, 156), GoldBrass);
                // Tall graceful Minaret on right!
                c.FillIsoBox(cx + 34, cy - 4, 10, 5, 58, WallCream, new(244, 248, 244), new(198, 208, 200), inked: true, castShadow: true);
                c.DrawLine(cx + 24, cy - 46, cx + 44, cy - 46, GoldBrass, 3);
                c.DrawMosqueDome(cx + 34, cy - 66, 9, 8, new(24, 134, 78), new(48, 188, 112), new(112, 232, 156), GoldBrass);
                break;

            case BuildingType.Tpq:
                c.FillIsoDiamond(cx, cy, 50, 25, new(186, 208, 178));
                c.FillIsoBox(cx, cy - 2, 30, 15, 22, WallCream, new(232, 246, 228), new(194, 216, 192), inked: true, castShadow: true);
                c.DrawIsoDoor(cx - 16, cy - 14, 9, 13, false, TeakMid, TeakDark);
                c.DrawIsoWindow(cx + 8, cy - 15, 10, 9, true, WindowWarm, new(52, 168, 104));
                c.FillTiledPyramidRoof(cx, cy - 24, 35, 18, 19, new(62, 178, 112), new(42, 138, 84), new(52, 158, 98), GoldBrass);
                break;

            // ==================== ZONA HIBURAN ====================
            case BuildingType.PasarMalam:
                c.FillIsoDiamond(cx, cy, 60, 30, new(166, 154, 138));
                // Festive striped night-market booths!
                c.FillIsoBox(cx - 24, cy + 4, 16, 8, 16, new(242, 82, 72), WallCream, WallCreamShade, inked: true, castShadow: true);
                c.FillTiledPyramidRoof(cx - 24, cy - 12, 20, 10, 12, new(242, 82, 72), GoldBrass, new(242, 82, 72), WallCream, false);
                c.FillIsoBox(cx + 24, cy + 6, 16, 8, 16, new(56, 158, 232), WallCream, WallCreamShade, inked: true, castShadow: true);
                c.FillTiledPyramidRoof(cx + 24, cy - 10, 20, 10, 12, new(56, 158, 232), GoldBrass, new(56, 158, 232), WallCream, false);
                // Bianglala Ferris wheel A-frame (wheel rotates live in SimNdesoGame!)
                c.DrawLine(cx - 14, cy + 2, cx, cy - 48, GoldBrass, 4);
                c.DrawLine(cx + 14, cy + 2, cx, cy - 48, GoldBrass, 4);
                break;

            case BuildingType.OrganTunggal:
                c.FillIsoDiamond(cx, cy, 54, 27, new(156, 148, 162));
                c.FillIsoBox(cx, cy - 2, 34, 17, 12, TeakMid, TeakLight, TeakDark, inked: true, castShadow: true);
                c.FillIsoBox(cx - 24, cy - 14, 8, 4, 22, new(48, 50, 62), new(64, 68, 82), new(36, 38, 48), inked: true);
                c.FillIsoBox(cx + 24, cy - 14, 8, 4, 22, new(48, 50, 62), new(64, 68, 82), new(36, 38, 48), inked: true);
                c.FillQuad(cx - 36, cy - 40, cx, cy - 56, cx + 36, cy - 40, cx, cy - 24, new(156, 78, 226));
                break;

            case BuildingType.Dangdutan:
                c.FillIsoDiamond(cx, cy, 58, 29, new(138, 126, 148));
                c.FillIsoBox(cx, cy - 2, 40, 20, 16, new(68, 58, 88), new(88, 76, 112), new(52, 44, 68), inked: true, castShadow: true);
                c.DrawLine(cx - 34, cy - 18, cx - 34, cy - 52, new(242, 86, 162), 4);
                c.DrawLine(cx + 34, cy - 18, cx + 34, cy - 52, new(86, 236, 246), 4);
                c.FillQuad(cx - 38, cy - 52, cx, cy - 68, cx + 38, cy - 52, cx, cy - 36, new(232, 66, 142));
                c.FillCircle(cx - 12, cy - 44, 5, new(255, 228, 78));
                c.FillCircle(cx + 12, cy - 44, 5, new(86, 242, 248));
                break;

            // ==================== ZONA ABU-ABU ====================
            case BuildingType.SabungAyam:
                c.FillIsoDiamond(cx, cy, 54, 27, new(158, 128, 88));
                c.FillEllipse(cx, cy, 34, 17, BambooMid);
                c.FillEllipse(cx, cy, 26, 13, new(126, 94, 58));
                c.StrokeEllipse(cx, cy, 34, 17, IsoSpriteCanvas.InkDark);
                c.FillCircle(cx - 8, cy, 4, new(226, 62, 44));
                c.FillCircle(cx + 8, cy, 4, new(244, 224, 182));
                break;

            case BuildingType.JudiIlegal:
                c.FillIsoDiamond(cx, cy, 50, 25, new(118, 102, 92));
                c.FillIsoBox(cx, cy - 2, 30, 15, 22, new(96, 76, 74), new(82, 66, 64), new(62, 48, 48), inked: true, castShadow: true);
                c.FillTiledPyramidRoof(cx, cy - 24, 34, 17, 16, new(138, 48, 48), new(102, 34, 34), new(118, 40, 40), new(236, 68, 62));
                c.FillCircle(cx - 12, cy - 14, 5, new(252, 58, 52)); // red lantern
                break;

            case BuildingType.Lokalisasi:
                c.FillIsoDiamond(cx, cy, 54, 27, new(88, 70, 92));
                c.FillIsoBox(cx, cy - 2, 36, 18, 28, new(122, 72, 106), new(106, 60, 92), new(78, 42, 70), inked: true, castShadow: true);
                c.DrawIsoWindow(cx - 22, cy - 18, 12, 10, false, new(255, 102, 198), IsoSpriteCanvas.InkDark);
                c.DrawIsoWindow(cx + 10, cy - 18, 12, 10, true, new(255, 102, 198), IsoSpriteCanvas.InkDark);
                c.FillTiledPyramidRoof(cx, cy - 30, 40, 20, 18, new(206, 52, 124), new(156, 36, 94), new(182, 44, 110), new(255, 122, 206));
                break;

            // ==================== INFRASTRUKTUR & KERAMAT ====================
            case BuildingType.LampuJalan:
                // Elegant black iron village streetlamp with warm amber glass lantern!
                c.FillEllipse(cx + 6, cy + 2, 12, 6, IsoSpriteCanvas.GroundShadow);
                c.FillIsoBox(cx, cy, 8, 4, 6, StoneLight, StoneLight, StoneDark, inked: true);
                c.DrawLine(cx, cy - 4, cx, cy - 58, new(58, 64, 72), 4);
                c.DrawLine(cx, cy - 58, cx + 16, cy - 62, new(58, 64, 72), 3);
                c.FillCircle(cx + 17, cy - 59, 9, new(255, 232, 124, 145));
                c.FillCircle(cx + 17, cy - 59, 5, new(255, 248, 208));
                break;

            case BuildingType.PohonBeringin:
                // Iconic sprawling sacred Javanese Banyan with hanging aerial roots!
                c.DrawIllustratedTree(cx, cy + 4, 28, 30, TeakDark, new(32, 86, 42), new(56, 134, 58), new(102, 178, 72));
                // Hanging aerial roots
                c.DrawLine(cx - 18, cy - 22, cx - 20, cy + 4, TeakMid, 2);
                c.DrawLine(cx + 16, cy - 20, cx + 18, cy + 5, TeakMid, 2);
                c.DrawLine(cx - 9, cy - 20, cx - 10, cy + 6, TeakDark, 2);
                c.DrawLine(cx + 8, cy - 19, cx + 9, cy + 6, TeakDark, 2);
                break;

            case BuildingType.KuburanKeramat:
                // Atmospheric Kuburan RW 04 with mossy Javanese nisan tombstones & Kamboja blossoms!
                c.FillIsoDiamond(cx, cy, 58, 29, new(78, 118, 74));
                DrawNisan(c, cx - 20, cy - 4);
                DrawNisan(c, cx + 6, cy - 10);
                DrawNisan(c, cx + 22, cy + 6);
                DrawNisan(c, cx - 6, cy + 12);
                // Frangipani Kamboja tree dropping white-gold blossoms!
                c.DrawIllustratedTree(cx - 28, cy - 8, 16, 14, TeakDark, new(42, 92, 52), new(64, 124, 68), new(98, 158, 86), blossoms: true);
                break;
        }
    }

    private static void DrawLivestockCritter(IsoSpriteCanvas c, int x, int y, BuildingType type)
    {
        c.FillEllipse(x + 1, y + 4, 7, 3, IsoSpriteCanvas.GroundShadow);
        switch (type)
        {
            case BuildingType.Sapi:
                c.FillEllipse(x, y, 8, 5, new(246, 242, 232));
                c.FillCircle(x - 2, y - 1, 2, new(52, 42, 36));
                c.FillCircle(x + 3, y + 1, 2, new(52, 42, 36));
                c.FillCircle(x + 8, y - 3, 4, new(246, 242, 232));
                c.StrokeEllipse(x, y, 8, 5, IsoSpriteCanvas.InkSoft);
                break;
            case BuildingType.Kerbau:
                c.FillEllipse(x, y, 9, 5, new(88, 92, 102));
                c.FillCircle(x + 9, y - 3, 4, new(76, 80, 90));
                c.DrawLine(x + 7, y - 6, x + 13, y - 8, WallCream, 2); // horns
                break;
            case BuildingType.Kambing:
                c.FillEllipse(x, y, 6, 4, new(226, 210, 182));
                c.FillCircle(x + 6, y - 3, 3, new(216, 198, 170));
                break;
            case BuildingType.AyamKampung:
                c.FillCircle(x, y, 4, new(228, 126, 48));
                c.SetPixel(x + 3, y - 3, new(238, 42, 42));
                break;
            default:
                DrawDuck(c, x, y);
                break;
        }
    }

    private static void DrawNisan(IsoSpriteCanvas c, int x, int y)
    {
        c.FillEllipse(x + 4, y + 3, 9, 4, IsoSpriteCanvas.GroundShadow);
        c.FillIsoBox(x, y, 10, 5, 4, new(138, 146, 140), new(118, 126, 120), new(92, 100, 96), inked: true);
        c.FillRect(x - 4, y - 16, 8, 13, new(166, 176, 170));
        c.StrokeRect(x - 4, y - 16, 8, 13, IsoSpriteCanvas.InkSoft);
        c.FillCircle(x, y - 18, 3, new(186, 196, 190));
    }
}
