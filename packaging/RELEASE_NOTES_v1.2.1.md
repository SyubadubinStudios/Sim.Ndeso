# Sim Ndeso v1.2.1 — Seamless Roads/Canals & Living Animated Water

> **Created by Ariana Mischa Fadhila from Syubadubin Studios**  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

---

## Highlights (`v1.2.1`)

### 1. Seamless Roads, Lanes, Bridges & Irrigation Canals (Zero Joint Seams!)
- Rebuilt auto-tile rasterization for **Jalan Aspal**, **Jalan Tanah**, **Saluran Irigasi**, and **Timber River Bridges** using exact flat-ended isometric polygon ribbons (`FillIsoArmRibbon`) clipped cleanly to the shared tile diamond borders.
- Eliminated the cream/white sidewalk, earth-verge, and stone-wall dividing arcs that previously appeared across every road and canal connection joint.

### 2. Living Animated Water Across the Entire Village
- **Kali Ndeso River (8 Seamless Downstream Frames)**: Pre-baked 4 spatial variants × 8 periodic caustic animation frames that flow continuously downstream (`NE → SW`) across tile boundaries with drifting white-cyan current streaks, bobbing lily pads with expanding water rings, swimming village ducks with animated V-wakes, darting fish shadows, and daytime specular glints.
- **Saluran Irigasi (4 Flowing Frames × 16 Auto-Tile Masks)**: Sparkling animated water currents glide continuously along every connected stone-lined irrigation channel.
- **Sawah, Fishponds & Floodwaters**: Flooded emerald rice paddies twinkle with subtle sunlit water glints, fishponds (*Kolam Lele, Kolam Nila, Tambak, Empang Pemancingan*) show expanding concentric ripple rings, and flood tiles shimmer dynamically.

### 3. Automated Quality Verification
- Added automated pixel-level verification in `EngineRenderTests.cs` confirming zero sidewalk/stone seams across connected joints and genuine multi-frame water animation (**15/15 tests passing, 0 warnings**).

---

## Downloads (Self-Contained — No .NET Runtime Required)

| Platform | File | Notes |
|---|---|---|
| **Windows (x64 Installer)** | `SimNdeso-1.2.1-win-x64-Setup.exe` | Inno Setup 6 installer with Start Menu & optional Desktop shortcut |
| **Windows (x64 Portable)** | `SimNdeso-1.2.1-win-x64-portable.zip` | Extract & run `SimNdeso.Desktop.exe` |
| **Linux (Debian / Ubuntu)** | `sim-ndeso_1.2.1_amd64.deb` | `sudo apt install ./sim-ndeso_1.2.1_amd64.deb` |
| **Linux (Universal)** | `SimNdeso-1.2.1-linux-x64.tar.gz` | Extract & run `./install.sh` |
| **macOS (Apple Silicon)** | `SimNdeso-1.2.1-osx-arm64.tar.gz` | Extract & run `Install Sim Ndeso.command` (native `.dmg` attached automatically by GitHub Actions) |
| **macOS (Intel x64)** | `SimNdeso-1.2.1-osx-x64.tar.gz` | Extract & run `Install Sim Ndeso.command` |
| **Checksums** | `SHA256SUMS.txt` | Verify with `sha256sum -c SHA256SUMS.txt` |
