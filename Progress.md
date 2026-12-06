# Sim Ndeso — Development Progress (`Progress.md`)

> **Developer**: Ariana Mischa Fadhila — **Syubadubin Studios**  
> **Stack**: .NET 10 · Avalonia UI · Blitz.Net (`Blitz.Net`, `Blitz.Net.Avalonia`, `Blitz.Net.Audio`, `Blitz.Net.Audio.OpenAL`)

---

## Overall Status

| Phase | Area | Status | Notes |
|---|---|---|---|
| 1 | Architecture, UI Design Tokens & Planning | ✅ Done | `PLAN.md` & `Progress.md` created; Pendopo Teak & Brass design system defined |
| 1b | 2D Art Assets (Rodin MCP / GPT Image Flare) | ✅ Done | Village crest icon, twilight hero diorama, Carik Desa portrait, Kuburan RW 04 folklore card |
| 2 | `.NET 10` Solution Scaffolding | ✅ Done | `SimNdeso.slnx`, `SimNdeso.Core`, `SimNdeso.Engine`, `SimNdeso.Desktop`, `SimNdeso.Tests` |
| 3 | `SimNdeso.Core` Simulation Engine | ✅ Done | 48 buildings, 10 zones, NPCs, RT/RW, Weton calendar, economy, Pilkades, spirits, UFOs, disasters, gossip, 5 end-game paths, JSON save/load |
| 4 | `SimNdeso.Engine` Isometric Renderer & Audio | ✅ Done | Pre-baked 64×84 isometric sprite atlas, frustum culling, Blitz.Net 2D `LightingSystem` & `PostProcessor`, particles, procedural Pelog Gamelan & Kentongan SFX |
| 5 | `SimNdeso.Desktop` Avalonia UI/UX | ✅ Done | Floating Double-Bezel Nusantara HUD, live minimap, sparklines, bilingual ID/EN, decision & about modals |
| 6 | Automated Tests & Visual QA | ✅ Done | 12/12 xUnit tests passing, 0 warnings/errors, visual polish pass verified via live screenshots |
| 7 | Screenshots & Bilingual Documentation | ✅ Done | 6 live screenshots captured + full EN & ID `README`, `architecture`, and `gameplay-guide` |

---

## Milestone Log

### 2026-12-06 — Full Solution Delivery & Visual Polish
- Verified `.NET 10` SDK and NuGet packages `Blitz.Net 1.0.0`, `Blitz.Net.Avalonia 1.0.0`, `Blitz.Net.Audio 1.0.0`, `Blitz.Net.Audio.OpenAL 1.0.0`.
- Generated 4 bespoke 2D game illustrations with Rodin MCP (`GenerateImageWithGptImageFlare`) stored in `assets/art/` and optimized desktop resources + `.ico` in `src/SimNdeso.Desktop/Assets/`.
- Implemented `SimNdeso.Core` with contiguous `TileData[]` map storage, `FrozenDictionary` 48-building catalog, 4 playable scenarios, 4 RW governance tracker, dynamic 8-commodity market, Javanese Weton calendar, Pilkades elections, 6 Nusantara mystical entities, UFO/Crop Circle/Alien rare phenomena, natural & social disasters, Grup WA rumor feed, and 5 end-game village paths.
- Implemented `SimNdeso.Engine` on `Blitz.Net` featuring pre-baked pixel-shaded isometric sprites, 16-state road & canal auto-tiling, frustum-culled depth-sorted rendering, live waving flags, spinning Pasar Malam Bianglala Ferris wheel, pooled 2D dynamic lighting & bloom, weather/firefly/confetti particles, and procedural Javanese Pelog Gamelan music & Kentongan SFX.
- Built `SimNdeso.Desktop` on Avalonia 11 hosting `BlitzView` with Pendopo Teak & Gamelan Brass Double-Bezel HUD, interactive minimap, commodity sparklines, full live `ID`/`EN` switching, and `--capture-screenshots` automation.
- Executed visual QA pass across all 6 live screenshots: tuned night lighting & bloom intensity for cinematic clarity, fixed DPI-aware screenshot capture, added full English header translations, and enabled modal heading wrapping.
- Verified `dotnet test SimNdeso.slnx` (12/12 passing, 0 warnings) and authored complete bilingual documentation (`README.md`, `README.id.md`, `docs/architecture*.md`, `docs/gameplay-guide*.md`).

### 2026-12-07 — Repository Migration, Social Marketing Kit & Cross-Platform Release `v1.0.0`
- Migrated full solution cleanly to `C:\experiment\syubadubin\Sim.Ndeso` (`github.com/SyubadubinStudios/Sim.Ndeso`).
- Generated 4 original social media marketing illustrations via Rodin MCP (`GenerateImageWithGptImageFlare`) and composed 8 ready-to-publish marketing visuals (including 4 annotated live in-game screenshots) in `docs/marketing/` + `docs/marketing/SOCIAL-KIT.md`.
- Built self-contained cross-platform installers for **Windows (`Setup.exe` via Inno Setup 6 + `portable.zip`)**, **Linux (`amd64.deb` + universal `.tar.gz`)**, and **macOS (`osx-arm64` & `osx-x64` `.app` bundles)** plus `SHA256SUMS.txt` and GitHub Actions workflow `.github/workflows/release.yml`.
- Updated `README.md` and `README.id.md` with direct release download links and marketing gallery previews.

### 2026-12-07 — `v1.1.0` Illustrated HD Graphics Upgrade & Title Menu Exit Button
- Added `⏻ Keluar Game / Exit Game` and `▶ Lanjutkan Desa / Resume Village` controls to `TitleOverlayView`.
- Upgraded isometric rendering to 2× HD (`128×64` seamless organic terrain variants, wildflowers, woodland canopies, coconut palms, swimming ducks, timber river bridges, zebra-crosswalked asphalt roads, cobblestone lanes, and 48 hand-inked `128×168` Nusantara structures with cast shadows).
- Created `EntitySpriteAtlas` with hand-inked animated sprites for all 10 villager professions, 6 Nusantara spirits, 4 road-cruising Indonesian vehicles (*Angkot, Motor Ojek, Pikap Sayur, Becak*), soaring bird flocks, and detailed UFO + spotted cow.
- Refreshed all live screenshots, social marketing cards, bilingual READMEs, and cross-platform `v1.1.0` installers.
- Generated 9 transparent 4×2 isometric sprite sheets via Rodin MCP (`GenerateImageWithGptImageFlare`) and sliced 77 hand-painted PNG sprites (`tools/slice_rodin_sprites.py`, 1.86 MB embedded in `SimNdeso.Engine`) covering every building, farm, forest canopy, 10 villager professions, 6 Nusantara spirits, 4 village vehicles, UFO saucer, and spotted cow.
- Visually verified all live screenshots & refreshed all 8 social media marketing cards in `docs/marketing/`.

### 2026-12-07 — `v1.2.0` 4-Direction Keyframe Animations, LHD Traffic & Seamless 2:1 Crops/Foliage
- Generated 16 transparent Rodin MCP (GPT Image Flare) animated sprite sheets and sliced **282 crisp HD sprites** (`2.54 MB` embedded in `SimNdeso.Engine`) with uniform per-sheet animation scaling and stray-speck removal (`tools/slice_rodin_sprites.py`):
  - **10/10 Villager Professions** (`Petani, Kyai, Hansip, PerangkatDesa, Guru, Pedagang, Nelayan, TukangBangunan, Preman, Dukun`): genuine **4 isometric directions (`SE/SW/NE/NW`) × 4 walk keyframes** (`160` sprites) locked to exact `IsoDirectionMath` screen velocity, with calm standing pose when idle.
  - **6/6 Nusantara Ghosts** (`Pocong, Kuntilanak, Genderuwo, Tuyul, WeweGombel, Leak`): genuine **4-frame keyframe animations × 2 horizontal sides** (`48` sprites), including synchronized 4-stage Pocong hop physics (crouch → launch → apex → land) and grounded Tuyul/Genderuwo stride.
  - **4/4 Indonesian Vehicles** (`Angkot, PikapSayur, MotorOjek, Becak`): genuine **4 isometric directions (`SE/SW/NW/NE`)** with front & rear views, Indonesian **Left-Hand Traffic (LHD)** lane offsets so opposing vehicles pass cleanly without collisions, and directional night headlights.
  - **Zero-Allocation Isometric Depth-Sorting**: Per-diagonal `O(N)` entity buckets interleave vehicles, villagers, and spirits cleanly behind/in front of village roofs and landmarks.
- **Seamless Crops, Ground Tiles & Base-Free Trees**:
  - Replaced all crop tiles (`Sawah`, new golden `SawahPanen` patchwork variant, `Jagung`, `Singkong`, `Cabai`, `Bawang`, `Tebu`) and projected all ground-hugging sports courts/ponds/pastures mathematically to exact **2:1 (`128×64`) isometric footprints** with smooth feathered rims — completely eliminating tile stacking and dark cliff borders.
  - Replaced `PohonBeringin`, 6 woodland `forest_0..5` groves, and `deco_Hibiscus` with **base-free isolated trees** + soft elliptical contact shadows and organically feathered `deco_Wildflowers` meadow patches.
- Verified `14/14` passing xUnit tests (`0` warnings/errors), visually inspected all 7 refreshed live screenshots (including `07-farmland-traffic.png`), refreshed social marketing cards, and published cross-platform `v1.2.0` installers.

### 2026-12-07 — `v1.2.1` Seamless Auto-Tiled Roads/Canals & Living Animated Water
- Replaced round-capped `DrawLine` road/canal arm rasterization in `SpriteAtlasBuilder.cs` with mathematically exact flat-ended isometric ribbon quads (`FillIsoArmRibbon` / `FillIsoArmSegment`), eliminating all white sidewalk/verge/stone dividing arcs across `Jalan Aspal`, `Jalan Tanah`, `Saluran Irigasi`, and timber river bridges (`BridgeEW`/`BridgeNS`).
- Added living water animations across the entire village:
  - **Kali Ndeso River**: 4 spatial variants × **8 seamless periodic caustic frames** flowing downstream (`NE → SW`) across tile borders without seams, with drifting current streaks, gently bobbing lily pads & ducks, animated wake/ripples, darting fish silhouette, and daytime sunlit glints.
  - **Saluran Irigasi**: **4 animated flowing water frames** per 4-bit auto-tile connection mask (`16 × 4`) gliding along connected irrigation channels.
  - **Sawah, Fishponds & Flooded Tiles**: Live animated sunlight glints on flooded emerald rice terraces, expanding concentric ripple rings on `Kolam Lele`, `Kolam Nila`, `Tambak`, and `Empang Pemancingan`, and flowing ripples on flooded tiles.
- Verified `15/15` xUnit tests passing (`0` warnings/errors), visually audited all refreshed screenshots & marketing cards, and published `v1.2.1` cross-platform installers.
