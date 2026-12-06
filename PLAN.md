# Sim Ndeso — Development Roadmap (`PLAN.md`)

> *"Bangun kampung, hadapi takdir, kelola warga... dan jangan lupa, ada pocong di kuburan RW 04."*  
> **Created by Ariana Mischa Fadhila from Syubadubin Studios**

---

## 1. Vision & Architecture

**Sim Ndeso** is a 2D isometric Indonesian village city-builder inspired by *SimCity 2000*, *Tropico*, *Banished*, *RimWorld*, and *Stardew Valley*, engineered on **.NET 10**, **Avalonia UI**, and **Blitz.Net** (`Blitz.Net`, `Blitz.Net.Avalonia`, `Blitz.Net.Audio`, `Blitz.Net.Audio.OpenAL`).

### Solution Layout

```text
SimNdeso.slnx
├── src/
│   ├── SimNdeso.Core/        # Pure deterministic simulation engine (zero UI dependency)
│   ├── SimNdeso.Engine/      # Blitz.Net 2D isometric renderer, atlas, lighting, particles, audio
│   └── SimNdeso.Desktop/     # Avalonia 11 Nusantara HUD, title screen, Balai Desa drawers, dialogs
├── tests/
│   └── SimNdeso.Tests/       # Comprehensive xUnit test suite + headless render verification
├── assets/                   # Rodin MCP generated 2D art, crest icon, splash art, portraits
└── docs/                     # Bilingual EN/ID guides, architecture docs, and live screenshots
```

---

## 2. Milestones & Feature Roadmap

### Phase 1 — Foundation, Design System & Art Assets
- [x] Establish architectural plan (`PLAN.md`) and progress tracker (`Progress.md`).
- [x] Generate bespoke 2D art assets via Rodin MCP (`GenerateImageWithGptImageFlare`): village emblem icon, twilight Nusantara hero diorama, Carik Desa advisor portrait, and Kuburan RW 04 folklore illustration.
- [x] Scaffold `.NET 10` multi-project solution referencing NuGet packages `Blitz.Net`, `Blitz.Net.Avalonia`, `Blitz.Net.Audio`, and `Blitz.Net.Audio.OpenAL`.
- [x] Configure shared build settings (`Directory.Build.props`, nullable enabled, warnings clean, performance-oriented defaults).

### Phase 2 — `SimNdeso.Core`: Deep Village Simulation Engine
- [x] **Isometric Grid & Map Generator**: 36×36 isometric village grid divided into **4 RW (RW 01–RW 04)** with procedural river, fertile lowlands, highland foothills, ancestral **Kuburan RW 04**, and 4 starter scenarios (*Sukamaju*, *Keramat RW 04*, *Tani Makmur*, *Sandbox Sultan*).
- [x] **45+ Buildings across 10 Categories**:
  - Pemukiman (Gubuk Bambu → Villa Pensiunan)
  - Usaha (Warung Kopi, Kelontong, Warteg, Bengkel, Konter HP, Toko Bangunan, Bakso & Mie Ayam)
  - Pertanian (Sawah, Jagung, Singkong, Cabai, Bawang, Tebu)
  - Peternakan (Sapi, Kambing, Kerbau, Ayam Kampung, Bebek)
  - Perikanan (Empang Pemancingan, Kolam Lele, Kolam Nila, Tambak)
  - Sosial & Pemerintahan (Kantor Kepala Desa, Pos Kamling, Balai Warga, Lapangan Bola, Lapangan Voli, Alun-Alun)
  - Pendidikan & Agama (Sekolah, Pesantren, Musholla, Masjid, TPQ)
  - Hiburan (Pasar Malam, Organ Tunggal, Dangdutan)
  - Zona Abu-Abu (Sabung Ayam, Judi Ilegal, Lokalisasi)
  - Infrastruktur & Alam (Jalan Tanah, Jalan Aspal, Lampu Jalan, Saluran Irigasi, Pohon Beringin Keramat)
- [x] **Sistem Warga (NPC Simulation)**: Citizens with authentic names, 9 professions (*Petani, Guru, Kyai, Pedagang, Nelayan, Tukang Bangunan, Preman, Dukun, Perangkat Desa*), family household links, education, health, religiosity, social harmony, and path-walking schedules.
- [x] **Sistem RT/RW**: Per-RW demand evaluation (Jalan Aspal, Musholla/Masjid, Lapangan Olahraga, Saluran Irigasi, Penerangan/Keamanan), loyalty scores, and targeted requests.
- [x] **Kalender Jawa (Weton) & Day/Night/Weather Cycle**: Authentic *Pasaran* cycle (*Legi, Pahing, Pon, Wage, Kliwon*) where **Malam Jumat Kliwon** amplifies mystical sightings and **Pasar Kliwon/Wage** shifts commodity trade!
- [x] **Sistem Ekonomi Dinamis**: Live commodity pricing (Beras, Jagung, Singkong, Cabai, Bawang, Tebu, Ternak, Ikan) driven by weather, season, road/market distribution, and supply/demand history (with trend sparklines).
- [x] **Sistem Budaya**: Triggerable & seasonal events (*Karnaval 17 Agustus*, *Hajatan*, *Pernikahan*, *Pengajian*, *Wayang Kulit*, *Sunatan*).
- [x] **Sistem Politik Desa (Pilkades)**: Live approval polling, 4 rival archetypes (*Ulama, Pengusaha, Aktivis, Birokrat*), campaign actions (*Blusukan, Janji Aspal, Pengajian Akbar, Bagi Sembako, Debat Balai*), and election cycles.
- [x] **Sistem Mistis & Countermeasures**: Visible roaming *Pocong, Kuntilanak, Genderuwo, Tuyul, Wewe Gombel, Leak*; countered via *Pengajian*, *Penerangan Jalan*, *Satgas Warga / Ronda Malam* (Kentongan rally!), and optional *Ruwatan Dukun*.
- [x] **Fenomena Langka & Bencana**: *UFO Menculik Ternak*, *Crop Circle*, *Alien Invasion*; Natural disasters (*Banjir, Longsor, Gempa, Tsunami, Letusan Gunung*) and Social crises (*Tawuran, Korupsi Perangkat Desa, Hoax WhatsApp, Penyakit Ternak*) with interactive Kepala Desa decision modals.
- [x] **Sistem Gosip ("Grup WA Warga")**: Contextual rumor propagation influencing happiness, commodity demand, political trust, and panic — with actionable responses.
- [x] **5 End-Game Village Paths**: *Desa Wisata*, *Desa Agropolitan*, *Desa Santri*, *Desa Industri*, *Smart Village*.
- [x] **Save/Load Serialization**: Clean JSON village persistence (`System.Text.Json`).

### Phase 3 — `SimNdeso.Engine`: High-Performance Blitz.Net 2D Isometric Renderer & Audio
- [x] **Pre-Baked Procedural Isometric Sprite Atlas**: Render rich multi-layered 2D pixel-art isometric sprites for all 45+ buildings, auto-tiled roads/canals, terrain tiles, crops, animals, villagers, supernatural beings, and UFO once at load time into pooled `Texture2D` assets for zero-allocation 60 FPS blitting.
- [x] **Frustum-Culled Depth-Sorted Isometric Painter**: Painter's algorithm with `Camera2D` pan/zoom/shake, hover placement ghost preview (valid green / blocked red + coverage radius rings), and 6 SimCity-style Data Overlays (*Normal, RT/RW, Keamanan & Lampu, Aura Mistis, Irigasi & Ekonomi, Nilai Lahan*).
- [x] **Dynamic 2D Lighting & Post-Processing**: Leverage `Blitz.Net.Graphics.Lighting.LightingSystem` (`PointLight2D` streetlamps/warungs/masjid/ghost auras, `SpotLight2D` UFO tractor beam & Hansip flashlights) and `PostProcessor` (subtle warm bloom & atmospheric color grading across dawn/noon/dusk/Jumat Kliwon night).
- [x] **Living Particle Effects**: `ParticleSystem` for cooking smoke, rain, volcanic embers, fireflies, 17-Agustus confetti, mystical cemetery mist, and construction dust.
- [x] **Procedural Gamelan & Village Audio**: `Blitz.Net.Audio` + `OpenALAudioOutput` with pentatonic Pelog/Slendro ambient synth loop and procedural SFX (Kentongan bamboo strike, building placement, coin chime, gamelan gong, ghost howl, UFO hum, rain).

### Phase 4 — `SimNdeso.Desktop`: Bespoke Nusantara Avalonia UI/UX
- [x] **Pendopo Teak & Gamelan Brass Design System**: Double-bezel carved panels, `Sitka Display` / `Bahnschrift` / `Cascadia Mono` typography, smooth spring-like visual transitions, responsive resizable layout.
- [x] **Title Screen & Scenario Selector**: Full-bleed Rodin key art backdrop, scenario cards, Save/Load, bilingual `ID` / `EN` switch, and Syubadubin Studios credit.
- [x] **Full-Bleed Interactive HUD**: Top Pendopo resource & Weton medallion bar, collapsible Left Build Dock (10 categories + quick search + bulldoze/inspect), collapsible Right Balai Desa Command Drawer (Inspector, RT/RW, Pasar Komoditas with sparklines, Pilkades, Mistis & Budaya, End-Game Takdir), Live Minimap, Grup WA Warga gossip feed, Kentongan emergency button, and Decision Dilemma modals.
- [x] **Automated Screenshot Capture Mode (`--capture-screenshots`)**: Deterministic multi-scene screenshot exporter for documentation and visual QA.

### Phase 5 — Verification, Screenshots & Bilingual Documentation
- [x] Unit tests for every core subsystem + headless Blitz.Net frame verification + performance benchmark checks.
- [x] Capture and visually inspect live screenshots across daylight, Malam Jumat Kliwon mystical lighting, overlays, dialogs, and English/Indonesian UI.
- [x] Complete bilingual documentation (`README.md`, `README.id.md`, `docs/architecture.md`, `docs/architecture.id.md`, `docs/gameplay-guide.md`, `docs/gameplay-guide.id.md`) featuring live screenshots and full credits for **Ariana Mischa Fadhila dari Syubadubin Studios**.
