"""
Slices all 9 transparent Rodin MCP (GPT Image Flare) 4x2 isometric sprite sheets
into crisp, bottom-anchored, game-ready PNG sprites embedded in SimNdeso.Engine.
"""
import shutil
from pathlib import Path
from PIL import Image, ImageOps

ROOT = Path(r"C:\experiment\syubadubin\Sim.Ndeso")
SHEETS = ROOT / "assets" / "sheets"
OUT = ROOT / "src" / "SimNdeso.Engine" / "Assets" / "Sprites"

# Canvas sizes matching VillageSpriteAtlas (128x168 anchor y=128 -> diamond spans y=96..160!)
# Notice our 128x64 diamond extends from y=anchorY-32 (96) to y=anchorY+32 (160)!
# So placing the bottom pixel of each isometric building sprite right around y=160
# aligns the isometric diamond footprint PERFECTLY onto the 128x64 terrain tile!!
BLDG_CANVAS = (144, 176)   # Anchor at (72, 134): tile bottom tip at y=166!
BLDG_FOOT_Y = 166          # Bottom tip of isometric base diamond
CHAR_CANVAS = (44, 62)     # Anchor at (22, 58)
GHOST_CANVAS = (58, 76)    # Anchor at (29, 70)
VEH_CANVAS = (76, 58)      # Anchor at (38, 46)
UFO_CANVAS = (96, 66)      # Centered
COW_CANVAS = (42, 34)      # Centered

def extract_cell(sheet: Image.Image, col: int, row: int, cols=4, rows=2) -> Image.Image:
    cw = sheet.width / cols
    ch = sheet.height / rows
    # Small inner margin (2px) avoids any stray edge pixels from neighbor cell
    x0 = int(round(col * cw)) + 2
    y0 = int(round(row * ch)) + 2
    x1 = int(round((col + 1) * cw)) - 2
    y1 = int(round((row + 1) * ch)) - 2
    cell = sheet.crop((x0, y0, x1, y1)).convert("RGBA")

    # Strip near-invisible alpha dust (< 18) so tight bbox is razor-accurate
    alpha = cell.getchannel("A")
    clean_alpha = alpha.point(lambda a: 0 if a < 18 else a)
    cell.putalpha(clean_alpha)
    bbox = cell.getbbox()
    if bbox is None:
        return cell
    return cell.crop(bbox)

def fit_into_canvas(sprite: Image.Image, canvas_size, max_w: int, max_h: int, bottom_y: int, flip_x=False) -> Image.Image:
    if flip_x:
        sprite = ImageOps.mirror(sprite)
    scale = min(max_w / max(1, sprite.width), max_h / max(1, sprite.height))
    nw = max(1, int(round(sprite.width * scale)))
    nh = max(1, int(round(sprite.height * scale)))
    resized = sprite.resize((nw, nh), Image.Resampling.LANCZOS)
    out = Image.new("RGBA", canvas_size, (0, 0, 0, 0))
    px = (canvas_size[0] - nw) // 2
    py = max(0, bottom_y - nh)
    out.paste(resized, (px, py), resized)
    return out

def save_sprite(img: Image.Image, name: str):
    p = OUT / f"{name}.png"
    img.save(p, format="PNG", optimize=True)

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("*.png"):
        old.unlink()

    # Building mapping: (sheet_file, col, row, output_name, max_w, max_h, bottom_y)
    # Standard diamond footprint tiles fill ~132px width; tall landmarks up to 160px height!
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

        # Sheet 3: Shops, Landmarks & Cattle
        ("sheet3-shops-agro-nature.png", 0, 0, "bldg_Kelontong",      132, 148, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 1, 0, "bldg_Bengkel",        134, 148, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 2, 0, "bldg_KonterHp",       132, 158, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 3, 0, "bldg_TokoBangunan",   136, 150, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 0, 1, "bldg_AlunAlun",       136, 152, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 1, 1, "bldg_KuburanKeramat", 136, 154, BLDG_FOOT_Y),
        ("sheet3-shops-agro-nature.png", 2, 1, "bldg_PohonBeringin",  134, 158, BLDG_FOOT_Y - 2),
        ("sheet3-shops-agro-nature.png", 3, 1, "bldg_Sapi",           136, 150, BLDG_FOOT_Y),

        # Sheet 4: Forests, Fishing, Entertainment & Grey Zones
        ("sheet4-nature-ent-grey.png", 0, 0, "forest_0",              132, 152, BLDG_FOOT_Y - 2),
        ("sheet4-nature-ent-grey.png", 1, 0, "forest_1",              130, 152, BLDG_FOOT_Y - 2),
        ("sheet4-nature-ent-grey.png", 2, 0, "bldg_EmpangPemancingan",136, 148, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 3, 0, "bldg_Dangdutan",        138, 156, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 0, 1, "bldg_OrganTunggal",     136, 150, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 1, 1, "bldg_SabungAyam",       136, 148, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 2, 1, "bldg_JudiIlegal",       132, 148, BLDG_FOOT_Y),
        ("sheet4-nature-ent-grey.png", 3, 1, "bldg_Lokalisasi",       134, 156, BLDG_FOOT_Y),

        # Sheet 6 cell (3,1): Terraced Sawah!
        ("sheet6-ghosts-veh-ufo.png",  3, 1, "bldg_Sawah",            134, 118, BLDG_FOOT_Y),

        # Sheet 7: Crops & Livestock
        ("sheet7-crops-livestock.png", 0, 0, "bldg_Jagung",           134, 124, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 1, 0, "bldg_Singkong",         134, 120, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 2, 0, "bldg_Cabai",            134, 120, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 3, 0, "bldg_Bawang",           134, 118, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 0, 1, "bldg_Tebu",             134, 136, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 1, 1, "bldg_Kambing",          136, 144, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 2, 1, "bldg_Kerbau",           136, 144, BLDG_FOOT_Y),
        ("sheet7-crops-livestock.png", 3, 1, "bldg_AyamKampung",      136, 148, BLDG_FOOT_Y),

        # Sheet 8: Fisheries, Sports, TPQ & Lampu Jalan
        ("sheet8-fish-sports-chars.png", 0, 0, "bldg_KolamLele",      134, 126, BLDG_FOOT_Y),
        ("sheet8-fish-sports-chars.png", 1, 0, "bldg_Tambak",         136, 134, BLDG_FOOT_Y),
        ("sheet8-fish-sports-chars.png", 2, 0, "bldg_LapanganBola",   136, 126, BLDG_FOOT_Y),
        ("sheet8-fish-sports-chars.png", 3, 0, "bldg_LapanganVoli",   136, 126, BLDG_FOOT_Y),
        ("sheet8-fish-sports-chars.png", 0, 1, "bldg_Tpq",            132, 148, BLDG_FOOT_Y),
        ("sheet8-fish-sports-chars.png", 1, 1, "bldg_LampuJalan",      72, 134, BLDG_FOOT_Y - 10),

        # Sheet 9: Forest 2, Kolam Nila, Bebek
        ("sheet9-chars-farm-nature.png", 1, 1, "forest_2",            132, 148, BLDG_FOOT_Y - 2),
        ("sheet9-chars-farm-nature.png", 2, 1, "bldg_KolamNila",      136, 132, BLDG_FOOT_Y),
        ("sheet9-chars-farm-nature.png", 3, 1, "bldg_Bebek",          136, 138, BLDG_FOOT_Y),
    ]

    cache = {}
    def get_sheet(fn: str) -> Image.Image:
        if fn not in cache:
            cache[fn] = Image.open(SHEETS / fn).convert("RGBA")
        return cache[fn]

    for fn, col, row, name, mw, mh, by in buildings:
        cell = extract_cell(get_sheet(fn), col, row)
        save_sprite(fit_into_canvas(cell, BLDG_CANVAS, mw, mh, by), name)

    # Also save mirrored forest_3 for 4 varied woodland canopies
    f0 = extract_cell(get_sheet("sheet4-nature-ent-grey.png"), 0, 0)
    save_sprite(fit_into_canvas(f0, BLDG_CANVAS, 132, 152, BLDG_FOOT_Y - 2, flip_x=True), "forest_3")

    # 10 Villager Professions
    chars = [
        ("sheet5-chars-ghosts-veh.png",  0, 0, "char_Petani"),
        ("sheet5-chars-ghosts-veh.png",  1, 0, "char_Kyai"),
        ("sheet5-chars-ghosts-veh.png",  2, 0, "char_Hansip"),
        ("sheet5-chars-ghosts-veh.png",  3, 0, "char_PerangkatDesa"),
        ("sheet8-fish-sports-chars.png", 2, 1, "char_Guru"),
        ("sheet8-fish-sports-chars.png", 3, 1, "char_Pedagang"),
        ("sheet9-chars-farm-nature.png", 0, 0, "char_Nelayan"),
        ("sheet9-chars-farm-nature.png", 1, 0, "char_TukangBangunan"),
        ("sheet9-chars-farm-nature.png", 2, 0, "char_Preman"),
        ("sheet9-chars-farm-nature.png", 3, 0, "char_Dukun"),
    ]
    for fn, col, row, name in chars:
        cell = extract_cell(get_sheet(fn), col, row)
        save_sprite(fit_into_canvas(cell, CHAR_CANVAS, 40, 56, 58), name)

    # 6 Nusantara Folklore Ghosts
    ghosts = [
        ("sheet5-chars-ghosts-veh.png", 0, 1, "ghost_Pocong"),
        ("sheet5-chars-ghosts-veh.png", 1, 1, "ghost_Kuntilanak"),
        ("sheet6-ghosts-veh-ufo.png",   0, 0, "ghost_Genderuwo"),
        ("sheet6-ghosts-veh-ufo.png",   1, 0, "ghost_Tuyul"),
        ("sheet6-ghosts-veh-ufo.png",   2, 0, "ghost_WeweGombel"),
        ("sheet6-ghosts-veh-ufo.png",   3, 0, "ghost_Leak"),
    ]
    for fn, col, row, name in ghosts:
        cell = extract_cell(get_sheet(fn), col, row)
        save_sprite(fit_into_canvas(cell, GHOST_CANVAS, 54, 70, 70), name)

    # 4 Village Vehicles (save both left & right facing!)
    vehicles = [
        ("sheet5-chars-ghosts-veh.png", 2, 1, "veh_Angkot"),
        ("sheet5-chars-ghosts-veh.png", 3, 1, "veh_PikapSayur"),
        ("sheet6-ghosts-veh-ufo.png",   0, 1, "veh_MotorOjek"),
        ("sheet6-ghosts-veh-ufo.png",   1, 1, "veh_Becak"),
    ]
    for fn, col, row, name in vehicles:
        cell = extract_cell(get_sheet(fn), col, row)
        save_sprite(fit_into_canvas(cell, VEH_CANVAS, 70, 52, 52, flip_x=False), f"{name}_0")
        save_sprite(fit_into_canvas(cell, VEH_CANVAS, 70, 52, 52, flip_x=True),  f"{name}_1")

    # UFO Saucer & Spotted Cow
    ufo = extract_cell(get_sheet("sheet6-ghosts-veh-ufo.png"), 2, 1)
    save_sprite(fit_into_canvas(ufo, UFO_CANVAS, 92, 62, 62), "rare_Ufo")
    cow = extract_cell(get_sheet("sheet9-chars-farm-nature.png"), 0, 1)
    save_sprite(fit_into_canvas(cow, COW_CANVAS, 38, 30, 31), "rare_Cow")

    total = len(list(OUT.glob("*.png")))
    size_mb = sum(p.stat().st_size for p in OUT.glob("*.png")) / 1_048_576
    print(f"Sliced {total} transparent Rodin HD sprites into {OUT} ({size_mb:.2f} MB total)!")

if __name__ == "__main__":
    main()
