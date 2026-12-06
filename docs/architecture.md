# Sim Ndeso — Technical Architecture

> **Created by Ariana Mischa Fadhila from Syubadubin Studios**  
> [Baca dalam Bahasa Indonesia](architecture.id.md) · [Back to README](../README.md)

---

## 1. High-Level Overview

**Sim Ndeso** follows a strict three-layer architecture built on **.NET 10**, **Avalonia UI**, and **Blitz.Net**, isolating pure deterministic game rules from rendering and desktop UI presentation.

```text
+-------------------------------------------------------------------+
|  SimNdeso.Desktop (Avalonia 11 + Blitz.Net.Avalonia BlitzView)    |
|  - Floating Pendopo Teak & Gamelan Brass HUD                      |
|  - Double-Bezel Build Dock & Balai Desa Command Drawer            |
|  - Interactive Minimap, Commodity Sparklines & Dilemma Modals     |
+---------------------------------+---------------------------------+
                                  | Events & Commands
                                  v
+-------------------------------------------------------------------+
|  SimNdeso.Engine (Blitz.Net + Blitz.Net.Audio + OpenAL)           |
|  - Pre-baked 64x84 Pixel-Shaded Isometric Sprite Atlas (48 bldgs) |
|  - Frustum-Culled Depth-Sorted Isometric Painter (Camera2D)       |
|  - 2D Dynamic LightingSystem (PointLight2D & SpotLight2D)         |
|  - PostProcessor (BloomEffect + VignetteEffect) & Particles       |
|  - Procedural Javanese Pelog Gamelan Loop & Bamboo Kentongan SFX  |
+---------------------------------+---------------------------------+
                                  | Direct Struct Read / Step(dt)
                                  v
+-------------------------------------------------------------------+
|  SimNdeso.Core (Pure .NET 10 Deterministic Simulation)            |
|  - Flat Contiguous 36x36 TileData[] Array (Cache-Friendly)        |
|  - BuildingCatalog (FrozenDictionary, O(1) Zero-Allocation)       |
|  - Citizens, RT/RW Demands, Weton Calendar, Dynamic Market        |
|  - Pilkades Politics, Nusantara Spirits, UFOs, Disasters, Gossip  |
|  - JSON Save/Load Serializer (System.Text.Json)                   |
+-------------------------------------------------------------------+
```

---

## 2. Performance & Memory Engineering

Sim Ndeso is engineered to sustain smooth 60 FPS isometric rendering on CPU software rasterization (Blitz.Net) with minimal garbage collection pressure:

1. **Contiguous Value-Type World Grid (`TileData[]`)**:
   - The 36×36 village map (1,296 tiles) is stored in a single flat `TileData[]` array rather than heap-allocated object graphs (~82 KB total), maximizing L1/L2 cache locality during coverage radiation and back-to-front painter traversal.
2. **Pre-Baked Procedural Isometric Sprite Atlas (`VillageSpriteAtlas`)**:
   - All 7 terrain types, 16-state auto-tiled roads (dirt & asphalt), 16-state irrigation canals, and 48 distinct Nusantara structures are rasterized **once at startup** onto premultiplied `Texture2D` sprites. Per-frame rendering performs direct multithreaded `SpriteBatch.Draw(...)` blits instead of recalculating geometry every frame.
3. **Viewport Frustum Culling**:
   - During diagonal depth-sorted traversal (`x + y` from `0` to `2 * (N - 1)`), tiles outside `Camera.VisibleBounds` (with sprite height padding) are skipped immediately before issuing batch draw commands.
4. **Pooled Lights, Particles & Bounded Citizens**:
   - 48 `PointLight2D` instances are pre-allocated and recycled each frame without `new` allocations.
   - Weather, fireflies, smoke, volcanic embers, and 17-Agustus confetti run on a fixed-size ring buffer (`AmbientParticle[180]`).
   - Simulated walking villagers are capped at `MaxSimulatedVillagers = 140` while faithfully representing total housing population.
5. **Throttled UI Binding (260 ms HUD Sync)**:
   - The Blitz.Net canvas runs at full compositor VSync (60 FPS), while the Avalonia HUD synchronizes telemetry via a dirty-flagged 260 ms `DispatcherTimer` and copies the 72×72 minimap directly via unmanaged `Buffer.MemoryCopy`.
6. **Zero-Asset Procedural Audio (`VillageAudioEngine`)**:
   - A seamless 12-second stereo **Javanese Pelog Gamelan** loop and 11 distinct SFX cues (including resonant hollow-bamboo *Kentongan* and shimmering *Gong Ageng*) are synthesized mathematically at 44.1 kHz into `Blitz.Net.Audio.AudioClip` buffers and streamed via `OpenALAudioOutput.CreateOrFallback(mixer)` with safe silent fallback for CI/headless execution.

---

## 3. Core Subsystems

| Subsystem | Key Type(s) | Responsibility |
|---|---|---|
| Building Definitions | `BuildingCatalog` | `FrozenDictionary` storing all 48 Nusantara structures across 10 zones |
| Map & Scenarios | `MapGenerator` | Generates river, volcano slopes, fertile lowlands, 4 RWs, Kuburan RW 04, and 4 starter villages |
| Simulation Loop | `VillageSimulation` | Steps Weton calendar, economy, villagers, RT/RW demands, spirits, UFOs, disasters, Pilkades, end-game |
| Persistence | `VillageSerializer` | Compact `System.Text.Json` village save/load serialization |
| Isometric Math | `IsoMath` | 64×32 2:1 projection + elevation-aware `PickTile` hit-testing |
| Renderer | `SimNdesoGame` | Blitz.Net `Game` combining frustum-culled sprites, dynamic lighting, particles & post-processing |
| Desktop UI | `MainWindow`, `NusantaraTheme` | Pendopo Teak & Brass Avalonia HUD, bilingual ID/EN, minimap, sparklines, decision modals |

---

## 4. Testing & Automated Verification

`tests/SimNdeso.Tests` uses **xUnit** to verify:
- Complete bilingual catalog integrity across all 48 structures & 10 categories.
- All 4 scenario initializers and Kuburan RW 04 sacred protection.
- Building placement, direct dirt-to-asphalt road upgrades, and bulldoze refunds.
- Malam Jumat Kliwon mystical spawning, Kentongan Ronda dispatch, and Pengajian Akbar banishment.
- Pilkades polling normalization, campaign actions, and decision modal resolution.
- Rare phenomena (UFO, Crop Circle) and disasters under extended multi-second stepping.
- JSON serialization round-trips.
- Headless Blitz.Net day + night dynamic lighting frame rendering and speed benchmarks.
