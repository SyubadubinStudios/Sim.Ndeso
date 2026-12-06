"""
Generates high-craft social media marketing posters & annotated in-game screenshot cards
for Sim Ndeso (Syubadubin Studios) using Pillow + Rodin MCP artworks + live screenshots.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(r"C:\experiment\syubadubin\Sim.Ndeso")
MKT = ROOT / "docs" / "marketing"
ART = ROOT / "assets" / "art"
IMG = ROOT / "docs" / "images"
ICON_PATH = ROOT / "src" / "SimNdeso.Desktop" / "Assets" / "simndeso-icon.png"

# Nusantara Pendopo Teak & Gamelan Brass Palette
TEAK_VOID = (17, 13, 10)
TEAK_OUTER = (28, 21, 16)
TEAK_SURFACE = (38, 29, 22)
TEAK_RIM = (78, 60, 44)
BRASS = (221, 167, 66)
BRASS_BRIGHT = (246, 208, 118)
PADDY = (82, 170, 106)
JADE = (86, 227, 184)
CRIMSON = (223, 92, 60)
LONTAR = (245, 236, 221)
LONTAR_SUB = (198, 182, 160)

def load_font(candidates, size):
    for name in candidates:
        p = Path(r"C:\Windows\Fonts") / name
        if p.exists():
            try:
                return ImageFont.truetype(str(p), size)
            except Exception:
                pass
    return ImageFont.load_default()

def f_display(size):
    return load_font(["georgiab.ttf", "cambriab.ttf", "SitkaVF.ttf", "bahnschrift.ttf"], size)

def f_italic(size):
    return load_font(["georgiai.ttf", "cambriai.ttf", "georgia.ttf"], size)

def f_body(size):
    return load_font(["bahnschrift.ttf", "segoeuib.ttf", "segoeui.ttf"], size)

def f_mono(size):
    return load_font(["CascadiaMono.ttf", "consolab.ttf", "consola.ttf"], size)

def fit_cover(im: Image.Image, target_w: int, target_h: int) -> Image.Image:
    src_ratio = im.width / im.height
    dst_ratio = target_w / target_h
    if src_ratio > dst_ratio:
        new_h = target_h
        new_w = int(target_h * src_ratio)
    else:
        new_w = target_w
        new_h = int(target_w / src_ratio)
    resized = im.resize((new_w, new_h), Image.Resampling.LANCZOS)
    left = (new_w - target_w) // 2
    top = (new_h - target_h) // 2
    return resized.crop((left, top, left + target_w, top + target_h))

def add_gradient_band(base: Image.Image, y0: int, y1: int, color=(15, 11, 8), max_alpha=225, reverse=False):
    overlay = Image.new("RGBA", base.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    span = max(1, y1 - y0)
    for y in range(max(0, y0), min(base.height, y1)):
        t = (y - y0) / span
        if reverse:
            t = 1.0 - t
        a = int(max_alpha * (t ** 1.35))
        draw.line([(0, y), (base.width, y)], fill=(*color, a))
    return Image.alpha_composite(base, overlay)

def paste_circular_crest(base: Image.Image, x: int, y: int, size: int):
    icon = Image.open(ICON_PATH).convert("RGBA").resize((size, size), Image.Resampling.LANCZOS)
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, size - 1, size - 1), fill=255)
    # Brass rim
    d = ImageDraw.Draw(base)
    d.ellipse((x - 3, y - 3, x + size + 3, y + size + 3), fill=(*BRASS, 255))
    base.paste(icon, (x, y), mask)

def draw_pill(draw: ImageDraw.ImageDraw, x: int, y: int, text: str, font, bg, border, fg, px=16, py=8):
    bbox = draw.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    w, h = tw + px * 2, th + py * 2
    draw.rounded_rectangle((x, y, x + w, y + h), radius=h // 2, fill=bg, outline=border, width=2)
    draw.text((x + px, y + py - bbox[1]), text, font=font, fill=fg)
    return w, h

def draw_double_bezel_frame(base: Image.Image, box, outer_r=22, rim=BRASS):
    x0, y0, x1, y1 = box
    d = ImageDraw.Draw(base)
    d.rounded_rectangle((x0, y0, x1, y1), radius=outer_r, fill=(*TEAK_OUTER, 240), outline=(*rim, 220), width=2)
    d.rounded_rectangle((x0 + 6, y0 + 6, x1 - 6, y1 - 6), radius=outer_r - 4, fill=(*TEAK_SURFACE, 248), outline=(*TEAK_RIM, 180), width=1)

def draw_callout_chip(draw: ImageDraw.ImageDraw, x: int, y: int, w: int, h: int, num: str, title: str, desc: str, accent=BRASS):
    draw.rounded_rectangle((x, y, x + w, y + h), radius=14, fill=(*TEAK_SURFACE, 245), outline=(*accent, 210), width=2)
    # Accent circular badge
    draw.ellipse((x + 12, y + 14, x + 44, y + 46), fill=(*accent, 255))
    nf = f_mono(16)
    nb = draw.textbbox((0, 0), num, font=nf)
    draw.text((x + 28 - (nb[2] - nb[0]) // 2, y + 30 - (nb[3] - nb[1]) // 2 - nb[1]), num, font=nf, fill=TEAK_VOID)
    draw.text((x + 56, y + 12), title, font=f_body(18), fill=LONTAR)
    draw.text((x + 56, y + 37), desc, font=f_body(13), fill=LONTAR_SUB)

def fit_contain(im: Image.Image, target_w: int, target_h: int, bg=(17, 13, 10, 255)) -> Image.Image:
    scale = min(target_w / im.width, target_h / im.height)
    nw, nh = max(1, int(im.width * scale)), max(1, int(im.height * scale))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
    out = Image.new("RGBA", (target_w, target_h), bg)
    out.paste(resized, ((target_w - nw) // 2, (target_h - nh) // 2), resized)
    return out

def raw_art(name: str) -> Path:
    return ART / name if (ART / name).exists() else MKT / name

# ==================== 1. PROMO LAUNCH BANNER (1600x900) ====================
def build_launch_banner():
    raw = Image.open(raw_art("raw-launch-banner.png")).convert("RGBA")
    canvas = fit_cover(raw, 1600, 900)
    canvas = add_gradient_band(canvas, 0, 260, TEAK_VOID, 195, reverse=True)
    canvas = add_gradient_band(canvas, 500, 900, TEAK_VOID, 245, reverse=False)
    d = ImageDraw.Draw(canvas)

    # Top pill bar
    draw_pill(d, 48, 36, "FREE & OPEN-SOURCE · WINDOWS · LINUX · MACOS", f_mono(15), (*TEAK_OUTER, 220), (*BRASS, 220), BRASS_BRIGHT, 18, 9)
    draw_pill(d, 1185, 36, ".NET 10 + AVALONIA + BLITZ.NET", f_mono(15), (*TEAK_OUTER, 220), (*JADE, 210), JADE, 18, 9)

    # Bottom hero typography + crest
    paste_circular_crest(canvas, 50, 680, 148)
    d.text((228, 668), "SYUBADUBIN STUDIOS PRESENTS", font=f_mono(17), fill=BRASS_BRIGHT)
    d.text((225, 692), "SIM NDESO", font=f_display(76), fill=LONTAR)
    d.text((228, 778), "“Bangun kampung, hadapi takdir, kelola warga... dan jangan lupa, ada pocong di kuburan RW 04!”", font=f_italic(22), fill=BRASS_BRIGHT)
    d.text((228, 818), "2D Isometric Indonesian Village City Builder  ·  48 Bangunan Nusantara  ·  Pilkades  ·  Gamelan Prosedural", font=f_body(18), fill=LONTAR_SUB)
    d.text((228, 852), "Created by Ariana Mischa Fadhila — Syubadubin Studios  |  github.com/SyubadubinStudios/Sim.Ndeso", font=f_mono(14), fill=JADE)

    canvas.convert("RGB").save(MKT / "01-promo-launch-banner.png", optimize=True)

# ==================== 2. INSTAGRAM SQUARE (1080x1080) ====================
def build_instagram_square():
    raw = Image.open(raw_art("raw-instagram-square.png")).convert("RGBA")
    canvas = fit_cover(raw, 1080, 1080)
    canvas = add_gradient_band(canvas, 0, 220, TEAK_VOID, 215, reverse=True)
    canvas = add_gradient_band(canvas, 760, 1080, TEAK_VOID, 245, reverse=False)
    d = ImageDraw.Draw(canvas)

    # Top title
    paste_circular_crest(canvas, 44, 34, 88)
    d.text((152, 34), "INDONESIAN 2D ISOMETRIC CITY BUILDER", font=f_mono(15), fill=BRASS_BRIGHT)
    d.text((150, 54), "SIM NDESO", font=f_display(54), fill=LONTAR)
    draw_pill(d, 790, 52, "v1.1.0 HD RELEASE", f_mono(15), (*BRASS, 255), (*BRASS_BRIGHT, 255), TEAK_VOID, 16, 10)

    # Split callouts (clean typographic markers, zero missing emoji boxes)
    draw_pill(d, 44, 792, "SIANG · SAWAH, WARUNG & PILKADES", f_mono(14), (*TEAK_OUTER, 235), (*BRASS, 220), BRASS_BRIGHT, 16, 9)
    draw_pill(d, 546, 792, "MALAM KLIWON · POCONG RW 04 & UFO!", f_mono(14), (*TEAK_OUTER, 235), (*JADE, 220), JADE, 16, 9)

    d.text((48, 854), "“Bangun kampung, hadapi takdir, kelola warga...", font=f_italic(25), fill=LONTAR)
    d.text((48, 888), "dan jangan lupa, ada pocong di kuburan RW 04.”", font=f_italic(25), fill=BRASS_BRIGHT)

    # Footer bar
    d.rounded_rectangle((44, 948, 1036, 1036), radius=18, fill=(*TEAK_OUTER, 235), outline=(*BRASS, 200), width=2)
    d.text((68, 964), "WINDOWS · LINUX · MACOS  |  GRATIS DI GITHUB RELEASES", font=f_mono(16), fill=LONTAR)
    d.text((68, 996), "Dibuat oleh Ariana Mischa Fadhila — Syubadubin Studios  (.NET 10 + Avalonia + Blitz.Net)", font=f_body(16), fill=LONTAR_SUB)

    canvas.convert("RGB").save(MKT / "02-promo-instagram-square.png", optimize=True)

# ==================== 3. TIKTOK / REELS / STORY (1080x1920) ====================
def build_vertical_story():
    raw = Image.open(raw_art("raw-story-vertical.png")).convert("RGBA")
    canvas = fit_cover(raw, 1080, 1920)
    canvas = add_gradient_band(canvas, 0, 440, TEAK_VOID, 235, reverse=True)
    canvas = add_gradient_band(canvas, 1380, 1920, TEAK_VOID, 250, reverse=False)
    d = ImageDraw.Draw(canvas)

    # Top centered crest & poster title
    paste_circular_crest(canvas, (1080 - 128) // 2, 56, 128)
    t1 = "SYUBADUBIN STUDIOS"
    b1 = d.textbbox((0, 0), t1, font=f_mono(18))
    d.text(((1080 - (b1[2] - b1[0])) // 2, 206), t1, font=f_mono(18), fill=BRASS_BRIGHT)

    t2 = "SIM NDESO"
    b2 = d.textbbox((0, 0), t2, font=f_display(86))
    d.text(((1080 - (b2[2] - b2[0])) // 2, 232), t2, font=f_display(86), fill=LONTAR)

    t3 = "CITY BUILDER KAMPUNG INDONESIA"
    b3 = d.textbbox((0, 0), t3, font=f_body(24))
    d.text(((1080 - (b3[2] - b3[0])) // 2, 336), t3, font=f_body(24), fill=JADE)

    # Bottom promo panel
    draw_double_bezel_frame(canvas, (52, 1480, 1028, 1852), outer_r=26, rim=BRASS)
    d = ImageDraw.Draw(canvas)
    d.text((88, 1512), "SIAP JADI KEPALA DESA?", font=f_display(38), fill=BRASS_BRIGHT)
    d.text((88, 1566), "• 48 Bangunan Khas Kampung & 4 Wilayah RT/RW", font=f_body(22), fill=LONTAR)
    d.text((88, 1604), "• Pasar Cabai Rawit, Pilkades & Gosip Grup WA", font=f_body(22), fill=LONTAR)
    d.text((88, 1642), "• Malam Jumat Kliwon: Pocong, Kuntilanak & UFO!", font=f_body(22), fill=JADE)
    d.text((88, 1680), "• Musik Gamelan Pelog & Kentongan Prosedural", font=f_body(22), fill=LONTAR)

    draw_pill(d, 88, 1738, "DOWNLOAD GRATIS v1.1.0 — WINDOWS / LINUX / MACOS", f_mono(18), (*BRASS, 255), (*BRASS_BRIGHT, 255), TEAK_VOID, 22, 12)
    d.text((88, 1802), "Ariana Mischa Fadhila · Syubadubin Studios  |  github.com/SyubadubinStudios/Sim.Ndeso", font=f_mono(14), fill=LONTAR_SUB)

    canvas.convert("RGB").save(MKT / "03-promo-reels-story.png", optimize=True)

# ==================== 4. CHARACTERS & PILKADES CAST (1600x900) ====================
def build_characters_banner():
    raw = Image.open(raw_art("raw-characters-pilkades.png")).convert("RGBA")
    canvas = fit_cover(raw, 1600, 900)
    canvas = add_gradient_band(canvas, 0, 210, TEAK_VOID, 210, reverse=True)
    canvas = add_gradient_band(canvas, 610, 900, TEAK_VOID, 245, reverse=False)
    d = ImageDraw.Draw(canvas)

    d.text((52, 30), "SISTEM POLITIK PILKADES & TOKOH DESA", font=f_mono(16), fill=BRASS_BRIGHT)
    d.text((50, 52), "MENANGKAN HATI WARGA... ATAU KENA GOSIP GRUP WA!", font=f_display(40), fill=LONTAR)

    # Character badges along bottom aligned with the 5 cast + Pocong
    cast = [
        (52, "Pak Carik", "Sekretaris Desa", BRASS),
        (312, "K.H. Mansyur", "Kandidat Ulama", PADDY),
        (586, "H. Juragan", "Kandidat Pengusaha", (235, 152, 56)),
        (868, "Mbak Ratna", "Kandidat Aktivis", (82, 196, 223)),
        (1140, "Bang Udin", "Satgas Ronda", PADDY),
        (1375, "Pocong", "Warga RW 04", JADE),
    ]
    for x, name, role, col in cast:
        w = 210 if name != "Pocong" else 185
        d.rounded_rectangle((x, 738, x + w, 816), radius=14, fill=(*TEAK_OUTER, 238), outline=(*col, 230), width=2)
        d.text((x + 14, 748), name, font=f_display(21), fill=LONTAR)
        d.text((x + 14, 780), role, font=f_mono(13), fill=col)

    d.text((52, 846), "SIM NDESO  ·  Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios  ·  Windows / Linux / macOS", font=f_mono(15), fill=LONTAR_SUB)
    canvas.convert("RGB").save(MKT / "04-promo-pilkades-cast.png", optimize=True)

# ==================== 5-8. ANNOTATED IN-GAME SCREENSHOT MARKETING CARDS ====================
def build_annotated_ingame(src_name: str, out_name: str, eyebrow: str, headline: str, subtitle: str, callouts: list, rim=BRASS):
    canvas = Image.new("RGBA", (1600, 1020), (*TEAK_VOID, 255))
    d = ImageDraw.Draw(canvas)

    # Subtle ambient brass radial glow header strip
    d.rectangle((0, 0, 1600, 134), fill=(*TEAK_OUTER, 255))
    d.line([(0, 134), (1600, 134)], fill=(*rim, 180), width=2)

    paste_circular_crest(canvas, 36, 24, 84)
    d.text((142, 22), eyebrow, font=f_mono(15), fill=rim)
    d.text((140, 46), headline, font=f_display(31), fill=LONTAR)
    d.text((142, 92), subtitle, font=f_body(16), fill=LONTAR_SUB)
    draw_pill(d, 1368, 16, "IN-GAME CAPTURE", f_mono(13), (*TEAK_SURFACE, 255), (*rim, 230), rim, 15, 7)

    # Double-Bezel Screenshot Frame (16:9 exact fit_contain -> zero HUD cropping!)
    frame_box = (176, 148, 1424, 844)
    draw_double_bezel_frame(canvas, frame_box, outer_r=20, rim=rim)
    shot = Image.open(IMG / src_name).convert("RGBA")
    inner_w, inner_h = 1424 - 176 - 20, 844 - 148 - 20
    shot_fit = fit_contain(shot, inner_w, inner_h, bg=(*TEAK_VOID, 255))
    mask = Image.new("L", (inner_w, inner_h), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, inner_w - 1, inner_h - 1), radius=12, fill=255)
    canvas.paste(shot_fit, (186, 158), mask)

    # Bottom 4 Annotated Feature Callout Cards
    d = ImageDraw.Draw(canvas)
    card_w = 366
    gap = 20
    start_x = 36
    for idx, (title, desc, accent) in enumerate(callouts):
        cx = start_x + idx * (card_w + gap)
        draw_callout_chip(d, cx, 858, card_w, 92, f"0{idx + 1}", title, desc, accent)

    # Footer attribution line
    d.text((38, 972), "SIM NDESO — Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios", font=f_mono(14), fill=BRASS_BRIGHT)
    r_txt = ".NET 10 · Avalonia UI · Blitz.Net  |  github.com/SyubadubinStudios/Sim.Ndeso"
    rb = d.textbbox((0, 0), r_txt, font=f_mono(14))
    d.text((1562 - (rb[2] - rb[0]), 972), r_txt, font=f_mono(14), fill=LONTAR_SUB)

    canvas.convert("RGB").save(MKT / out_name, optimize=True)

def build_dual_ingame():
    canvas = Image.new("RGBA", (1600, 1020), (*TEAK_VOID, 255))
    d = ImageDraw.Draw(canvas)
    d.rectangle((0, 0, 1600, 134), fill=(*TEAK_OUTER, 255))
    d.line([(0, 134), (1600, 134)], fill=(*BRASS, 180), width=2)

    paste_circular_crest(canvas, 36, 24, 84)
    d.text((142, 22), "IN-GAME FEATURE SHOWCASE  ·  EKONOMI, POLITIK & FENOMENA LANGKA", font=f_mono(15), fill=BRASS_BRIGHT)
    d.text((140, 44), "PASAR CABAI RAWIT, PILKADES & UFO PENCULIK TERNAK!", font=f_display(35), fill=LONTAR)
    d.text((142, 92), "Simulasi penuh dwibahasa (Indonesia & English) lengkap dengan overlay data RT/RW dan grafik harga komoditas.", font=f_body(16), fill=LONTAR_SUB)

    # Left & Right framed live captures (uncropped full HUD via fit_contain!)
    for box, src, caption, col in [
        ((36, 176, 788, 668), "04-market-rtrw-overlay.png", "Overlay RT/RW & Grafik Sparkline Pasar Komoditas (Mode ID)", BRASS),
        ((812, 176, 1564, 668), "05-pilkades-ufo-english.png", "Pilkades Election Polling & UFO Cattle Abduction (Mode EN)", JADE),
    ]:
        draw_double_bezel_frame(canvas, box, outer_r=18, rim=col)
        iw, ih = box[2] - box[0] - 20, box[3] - box[1] - 58
        im = fit_contain(Image.open(IMG / src).convert("RGBA"), iw, ih, bg=(*TEAK_VOID, 255))
        mask = Image.new("L", (iw, ih), 0)
        ImageDraw.Draw(mask).rounded_rectangle((0, 0, iw - 1, ih - 1), radius=10, fill=255)
        canvas.paste(im, (box[0] + 10, box[1] + 10), mask)
        d = ImageDraw.Draw(canvas)
        d.text((box[0] + 16, box[3] - 38), caption, font=f_mono(14), fill=col)

    callouts = [
        ("8 Komoditas Dinamis", "Harga Cabai & Beras berubah ikut musim", BRASS),
        ("4 Wilayah RT/RW", "Penuhi aspal, musholla, irigasi & lampu", PADDY),
        ("Survei Pilkades", "Kampanye blusukan vs 4 kandidat desa", (235, 152, 56)),
        ("UFO & Crop Circle", "Sinar traktor hijau & mode dwibahasa", JADE),
    ]
    for idx, (t, desc, col) in enumerate(callouts):
        draw_callout_chip(d, 36 + idx * 386, 720, 366, 108, f"0{idx + 1}", t, desc, col)

    # Extra explanatory banner for dual showcase
    d.rounded_rectangle((36, 850, 1564, 922), radius=14, fill=(*TEAK_SURFACE, 240), outline=(*TEAK_RIM, 200), width=1)
    d.text((58, 864), "FITUR LENGKAP:  48 Bangunan Nusantara  ·  6 Makhluk Mistis  ·  6 Event Budaya  ·  5 Jalur End Game  ·  Gamelan Pelog Prosedural  ·  Simpan/Muat JSON", font=f_body(18), fill=LONTAR)
    d.text((58, 892), "FULL FEATURE SET:  48 Nusantara Structures  ·  6 Folklore Spirits  ·  6 Cultural Events  ·  5 End-Game Paths  ·  Procedural Gamelan Audio  ·  JSON Save/Load", font=f_mono(12), fill=LONTAR_SUB)

    d.text((38, 956), "SIM NDESO — Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios", font=f_mono(15), fill=BRASS_BRIGHT)
    r_txt = "Windows · Linux · macOS  |  github.com/SyubadubinStudios/Sim.Ndeso"
    rb = d.textbbox((0, 0), r_txt, font=f_mono(15))
    d.text((1562 - (rb[2] - rb[0]), 956), r_txt, font=f_mono(15), fill=LONTAR_SUB)

    canvas.convert("RGB").save(MKT / "07-ingame-ekonomi-pilkades-ufo.png", optimize=True)

if __name__ == "__main__":
    MKT.mkdir(parents=True, exist_ok=True)
    build_launch_banner()
    build_instagram_square()
    build_vertical_story()
    build_characters_banner()
    build_annotated_ingame(
        "02-village-daylight.png",
        "05-ingame-kampung-daylight.png",
        "IN-GAME SCREENSHOT  ·  DESA SUKAMAJU (SIANG HARI)",
        "48 BANGUNAN KHAS NUSANTARA & 10 ZONA KAMPUNG",
        "Dari Gubuk Bambu, Warung Kopi, Sawah Terasering, Masjid Agung hingga Pasar Malam dengan Bianglala berputar!",
        [
            ("Kantor Desa Joglo", "Bendera Merah-Putih berkibar hidup", BRASS),
            ("Auto-Tile Jalan & Air", "Jalan aspal & saluran irigasi nyambung", PADDY),
            ("Warga NPC & Profesi", "Petani caping, Kyai, Hansip & pedagang", (82, 196, 223)),
            ("Minimap & 6 Overlay", "Pantau nilai lahan, RT/RW & keamanan", BRASS_BRIGHT),
        ],
        rim=BRASS,
    )
    build_annotated_ingame(
        "03-malam-jumat-kliwon.png",
        "06-ingame-malam-jumat-kliwon.png",
        "IN-GAME SCREENSHOT  ·  MALAM JUMAT KLIWON DI KUBURAN RW 04",
        "PENCAHAYAAN 2D DINAMIS & RONDA MENGHADAPI POCONG!",
        "Saat Kalender Weton menyentuh Jumat Kliwon, Pocong, Kuntilanak & Leak Api bermunculan — bunyikan Kentongan!",
        [
            ("Kalender Weton Jawa", "Legi, Pahing, Pon, Wage & Jumat Kliwon", JADE),
            ("6 Makhluk Mistis", "Pocong, Kuntilanak, Genderuwo, Tuyul, Leak", JADE),
            ("Kentongan Ronda (K)", "Kerahkan Hansip & gelombang suara emas", BRASS),
            ("Lampu PJU & Pengajian", "Cahaya 2D dinamis & doa usir gangguan", PADDY),
        ],
        rim=JADE,
    )
    build_dual_ingame()
    build_annotated_ingame(
        "06-decision-modal.png",
        "08-ingame-keputusan-takdir.png",
        "IN-GAME SCREENSHOT  ·  GRUP WA WARGA & DILEMA TAKDIR DESA",
        "HOAX WHATSAPP, AUDIT KORUPSI & KEPUTUSAN KEPALA DESA",
        "Setiap gosip dan krisis sosial menuntut kebijakan tegas Kepala Desa — jaga moral, kas desa, dan suara warga!",
        [
            ("Ilustrasi Folklore 2D", "Karya visual Nusantara eksklusif Rodin", JADE),
            ("Pilihan Berdampak", "Ubah kas desa, moral, keamanan & vote", BRASS),
            ("Feed Grup WA Warga", "Gosip live tiap RT dengan tombol Klarifikasi", PADDY),
            ("5 Jalur End Game", "Wisata, Agropolitan, Santri, Industri, Smart", (82, 196, 223)),
        ],
        rim=JADE,
    )
    print("Generated all 8 social media marketing graphics successfully!")
