using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using SimNdeso.Core.Models;

namespace SimNdeso.Engine.Rendering;

/// <summary>
/// Pre-bakes all isometric terrain tiles, 16-state auto-tiled roads &amp; irrigation canals,
/// and all 48 Nusantara buildings into Blitz.Net Texture2D sprites once at startup.
/// Anchor for terrain tiles (64x48): diamond center is at (32, 16).
/// Anchor for building sprites (64x84): diamond base center is at (32, 64).
/// </summary>
public sealed class VillageSpriteAtlas
{
    public const int TileTexW = 64;
    public const int TileTexH = 48;
    public const int TileAnchorX = 32;
    public const int TileAnchorY = 16;

    public const int BldgTexW = 64;
    public const int BldgTexH = 84;
    public const int BldgAnchorX = 32;
    public const int BldgAnchorY = 64;

    public readonly Dictionary<TerrainType, Texture2D> Terrains = [];
    public readonly Texture2D[] DirtRoads = new Texture2D[16];
    public readonly Texture2D[] AsphaltRoads = new Texture2D[16];
    public readonly Texture2D[] IrrigationCanals = new Texture2D[16];
    public readonly Dictionary<BuildingType, Texture2D> Buildings = [];

    // Shared authentic Nusantara color palette
    private static readonly Color TeakDark = new(74, 48, 30);
    private static readonly Color TeakMid = new(118, 78, 46);
    private static readonly Color TeakLight = new(156, 108, 66);
    private static readonly Color BambooLight = new(196, 169, 112);
    private static readonly Color BambooDark = new(146, 120, 72);
    private static readonly Color WallCream = new(235, 224, 200);
    private static readonly Color WallCreamShade = new(202, 189, 164);
    private static readonly Color RoofSokaL = new(198, 92, 54);
    private static readonly Color RoofSokaR = new(154, 66, 38);
    private static readonly Color RoofSokaBack = new(176, 78, 46);
    private static readonly Color RoofRidge = new(232, 140, 88);
    private static readonly Color LeafDark = new(34, 88, 44);
    private static readonly Color LeafMid = new(54, 128, 62);
    private static readonly Color LeafHi = new(96, 168, 76);
    private static readonly Color GoldBrass = new(236, 188, 72);
    private static readonly Color WaterTop = new(54, 146, 178);
    private static readonly Color WaterDeep = new(36, 108, 142);

    public VillageSpriteAtlas()
    {
        BakeTerrains();
        BakeAutoTiles();
        BakeAllBuildings();
    }

    private void BakeTerrains()
    {
        var c = new IsoSpriteCanvas(TileTexW, TileTexH);

        void BakeSlab(TerrainType kind, Color top, Color leftSkirt, Color rightSkirt, float noise, int skirtH = 12, Color? rim = null)
        {
            c.Clear();
            // Earth skirt for crisp 3D terrace depth
            c.FillQuad(0, 16, 32, 32, 32, 32 + skirtH, 0, 16 + skirtH, leftSkirt);
            c.FillQuad(32, 32, 64, 16, 64, 16 + skirtH, 32, 32 + skirtH, rightSkirt);
            c.FillIsoDiamond(32, 16, 32, 16, top, (int)kind + 3, noise, rim);
            Terrains[kind] = c.ToTexture($"Terrain_{kind}");
        }

        BakeSlab(TerrainType.Grass, new(88, 146, 72), new(98, 76, 52), new(76, 56, 38), 0.08f, 12, new Color(76, 132, 62, 180));
        BakeSlab(TerrainType.FertileSoil, new(96, 134, 64), new(84, 64, 42), new(64, 46, 30), 0.10f, 12, new Color(82, 118, 54, 180));
        BakeSlab(TerrainType.Sand, new(202, 178, 124), new(146, 122, 82), new(118, 96, 62), 0.09f, 10);
        BakeSlab(TerrainType.Highland, new(116, 132, 86), new(102, 92, 74), new(78, 70, 56), 0.11f, 14);
        BakeSlab(TerrainType.Forest, new(62, 114, 58), new(74, 62, 42), new(56, 46, 32), 0.11f, 12);
        BakeSlab(TerrainType.VolcanoSlope, new(104, 96, 94), new(78, 70, 68), new(58, 52, 50), 0.14f, 15);

        // River water tile (recessed slightly)
        c.Clear();
        c.FillIsoDiamond(32, 18, 32, 16, WaterTop, 77, 0.08f, new Color(118, 198, 218, 150));
        // Subtle water ripples
        c.DrawLine(20, 16, 30, 16, new Color(158, 224, 238, 130));
        c.DrawLine(34, 21, 45, 21, new Color(158, 224, 238, 120));
        Terrains[TerrainType.River] = c.ToTexture("Terrain_River");
    }

    private void BakeAutoTiles()
    {
        var c = new IsoSpriteCanvas(BldgTexW, BldgTexH);
        const int cx = BldgAnchorX;
        const int cy = BldgAnchorY;

        for (int mask = 0; mask < 16; mask++)
        {
            // Dirt road
            c.Clear();
            DrawAutoPath(c, cx, cy, mask, new Color(162, 126, 84), new Color(128, 96, 62), dashedCenter: false);
            DirtRoads[mask] = c.ToTexture($"RoadDirt_{mask}");

            // Asphalt road with clean white Indonesian road dashes
            c.Clear();
            DrawAutoPath(c, cx, cy, mask, new Color(82, 88, 98), new Color(148, 152, 156), dashedCenter: true);
            AsphaltRoads[mask] = c.ToTexture($"RoadAspal_{mask}");

            // Stone irrigation canal with sparkling water
            c.Clear();
            DrawAutoPath(c, cx, cy, mask, WaterTop, new Color(146, 142, 132), dashedCenter: false, isCanal: true);
            IrrigationCanals[mask] = c.ToTexture($"Canal_{mask}");
        }
    }

    private static void DrawAutoPath(IsoSpriteCanvas c, int cx, int cy, int mask, Color surface, Color curb, bool dashedCenter, bool isCanal = false)
    {
        // Isometric direction midpoints along tile edges:
        // N=(x,y-1) -> top-right (+16,-8), E=(x+1,y) -> bottom-right (+16,+8),
        // S=(x,y+1) -> bottom-left (-16,+8), W=(x-1,y) -> top-left (-16,-8)
        int thick = isCanal ? 7 : 9;
        c.FillIsoDiamond(cx, cy, 10, 5, curb);
        c.FillIsoDiamond(cx, cy, 8, 4, surface);

        if ((mask & 1) != 0) DrawArm(cx, cy, cx + 16, cy - 8); // N
        if ((mask & 2) != 0) DrawArm(cx, cy, cx + 16, cy + 8); // E
        if ((mask & 4) != 0) DrawArm(cx, cy, cx - 16, cy + 8); // S
        if ((mask & 8) != 0) DrawArm(cx, cy, cx - 16, cy - 8); // W

        if (mask == 0)
            c.FillIsoDiamond(cx, cy, 12, 6, surface);

        void DrawArm(int x0, int y0, int x1, int y1)
        {
            c.DrawLine(x0, y0, x1, y1, curb, thick + 3);
            c.DrawLine(x0, y0, x1, y1, surface, thick);
            if (dashedCenter)
            {
                int mx = (x0 + x1) / 2;
                int my = (y0 + y1) / 2;
                c.DrawLine((x0 + mx) / 2, (y0 + my) / 2, mx, my, new Color(240, 232, 200), 1);
            }
            else if (isCanal)
            {
                c.DrawLine(x0, y0, x1, y1, new Color(138, 218, 238, 170), 2);
            }
        }
    }

    private void BakeAllBuildings()
    {
        var c = new IsoSpriteCanvas(BldgTexW, BldgTexH);
        const int cx = BldgAnchorX;
        const int cy = BldgAnchorY;

        foreach (BuildingType type in Enum.GetValues<BuildingType>())
        {
            if (type is BuildingType.None or BuildingType.JalanTanah or BuildingType.JalanAspal or BuildingType.SaluranIrigasi)
                continue;

            c.Clear();
            DrawBuildingSprite(c, cx, cy, type);
            Buildings[type] = c.ToTexture($"Bldg_{type}");
        }
    }

    private static void DrawBuildingSprite(IsoSpriteCanvas c, int cx, int cy, BuildingType type)
    {
        // Soft ground contact shadow for buildings
        if (type is not (BuildingType.Sawah or BuildingType.Jagung or BuildingType.Singkong or BuildingType.Cabai or BuildingType.Bawang or BuildingType.Tebu or BuildingType.LapanganBola or BuildingType.LapanganVoli or BuildingType.AlunAlun or BuildingType.KolamLele or BuildingType.KolamNila or BuildingType.Tambak or BuildingType.EmpangPemancingan))
        {
            c.FillIsoDiamond(cx + 2, cy + 1, 22, 11, new Color(16, 18, 14, 95));
        }

        switch (type)
        {
            // ========== PEMUKIMAN ==========
            case BuildingType.GubukBambu:
                c.FillIsoBox(cx, cy, 14, 7, 11, BambooLight, BambooLight, BambooDark);
                c.FillIsoPyramidRoof(cx, cy - 11, 17, 9, 10, new(156, 126, 72), new(122, 96, 52), new(138, 110, 62), BambooLight);
                c.FillRect(cx - 8, cy - 6, 4, 6, TeakDark); // door
                break;

            case BuildingType.RumahSederhana:
                c.FillIsoDiamond(cx, cy, 24, 12, new(124, 138, 92, 160));
                c.FillIsoBox(cx, cy, 17, 9, 13, WallCream, WallCream, WallCreamShade);
                c.FillIsoPyramidRoof(cx, cy - 13, 21, 11, 13, RoofSokaL, RoofSokaR, RoofSokaBack, RoofRidge);
                // Warm windows & door
                c.FillRect(cx - 10, cy - 6, 4, 6, TeakDark);
                c.FillRect(cx + 4, cy - 8, 5, 4, new(255, 212, 118));
                c.FillRect(cx - 14, cy - 8, 3, 4, new(255, 212, 118));
                break;

            case BuildingType.RumahPermanen:
                c.FillIsoDiamond(cx, cy, 26, 13, new(154, 152, 142, 200));
                c.FillIsoBox(cx, cy, 19, 10, 14, new(218, 228, 226), new(226, 232, 228), new(186, 198, 196));
                c.FillIsoBox(cx - 2, cy - 14, 14, 7, 11, new(228, 234, 232), new(216, 224, 222), new(176, 188, 186));
                c.FillIsoPyramidRoof(cx - 2, cy - 25, 17, 9, 11, new(62, 126, 142), new(42, 92, 108), new(52, 108, 124), new(122, 186, 202));
                // Glowing windows
                c.FillRect(cx + 5, cy - 9, 5, 5, new(255, 220, 130));
                c.FillRect(cx - 10, cy - 21, 5, 4, new(255, 220, 130));
                c.FillRect(cx + 2, cy - 21, 4, 4, new(255, 220, 130));
                break;

            case BuildingType.RumahMewah:
                c.FillIsoDiamond(cx, cy, 28, 14, new(178, 172, 158));
                c.FillIsoBox(cx, cy, 22, 11, 16, new(246, 242, 232), new(242, 238, 226), new(208, 202, 188));
                c.FillIsoBox(cx, cy - 16, 17, 9, 14, new(248, 244, 236), new(238, 234, 222), new(198, 192, 180));
                c.FillIsoPyramidRoof(cx, cy - 30, 21, 11, 13, new(54, 86, 148), new(38, 62, 116), new(46, 74, 132), GoldBrass);
                // Gold balcony trim & bright windows
                c.DrawLine(cx - 17, cy - 16, cx, cy - 7, GoldBrass, 2);
                c.DrawLine(cx, cy - 7, cx + 17, cy - 16, GoldBrass, 2);
                c.FillRect(cx - 12, cy - 10, 5, 6, new(255, 228, 142));
                c.FillRect(cx + 7, cy - 10, 5, 6, new(255, 228, 142));
                c.FillRect(cx - 7, cy - 25, 5, 5, new(255, 228, 142));
                c.FillRect(cx + 4, cy - 25, 5, 5, new(255, 228, 142));
                break;

            case BuildingType.VillaPensiunan:
                c.FillIsoDiamond(cx, cy, 28, 14, new(98, 152, 86));
                // Turquoise garden pool
                c.FillIsoDiamond(cx + 10, cy + 3, 9, 4, new(68, 198, 216));
                c.FillIsoBox(cx - 4, cy - 2, 16, 8, 14, TeakLight, WallCream, WallCreamShade);
                c.FillIsoPyramidRoof(cx - 4, cy - 16, 20, 10, 14, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                c.DrawLushTree(cx - 20, cy + 2, 7, 6, TeakDark, LeafDark, LeafMid, LeafHi);
                c.FillRect(cx - 10, cy - 10, 5, 5, new(255, 225, 140));
                break;

            // ========== USAHA ==========
            case BuildingType.WarungKopi:
                c.FillIsoDiamond(cx, cy, 24, 12, new(156, 138, 110));
                c.FillIsoBox(cx, cy - 1, 16, 8, 12, TeakMid, TeakLight, TeakDark);
                // Iconic Indonesian blue tarpaulin awning!
                c.FillQuad(cx - 19, cy - 10, cx, cy - 1, cx, cy - 7, cx - 18, cy - 15, new(44, 116, 206));
                c.FillIsoPyramidRoof(cx, cy - 13, 18, 9, 9, RoofSokaL, RoofSokaR, RoofSokaBack, RoofRidge);
                c.FillCircle(cx - 5, cy - 5, 2, new(255, 236, 140)); // warm hanging bulb
                break;

            case BuildingType.Kelontong:
                c.FillIsoBox(cx, cy, 18, 9, 15, WallCream, new(102, 166, 214), new(72, 126, 172));
                c.FillIsoPyramidRoof(cx, cy - 15, 20, 10, 10, new(184, 72, 54), new(142, 52, 38), new(162, 62, 46), WallCream);
                c.FillRect(cx - 12, cy - 8, 9, 6, new(255, 224, 136));
                c.FillRect(cx + 4, cy - 9, 7, 5, new(232, 92, 64)); // red storefront sign
                break;

            case BuildingType.Warteg:
                c.FillIsoBox(cx, cy, 18, 9, 14, WallCream, new(62, 178, 158), new(42, 138, 122));
                c.FillIsoPyramidRoof(cx, cy - 14, 20, 10, 10, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                c.FillRect(cx - 12, cy - 9, 10, 6, new(255, 232, 162)); // glowing glass food vitrine
                c.FillRect(cx + 3, cy - 10, 8, 3, new(255, 208, 64)); // WARTEG yellow sign
                break;

            case BuildingType.Bengkel:
                c.FillIsoDiamond(cx, cy, 26, 13, new(118, 120, 122));
                c.FillIsoBox(cx, cy, 19, 10, 14, new(138, 144, 152), new(156, 162, 168), new(112, 118, 126));
                // Corrugated tin roof
                c.FillQuad(cx - 21, cy - 13, cx, cy - 23, cx + 21, cy - 13, cx, cy - 3, new(132, 142, 156));
                c.FillCircle(cx + 12, cy + 4, 3, new(36, 36, 40)); // spare tires
                c.FillCircle(cx + 16, cy + 2, 3, new(36, 36, 40));
                c.FillRect(cx - 12, cy - 9, 9, 8, new(46, 52, 62)); // open garage bay
                break;

            case BuildingType.KonterHp:
                c.FillIsoBox(cx, cy, 17, 9, 15, new(62, 184, 224), new(48, 148, 196), new(34, 112, 156));
                // Mini signal tower on roof!
                c.DrawLine(cx, cy - 15, cx, cy - 36, new(210, 220, 230), 2);
                c.DrawLine(cx - 5, cy - 30, cx + 5, cy - 30, new(210, 220, 230));
                c.FillCircle(cx, cy - 37, 2, new(88, 246, 220)); // WiFi beacon
                c.FillRect(cx - 11, cy - 11, 8, 4, new(255, 236, 92)); // glowing neon sign
                break;

            case BuildingType.TokoBangunan:
                c.FillIsoDiamond(cx, cy, 27, 13, new(156, 142, 122));
                c.FillIsoBox(cx - 4, cy - 2, 16, 8, 15, new(196, 122, 74), new(184, 108, 62), new(146, 82, 46));
                // Sand & brick piles outside
                c.FillTriangle(cx + 6, cy + 7, cx + 16, cy + 7, cx + 11, cy - 1, new(188, 162, 116));
                c.FillRect(cx - 18, cy + 1, 7, 5, new(186, 76, 52));
                break;

            case BuildingType.BaksoMieAyam:
                c.FillIsoDiamond(cx, cy, 24, 12, new(162, 146, 122));
                c.FillIsoBox(cx + 3, cy - 2, 14, 7, 12, WallCream, new(224, 96, 74), new(184, 68, 52));
                c.FillIsoPyramidRoof(cx + 3, cy - 14, 17, 9, 9, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                // Iconic blue-and-wood Gerobak Bakso cart out front!
                c.FillIsoBox(cx - 12, cy + 3, 6, 3, 7, new(72, 152, 212), TeakLight, TeakMid);
                c.FillRect(cx - 14, cy - 3, 4, 3, new(255, 232, 160));
                break;

            // ========== PERTANIAN ==========
            case BuildingType.Sawah:
                c.FillIsoDiamond(cx, cy, 30, 15, new(84, 136, 62));
                // Terraced reflective water strips & lush green paddy stalks
                c.FillIsoDiamond(cx, cy, 26, 13, new(78, 156, 124));
                for (int r = -10; r <= 10; r += 4)
                    c.DrawLine(cx - 18 + Math.Abs(r), cy + r, cx + 18 - Math.Abs(r), cy + r, new(126, 198, 72), 2);
                // Tiny wooden scarecrow (orang-orangan sawah)
                c.DrawLine(cx + 8, cy - 10, cx + 8, cy, TeakDark, 1);
                c.DrawLine(cx + 4, cy - 7, cx + 12, cy - 7, TeakDark, 1);
                c.FillCircle(cx + 8, cy - 11, 2, BambooLight);
                break;

            case BuildingType.Jagung:
                c.FillIsoDiamond(cx, cy, 29, 14, new(118, 92, 54));
                for (int i = -14; i <= 14; i += 6)
                {
                    c.DrawLine(cx + i, cy + 4 - Math.Abs(i) / 3, cx + i, cy - 7 - Math.Abs(i) / 4, LeafMid, 2);
                    c.SetPixel(cx + i, cy - 6 - Math.Abs(i) / 4, GoldBrass);
                }
                break;

            case BuildingType.Singkong:
                c.FillIsoDiamond(cx, cy, 29, 14, new(112, 86, 56));
                for (int i = -15; i <= 15; i += 7)
                    c.FillCircle(cx + i, cy - 1 + (i % 2) * 3, 4, LeafMid);
                break;

            case BuildingType.Cabai:
                c.FillIsoDiamond(cx, cy, 29, 14, new(106, 82, 54));
                for (int i = -14; i <= 14; i += 6)
                {
                    c.FillCircle(cx + i, cy + (i % 3), 3, LeafDark);
                    c.SetPixel(cx + i, cy - 1 + (i % 3), new(238, 52, 42));
                    c.SetPixel(cx + i + 1, cy + (i % 3), new(238, 52, 42));
                }
                break;

            case BuildingType.Bawang:
                c.FillIsoDiamond(cx, cy, 29, 14, new(114, 88, 62));
                for (int i = -14; i <= 14; i += 5)
                {
                    c.DrawLine(cx + i, cy + 2, cx + i, cy - 4, new(102, 178, 86), 1);
                    c.FillCircle(cx + i, cy + 2, 2, new(184, 78, 128));
                }
                break;

            case BuildingType.Tebu:
                c.FillIsoDiamond(cx, cy, 29, 14, new(102, 92, 56));
                for (int i = -16; i <= 16; i += 5)
                {
                    c.DrawLine(cx + i, cy + 3, cx + i - 1, cy - 13, new(134, 188, 86), 2);
                    c.DrawLine(cx + i - 1, cy - 13, cx + i + 2, cy - 16, LeafHi, 1);
                }
                break;

            // ========== PETERNAKAN ==========
            case BuildingType.Sapi:
            case BuildingType.Kambing:
            case BuildingType.Kerbau:
            case BuildingType.AyamKampung:
            case BuildingType.Bebek:
                c.FillIsoDiamond(cx, cy, 28, 14, new(126, 148, 72));
                // Wooden corral fence
                c.DrawLine(cx - 24, cy, cx, cy + 12, TeakMid, 2);
                c.DrawLine(cx, cy + 12, cx + 24, cy, TeakDark, 2);
                // Little feed shed at back
                c.FillIsoBox(cx - 6, cy - 6, 9, 5, 9, TeakMid, TeakLight, TeakDark);
                c.FillIsoPyramidRoof(cx - 6, cy - 15, 11, 6, 6, BambooLight, BambooDark, BambooLight, WallCream);
                // Distinct animal silhouettes
                Color critter = type switch
                {
                    BuildingType.Sapi => new(242, 236, 224),
                    BuildingType.Kambing => new(216, 198, 168),
                    BuildingType.Kerbau => new(82, 84, 92),
                    BuildingType.AyamKampung => new(224, 126, 48),
                    _ => new(196, 212, 186)
                };
                int cr = type is BuildingType.AyamKampung or BuildingType.Bebek ? 2 : 4;
                c.FillEllipse(cx + 8, cy + 1, cr + 1, cr, critter);
                c.FillEllipse(cx - 2, cy + 5, cr + 1, cr, critter);
                if (type == BuildingType.Sapi)
                {
                    c.SetPixel(cx + 8, cy + 1, new(54, 42, 34));
                    c.SetPixel(cx - 1, cy + 5, new(54, 42, 34));
                }
                break;

            // ========== PERIKANAN ==========
            case BuildingType.EmpangPemancingan:
            case BuildingType.KolamLele:
            case BuildingType.KolamNila:
            case BuildingType.Tambak:
                Color bank = type == BuildingType.Tambak ? new(156, 142, 108) : new(118, 134, 88);
                Color water = type == BuildingType.KolamLele ? new(48, 122, 116) : new(46, 162, 194);
                c.FillIsoDiamond(cx, cy, 30, 15, bank);
                c.FillIsoDiamond(cx, cy, 24, 12, water, 11, 0.06f);
                c.DrawLine(cx - 10, cy - 1, cx + 6, cy - 1, new(166, 234, 248, 145));
                if (type == BuildingType.EmpangPemancingan)
                {
                    // Charming bamboo saung hut over pond
                    c.FillIsoBox(cx - 8, cy - 5, 8, 4, 8, BambooLight, BambooLight, BambooDark);
                    c.FillIsoPyramidRoof(cx - 8, cy - 13, 10, 5, 7, RoofSokaL, RoofSokaR, RoofSokaBack, BambooLight);
                }
                break;

            // ========== SOSIAL & PEMERINTAHAN ==========
            case BuildingType.KantorKepalaDesa:
                // Grand Javanese Joglo Pendopo!
                c.FillIsoDiamond(cx, cy, 30, 15, new(176, 162, 138));
                c.FillIsoBox(cx, cy, 24, 12, 5, new(196, 184, 162), new(166, 154, 134), new(136, 124, 106));
                // Open Pendopo pillars + warm glowing interior
                c.FillIsoBox(cx, cy - 5, 20, 10, 11, TeakDark, new(232, 184, 96, 210), new(192, 142, 68, 210));
                c.FillRect(cx - 18, cy - 16, 3, 11, TeakDark);
                c.FillRect(cx + 15, cy - 16, 3, 11, TeakDark);
                c.FillRect(cx - 1, cy - 11, 3, 11, TeakDark);
                // Iconic two-tiered Joglo roof!
                c.FillIsoPyramidRoof(cx, cy - 16, 26, 13, 10, RoofSokaL, RoofSokaR, RoofSokaBack, RoofRidge);
                c.FillIsoPyramidRoof(cx, cy - 24, 14, 7, 16, RoofSokaL, RoofSokaR, RoofSokaBack, GoldBrass);
                // Flagpole (flag animated live in renderer!)
                c.DrawLine(cx + 22, cy + 4, cx + 22, cy - 30, new(224, 224, 224), 2);
                break;

            case BuildingType.PosKamling:
                c.FillIsoDiamond(cx, cy, 22, 11, new(142, 132, 108));
                // Raised bamboo guard platform & posts
                c.FillIsoBox(cx, cy, 13, 7, 5, BambooLight, BambooMid(), BambooDark);
                c.FillRect(cx - 11, cy - 16, 2, 11, BambooDark);
                c.FillRect(cx + 9, cy - 16, 2, 11, BambooDark);
                c.FillRect(cx - 1, cy - 10, 2, 10, BambooDark);
                // Hanging wooden Kentongan!
                c.FillRect(cx - 5, cy - 14, 3, 6, TeakMid);
                // Warm lantern glow
                c.FillCircle(cx + 2, cy - 13, 3, new(255, 216, 98));
                c.FillIsoPyramidRoof(cx, cy - 16, 16, 8, 9, RoofSokaL, RoofSokaR, RoofSokaBack, BambooLight);
                break;

            case BuildingType.BalaiWarga:
                c.FillIsoDiamond(cx, cy, 28, 14, new(168, 158, 140));
                c.FillIsoBox(cx, cy, 22, 11, 13, WallCream, WallCream, WallCreamShade);
                c.FillIsoPyramidRoof(cx, cy - 13, 25, 13, 13, new(176, 98, 52), new(142, 74, 38), new(160, 86, 44), GoldBrass);
                c.FillRect(cx - 14, cy - 8, 7, 5, new(255, 220, 128));
                c.FillRect(cx + 7, cy - 8, 7, 5, new(255, 220, 128));
                break;

            case BuildingType.LapanganBola:
                c.FillIsoDiamond(cx, cy, 31, 15, new(66, 162, 76));
                // White pitch boundary & center circle
                c.DrawLine(cx - 25, cy, cx, cy - 12, WallCream);
                c.DrawLine(cx, cy - 12, cx + 25, cy, WallCream);
                c.DrawLine(cx + 25, cy, cx, cy + 12, WallCream);
                c.DrawLine(cx, cy + 12, cx - 25, cy, WallCream);
                c.DrawLine(cx - 12, cy + 6, cx + 12, cy - 6, WallCream);
                c.FillCircle(cx, cy, 3, WallCream);
                break;

            case BuildingType.LapanganVoli:
                c.FillIsoDiamond(cx, cy, 28, 14, new(196, 142, 82));
                c.FillIsoDiamond(cx, cy, 22, 11, new(218, 162, 92));
                // Net across center
                c.DrawLine(cx - 10, cy + 4, cx + 10, cy - 6, WallCream, 2);
                c.DrawLine(cx - 10, cy + 4, cx - 10, cy - 3, TeakDark, 1);
                c.DrawLine(cx + 10, cy - 6, cx + 10, cy - 13, TeakDark, 1);
                break;

            case BuildingType.AlunAlun:
                c.FillIsoDiamond(cx, cy, 31, 15, new(184, 174, 154));
                c.FillIsoDiamond(cx, cy, 22, 11, new(84, 152, 78));
                // Twin banyans & brass monument obelisk
                c.DrawLushTree(cx - 14, cy + 1, 7, 6, TeakDark, LeafDark, LeafMid, LeafHi);
                c.DrawLushTree(cx + 14, cy + 1, 7, 6, TeakDark, LeafDark, LeafMid, LeafHi);
                c.FillIsoBox(cx, cy, 5, 3, 18, GoldBrass, WallCream, WallCreamShade);
                c.FillCircle(cx, cy - 20, 3, GoldBrass);
                break;

            // ========== PENDIDIKAN & AGAMA ==========
            case BuildingType.Sekolah:
                c.FillIsoDiamond(cx, cy, 29, 14, new(182, 176, 162));
                c.FillIsoBox(cx, cy, 22, 11, 14, WallCream, new(244, 232, 206), new(212, 198, 172));
                c.FillIsoPyramidRoof(cx, cy - 14, 24, 12, 11, new(206, 68, 52), new(166, 48, 38), new(186, 58, 44), WallCream);
                c.FillRect(cx - 14, cy - 9, 5, 5, new(142, 206, 238));
                c.FillRect(cx - 6, cy - 6, 5, 5, new(142, 206, 238));
                c.FillRect(cx + 6, cy - 9, 5, 5, new(142, 206, 238));
                c.DrawLine(cx + 22, cy + 4, cx + 22, cy - 24, WallCream, 1);
                break;

            case BuildingType.Pesantren:
                c.FillIsoDiamond(cx, cy, 29, 14, new(172, 184, 164));
                c.FillIsoBox(cx - 3, cy, 20, 10, 15, WallCream, new(226, 240, 226), new(186, 208, 192));
                c.FillIsoPyramidRoof(cx - 3, cy - 15, 22, 11, 10, new(42, 146, 86), new(28, 112, 66), new(36, 130, 76), GoldBrass);
                c.DrawMosqueDome(cx - 3, cy - 26, 7, 6, new(28, 122, 72), new(48, 168, 98), new(96, 212, 136), GoldBrass);
                break;

            case BuildingType.Musholla:
                c.FillIsoDiamond(cx, cy, 24, 12, new(168, 174, 156));
                c.FillIsoBox(cx, cy, 15, 8, 13, WallCream, new(234, 242, 232), new(196, 210, 196));
                // Tiered Javanese Tajug roof
                c.FillIsoPyramidRoof(cx, cy - 13, 18, 9, 9, new(48, 148, 92), new(34, 114, 70), new(42, 132, 82), GoldBrass);
                c.FillIsoPyramidRoof(cx, cy - 21, 10, 5, 9, new(48, 148, 92), new(34, 114, 70), new(42, 132, 82), GoldBrass);
                c.FillCircle(cx, cy - 31, 2, GoldBrass);
                break;

            case BuildingType.Masjid:
                c.FillIsoDiamond(cx, cy, 30, 15, new(204, 206, 198));
                c.FillIsoBox(cx - 2, cy, 21, 11, 17, WallCream, new(244, 248, 242), new(204, 214, 204));
                // Grand emerald dome
                c.DrawMosqueDome(cx - 2, cy - 22, 13, 11, new(24, 128, 76), new(44, 178, 106), new(102, 224, 148), GoldBrass);
                // Minaret tower on right!
                c.FillIsoBox(cx + 18, cy - 2, 5, 3, 30, WallCream, new(238, 244, 238), new(192, 202, 194));
                c.DrawMosqueDome(cx + 18, cy - 34, 5, 4, new(24, 128, 76), new(44, 178, 106), new(102, 224, 148), GoldBrass);
                // Arched warm doorway
                c.FillRect(cx - 12, cy - 9, 6, 8, new(255, 224, 132));
                c.FillRect(cx + 2, cy - 9, 6, 8, new(255, 224, 132));
                break;

            case BuildingType.Tpq:
                c.FillIsoBox(cx, cy, 16, 8, 12, WallCream, new(224, 242, 220), new(184, 208, 182));
                c.FillIsoPyramidRoof(cx, cy - 12, 19, 10, 10, new(56, 166, 104), new(38, 128, 78), new(48, 146, 92), GoldBrass);
                c.FillRect(cx - 8, cy - 7, 5, 5, new(255, 228, 140));
                break;

            // ========== HIBURAN ==========
            case BuildingType.PasarMalam:
                c.FillIsoDiamond(cx, cy, 30, 15, new(134, 122, 112));
                // Colorful carnival stalls (Ferris wheel Bianglala animated live in SimNdesoGame!)
                c.FillIsoBox(cx - 12, cy + 2, 8, 4, 8, new(236, 76, 68), new(244, 226, 188), new(206, 186, 148));
                c.FillIsoPyramidRoof(cx - 12, cy - 6, 10, 5, 6, new(236, 76, 68), new(246, 196, 62), new(236, 76, 68), WallCream);
                c.FillIsoBox(cx + 12, cy + 3, 8, 4, 8, new(56, 152, 226), new(244, 226, 188), new(206, 186, 148));
                c.FillIsoPyramidRoof(cx + 12, cy - 5, 10, 5, 6, new(56, 152, 226), new(246, 196, 62), new(56, 152, 226), WallCream);
                // Ferris wheel A-frame base
                c.DrawLine(cx - 6, cy, cx, cy - 24, GoldBrass, 2);
                c.DrawLine(cx + 6, cy, cx, cy - 24, GoldBrass, 2);
                break;

            case BuildingType.OrganTunggal:
                c.FillIsoDiamond(cx, cy, 26, 13, new(132, 126, 136));
                c.FillIsoBox(cx, cy, 18, 9, 6, TeakMid, TeakLight, TeakDark);
                // Stage canopy & speaker stacks
                c.FillIsoBox(cx - 12, cy - 6, 4, 2, 12, new(44, 46, 56), new(58, 60, 72), new(34, 36, 44));
                c.FillIsoBox(cx + 12, cy - 6, 4, 2, 12, new(44, 46, 56), new(58, 60, 72), new(34, 36, 44));
                c.FillQuad(cx - 18, cy - 20, cx, cy - 28, cx + 18, cy - 20, cx, cy - 12, new(146, 72, 218));
                break;

            case BuildingType.Dangdutan:
                c.FillIsoDiamond(cx, cy, 29, 14, new(118, 106, 124));
                c.FillIsoBox(cx, cy, 21, 11, 8, new(62, 54, 78), new(82, 70, 102), new(46, 40, 62));
                // Neon pink/gold stage truss
                c.DrawLine(cx - 17, cy - 8, cx - 17, cy - 26, new(238, 84, 156), 2);
                c.DrawLine(cx + 17, cy - 8, cx + 17, cy - 26, new(84, 232, 238), 2);
                c.FillQuad(cx - 19, cy - 26, cx, cy - 34, cx + 19, cy - 26, cx, cy - 18, new(226, 62, 136));
                c.FillCircle(cx - 6, cy - 22, 3, new(255, 224, 72));
                c.FillCircle(cx + 6, cy - 22, 3, new(84, 238, 246));
                break;

            // ========== ZONA ABU-ABU ==========
            case BuildingType.SabungAyam:
                c.FillIsoDiamond(cx, cy, 26, 13, new(138, 108, 76));
                c.FillEllipse(cx, cy, 16, 8, new(176, 132, 82));
                c.FillEllipse(cx, cy, 12, 6, new(118, 86, 54));
                c.FillCircle(cx - 4, cy, 2, new(224, 62, 44));
                c.FillCircle(cx + 4, cy, 2, new(238, 214, 166));
                break;

            case BuildingType.JudiIlegal:
                c.FillIsoBox(cx, cy, 16, 8, 12, new(86, 68, 66), new(74, 58, 56), new(54, 42, 42));
                c.FillIsoPyramidRoof(cx, cy - 12, 18, 9, 8, new(126, 44, 44), new(92, 30, 30), new(108, 36, 36), new(226, 62, 56));
                c.FillCircle(cx - 6, cy - 6, 3, new(246, 54, 48)); // ominous red lantern
                break;

            case BuildingType.Lokalisasi:
                c.FillIsoDiamond(cx, cy, 26, 13, new(72, 58, 76));
                c.FillIsoBox(cx, cy, 18, 9, 15, new(112, 64, 96), new(98, 54, 84), new(72, 38, 64));
                c.FillIsoPyramidRoof(cx, cy - 15, 20, 10, 9, new(196, 48, 118), new(146, 32, 88), new(172, 40, 104), new(255, 112, 198));
                c.FillRect(cx - 11, cy - 10, 6, 5, new(255, 96, 196));
                c.FillRect(cx + 5, cy - 10, 6, 5, new(255, 96, 196));
                break;

            // ========== INFRASTRUKTUR & KERAMAT ==========
            case BuildingType.LampuJalan:
                c.FillIsoBox(cx, cy, 4, 2, 3, new(116, 122, 128), new(96, 102, 108), new(76, 82, 88));
                c.DrawLine(cx, cy - 2, cx, cy - 30, new(82, 88, 96), 2);
                c.DrawLine(cx, cy - 30, cx + 8, cy - 32, new(82, 88, 96), 2);
                c.FillCircle(cx + 9, cy - 31, 4, new(255, 232, 124, 155));
                c.FillCircle(cx + 9, cy - 31, 2, new(255, 248, 204));
                break;

            case BuildingType.PohonBeringin:
                // Iconic sprawling sacred Javanese Banyan tree with hanging aerial roots!
                c.DrawLushTree(cx, cy + 2, 14, 15, TeakDark, new(24, 72, 38), new(42, 108, 54), new(76, 148, 68));
                c.DrawLine(cx - 10, cy - 12, cx - 11, cy + 1, TeakMid);
                c.DrawLine(cx + 9, cy - 11, cx + 10, cy + 2, TeakMid);
                c.DrawLine(cx - 5, cy - 10, cx - 6, cy + 3, TeakDark);
                break;

            case BuildingType.KuburanKeramat:
                // Iconic atmospheric Kuburan RW 04!
                c.FillIsoDiamond(cx, cy, 29, 14, new(62, 88, 66));
                // Mossy stone tombstones (nisan)
                DrawNisan(c, cx - 10, cy - 2);
                DrawNisan(c, cx + 3, cy - 5);
                DrawNisan(c, cx + 11, cy + 3);
                DrawNisan(c, cx - 4, cy + 5);
                // Frangipani (Kamboja) blossom accents
                c.FillCircle(cx - 15, cy - 8, 5, new(44, 92, 54));
                c.SetPixel(cx - 16, cy - 9, new(255, 250, 224));
                c.SetPixel(cx - 13, cy - 7, new(255, 250, 224));
                c.SetPixel(cx + 6, cy + 6, new(255, 250, 224));
                break;
        }
    }

    private static Color BambooMid() => new(172, 144, 90);

    private static void DrawNisan(IsoSpriteCanvas c, int x, int y)
    {
        c.FillIsoBox(x, y, 5, 2, 2, new(118, 126, 120), new(98, 106, 100), new(78, 86, 82), outline: false);
        c.FillRect(x - 2, y - 9, 4, 7, new(156, 166, 160));
        c.FillRect(x - 1, y - 11, 2, 2, new(178, 188, 182));
    }
}
