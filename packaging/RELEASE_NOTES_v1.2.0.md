# Sim Ndeso v1.2.0 — 4-Direction Keyframe Animations & Seamless Crops/Foliage

> **Created by Ariana Mischa Fadhila from Syubadubin Studios**  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

---

## Highlights (`v1.2.0`)

### 1. True 4-Direction Keyframe Animations & Exact Velocity Alignment
Every moving entity across the village now faces its exact isometric travel direction with hand-painted multi-frame keyframe animations (**282 embedded transparent HD sprites** generated via Rodin MCP GPT Image Flare):
- **All 10 Villager Professions (`4 directions × 4 walk keyframes` = 160 frames)**: *Petani, Kyai, Hansip, Perangkat Desa, Guru, Pedagang, Nelayan, Tukang Bangunan, Preman,* and *Dukun* smoothly walk in **SE (down-right), SW (down-left), NE (up-right), and NW (up-left)** with matching front & back stride cycles and calm idle poses when stopped.
- **All 6 Nusantara Folklore Spirits (`2 sides × 4 keyframes` = 48 frames)**: *Pocong* (synchronized 4-stage crouch → spring → midair apex → land hop cycle!), *Kuntilanak* & *Wewe Gombel* (billowing hair & shroud glide), *Leak* (blazing animated fire trail), *Genderuwo* (heavy lumbering stomp), and *Tuyul* (grounded gold-sack tiptoe sprint).
- **All 4 Indonesian Village Vehicles (`4 isometric directions` = 16 sprites)**: *Angkot, Pikap Sayur, Motor Ojek,* and *Becak* now feature dedicated front-left, front-right, rear-left, and rear-right isometric views driving in proper **Indonesian Left-Hand Traffic (LHD)** lanes with directional night headlights.
- **True Isometric Occlusion Depth-Sorting**: Zero-allocation `O(N)` per-diagonal depth buckets naturally interleave villagers, vehicles, and spirits behind and in front of houses, trees, and mosques.

### 2. Seamless 2:1 Isometric Crops & Base-Free Tropical Trees
- **Zero Stacking, Zero Dark Dirt Pedestals**: Regenerated *Sawah*, new golden harvest *Sawah Panen* patchwork mosaic, *Jagung*, *Singkong*, *Cabai*, *Bawang Merah*, and *Tebu* projected mathematically onto exact **2:1 (`128×64`) isometric footprints** with smooth grass-blending diamond rims.
- **Ground-Hugging Courts, Ponds & Pastures**: Aligned *Lapangan Bola, Lapangan Voli, Kolam Lele, Kolam Nila, Tambak, Empang,* and livestock pens cleanly onto the 2:1 tile grid.
- **Base-Free Isolated Trees & Wildflowers**: Replaced *Pohon Beringin* and 6 woodland groves (*Shade Tree, Coconut Palm, Forest Pair, Mango, Kamboja/Frangipani, Banana & Bamboo*, plus *Hibiscus* and softly feathered *Wildflower* patches) with base-free isolated foliage and soft elliptical ground contact shadows.

### 3. UI Polish & Automated Verification
- Adjusted default window height (`1360×748`) and bottom overlay alignment so the floating Pendopo HUD stays cleanly unclipped across all standard laptop displays.
- Added automated unit tests verifying 4-axis `IsoDirectionMath` and complete `EntitySpriteAtlas` 4-direction/4-frame loading (**14/14 passing, 0 warnings**).

---

## Downloads (Self-Contained — No .NET Runtime Required)

| Platform | File | Notes |
|---|---|---|
| **Windows (x64 Installer)** | `SimNdeso-1.2.0-win-x64-Setup.exe` | Inno Setup 6 installer with Start Menu & optional Desktop shortcut |
| **Windows (x64 Portable)** | `SimNdeso-1.2.0-win-x64-portable.zip` | Extract & run `SimNdeso.Desktop.exe` |
| **Linux (Debian / Ubuntu)** | `sim-ndeso_1.2.0_amd64.deb` | `sudo apt install ./sim-ndeso_1.2.0_amd64.deb` |
| **Linux (Universal)** | `SimNdeso-1.2.0-linux-x64.tar.gz` | Extract & run `./install.sh` |
| **macOS (Apple Silicon)** | `SimNdeso-1.2.0-osx-arm64.tar.gz` | Extract & run `Install Sim Ndeso.command` (native `.dmg` attached automatically by GitHub Actions) |
| **macOS (Intel x64)** | `SimNdeso-1.2.0-osx-x64.tar.gz` | Extract & run `Install Sim Ndeso.command` |
| **Checksums** | `SHA256SUMS.txt` | Verify with `sha256sum -c SHA256SUMS.txt` |
