# Sim Ndeso — Arsitektur Teknis

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> [Read in English](architecture.md) · [Kembali ke README](../README.id.md)

---

## 1. Gambaran Besar Arsitektur

**Sim Ndeso** dirancang dengan arsitektur tiga lapis yang bersih berbasis **.NET 10**, **Avalonia UI**, dan **Blitz.Net**, memisahkan logika simulasi murni dari mesin grafis/audio dan antarmuka desktop.

```text
+-------------------------------------------------------------------+
|  SimNdeso.Desktop (Avalonia 11 + Blitz.Net.Avalonia BlitzView)    |
|  - HUD Nusantara Kayu Jati & Emas Gamelan (Double-Bezel)          |
|  - Panel Konstruksi 10 Zona & Laci Komando Balai Desa             |
|  - Minimap Interaktif, Grafik Harga Komoditas & Modal Keputusan   |
+---------------------------------+---------------------------------+
                                  | Event & Perintah
                                  v
+-------------------------------------------------------------------+
|  SimNdeso.Engine (Blitz.Net + Blitz.Net.Audio + OpenAL)           |
|  - Sprite Atlas Isometrik 64x84 Pre-Baked (48 Bangunan Nusantara) |
|  - Renderer Isometrik Depth-Sorted + Frustum Culling (Camera2D)   |
|  - Pencahayaan 2D Dinamis (PointLight2D & SpotLight2D)            |
|  - PostProcessor (BloomEffect + VignetteEffect) & Partikel Cuaca  |
|  - Musik Gamelan Pelog Prosedural & SFX Kentongan Bambu           |
+---------------------------------+---------------------------------+
                                  | Pembacaan Struct & Step(dt)
                                  v
+-------------------------------------------------------------------+
|  SimNdeso.Core (Mesin Simulasi Deterministik .NET 10 Murni)       |
|  - Grid Datar TileData[] 36x36 (Ramah Cache CPU)                  |
|  - BuildingCatalog (FrozenDictionary, O(1) Tanpa Alokasi GC)      |
|  - Warga NPC, Tuntutan RT/RW, Kalender Weton, Pasar Dinamis       |
|  - Pilkades, Makhluk Mistis, UFO, Bencana Alam/Sosial & Gosip WA  |
|  - Simpan/Muat JSON (System.Text.Json)                            |
+-------------------------------------------------------------------+
```

---

## 2. Optimasi Performa & Efisiensi Memori

Sim Ndeso dioptimalkan agar berjalan halus 60 FPS pada rasterizer perangkat lunak multithreaded **Blitz.Net** dengan tekanan GC seminimal mungkin:

1. **Grid Peta Berbasis Struct Kontigu (`TileData[]`)**:
   - Seluruh 1.296 petak (36×36) disimpan dalam satu array datar `TileData[]` (~82 KB total), mempercepat iterasi radiasi lampu/irigasi dan rendering isometrik secara signifikan.
2. **Pre-Baked Isometric Sprite Atlas (`VillageSpriteAtlas`)**:
   - Seluruh 7 jenis medan, 16 variasi auto-tile jalan tanah, 16 variasi jalan aspal, 16 variasi saluran irigasi, dan 48 bangunan khas Indonesia di-rasterisasi **satu kali saat startup** menjadi `Texture2D`. Saat frame berjalan, `SpriteBatch` cukup melakukan blit cepat tanpa menghitung ulang geometri poligon.
3. **Frustum Culling Kamera**:
   - Petak di luar `Camera.VisibleBounds` langsung dilewati sebelum masuk antrean gambar.
4. **Pooling Cahaya & Partikel**:
   - 48 objek `PointLight2D` didaur ulang setiap frame tanpa alokasi heap baru.
   - Partikel hujan, kunang-kunang malam, konfeti 17-an, debu bangunan, dan bara gunung berapi memakai ring-buffer tetap (`AmbientParticle[180]`).
5. **Sinkronisasi HUD Terkendali (260 ms)**:
   - Canvas Blitz.Net melaju penuh pada VSync 60 FPS, sementara panel Avalonia diperbarui setiap 260 ms dengan dirty-flag dan minimap 72×72 disalin langsung via `Buffer.MemoryCopy`.
6. **Audio Gamelan & SFX Prosedural (`VillageAudioEngine`)**:
   - Loop **Gamelan Pelog Jawa** 12 detik stereo beserta 11 efek suara (termasuk *Kentongan Bambu*, *Gong Ageng*, suara gaib, dan UFO) disintesis secara matematis memakai `Blitz.Net.Audio` dan diputar via `OpenALAudioOutput.CreateOrFallback` dengan fallback senyap otomatis di lingkungan headless/CI.

---

## 3. Pengujian Otomatis

`tests/SimNdeso.Tests` (xUnit) mencakup pengujian otomatis untuk:
- Kelengkapan katalog 48 bangunan dalam dua bahasa.
- Inisialisasi 4 skenario desa dan perlindungan situs keramat Kuburan RW 04.
- Pembangunan, peningkatan langsung Jalan Tanah → Jalan Aspal, dan pembongkaran.
- Kemunculan makhluk mistis di Malam Jumat Kliwon serta penangkal Kentongan & Pengajian Akbar.
- Simulasi Pilkades, kampanye, dan dialog keputusan Kepala Desa.
- Fenomena langka (UFO & Crop Circle), bencana, serialisasi Simpan/Muat JSON, serta render headless Blitz.Net siang & malam.
