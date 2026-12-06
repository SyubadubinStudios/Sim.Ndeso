"""
Slices all 16 transparent Rodin MCP (GPT Image Flare) 4x2 isometric sprite sheets
into crisp, geometrically calibrated, game-ready PNG sprites embedded in SimNdeso.Engine:
  - True 2:1 (128x64) isometric projection + soft diamond rim feathering for crops & ground tiles
    so Sawah, Jagung, Singkong, Cabai, Bawang, Tebu, ponds & sports courts blend seamlessly with ZERO stacking.
  - Base-free isolated tropical trees & Pohon Beringin with soft elliptical contact shadows.
  - 10/10 Villager professions x 4 isometric directions (SE/SW/NE/NW) x 4 walk keyframes (160 frames),
    uniformly scaled per character sheet for rock-steady zero-jitter stride cycles.
  - 6/6 Nusantara folklore ghosts x 2 horizontal directions (R/L) x 4 animation keyframes (48 frames).
  - 4/4 Indonesian village vehicles x 4 true isometric directions (SE/SW/NW/NE) with clean front & rear views.
"""
import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = Path(r"C:\experiment\syubadubin\Sim.Ndeso")
SHEETS = ROOT / "assets" / "sheets"
OUT = ROOT / "src" / "SimNdeso.Engine" / "Assets" / "Sprites"

# Canvas sizes matching VillageSpriteAtlas & EntitySpriteAtlas
BLDG_CANVAS = (144, 176)   # Anchor at (72, 134): 128x64 diamond spans x=8..136, y=102..166
BLDG_CX = 72
BLDG_CY = 134
BLDG_FOOT_Y = 166          # Exact bottom vertex of 128x64 isometric tile

CHAR_CANVAS = (46, 64)     # Anchor at (23, 60)
GHOST_CANVAS = (62, 80)    # Anchor at (31, 74)
VEH_CANVAS = (80, 62)      # Anchor at (40, 48)
UFO_CANVAS = (96, 66)      # Centered
COW_CANVAS = (42, 34)      # Centered


def strip_stray_specks(cell: Image.Image, min_component_pixels: int = 45) -> Image.Image:
    """
    Removes tiny disconnected dust specks AND any neighbor-cell bleed touching the outer 6px cell border.
    Preserves all real art (including floating smoke, coins, and flame sparks near the subject).
    """
    w, h = cell.size
    px = cell.load()
    visited = bytearray(w * h)
    comps: list[tuple[list[tuple[int, int]], bool]] = []
    for y0 in range(h):
        row_off = y0 * w
        for x0 in range(w):
            idx0 = row_off + x0
            if visited[idx0] or px[x0, y0][3] < 24:
                continue
            comp = [(x0, y0)]
            visited[idx0] = 1
            touches_border = (x0 < 6 or x0 >= w - 6 or y0 < 6 or y0 >= h - 6)
            head = 0
            while head < len(comp):
                cx, cy = comp[head]
                head += 1
                for ny in (cy - 1, cy, cy + 1):
                    if ny < 0 or ny >= h:
                        continue
                    noff = ny * w
                    for nx in (cx - 1, cx, cx + 1):
                        if nx < 0 or nx >= w:
                            continue
                        nidx = noff + nx
                        if not visited[nidx] and px[nx, ny][3] >= 24:
                            visited[nidx] = 1
                            comp.append((nx, ny))
                            if nx < 6 or nx >= w - 6 or ny < 6 or ny >= h - 6:
                                touches_border = True
            comps.append((comp, touches_border))

    if not comps:
        return cell
    largest = max(len(c) for c, _ in comps)
    for comp, touches_border in comps:
        if len(comp) < min_component_pixels or (touches_border and len(comp) < largest * 0.15):
            for sx, sy in comp:
                px[sx, sy] = (0, 0, 0, 0)
    return cell


def extract_cell(sheet: Image.Image, col: int, row: int, cols=4, rows=2, trim=True) -> Image.Image:
    cw = sheet.width / cols
    ch = sheet.height / rows
    x0 = int(round(col * cw)) + 5
    y0 = int(round(row * ch)) + 5
    x1 = int(round((col + 1) * cw)) - 5
    y1 = int(round((row + 1) * ch)) - 5
    cell = sheet.crop((x0, y0, x1, y1)).convert("RGBA")

    # Strip near-invisible alpha dust (< 20) and any stray border specks (< 45px)
    alpha = cell.getchannel("A")
    clean_alpha = alpha.point(lambda a: 0 if a < 20 else a)
    cell.putalpha(clean_alpha)
    cell = strip_stray_specks(cell, min_component_pixels=45)
    if not trim:
        return cell
    bbox = cell.getbbox()
    if bbox is None:
        return cell
    return cell.crop(bbox)


def extract_row_objects(sheet: Image.Image, row: int, rows: int = 2, expected: int = 4) -> list[Image.Image]:
    """
    Splits a sprite-sheet row by actual empty vertical whitespace gaps instead of fixed equal quarters,
    preventing wide objects (like Pohon Beringin) from ever being clipped by a fixed 1/4 boundary!
    """
    rh = sheet.height / rows
    y0 = int(round(row * rh)) + 4
    y1 = int(round((row + 1) * rh)) - 4
    strip = sheet.crop((0, y0, sheet.width, y1)).convert("RGBA")
    alpha = strip.getchannel("A").point(lambda a: 0 if a < 20 else a)
    strip.putalpha(alpha)

    w, h = strip.size
    px = strip.load()
    runs: list[list[int]] = []
    for x in range(w):
        if any(px[x, y][3] >= 24 for y in range(h)):
            if not runs or x > runs[-1][1] + 4:
                runs.append([x, x])
            else:
                runs[-1][1] = x
    # Keep the `expected` widest runs in left-to-right order
    if len(runs) > expected:
        runs = sorted(runs, key=lambda r: r[1] - r[0], reverse=True)[:expected]
        runs.sort(key=lambda r: r[0])

    results: list[Image.Image] = []
    for rx0, rx1 in runs:
        obj = strip.crop((max(0, rx0 - 2), 0, min(w, rx1 + 3), h))
        obj = strip_stray_specks(obj, min_component_pixels=45)
        bb = obj.getbbox()
        results.append(obj.crop(bb) if bb else obj)
    return results


def measure_diamond_base_height(sprite: Image.Image) -> float:
    """Finds the vertical midline of the left & right diamond tips to infer the painted base height."""
    w, h = sprite.size
    px = sprite.load()
    ys = []
    for x in (0, 1, 2, max(0, w - 3), max(0, w - 2), max(0, w - 1)):
        for y in range(h):
            if px[x, y][3] > 80:
                ys.append(y)
    if not ys:
        return float(h)
    ymid = sum(ys) / len(ys)
    return max(20.0, (h - ymid) * 2.0)


def apply_iso_diamond_feather(
    canvas: Image.Image,
    cx: float = BLDG_CX,
    cy: float = BLDG_CY,
    half_w: float = 64.5,
    half_h: float = 32.5,
    feather_start: float = 0.93,
    feather_end: float = 1.015,
    bottom_only: bool = False,
) -> Image.Image:
    """
    Applies a subtle feathered alpha fade along the exact 128x64 isometric diamond boundary.
    - When bottom_only=False (flat tiles like Sawah, Wildflowers): feathers all 4 diamond borders
      so neighboring crop tiles kiss edge-to-edge seamlessly with ZERO stacking.
    - When bottom_only=True (tall crops like Jagung/Tebu/Cabai): feathers outer base rim & bottom
      half cleanly while keeping stalks rising above y < cy untouched!
    """
    w, h = canvas.size
    px = canvas.load()
    span = max(0.001, feather_end - feather_start)
    for y in range(h):
        dy = y - cy
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            dx = abs(x - cx)
            if bottom_only and dy < 0:
                # Preserve tall stalks above the diamond horizontal center,
                # only gently trimming pixels far outside the left/right tile flanks
                if dx <= half_w - 1.5:
                    continue
                d = dx / half_w
            else:
                d = dx / half_w + abs(dy) / half_h

            if d >= feather_end:
                px[x, y] = (r, g, b, 0)
            elif d > feather_start:
                t = (feather_end - d) / span
                # Smoothstep curve for organic anti-aliased grass blend
                smooth = t * t * (3.0 - 2.0 * t)
                px[x, y] = (r, g, b, int(round(a * smooth)))
    return canvas


def fit_iso_ground_tile(
    sprite: Image.Image,
    target_w: float = 130.0,
    target_base_h: float = 65.0,
    min_y_ratio: float = 0.0,
    feather_all: bool = False,
    feather_bottom: bool = True,
) -> Image.Image:
    """
    Projects a 3/4-painted isometric ground tile cleanly onto our exact 2:1 (128x64) tile grid.
    Eliminates vertical diamond overshoot that caused neighboring Sawah/crop tiles to stack!
    """
    w, h = sprite.size
    base_h = measure_diamond_base_height(sprite)
    scale_x = target_w / max(1, w)
    ideal_scale_y = target_base_h / max(1.0, base_h)
    scale_y = max(ideal_scale_y, scale_x * min_y_ratio)

    nw = max(1, int(round(w * scale_x)))
    nh = max(1, int(round(h * scale_y)))
    resized = sprite.resize((nw, nh), Image.Resampling.LANCZOS)

    out = Image.new("RGBA", BLDG_CANVAS, (0, 0, 0, 0))
    px = (BLDG_CANVAS[0] - nw) // 2
    py = max(0, BLDG_FOOT_Y - nh)
    out.paste(resized, (px, py), resized)

    if feather_all:
        out = apply_iso_diamond_feather(out, half_w=64.5, half_h=32.5, feather_start=0.92, feather_end=1.015, bottom_only=False)
    elif feather_bottom:
        out = apply_iso_diamond_feather(out, half_w=65.0, half_h=32.8, feather_start=0.93, feather_end=1.02, bottom_only=True)
    return out


def fit_into_canvas(
    sprite: Image.Image,
    canvas_size,
    max_w: int,
    max_h: int,
    bottom_y: int,
    flip_x=False,
    forced_scale: float | None = None,
) -> Image.Image:
    if flip_x:
        sprite = ImageOps.mirror(sprite)
    scale = forced_scale if forced_scale is not None else min(max_w / max(1, sprite.width), max_h / max(1, sprite.height))
    nw = max(1, int(round(sprite.width * scale)))
    nh = max(1, int(round(sprite.height * scale)))
    resized = sprite.resize((nw, nh), Image.Resampling.LANCZOS)
    out = Image.new("RGBA", canvas_size, (0, 0, 0, 0))
    px = (canvas_size[0] - nw) // 2
    py = max(0, bottom_y - nh)
    out.paste(resized, (px, py), resized)
    return out


def compose_tree_with_shadow(
    parts: list[tuple[Image.Image, int, int, int, int, bool]],
    shadow_rx: int,
    shadow_ry: int,
    shadow_cy: int,
) -> Image.Image:
    """
    Composes base-free isolated tropical tree(s) onto BLDG_CANVAS with a soft organic
    contact shadow ellipse directly under the roots so they melt naturally onto sunlit grass.
    Each part tuple: (sprite, max_w, max_h, offset_x, bottom_y, flip_x).
    """
    # 1. Soft feathered contact shadow layer
    shadow = Image.new("RGBA", BLDG_CANVAS, (0, 0, 0, 0))
    sdraw = ImageDraw.Draw(shadow)
    sdraw.ellipse(
        (BLDG_CX - shadow_rx, shadow_cy - shadow_ry, BLDG_CX + shadow_rx, shadow_cy + shadow_ry),
        fill=(22, 52, 22, 74),
    )
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=3.2))

    # 2. Paste crisp base-free trees on top
    out = shadow
    for sprite, mw, mh, ox, by, flip_x in parts:
        sp = ImageOps.mirror(sprite) if flip_x else sprite
        scale = min(mw / max(1, sp.width), mh / max(1, sp.height))
        nw = max(1, int(round(sp.width * scale)))
        nh = max(1, int(round(sp.height * scale)))
        resized = sp.resize((nw, nh), Image.Resampling.LANCZOS)
        px = BLDG_CX + ox - nw // 2
        py = max(0, by - nh)
        layer = Image.new("RGBA", BLDG_CANVAS, (0, 0, 0, 0))
        layer.paste(resized, (px, py), resized)
        out = Image.alpha_composite(out, layer)
    return out


def clean_ojek_back_text(sprite: Image.Image) -> Image.Image:
    """Removes tiny white logo lettering on the green Ojek jacket back so art stays 100% original."""
    im = sprite.copy()
    w, h = im.size
    px = im.load()
    # Target the small bright white letters near the center-mid back of the jacket
    y0, y1 = int(h * 0.44), int(h * 0.56)
    x0, x1 = int(w * 0.42), int(w * 0.72)
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b, a = px[x, y]
            if a > 120 and r > 155 and g > 180 and b > 145:
                # Replace white text pixel with jacket emerald green
                px[x, y] = (46, 138, 56, a)
    return im


def save_sprite(img: Image.Image, name: str):
    p = OUT / f"{name}.png"
    img.save(p, format="PNG", optimize=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("*.png"):
        old.unlink()

    cache: dict[str, Image.Image] = {}

    def get_sheet(fn: str) -> Image.Image:
        if fn not in cache:
            cache[fn] = Image.open(SHEETS / fn).convert("RGBA")
        return cache[fn]

    # ==================== 1. ARCHITECTURAL BUILDINGS (SHEETS 1-4, 8) ====================
    buildings = [
        # Sheet 1: Civic & Faith
        ("sheet1-civic-faith.png", 0, 0, "bldg_KantorKepalaDesa", 136, 158, BLDG_FOOT_Y),
        ("sheet1-civic-faith.png", 1, 0, "bldg_Masjid",           138, 162, BLDG_FOOT_Y),
        ("sheet1-civic-faith.png", 2, 0, "bldg_Musholla",         130, 152, BLDG_FOOT_Y),
        ("sheet1-civic-faith.png", 3, 0, "bldg_Pesantren",        136, 154, BLDG_FOOT_Y),
        ("sheet1-civic-faith.png", 0, 1, "bldg_PosKamling",       118, 146, BLDG_FOOT_Y - 2),
        ("sheet1-civic-faith.png", 1, 1, "bldg_BalaiWarga",       136, 152, BLDG_FOOT_Y),
        ("sheet1-civic-faith.png", 2, 1, "bldg_Sekolah",          138, 150, BLDG_FOOT_Y),
        ("sheet1-civic-faith.png", 3, 1, "bldg_PasarMalam",       140, 162, BLDG_FOOT_Y),

        # Sheet 2: Housing & Commerce
        ("sheet2-housing-commerce.png", 0, 0, "bldg_GubukBambu",     126, 140, BLDG_FOOT_Y - 2),
        ("sheet2-housing-commerce.png", 1, 0, "bldg_RumahSederhana", 132, 148, BLDG_FOOT_Y),
        ("sheet2-housing-commerce.png", 2, 0, "bldg_RumahPermanen",  134, 158, BLDG_FOOT_Y),
        ("sheet2-housing-commerce.png", 3, 0, "bldg_RumahMewah",     138, 160, BLDG_FOOT_Y),
        ("sheet2-housing-commerce.png", 0, 1, "bldg_VillaPensiunan", 138, 158, BLDG_FOOT_Y),
        ("sheet2-housing-commerce.png", 1, 1, "bldg_WarungKopi",     132, 148, BLDG_FOOT_Y),
        ("sheet2-housing-commerce.png", 2, 1, "bldg_Warteg",         132, 148, BLDG_FOOT_Y),
        ("sheet2-housing-commerce.png", 3, 1, "bldg_BaksoMieAyam",   116, 134, BLDG_FOOT_Y - 2),

        # Sheet 3: Shops & Landmarks
        ("sheet3-shops-agro-nature.png", 0, 0, "bldg_Kelontong",      132, 148, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 1, 0, "bldg_Bengkel",        134, 148, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 2, 0, "bldg_KonterHp",       132, 158, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 3, 0, "bldg_TokoBangunan",   136, 150, BLDG_FOOT_Y),

        # Sheet 4: Entertainment & Grey Zones
        ("sheet4-nature-ent-grey.png", 3, 0, "bldg_Dangdutan",        138, 156, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 0, 1, "bldg_OrganTunggal",     136, 150, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 1, 1, "bldg_SabungAyam",       136, 148, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 2, 1, "bldg_JudiIlegal",       132, 148, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 3, 1, "bldg_Lokalisasi",       134, 156, BLDG_FOOT_Y),

        # Sheet 8: TPQ & Streetlamp
        ("sheet8-fish-sports-chars.png", 0, 1, "bldg_Tpq",            132, 148, BLDG_FOOT_Y),
        ("sheet8-fish-sports-chars.png", 1, 1, "bldg_LampuJalan",      72, 134, BLDG_FOOT_Y - 10),
    ]
    for fn, col, row, name, mw, mh, by in buildings:
        cell = extract_cell(get_sheet(fn), col, row)
        save_sprite(fit_into_canvas(cell, BLDG_CANVAS, mw, mh, by), name)

    # ==================== 2. SEAMLESS 2:1 ISOMETRIC CROPS (SHEET 10) ====================
    # Flat green-rimmed crops projected mathematically onto exact 128x64 diamonds -> ZERO stacking!
    crops_sheet = get_sheet("sheet10-crops-seamless.png")
    crop_specs = [
        # (col, row, name, feather_all, min_y_ratio)
        (0, 0, "bldg_Sawah",       True,  0.0),   # Exact flat 128x64 emerald water paddy!
        (2, 1, "bldg_SawahPanen",  True,  0.0),   # Exact flat 128x64 golden harvest paddy variant!
        (3, 1, "deco_Wildflowers", True,  0.0),   # Seamless sunlit wildflower meadow patch!
        (1, 0, "bldg_Jagung",      False, 0.72),  # Lush golden-tasseled corn rows
        (2, 0, "bldg_Singkong",    False, 0.72),  # Cassava leafy shrubs
        (3, 0, "bldg_Cabai",       False, 0.72),  # Vivid red chili bushes
        (0, 1, "bldg_Bawang",      False, 0.72),  # Red shallot bulbs + green shoots
        (1, 1, "bldg_Tebu",        False, 0.74),  # Tall sugarcane stalks rising above 2:1 base
    ]
    for col, row, name, f_all, min_yr in crop_specs:
        cell = extract_cell(crops_sheet, col, row)
        if name == "deco_Wildflowers":
            # Extra-soft organic meadow feather so wildflowers melt naturally with zero diamond rim
            img = fit_iso_ground_tile(cell, target_w=128.0, target_base_h=64.0, min_y_ratio=0.0, feather_all=False, feather_bottom=False)
            img = apply_iso_diamond_feather(img, half_w=62.0, half_h=31.0, feather_start=0.52, feather_end=0.95, bottom_only=False)
        else:
            img = fit_iso_ground_tile(
                cell,
                target_w=130.0,
                target_base_h=65.0,
                min_y_ratio=min_yr,
                feather_all=f_all,
                feather_bottom=not f_all,
            )
        save_sprite(img, name)

    # ==================== 3. GROUND-HUGGING COURTS, PONDS & PASTURES (EXACT 2:1 FIT) ====================
    ground_tiles = [
        # (sheet, col, row, name, target_w, min_y_ratio)
        ("sheet3-shops-agro-nature.png", 0, 1, "bldg_AlunAlun",       130.0, 0.76),
        ("sheet3-shops-agro-nature.png", 1, 1, "bldg_KuburanKeramat", 130.0, 0.78),
        ("sheet3-shops-agro-nature.png", 3, 1, "bldg_Sapi",           130.0, 0.74),
        ("sheet4-nature-ent-grey.png",   2, 0, "bldg_EmpangPemancingan", 130.0, 0.72),
        ("sheet7-crops-livestock.png",   1, 1, "bldg_Kambing",        130.0, 0.75),
        ("sheet7-crops-livestock.png",   2, 1, "bldg_Kerbau",         130.0, 0.75),
        ("sheet7-crops-livestock.png",   3, 1, "bldg_AyamKampung",    130.0, 0.76),
        ("sheet8-fish-sports-chars.png", 0, 0, "bldg_KolamLele",      130.0, 0.68),
        ("sheet8-fish-sports-chars.png", 1, 0, "bldg_Tambak",         130.0, 0.68),
        ("sheet8-fish-sports-chars.png", 2, 0, "bldg_LapanganBola",   130.0, 0.64),
        ("sheet8-fish-sports-chars.png", 3, 0, "bldg_LapanganVoli",   130.0, 0.66),
        ("sheet9-chars-farm-nature.png", 2, 1, "bldg_KolamNila",      130.0, 0.72),
        ("sheet9-chars-farm-nature.png", 3, 1, "bldg_Bebek",          130.0, 0.72),
    ]
    for fn, col, row, name, tw, min_yr in ground_tiles:
        cell = extract_cell(get_sheet(fn), col, row)
        img = fit_iso_ground_tile(cell, target_w=tw, target_base_h=65.0, min_y_ratio=min_yr, feather_all=False, feather_bottom=True)
        save_sprite(img, name)

    # ==================== 4. BASE-FREE ISOLATED TREES & FOLIAGE (SHEET 11) ====================
    # Split by true vertical whitespace gaps -> 100% unclipped full rounded canopies!
    trees_sheet = get_sheet("sheet11-trees-basefree.png")
    t_shade, t_palm, t_pair, t_beringin = extract_row_objects(trees_sheet, 0, rows=2, expected=4)
    t_banana, t_kamboja, t_mango, t_bush = extract_row_objects(trees_sheet, 1, rows=2, expected=4)

    # Grand Sacred Pohon Beringin landmark (full unclipped canopy + twisting roots + aerial vines!)
    save_sprite(
        compose_tree_with_shadow([(t_beringin, 138, 148, 0, 152, False)], shadow_rx=44, shadow_ry=18, shadow_cy=146),
        "bldg_PohonBeringin",
    )

    # 6 Varied Woodland Forest Canopies (natural tropical Indonesian groves, zero turf blocks!)
    save_sprite(
        compose_tree_with_shadow(
            [(t_shade, 108, 128, -8, 146, False), (t_bush, 48, 44, 24, 152, False)],
            shadow_rx=38, shadow_ry=15, shadow_cy=144,
        ),
        "forest_0",
    )
    save_sprite(
        compose_tree_with_shadow(
            [(t_palm, 96, 138, -12, 146, False), (t_banana, 68, 84, 22, 152, False)],
            shadow_rx=36, shadow_ry=14, shadow_cy=146,
        ),
        "forest_1",
    )
    save_sprite(
        compose_tree_with_shadow([(t_pair, 114, 136, 0, 150, False)], shadow_rx=38, shadow_ry=15, shadow_cy=146),
        "forest_2",
    )
    save_sprite(
        compose_tree_with_shadow(
            [(t_mango, 104, 124, -6, 148, False), (t_bush, 42, 38, -26, 152, True)],
            shadow_rx=36, shadow_ry=15, shadow_cy=145,
        ),
        "forest_3",
    )
    save_sprite(
        compose_tree_with_shadow(
            [(t_kamboja, 98, 118, 4, 148, False), (t_bush, 44, 40, -24, 152, False)],
            shadow_rx=35, shadow_ry=14, shadow_cy=145,
        ),
        "forest_4",
    )
    save_sprite(
        compose_tree_with_shadow(
            [(t_banana, 82, 104, -14, 148, True), (t_palm, 90, 132, 18, 150, True)],
            shadow_rx=38, shadow_ry=15, shadow_cy=146,
        ),
        "forest_5",
    )
    save_sprite(
        compose_tree_with_shadow([(t_bush, 56, 52, 0, 146, False)], shadow_rx=20, shadow_ry=9, shadow_cy=143),
        "deco_Hibiscus",
    )

    # ==================== 5. 10 VILLAGER PROFESSIONS x 4 DIRS x 4 WALK KEYFRAMES ====================
    # Row 0 = Front-Right (SE); Mirror Row 0 = Front-Left (SW)
    # Row 1 = Back-Right  (NE); Mirror Row 1 = Back-Left  (NW)
    villager_sheets = [
        ("Petani",         "anim-char-Petani.png"),
        ("Kyai",           "anim-char-Kyai.png"),
        ("Hansip",         "anim-char-Hansip.png"),
        ("PerangkatDesa",  "anim-char-PerangkatDesa.png"),
        ("Guru",           "anim-char-Guru.png"),
        ("Pedagang",       "anim-char-Pedagang.png"),
        ("Nelayan",        "anim-char-Nelayan.png"),
        ("TukangBangunan", "anim-char-TukangBangunan.png"),
        ("Preman",         "anim-char-Preman.png"),
        ("Dukun",          "anim-char-Dukun.png"),
    ]
    for prof, sheet_fn in villager_sheets:
        sh = get_sheet(sheet_fn)
        cells_front = [extract_cell(sh, c, 0) for c in range(4)]
        cells_back  = [extract_cell(sh, c, 1) for c in range(4)]
        all_cells = cells_front + cells_back
        # Uniform scale across all 8 keyframes prevents any height-pumping jitter!
        max_cw = max(im.width for im in all_cells)
        max_ch = max(im.height for im in all_cells)
        uni_scale = min(40.0 / max(1, max_cw), 56.0 / max(1, max_ch))

        for f in range(4):
            save_sprite(fit_into_canvas(cells_front[f], CHAR_CANVAS, 40, 56, 60, flip_x=False, forced_scale=uni_scale), f"char_{prof}_SE_{f}")
            save_sprite(fit_into_canvas(cells_front[f], CHAR_CANVAS, 40, 56, 60, flip_x=True,  forced_scale=uni_scale), f"char_{prof}_SW_{f}")
            save_sprite(fit_into_canvas(cells_back[f],  CHAR_CANVAS, 40, 56, 60, flip_x=False, forced_scale=uni_scale), f"char_{prof}_NE_{f}")
            save_sprite(fit_into_canvas(cells_back[f],  CHAR_CANVAS, 40, 56, 60, flip_x=True,  forced_scale=uni_scale), f"char_{prof}_NW_{f}")

    # ==================== 6. 6 NUSANTARA GHOSTS x 2 SIDES (R/L) x 4 KEYFRAMES ====================
    # Every single cell in all 3 ghost sheets faces RIGHT (+screenX); horizontal flip gives LEFT (-screenX)!
    ghost_rows = [
        ("Pocong",     "anim-ghost-Pocong-Kuntilanak.png", 0),
        ("Kuntilanak", "anim-ghost-Pocong-Kuntilanak.png", 1),
        ("Genderuwo",  "anim-ghost-Genderuwo-Tuyul.png",   0),
        ("Tuyul",      "anim-ghost-Genderuwo-Tuyul.png",   1),
        ("WeweGombel", "anim-ghost-WeweGombel-Leak.png",   0),
        ("Leak",       "anim-ghost-WeweGombel-Leak.png",   1),
    ]
    for kind, sheet_fn, row in ghost_rows:
        sh = get_sheet(sheet_fn)
        frames = [extract_cell(sh, c, row) for c in range(4)]
        max_gw = max(im.width for im in frames)
        max_gh = max(im.height for im in frames)
        uni_scale = min(56.0 / max(1, max_gw), 72.0 / max(1, max_gh))
        for f in range(4):
            save_sprite(fit_into_canvas(frames[f], GHOST_CANVAS, 56, 72, 74, flip_x=False, forced_scale=uni_scale), f"ghost_{kind}_R_{f}")
            save_sprite(fit_into_canvas(frames[f], GHOST_CANVAS, 56, 72, 74, flip_x=True,  forced_scale=uni_scale), f"ghost_{kind}_L_{f}")

    # ==================== 7. 4 VILLAGE VEHICLES x 4 TRUE ISOMETRIC DIRECTIONS ====================
    # Row 0 = Front-Right (SE, +gx); Mirror Row 0 = Front-Left (SW, +gy)
    # Row 1 = Rear-Left   (NW, -gx); Mirror Row 1 = Rear-Right (NE, -gy)
    veh_sheet = get_sheet("anim-vehicles-4dir.png")
    veh_cols = [
        (0, "Angkot",     74, 54),
        (1, "PikapSayur", 74, 54),
        (2, "MotorOjek",  56, 52),
        (3, "Becak",      64, 54),
    ]
    for col, kind, mw, mh in veh_cols:
        front_se = extract_cell(veh_sheet, col, 0)
        rear_nw  = extract_cell(veh_sheet, col, 1)
        if kind == "MotorOjek":
            rear_nw = clean_ojek_back_text(rear_nw)
        uni_scale = min(mw / max(1, max(front_se.width, rear_nw.width)), mh / max(1, max(front_se.height, rear_nw.height)))
        save_sprite(fit_into_canvas(front_se, VEH_CANVAS, mw, mh, 54, flip_x=False, forced_scale=uni_scale), f"veh_{kind}_SE")
        save_sprite(fit_into_canvas(front_se, VEH_CANVAS, mw, mh, 54, flip_x=True,  forced_scale=uni_scale), f"veh_{kind}_SW")
        save_sprite(fit_into_canvas(rear_nw,  VEH_CANVAS, mw, mh, 54, flip_x=False, forced_scale=uni_scale), f"veh_{kind}_NW")
        save_sprite(fit_into_canvas(rear_nw,  VEH_CANVAS, mw, mh, 54, flip_x=True,  forced_scale=uni_scale), f"veh_{kind}_NE")

    # ==================== 8. RARE PHENOMENA (UFO SAUCER & SPOTTED COW) ====================
    ufo = extract_cell(get_sheet("sheet6-ghosts-veh-ufo.png"), 2, 1)
    save_sprite(fit_into_canvas(ufo, UFO_CANVAS, 92, 62, 62), "rare_Ufo")
    cow = extract_cell(get_sheet("sheet9-chars-farm-nature.png"), 0, 1)
    save_sprite(fit_into_canvas(cow, COW_CANVAS, 38, 30, 31), "rare_Cow")

    files = list(OUT.glob("*.png"))
    size_mb = sum(p.stat().st_size for p in files) / 1_048_576
    print(f"Sliced {len(files)} transparent HD sprites into {OUT} ({size_mb:.2f} MB total)!")


if __name__ == "__main__":
    main()
