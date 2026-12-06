# Sim Ndeso `v1.0.0` — Initial Public Release

> *“Bangun kampung, hadapi takdir, kelola warga... dan jangan lupa, ada pocong di kuburan RW 04.”*  
> **Created by Ariana Mischa Fadhila from Syubadubin Studios**  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

---

## Highlights

- **48 Authentic Nusantara Structures across 10 Zones**: Housing (*Gubuk Bambu → Villa Pensiunan*), Commerce (*Warung Kopi, Warteg, Kelontong, Bengkel, Konter HP & WiFi, Toko Bangunan, Bakso & Mie Ayam*), Agriculture (*Sawah, Jagung, Singkong, Cabai, Bawang, Tebu*), Livestock, Fisheries, Civic (*Kantor Kepala Desa Joglo, Pos Kamling, Balai Warga, Alun-Alun*), Faith & Education (*Masjid Agung, Pesantren, Musholla, TPQ, Sekolah*), Entertainment (*Pasar Malam with spinning Bianglala, Organ Tunggal, Dangdutan*), Grey Zones, and auto-tiled Roads & Irrigation Canals.
- **Deep Village Simulation (`.NET 10`)**: 4 RT/RW districts, named villagers with 10 professions, dynamic 8-commodity market with live Sparklines, **Pilkades** village elections, 6 cultural events (*Karnaval 17 Agustus, Wayang Kulit, Pengajian Akbar*, etc.), **Grup WA Warga** gossip feed, interactive Kepala Desa decision dilemmas, and 5 End-Game Village Paths.
- **Javanese Weton Calendar & Nusantara Folklore (`Blitz.Net`)**: Experience **Malam Jumat Kliwon** with 2D dynamic lighting & bloom, roaming *Pocong, Kuntilanak, Genderuwo, Tuyul, Wewe Gombel,* and *Leak* around Kuburan RW 04 — plus **UFO cattle abductions**, **Crop Circles**, and natural/social disasters. Strike **Kentongan (`K`)** to rally Ronda patrols!
- **Procedural Pelog Gamelan Audio (`Blitz.Net.Audio` + OpenAL)**: Real-time synthesized Javanese Pelog Gamelan ambient loop & bamboo Kentongan SFX.
- **Live Bilingual UI (`ID` / `EN`)** & JSON Save/Load persistence.

---

## Platform Installers (Self-Contained — No .NET Runtime Required)

| Platform | File | Install Instructions |
|---|---|---|
| **Windows (x64)** | `SimNdeso-1.0.0-win-x64-Setup.exe` | Run installer wizard (Start Menu + optional Desktop shortcut + Uninstaller) |
| **Windows Portable** | `SimNdeso-1.0.0-win-x64-portable.zip` | Unzip and launch `SimNdeso.Desktop.exe` |
| **Linux (Debian / Ubuntu / Mint)** | `sim-ndeso_1.0.0_amd64.deb` | `sudo apt install ./sim-ndeso_1.0.0_amd64.deb` then run `sim-ndeso` |
| **Linux (Universal)** | `SimNdeso-1.0.0-linux-x64.tar.gz` | Extract and run `./install.sh` |
| **macOS Apple Silicon (M1–M4)** | `SimNdeso-1.0.0-osx-arm64.tar.gz` | Extract and run `Install Sim Ndeso.command` (installs `Sim Ndeso.app` to `/Applications`) |
| **macOS Intel (x64)** | `SimNdeso-1.0.0-osx-x64.tar.gz` | Extract and run `Install Sim Ndeso.command` (installs `Sim Ndeso.app` to `/Applications`) |
| **Checksums** | `SHA256SUMS.txt` | Verify file integrity with `sha256sum -c SHA256SUMS.txt` |

---

## Verification

- All 12 automated simulation & headless rendering unit tests pass (`dotnet test SimNdeso.slnx -c Release`).
- Social media marketing kit & annotated in-game screenshots included in `docs/marketing/`.
