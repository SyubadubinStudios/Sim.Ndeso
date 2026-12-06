using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using SimNdeso.Core.Models;

namespace SimNdeso.Engine.Rendering;

public enum VillageVehicleKind : byte
{
    Angkot,
    MotorOjek,
    PikapSayur,
    Becak
}

/// <summary>
/// Pre-baked illustrated character, Nusantara ghost, Indonesian village vehicle,
/// and UFO/cow sprites with crisp hand-inked contours and multi-frame motion.
/// </summary>
public sealed class EntitySpriteAtlas
{
    public const int CharW = 46;
    public const int CharH = 64;
    public const int CharAnchorX = 23;
    public const int CharAnchorY = 60;

    public const int GhostW = 62;
    public const int GhostH = 80;
    public const int GhostAnchorX = 31;
    public const int GhostAnchorY = 74;

    public const int VehW = 80;
    public const int VehH = 62;
    public const int VehAnchorX = 40;
    public const int VehAnchorY = 49;

    public const int AnimFrameCount = 4;
    private static readonly string[] DirSuffixes = ["SE", "SW", "NW", "NE"];

    /// <summary>10 professions x [4 isometric dirs (SE/SW/NW/NE), 4 walk keyframes].</summary>
    public readonly Dictionary<Profession, Texture2D[,]> VillagerAnims = [];
    /// <summary>6 folklore ghosts x [2 horizontal sides (0=Right, 1=Left), 4 keyframes].</summary>
    public readonly Dictionary<MysticalCreatureType, Texture2D[,]> GhostAnims = [];
    /// <summary>4 village vehicles x [4 isometric dirs (SE/SW/NW/NE)].</summary>
    public readonly Dictionary<VillageVehicleKind, Texture2D[]> VehicleDirs = [];

    // Legacy quick-access aliases kept for any external callers/tests
    public readonly Dictionary<Profession, Texture2D[]> Villagers = [];
    public readonly Dictionary<MysticalCreatureType, Texture2D[]> Ghosts = [];
    public readonly Dictionary<VillageVehicleKind, Texture2D[]> Vehicles = [];
    public Texture2D UfoSaucer = null!;
    public Texture2D CowSprite = null!;

    public Texture2D GetVillagerFrame(Profession prof, byte isoDir, int frame) =>
        VillagerAnims[prof][isoDir & 3, frame & 3];

    public Texture2D GetGhostFrame(MysticalCreatureType kind, byte isoDir, int frame) =>
        GhostAnims[kind][IsoDirectionMath.IsFacingLeft(isoDir) ? 1 : 0, frame & 3];

    public Texture2D GetVehicleDir(VillageVehicleKind kind, byte isoDir) =>
        VehicleDirs[kind][isoDir & 3];

    private static readonly Color Skin = new(218, 166, 122);
    private static readonly Color SkinShade = new(184, 134, 94);
    private static readonly Color HairDark = new(34, 26, 24);
    private static readonly Color Ink = IsoSpriteCanvas.InkDark;
    private static readonly Color Shadow = IsoSpriteCanvas.GroundShadow;
    private static readonly Color Gold = new(244, 200, 78);

    public EntitySpriteAtlas()
    {
        BakeVillagers();
        BakeGhosts();
        BakeVehicles();
        BakeUfoAndCow();
    }

    private void BakeVillagers()
    {
        var c = new IsoSpriteCanvas(CharW, CharH);
        const int cx = CharAnchorX, by = CharAnchorY;

        foreach (Profession prof in Enum.GetValues<Profession>())
        {
            var anim = new Texture2D[4, AnimFrameCount];
            bool allLoaded = true;
            for (int d = 0; d < 4 && allLoaded; d++)
            {
                for (int f = 0; f < AnimFrameCount; f++)
                {
                    if (RodinSpriteLoader.TryLoad($"char_{prof}_{DirSuffixes[d]}_{f}") is { } frameTex)
                        anim[d, f] = frameTex;
                    else
                    {
                        allLoaded = false;
                        break;
                    }
                }
            }

            if (allLoaded)
            {
                VillagerAnims[prof] = anim;
                Villagers[prof] = [anim[IsoDirectionMath.SE, 0], anim[IsoDirectionMath.SW, 0]];
                continue;
            }

            // Procedural fallback (guaranteed non-null 4x4 grid)
            var fallbackFrames = new Texture2D[AnimFrameCount];
            int[] steps = [-2, 0, 2, 0];
            for (int f = 0; f < AnimFrameCount; f++)
            {
                c.Clear();
                DrawVillager(c, cx, by, prof, steps[f]);
                fallbackFrames[f] = c.ToTexture($"Char_{prof}_{f}");
            }
            for (int f = 0; f < AnimFrameCount; f++)
            {
                var flipped = RodinSpriteLoader.FlipHorizontal(fallbackFrames[f]);
                anim[IsoDirectionMath.SE, f] = fallbackFrames[f];
                anim[IsoDirectionMath.NE, f] = fallbackFrames[f];
                anim[IsoDirectionMath.SW, f] = flipped;
                anim[IsoDirectionMath.NW, f] = flipped;
            }
            VillagerAnims[prof] = anim;
            Villagers[prof] = [fallbackFrames[0], anim[IsoDirectionMath.SW, 0]];
        }
    }

    private static void DrawVillager(IsoSpriteCanvas c, int cx, int by, Profession prof, int legStep)
    {
        (Color shirt, Color pants, Color accent) = prof switch
        {
            Profession.Petani => (new Color(86, 152, 68), new Color(74, 58, 44), new Color(218, 186, 114)),
            Profession.Kyai => (new Color(248, 250, 244), new Color(52, 132, 82), new Color(52, 156, 92)),
            Profession.Hansip => (new Color(52, 136, 72), new Color(42, 92, 54), new Color(236, 194, 72)),
            Profession.Guru => (new Color(204, 174, 118), new Color(126, 98, 64), new Color(68, 92, 128)),
            Profession.Pedagang => (new Color(232, 122, 54), new Color(58, 72, 96), new Color(248, 212, 92)),
            Profession.Nelayan => (new Color(58, 148, 206), new Color(46, 62, 84), new Color(232, 82, 62)),
            Profession.TukangBangunan => (new Color(212, 138, 62), new Color(68, 78, 94), new Color(248, 206, 48)),
            Profession.Preman => (new Color(66, 56, 64), new Color(44, 42, 50), new Color(216, 48, 48)),
            Profession.Dukun => (new Color(54, 42, 76), new Color(42, 34, 56), new Color(168, 112, 246)),
            _ => (new Color(164, 108, 44), new Color(44, 38, 36), Gold)
        };

        // Ground shadow
        c.FillEllipse(cx, by, 7, 3, Shadow);

        // Animated legs + sandals
        c.FillRect(cx - 4, by - 9 + Math.Max(0, legStep / 2), 3, 9, pants);
        c.FillRect(cx + 1, by - 9 + Math.Max(0, -legStep / 2), 3, 9, IsoSpriteCanvas.Shade(pants, 0.85f));
        c.StrokeRect(cx - 4, by - 9, 3, 9, Ink);
        c.StrokeRect(cx + 1, by - 9, 3, 9, Ink);

        // Torso with directional shading & crisp ink border
        c.FillRect(cx - 6, by - 22, 12, 14, shirt);
        c.FillRect(cx + 1, by - 22, 5, 14, IsoSpriteCanvas.Shade(shirt, 0.84f));
        if (prof == Profession.PerangkatDesa)
        {
            // Batik gold dots motif!
            c.SetPixel(cx - 3, by - 19, Gold); c.SetPixel(cx + 2, by - 16, Gold); c.SetPixel(cx - 2, by - 13, Gold);
        }
        else if (prof == Profession.Kyai)
        {
            // Green woven scarf (Sorban)
            c.FillRect(cx - 5, by - 22, 3, 12, accent);
            c.FillRect(cx + 2, by - 22, 3, 12, accent);
        }
        c.StrokeRect(cx - 6, by - 22, 12, 14, Ink);

        // Swinging arms
        c.FillRect(cx - 8, by - 20 + legStep / 2, 3, 9, Skin);
        c.FillRect(cx + 5, by - 20 - legStep / 2, 3, 9, SkinShade);

        // Head with crisp ink rim & expressive eyes
        c.FillCircle(cx, by - 28, 6, Ink);
        c.FillCircle(cx, by - 28, 5, Skin);
        c.FillCircle(cx + 2, by - 28, 3, SkinShade);
        c.SetPixel(cx - 2, by - 28, HairDark);
        c.SetPixel(cx + 1, by - 28, HairDark);

        // Signature Indonesian headgear & props!
        switch (prof)
        {
            case Profession.Petani:
                // Iconic woven conical Caping hat!
                c.FillTriangle(cx - 11, by - 31, cx + 11, by - 31, cx, by - 40, accent);
                c.DrawLine(cx - 11, by - 31, cx, by - 40, Ink);
                c.DrawLine(cx + 11, by - 31, cx, by - 40, Ink);
                c.DrawLine(cx - 11, by - 31, cx + 11, by - 31, Ink);
                break;

            case Profession.Kyai:
                c.FillRect(cx - 5, by - 36, 10, 5, new(252, 252, 248));
                c.StrokeRect(cx - 5, by - 36, 10, 5, Ink);
                break;

            case Profession.PerangkatDesa:
                // Black velvet Peci cap!
                c.FillRect(cx - 5, by - 36, 10, 5, new(30, 28, 32));
                c.StrokeRect(cx - 5, by - 36, 10, 5, Ink);
                break;

            case Profession.Hansip:
                // Green Hansip cap + wooden Kentongan carried in hand!
                c.FillRect(cx - 6, by - 35, 12, 4, new(42, 108, 56));
                c.FillRect(cx - 2, by - 33, 9, 2, new(30, 82, 42));
                c.FillRect(cx + 6, by - 21, 4, 11, new(166, 122, 68));
                c.StrokeRect(cx + 6, by - 21, 4, 11, Ink);
                break;

            case Profession.TukangBangunan:
                c.FillEllipse(cx, by - 33, 6, 4, accent);
                c.StrokeEllipse(cx, by - 33, 6, 4, Ink);
                break;

            case Profession.Preman:
                c.FillRect(cx - 5, by - 33, 10, 3, accent);
                break;

            case Profession.Dukun:
                // Javanese Blangkon headdress + mystical glow!
                c.FillEllipse(cx, by - 33, 6, 4, new(118, 82, 48));
                c.FillCircle(cx + 7, by - 20, 3, new(168, 112, 246, 175));
                break;

            default:
                c.FillEllipse(cx, by - 33, 5, 3, HairDark);
                break;
        }
    }

    private void BakeGhosts()
    {
        var c = new IsoSpriteCanvas(GhostW, GhostH);
        const int cx = GhostAnchorX, by = GhostAnchorY;

        foreach (MysticalCreatureType kind in Enum.GetValues<MysticalCreatureType>())
        {
            var anim = new Texture2D[2, AnimFrameCount];
            bool allLoaded = true;
            for (int f = 0; f < AnimFrameCount; f++)
            {
                var right = RodinSpriteLoader.TryLoad($"ghost_{kind}_R_{f}");
                var left = RodinSpriteLoader.TryLoad($"ghost_{kind}_L_{f}");
                if (right is not null && left is not null)
                {
                    anim[0, f] = right;
                    anim[1, f] = left;
                }
                else
                {
                    allLoaded = false;
                    break;
                }
            }

            if (allLoaded)
            {
                GhostAnims[kind] = anim;
                Ghosts[kind] = [anim[0, 0], anim[1, 0]];
                continue;
            }

            for (int f = 0; f < AnimFrameCount; f++)
            {
                c.Clear();
                DrawGhost(c, cx, by, kind, f & 1);
                var tex = c.ToTexture($"Ghost_{kind}_{f}");
                anim[0, f] = tex;
                anim[1, f] = RodinSpriteLoader.FlipHorizontal(tex);
            }
            GhostAnims[kind] = anim;
            Ghosts[kind] = [anim[0, 0], anim[1, 0]];
        }
    }

    private static void DrawGhost(IsoSpriteCanvas c, int cx, int by, MysticalCreatureType kind, int frame)
    {
        switch (kind)
        {
            case MysticalCreatureType.Pocong:
                // Iconic Nusantara Pocong with pleated white kain kafan, top-knot & glowing turquoise aura!
                int hop = frame == 0 ? 0 : 5;
                c.FillEllipse(cx, by, 10, 4, new(24, 62, 54, 110));
                c.FillCircle(cx, by - 24 - hop, 17, new(86, 242, 202, 58));
                // Tied white shroud silhouette
                c.FillEllipse(cx, by - 20 - hop, 9, 17, Ink);
                c.FillEllipse(cx, by - 20 - hop, 8, 16, new(240, 248, 246));
                c.FillEllipse(cx + 3, by - 20 - hop, 4, 14, new(204, 224, 222));
                // Waist & ankle cloth ties
                c.DrawLine(cx - 7, by - 14 - hop, cx + 7, by - 14 - hop, new(142, 172, 168), 2);
                c.DrawLine(cx - 6, by - 6 - hop, cx + 6, by - 6 - hop, new(142, 172, 168), 2);
                // Signature tied top-knot!
                c.FillTriangle(cx - 7, by - 37 - hop, cx + 7, by - 37 - hop, cx, by - 50 - hop, new(246, 252, 250));
                c.DrawLine(cx - 4, by - 38 - hop, cx + 4, by - 38 - hop, new(126, 164, 158), 2);
                // Cheeky spooky dark face + glowing cyan eyes!
                c.FillCircle(cx, by - 29 - hop, 5, new(30, 36, 42));
                c.FillCircle(cx - 2, by - 30 - hop, 1, new(102, 255, 224));
                c.FillCircle(cx + 2, by - 30 - hop, 1, new(102, 255, 224));
                break;

            case MysticalCreatureType.Kuntilanak:
                int sway = frame == 0 ? -2 : 2;
                c.FillCircle(cx, by - 26, 18, new(126, 255, 204, 54));
                // Flowing tattered translucent white gown
                c.FillTriangle(cx, by - 44, cx - 12 + sway, by - 6, cx + 12 + sway, by - 6, new(232, 248, 242, 225));
                c.FillTriangle(cx, by - 42, cx - 5 + sway, by - 6, cx + 8 + sway, by - 6, new(192, 222, 214, 180));
                // Flowing long black hair & eerie red eyes
                c.FillEllipse(cx, by - 40, 8, 10, new(22, 20, 28));
                c.FillCircle(cx, by - 39, 4, new(218, 228, 222));
                c.FillCircle(cx - 2, by - 39, 1, new(255, 66, 66));
                c.FillCircle(cx + 2, by - 39, 1, new(255, 66, 66));
                break;

            case MysticalCreatureType.Genderuwo:
                int stomp = frame == 0 ? 0 : 2;
                c.FillEllipse(cx, by, 14, 6, Shadow);
                c.FillCircle(cx, by - 26, 19, new(226, 68, 52, 48));
                // Broad hulking dark shaggy shoulders
                c.FillEllipse(cx, by - 24 - stomp, 14, 18, new(42, 32, 38));
                c.FillEllipse(cx, by - 36 - stomp, 11, 10, new(34, 26, 32));
                c.FillCircle(cx - 4, by - 36 - stomp, 2, new(255, 76, 56));
                c.FillCircle(cx + 4, by - 36 - stomp, 2, new(255, 76, 56));
                break;

            case MysticalCreatureType.Tuyul:
                int run = frame == 0 ? -2 : 2;
                c.FillEllipse(cx, by, 8, 3, Shadow);
                c.FillEllipse(cx, by - 14 + Math.Abs(run), 6, 8, new(124, 218, 112));
                c.FillCircle(cx, by - 24 + Math.Abs(run), 6, new(146, 234, 134));
                c.SetPixel(cx - 2, by - 24 + Math.Abs(run), Ink);
                c.SetPixel(cx + 2, by - 24 + Math.Abs(run), Ink);
                // Bulging stolen gold coin sack!
                c.FillCircle(cx + 9, by - 16, 5, Gold);
                c.StrokeEllipse(cx + 9, by - 16, 5, 5, Ink);
                break;

            case MysticalCreatureType.Leak:
                int pulse = frame == 0 ? 2 : 0;
                c.FillCircle(cx, by - 32, 18 + pulse, new(255, 118, 36, 72));
                c.FillCircle(cx, by - 32, 12, new(255, 152, 42, 195));
                c.FillCircle(cx, by - 32, 8, new(255, 224, 112));
                c.FillCircle(cx - 3, by - 33, 2, new(232, 38, 32));
                c.FillCircle(cx + 3, by - 33, 2, new(232, 38, 32));
                break;

            default: // Wewe Gombel
                c.FillCircle(cx, by - 28, 18, new(176, 118, 255, 56));
                c.FillTriangle(cx, by - 44, cx - 13, by - 8, cx + 13, by - 8, new(96, 62, 138, 225));
                c.FillCircle(cx, by - 40, 6, new(212, 198, 226));
                c.FillCircle(cx - 2, by - 40, 1, new(255, 216, 98));
                c.FillCircle(cx + 2, by - 40, 1, new(255, 216, 98));
                break;
        }
    }

    private void BakeVehicles()
    {
        var c = new IsoSpriteCanvas(VehW, VehH);
        const int cx = VehAnchorX, by = VehAnchorY;

        foreach (VillageVehicleKind kind in Enum.GetValues<VillageVehicleKind>())
        {
            var dirs = new Texture2D[4];
            bool allLoaded = true;
            for (int d = 0; d < 4; d++)
            {
                if (RodinSpriteLoader.TryLoad($"veh_{kind}_{DirSuffixes[d]}") is { } tex)
                    dirs[d] = tex;
                else
                {
                    allLoaded = false;
                    break;
                }
            }

            if (allLoaded)
            {
                VehicleDirs[kind] = dirs;
                Vehicles[kind] = dirs;
                continue;
            }

            c.Clear();
            DrawVehicle(c, cx, by, kind, flipX: false);
            var se = c.ToTexture($"Veh_{kind}_SE");
            c.Clear();
            DrawVehicle(c, cx, by, kind, flipX: true);
            var sw = c.ToTexture($"Veh_{kind}_SW");
            dirs[IsoDirectionMath.SE] = se;
            dirs[IsoDirectionMath.SW] = sw;
            dirs[IsoDirectionMath.NW] = sw;
            dirs[IsoDirectionMath.NE] = se;
            VehicleDirs[kind] = dirs;
            Vehicles[kind] = dirs;
        }
    }

    private static void DrawVehicle(IsoSpriteCanvas c, int cx, int by, VillageVehicleKind kind, bool flipX)
    {
        int s = flipX ? -1 : 1;
        c.FillEllipse(cx, by + 3, 18, 8, Shadow);

        switch (kind)
        {
            case VillageVehicleKind.Angkot:
                // Iconic Indonesian sky-blue & yellow Angkot minibus!
                c.FillIsoBox(cx, by, 17, 9, 13, new(62, 178, 224), new(48, 152, 206), new(36, 118, 168), inked: true);
                // Yellow waist stripe
                c.DrawLine(cx - 16, by - 4, cx, by + 4, Gold, 3);
                c.DrawLine(cx, by + 4, cx + 16, by - 4, Gold, 3);
                // Windshield & passenger windows
                c.DrawIsoWindow(cx - 12, by - 11, 10, 5, false, new(206, 242, 255), Ink);
                c.DrawIsoWindow(cx + 3, by - 10, 10, 5, true, new(206, 242, 255), Ink);
                // Wheels & warm headlights
                c.FillCircle(cx - 9, by + 5, 4, Ink);
                c.FillCircle(cx + 9, by + 5, 4, Ink);
                c.FillCircle(cx + s * 14, by - 1, 2, new(255, 244, 156));
                break;

            case VillageVehicleKind.PikapSayur:
                // Rural farm pickup loaded with green veggies & red chili crates!
                c.FillIsoBox(cx + s * 5, by - 1, 10, 5, 11, new(224, 92, 54), new(206, 78, 44), new(166, 58, 34), inked: true);
                c.FillIsoBox(cx - s * 7, by + 3, 12, 6, 7, new(146, 154, 162), new(126, 134, 142), new(96, 102, 110), inked: true);
                // Fresh produce cargo!
                c.FillCircle(cx - s * 8, by - 4, 5, new(84, 174, 68));
                c.FillCircle(cx - s * 4, by - 3, 4, new(238, 62, 46));
                c.FillCircle(cx - 9, by + 6, 4, Ink);
                c.FillCircle(cx + 9, by + 4, 4, Ink);
                break;

            case VillageVehicleKind.MotorOjek:
                // Iconic Indonesian motorbike + Ojek rider in emerald jacket!
                c.FillCircle(cx - 7, by + 3, 4, Ink);
                c.FillCircle(cx + 7, by + 1, 4, Ink);
                c.DrawLine(cx - 7, by + 1, cx + 7, by - 2, new(218, 56, 48), 4);
                c.FillRect(cx - 3, by - 13, 7, 10, new(48, 178, 92));
                c.FillCircle(cx, by - 16, 4, new(38, 146, 76)); // green helmet
                c.FillCircle(cx + s * 9, by - 4, 2, new(255, 244, 156));
                break;

            case VillageVehicleKind.Becak:
                // Charming 3-wheeled traditional Indonesian Becak pedicab!
                c.FillIsoBox(cx + s * 4, by, 10, 5, 11, new(236, 76, 62), new(216, 62, 50), new(166, 44, 36), inked: true);
                c.FillCircle(cx - 9, by + 3, 4, Ink);
                c.FillCircle(cx + 8, by + 4, 4, Ink);
                c.FillRect(cx - s * 9 - 2, by - 12, 5, 9, new(72, 136, 198));
                c.FillTriangle(cx - s * 9 - 5, by - 13, cx - s * 9 + 5, by - 13, cx - s * 9, by - 18, new(218, 186, 114));
                break;
        }
    }

    private void BakeUfoAndCow()
    {
        if (RodinSpriteLoader.TryLoad("rare_Ufo") is { } ufoPainted)
            UfoSaucer = ufoPainted;
        if (RodinSpriteLoader.TryLoad("rare_Cow") is { } cowPainted)
            CowSprite = cowPainted;
        if (UfoSaucer is not null && CowSprite is not null)
            return;
        var u = new IsoSpriteCanvas(76, 48);
        const int cx = 38, cy = 26;
        // Glowing emerald underglow
        u.FillEllipse(cx, cy + 5, 24, 9, new(82, 255, 178, 80));
        // Classic metallic saucer body
        u.FillEllipse(cx, cy, 34, 12, Ink);
        u.FillEllipse(cx, cy, 32, 10, new(156, 170, 186));
        u.FillEllipse(cx, cy - 2, 28, 7, new(198, 212, 226));
        // Glass dome
        u.FillEllipse(cx, cy - 7, 15, 11, Ink);
        u.FillEllipse(cx, cy - 7, 14, 10, new(118, 240, 255, 225));
        u.FillEllipse(cx - 4, cy - 10, 6, 4, new(226, 252, 255));
        // Neon rim bulbs
        for (int i = -24; i <= 24; i += 12)
            u.FillCircle(cx + i, cy + 2, 3, (i % 24 == 0) ? new(92, 255, 178) : Gold);
        UfoSaucer = u.ToTexture("UfoSaucer");

        // Cute detailed spotted levitating cow!
        var cow = new IsoSpriteCanvas(34, 24);
        cow.FillEllipse(17, 12, 11, 7, Ink);
        cow.FillEllipse(17, 12, 10, 6, new(248, 244, 236));
        cow.FillCircle(14, 11, 3, new(44, 36, 32));
        cow.FillCircle(21, 13, 3, new(44, 36, 32));
        cow.FillCircle(26, 9, 5, new(248, 244, 236));
        cow.SetPixel(28, 8, Ink);
        cow.FillRect(11, 17, 2, 5, Ink);
        cow.FillRect(21, 17, 2, 5, Ink);
        CowSprite = cow.ToTexture("LevitatingCow");
    }
}
