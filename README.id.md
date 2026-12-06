<p align="center">
  <img src="src/SimNdeso.Desktop/Assets/simndeso-icon.png" width="128" alt="Lambang Sim Ndeso" />
</p>

<h1 align="center">Sim Ndeso</h1>

<p align="center">
  <b>City Builder 2D Isometrik Kampung Indonesia — Dibangun dengan .NET 10, Avalonia UI &amp; Blitz.Net</b><br/>
  <i>“Bangun kampung, hadapi takdir, kelola warga... dan jangan lupa, ada pocong di kuburan RW 04.”</i><br/><br/>
  <a href="README.md">🇬🇧 Read in English</a> ·
  <a href="https://github.com/SyubadubinStudios/Sim.Ndeso/releases/tag/v1.2.0">⬇️ Unduh v1.2.0</a> ·
  <a href="docs/gameplay-guide.id.md">📖 Panduan Bermain</a> ·
  <a href="docs/architecture.id.md">⚙️ Arsitektur Teknis</a> ·
  <a href="docs/marketing/SOCIAL-KIT.md">📣 Konten Sosmed</a>
</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4" />
  <img alt="Avalonia UI" src="https://img.shields.io/badge/Avalonia-11.3-DDA742" />
  <img alt="Blitz.Net" src="https://img.shields.io/badge/Blitz.Net-1.0.0-52AA6A" />
  <img alt="Platform" src="https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20%7C%20macOS-4CC3DE" />
  <img alt="Dwibahasa" src="https://img.shields.io/badge/Bahasa-ID%20%7C%20EN-56E3B8" />
  <img alt="Studio" src="https://img.shields.io/badge/Syubadubin%20Studios-Ariana%20Mischa%20Fadhila-DF5C3C" />
</p>

---

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

**Sim Ndeso** adalah game *city builder* 2D isometrik yang terinspirasi dari *SimCity 2000*, *Tropico*, *Banished*, *RimWorld*, dan *Stardew Valley*, berfokus pada pembangunan dan pengelolaan kampung khas Indonesia. Pemain berperan sebagai **Kepala Desa** yang harus menyeimbangkan ekonomi komoditas, budaya Nusantara, agama, keamanan ronda, pendidikan, politik **Pilkades**, gosip **Grup WA**, dan fenomena mistis di **Kuburan RW 04**.

![Banner Peluncuran Sim Ndeso](docs/marketing/01-promo-launch-banner.png)

---

## Unduh Installer Resmi (`v1.2.0`)

Semua paket bersifat *self-contained* — **tidak perlu menginstal .NET Runtime terlebih dahulu**! Unduh langsung dari [GitHub Releases (`v1.2.0`)](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/tag/v1.2.0):

| Platform | Installer / Paket | Cara Instalasi |
|---|---|---|
| **Windows (x64)** | [`SimNdeso-1.2.0-win-x64-Setup.exe`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/SimNdeso-1.2.0-win-x64-Setup.exe) | Klik dua kali installer (lengkap dengan shortcut Start Menu & Desktop) |
| **Windows Portable** | [`SimNdeso-1.2.0-win-x64-portable.zip`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/SimNdeso-1.2.0-win-x64-portable.zip) | Ekstrak ZIP lalu jalankan `SimNdeso.Desktop.exe` |
| **Linux (Debian / Ubuntu / Mint)** | [`sim-ndeso_1.2.0_amd64.deb`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/sim-ndeso_1.2.0_amd64.deb) | `sudo apt install ./sim-ndeso_1.2.0_amd64.deb` lalu jalankan `sim-ndeso` |
| **Linux (Universal)** | [`SimNdeso-1.2.0-linux-x64.tar.gz`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/SimNdeso-1.2.0-linux-x64.tar.gz) | Ekstrak lalu jalankan `./install.sh` |
| **macOS (Apple Silicon M1–M4)** | [`SimNdeso-1.2.0-osx-arm64.tar.gz`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/SimNdeso-1.2.0-osx-arm64.tar.gz) | Ekstrak & klik dua kali `Install Sim Ndeso.command` (atau salin `Sim Ndeso.app` ke Applications) |
| **macOS (Intel x64)** | [`SimNdeso-1.2.0-osx-x64.tar.gz`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/SimNdeso-1.2.0-osx-x64.tar.gz) | Ekstrak & klik dua kali `Install Sim Ndeso.command` (atau salin `Sim Ndeso.app` ke Applications) |
| **Checksum Verifikasi** | [`SHA256SUMS.txt`](https://github.com/SyubadubinStudios/Sim.Ndeso/releases/download/v1.2.0/SHA256SUMS.txt) | Verifikasi keutuhan berkas via `sha256sum -c SHA256SUMS.txt` |

---

## Galeri Tangkapan Layar Langsung

| Layar Utama & Pilihan Skenario | Suasana Siang Hari (*Desa Sukamaju*) |
|---|---|
| ![Layar Utama](docs/images/01-title-screen.png) | ![Desa Siang Hari](docs/images/02-village-daylight.png) |

| Malam Jumat Kliwon & Pocong RW 04 (Pencahayaan 2D Dinamis) | Overlay Wilayah RT/RW & Grafik Harga Komoditas |
|---|---|
| ![Malam Jumat Kliwon](docs/images/03-malam-jumat-kliwon.png) | ![Pasar & Overlay RT/RW](docs/images/04-market-rtrw-overlay.png) |

| Area Pertanian Seamless RW 02 & Lalu Lintas 4 Arah | Dialog Keputusan Kepala Desa |
|---|---|
| ![Sawah Seamless & Lalu Lintas 4 Arah](docs/images/07-farmland-traffic.png) | ![Dialog Keputusan](docs/images/06-decision-modal.png) |

| Mode Bahasa Inggris · Pilkades & UFO Penculik Ternak | |
|---|---|
| ![Pilkades & UFO](docs/images/05-pilkades-ufo-english.png) | |

---

## Konten Marketing Sosmed & Press Kit

Seluruh poster promosi (Instagram Feed, TikTok/Reels Story, Banner YouTube/X, Ensemble Tokoh Pilkades) dan **tangkapan layar in-game beranotasi** tersedia siap pakai di [`docs/marketing/`](docs/marketing/SOCIAL-KIT.md):

| Pulau Split Siang/Malam (Instagram Square) | Jajaran Tokoh Pilkades & Pocong RW 04 |
|---|---|
| ![Instagram Square](docs/marketing/02-promo-instagram-square.png) | ![Tokoh Pilkades](docs/marketing/04-promo-pilkades-cast.png) |

| In-Game Beranotasi: Malam Jumat Kliwon | In-Game Beranotasi: Ekonomi, Pilkades & UFO |
|---|---|
| ![In-Game Malam](docs/marketing/06-ingame-malam-jumat-kliwon.png) | ![In-Game Dual](docs/marketing/07-ingame-ekonomi-pilkades-ufo.png) |

Lihat seluruh 8 materi visual + draf caption siap posting di **[Social Media Marketing Kit (`SOCIAL-KIT.md`)](docs/marketing/SOCIAL-KIT.md)**.

---

## Fitur Utama

### 10 Kategori Zona & 48 Bangunan Khas Nusantara
- **Zona Pemukiman**: *Gubuk Bambu, Rumah Sederhana, Rumah Permanen, Rumah Mewah, Villa Pensiunan*
- **Zona Usaha**: *Warung Kopi, Kelontong, Warteg, Bengkel, Konter HP & WiFi, Toko Bangunan, Bakso & Mie Ayam*
- **Zona Pertanian**: *Sawah, Jagung, Singkong, Cabai, Bawang, Tebu*
- **Zona Peternakan**: *Sapi, Kambing, Kerbau, Ayam Kampung, Bebek*
- **Zona Perikanan**: *Empang Pemancingan, Kolam Lele, Kolam Nila, Tambak*
- **Zona Sosial & Pemerintahan**: *Kantor Kepala Desa (Joglo), Pos Kamling, Balai Warga, Lapangan Bola, Lapangan Voli, Alun-Alun*
- **Zona Pendidikan & Agama**: *Sekolah, Pesantren, Musholla, Masjid Agung, TPQ*
- **Zona Hiburan**: *Pasar Malam (Bianglala berputar aktif!), Organ Tunggal, Dangdutan*
- **Zona Abu-Abu**: *Sabung Ayam, Judi Ilegal, Lokalisasi* (kas cepat namun menggerus moral & rawan tawuran!)
- **Infrastruktur**: Auto-tile *Jalan Tanah*, *Jalan Aspal*, *Lampu Jalan PJU*, *Saluran Irigasi*, *Pohon Beringin*, serta situs keramat *Kuburan RW 04*.

### Simulasi Kampung yang Hidup & Saling Terhubung
- **Sistem Warga NPC**: Warga bernama khas Indonesia dengan 10 profesi (*Petani, Guru, Kyai, Pedagang, Nelayan, Tukang Bangunan, Preman, Dukun, Perangkat Desa, Hansip*), keluarga, pendidikan, kesehatan, kepercayaan, dan rutinitas jalan kaki di peta.
- **Sistem RT/RW**: 4 wilayah (*RW 01 Krajan*, *RW 02 Sawah Kulon*, *RW 03 Pasar Lor*, *RW 04 Kuburan Keramat*) masing-masing memantau kebutuhan jalan aspal, musholla/masjid, lapangan olahraga, saluran irigasi, dan lampu jalan.
- **Kalender Weton Jawa & Pencahayaan Dinamis**: Siklus pasaran *Legi, Pahing, Pon, Wage, Kliwon* — **Malam Jumat Kliwon** memunculkan kabut mistis dan penampakan yang diterangi `LightingSystem` & `BloomEffect` 2D Blitz.Net.
- **Sistem Mistis & Penangkal**: **Pocong, Kuntilanak, Genderuwo, Tuyul, Wewe Gombel,** dan **Leak** dapat diatasi dengan **Lampu Jalan**, **Pos Kamling**, **Masjid/Pesantren**, **Pengajian Akbar**, serta tombol darurat **Kentongan Ronda (`K`)**!
- **Budaya & Politik Pilkades**: Gelar *Karnaval 17 Agustus, Wayang Kulit, Pengajian, Hajatan, Pernikahan,* dan *Sunatan*; bersaing dengan kandidat *Ulama, Pengusaha, Aktivis,* dan *Birokrat* di ajang **Pilkades**.
- **Ekonomi Komoditas Dinamis**: Grafik **Sparkline** real-time untuk 8 komoditas (termasuk harga *Cabai Rawit* yang fluktuatif!) berdasarkan musim, cuaca, irigasi, dan permintaan pasar.
- **Fenomena Langka, Bencana & Gosip Grup WA**: Hadapi **UFO menculik ternak**, **Crop Circle**, **Alien Invasion**, banjir, gempa, erupsi, tawuran, audit korupsi, serta hoax Grup WA dengan keputusan interaktif.
- **5 Jalur End Game**: Kembangkan kampung menjadi **Desa Wisata**, **Desa Agropolitan**, **Desa Santri**, **Desa Industri**, atau **Smart Village**.
- **Audio Gamelan Pelog Prosedural**: Loop musik **Gamelan Pelog** stereo dan efek suara *Kentongan Bambu* yang disintesis langsung oleh `Blitz.Net.Audio` + `OpenAL`.
- **Antarmuka Dwibahasa (`ID` / `EN`)** & fitur Simpan/Muat desa (JSON).

---

## Membangun dari Kode Sumber

```bash
dotnet run --project src/SimNdeso.Desktop
dotnet test SimNdeso.slnx -c Release
python packaging/build_installers.py
```

---

## Dokumentasi Lengkap
- **Bahasa Indonesia**: [Panduan Bermain](docs/gameplay-guide.id.md) · [Arsitektur Teknis](docs/architecture.id.md) · [Konten Marketing Sosmed](docs/marketing/SOCIAL-KIT.md) · [Roadmap (PLAN.md)](PLAN.md) · [Progres (Progress.md)](Progress.md)
- **English**: [English README](README.md) · [Gameplay Guide](docs/gameplay-guide.md) · [Technical Architecture](docs/architecture.md)

---

## Kredit

**Sim Ndeso** dibuat oleh **Ariana Mischa Fadhila** dari **Syubadubin Studios**.  
Dibangun dengan **.NET 10**, **Avalonia UI**, dan **Blitz.Net**.
