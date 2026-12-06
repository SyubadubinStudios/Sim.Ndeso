using System.Numerics;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Graphics.PostProcessing;
using Blitz.Net.Input;
using Blitz.Net.Mathematics;
using SimNdeso.Core.Catalog;
using SimNdeso.Core.Models;
using SimNdeso.Core.Simulation;
using SimNdeso.Engine.Audio;
using SimNdeso.Engine.Rendering;

namespace SimNdeso.Engine;

/// <summary>
/// Blitz.Net 2D isometric game host for Sim Ndeso.
/// Features frustum-culled depth-sorted rendering, pre-baked architectural sprites,
/// dynamic Blitz.Net LightingSystem (streetlamps, mosques, Pasar Malam, ghostly auras, UFO beam),
/// PostProcessor (bloom + atmospheric vignette), procedural particles, and Pelog Gamelan audio.
/// </summary>
public sealed class SimNdesoGame : Game
{
    public VillageSimulation Simulation { get; }
    public VillageAudioEngine Audio { get; }
    public VillageSpriteAtlas Atlas { get; private set; } = null!;

    // Interaction state shared cleanly with the Avalonia HUD
    public ToolMode ActiveTool { get; set; } = ToolMode.Build;
    public BuildingType SelectedBuilding { get; set; } = BuildingType.RumahSederhana;
    public MapOverlayMode OverlayMode { get; set; } = MapOverlayMode.Normal;
    public float SimulationSpeed { get; set; } = 1f;
    public (int X, int Y) HoveredTile { get; private set; } = (-1, -1);
    public (int X, int Y) SelectedTile { get; set; } = (17, 14);
    public bool ShowTileGrid { get; set; }
    public bool ShowFloatingToast { get; set; } = true;

    public event Action<int, int>? TileClicked;
    public event Action<string, string, bool>? ActionFeedback; // (idMsg, enMsg, isError)

    // Blitz.Net graphics subsystems
    private readonly LightingSystem _lighting = new() { Downscale = 2, ShadowBins = 240, ShadowSoftness = 2 };
    private readonly PostProcessor _post = new();
    private readonly BloomEffect _bloom = new() { Threshold = 0.84f, Intensity = 0.24f, Radius = 3, Passes = 1 };
    private readonly VignetteEffect _vignette = new() { Strength = 0.28f, Radius = 0.84f };

    // Pre-allocated light pool (zero per-frame GC allocation!)
    private readonly PointLight2D[] _pointLightPool = new PointLight2D[48];
    private readonly SpotLight2D _ufoBeamLight = new() { Radius = 195f, ConeAngle = 0.50f, Color = new Color(82, 245, 168), Intensity = 1.05f, CastShadows = false };

    // Lightweight pooled weather/ambient particles (rain, fireflies, smoke, confetti, embers)
    private struct AmbientParticle
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
    }
    private readonly AmbientParticle[] _particles = new AmbientParticle[180];
    private int _particleCursor;

    // Camera dragging & zoom
    private bool _draggingCamera;
    private Vector2 _lastMouse;
    private float _targetZoom = 1.15f;
    private float _animClock;

    // Cached minimap framebuffer (72x72 -> 2px per tile)
    public Texture2D MinimapTexture { get; } = new(72, 72) { Name = "Minimap" };
    private float _minimapTimer;

    public SimNdesoGame(VillageSimulation? simulation = null, bool enableHardwareAudio = true)
        : base(new GameSettings
        {
            Title = "Sim Ndeso — Syubadubin Studios",
            Width = 1040,
            Height = 640,
            FixedUpdateHz = 60,
            ClearColor = new Color(22, 26, 30)
        })
    {
        Simulation = simulation ?? new VillageSimulation();
        Audio = new VillageAudioEngine(enableHardwareAudio);

        for (int i = 0; i < _pointLightPool.Length; i++)
            _pointLightPool[i] = new PointLight2D { CastShadows = false, Falloff = 1.7f };

        _post.Add(_bloom);
        _post.Add(_vignette);
    }

    protected override void Initialize()
    {
        Atlas = new VillageSpriteAtlas();
        CenterCameraOnTile(18, 16);
        Camera.Zoom = _targetZoom;
        Camera.PixelSnap = true;
        RefreshMinimap();
    }

    public void CenterCameraOnTile(float gx, float gy)
    {
        Camera.Position = IsoMath.GridToWorld(gx, gy, 2f);
    }

    public void ZoomBy(float delta)
    {
        _targetZoom = Math.Clamp(_targetZoom + delta, 0.58f, 2.25f);
    }

    public void TriggerShake(float strength = 7f, float duration = 0.45f) => Camera.Shake(strength, duration);

    protected override void Update(in GameTime time)
    {
        float dt = time.Delta;
        _animClock += dt;

        // 1. Camera controls (WASD / Arrows + right/middle mouse drag + wheel zoom)
        Vector2 pan = Vector2.Zero;
        if (Input.IsDown(Keys.W) || Input.IsDown(Keys.Up)) pan.Y -= 1f;
        if (Input.IsDown(Keys.S) || Input.IsDown(Keys.Down)) pan.Y += 1f;
        if (Input.IsDown(Keys.A) || Input.IsDown(Keys.Left)) pan.X -= 1f;
        if (Input.IsDown(Keys.D) || Input.IsDown(Keys.Right)) pan.X += 1f;

        if (pan.LengthSquared() > 0.01f)
            Camera.Position += Vector2.Normalize(pan) * (460f / Camera.Zoom) * dt;

        if (Input.IsPressed(MouseButton.Right) || Input.IsPressed(MouseButton.Middle))
        {
            _draggingCamera = true;
            _lastMouse = Input.MousePosition;
        }
        if (Input.IsReleased(MouseButton.Right) || Input.IsReleased(MouseButton.Middle))
            _draggingCamera = false;

        if (_draggingCamera)
        {
            Vector2 delta = Input.MousePosition - _lastMouse;
            Camera.Position -= delta / Camera.Zoom;
            _lastMouse = Input.MousePosition;
        }

        if (MathF.Abs(Input.WheelDelta) > 0.001f)
            _targetZoom = Math.Clamp(_targetZoom + Input.WheelDelta * 0.11f, 0.58f, 2.25f);

        Camera.Zoom += (_targetZoom - Camera.Zoom) * MathF.Min(1f, dt * 11f);
        ClampCamera();
        Camera.Update(dt);

        // Quick hotkeys directly in viewport
        if (Input.IsPressed(Keys.K))
        {
            Simulation.RingKentonganRonda();
            Camera.Shake(5f, 0.35f);
        }
        else if (Input.IsPressed(Keys.G))
        {
            ShowTileGrid = !ShowTileGrid;
        }
        else if (Input.IsPressed(Keys.Space))
        {
            SimulationSpeed = SimulationSpeed > 0f ? 0f : 1f;
        }

        // 2. Isometric tile picking & left-click actions
        var (hx, hy, valid) = IsoMath.PickTile(Camera, Input.MousePosition, Simulation);
        HoveredTile = valid ? (hx, hy) : (-1, -1);

        if (valid && Input.IsPressed(MouseButton.Left))
        {
            SelectedTile = (hx, hy);
            HandleTileClick(hx, hy);
            TileClicked?.Invoke(hx, hy);
        }

        // 3. Advance village simulation
        if (!Paused && SimulationSpeed > 0f)
        {
            Simulation.Step(dt * SimulationSpeed);
        }

        // 4. Drain procedural audio cues
        while (Simulation.TryDequeueSound(out var cue))
        {
            Audio.PlayCue(cue);
            if (cue is SimSoundCue.DisasterAlarm or SimSoundCue.Kentongan)
                Camera.Shake(4.5f, 0.3f);
        }

        // 5. Update ambient particles & periodic minimap refresh
        UpdateAmbientParticles(dt);

        _minimapTimer += dt;
        if (_minimapTimer >= 0.45f)
        {
            _minimapTimer = 0f;
            RefreshMinimap();
        }
    }

    private void HandleTileClick(int x, int y)
    {
        switch (ActiveTool)
        {
            case ToolMode.Build when SelectedBuilding != BuildingType.None:
                if (Simulation.TryPlaceBuilding(x, y, SelectedBuilding, out string okId, out string okEn))
                {
                    SpawnBuildDust(x, y);
                    ActionFeedback?.Invoke(okId, okEn, false);
                }
                else
                {
                    Audio.PlayCue(SimSoundCue.Click);
                    ActionFeedback?.Invoke(okId, okEn, true);
                }
                break;

            case ToolMode.Bulldoze:
                if (Simulation.TryBulldoze(x, y, out string delId, out string delEn))
                {
                    SpawnBuildDust(x, y);
                    Camera.Shake(3.5f, 0.2f);
                    ActionFeedback?.Invoke(delId, delEn, false);
                }
                else
                {
                    ActionFeedback?.Invoke(delId, delEn, true);
                }
                break;

            case ToolMode.Inspect:
                Audio.PlayCue(SimSoundCue.Click);
                break;
        }
    }

    private void ClampCamera()
    {
        Vector2 minP = IsoMath.GridToWorld(0, Simulation.MapSize - 1, 2);
        Vector2 maxP = IsoMath.GridToWorld(Simulation.MapSize - 1, 0, 2);
        Vector2 topP = IsoMath.GridToWorld(0, 0, 2);
        Vector2 botP = IsoMath.GridToWorld(Simulation.MapSize - 1, Simulation.MapSize - 1, 2);
        Camera.Position = new Vector2(
            Math.Clamp(Camera.Position.X, minP.X - 80f, maxP.X + 80f),
            Math.Clamp(Camera.Position.Y, topP.Y - 60f, botP.Y + 60f));
    }

    // ==================== MAIN RENDER PASS ====================

    protected override void Draw(in GameTime time)
    {
        float nightFactor = ComputeNightFactor(Simulation.TimeOfDay);
        Color skyColor = ComputeSkyColor(Simulation.TimeOfDay, Simulation.IsJumatKliwon);
        Framebuffer.Clear(skyColor);

        // Compute visible world rectangle for tight frustum culling
        Rect vis = Camera.VisibleBounds;
        float padX = 96f;
        float padY = 128f;
        float minX = vis.X - padX, maxX = vis.Right + padX;
        float minY = vis.Y - padY, maxY = vis.Bottom + padY;

        int lightCount = 0;
        _lighting.Lights.Clear();

        Batch.Begin(Framebuffer, Camera.GetViewMatrix(), BlendMode.Alpha);

        // Soft decorative horizon haze behind the isometric island
        DrawMapBorderShadow();

        // Depth-sorted painter's algorithm: iterate diagonal sum (x + y) back-to-front
        int size = Simulation.MapSize;
        for (int sum = 0; sum <= (size - 1) * 2; sum++)
        {
            int xStart = Math.Max(0, sum - (size - 1));
            int xEnd = Math.Min(size - 1, sum);

            for (int x = xStart; x <= xEnd; x++)
            {
                int y = sum - x;
                ref readonly var tile = ref Simulation.GetTileRef(x, y);
                Vector2 worldPos = IsoMath.GridToWorld(x, y, tile.Elevation);

                // Frustum culling!
                if (worldPos.X < minX || worldPos.X > maxX || worldPos.Y < minY || worldPos.Y > maxY)
                    continue;

                // 1. Terrain slab
                var terrainTex = Atlas.Terrains[tile.Terrain];
                Color terrainTint = Color.White;
                if (tile.Terrain == TerrainType.River)
                {
                    float wave = 0.94f + 0.06f * MathF.Sin(_animClock * 2.8f + x * 0.7f + y * 0.5f);
                    terrainTint = new Color(wave, wave, 1f, 1f);
                }
                Batch.Draw(terrainTex, new Vector2(worldPos.X - VillageSpriteAtlas.TileAnchorX, worldPos.Y - VillageSpriteAtlas.TileAnchorY), terrainTint);

                // Flooded tile overlay
                if (tile.IsFlooded)
                    DrawIsoDiamondWorld(worldPos, 30f, 15f, new Color(56, 148, 198, 145));

                // Crop Circle rare phenomenon glowing geometry!
                if (tile.HasCropCircle)
                {
                    Batch.DrawCircle(worldPos, 13f, new Color(118, 255, 196, 210), 2f);
                    Batch.DrawCircle(worldPos, 7f, new Color(242, 218, 98, 195), 1.5f);
                }

                // 2. Data Overlay (SimCity 2000 heatmap!)
                if (OverlayMode != MapOverlayMode.Normal)
                    DrawDataOverlayTile(worldPos, in tile);

                // Optional subtle grid
                if (ShowTileGrid)
                    DrawIsoDiamondOutline(worldPos, 32f, 16f, new Color(244, 235, 220, 42), 1f);

                // 3. Auto-tiled Roads & Irrigation Canals
                if (tile.Building == BuildingType.JalanTanah)
                {
                    Batch.Draw(Atlas.DirtRoads[tile.RoadMask & 15],
                        new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY), Color.White);
                }
                else if (tile.Building == BuildingType.JalanAspal)
                {
                    Batch.Draw(Atlas.AsphaltRoads[tile.RoadMask & 15],
                        new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY), Color.White);
                }
                else if (tile.Building == BuildingType.SaluranIrigasi)
                {
                    Batch.Draw(Atlas.IrrigationCanals[tile.IrrigationMask & 15],
                        new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY), Color.White);
                }
                else if (tile.HasBuilding && Atlas.Buildings.TryGetValue(tile.Building, out var bTex))
                {
                    // Spring pop-in scale when freshly built
                    float pop = tile.BuildAnimTimer > 0f
                        ? 1f + MathF.Sin((1f - tile.BuildAnimTimer / 0.45f) * MathF.PI) * 0.16f
                        : 1f;

                    var drawPos = new Vector2(
                        worldPos.X - VillageSpriteAtlas.BldgAnchorX * pop,
                        worldPos.Y - VillageSpriteAtlas.BldgAnchorY * pop);

                    if (MathF.Abs(pop - 1f) < 0.005f)
                        Batch.Draw(bTex, drawPos, Color.White);
                    else
                        Batch.Draw(new TextureRegion(bTex), worldPos, Color.White, 0f,
                            new Vector2(VillageSpriteAtlas.BldgAnchorX, VillageSpriteAtlas.BldgAnchorY),
                            new Vector2(pop, pop));

                    // Dynamic animated details on iconic structures!
                    DrawBuildingLiveAnimations(worldPos, tile.Building, x, y);
                }

                // 4. Register dynamic 2D point lights during twilight/night
                if (nightFactor > 0.12f && tile.HasBuilding && lightCount < _pointLightPool.Length - 8)
                {
                    TryEmitBuildingLight(worldPos, tile.Building, ref lightCount, nightFactor);
                }
            }
        }

        // 5. Animated Villagers
        DrawVillagers(minX, maxX, minY, maxY, nightFactor, ref lightCount);

        // 6. Mystical Supernatural Creatures (Pocong, Kuntilanak, Genderuwo, Tuyul, Wewe Gombel, Leak!)
        DrawMysticalEntities(ref lightCount);

        // 7. Rare Phenomenon UFO Saucer + Tractor Beam!
        DrawRarePhenomenon();

        // 8. Selected & Hovered tile highlight + placement ghost preview
        DrawSelectionAndHover(minX, maxX, minY, maxY);

        // 9. Ambient Particles (smoke, fireflies, rain, confetti, embers)
        DrawAmbientParticles();

        Batch.End();

        // 10. Blitz.Net 2D Dynamic LightingSystem pass (golden hour -> twilight -> Malam Jumat Kliwon!)
        ApplyAtmosphericLighting(nightFactor);

        // 11. Subtle PostProcessing (warm lantern bloom at night + tasteful framing vignette)
        _bloom.Enabled = nightFactor > 0.3f || Simulation.RarePhenomenon.ActiveType != RarePhenomenonType.None;
        _bloom.Intensity = 0.16f + nightFactor * 0.14f;
        _vignette.Strength = 0.22f + nightFactor * 0.18f + (Simulation.IsJumatKliwon ? 0.06f : 0f);
        _post.Apply(Framebuffer);

        // 12. Subtle in-canvas atmospheric badge when Karnaval / Jumat Kliwon / Kentongan is active
        DrawCanvasLiveBadges();
    }

    private void DrawMapBorderShadow()
    {
        int s = Simulation.MapSize;
        var top = IsoMath.GridToWorld(0, 0, 0) + new Vector2(0, -16);
        var right = IsoMath.GridToWorld(s - 1, 0, 0) + new Vector2(36, 4);
        var bot = IsoMath.GridToWorld(s - 1, s - 1, 0) + new Vector2(0, 32);
        var left = IsoMath.GridToWorld(0, s - 1, 0) + new Vector2(-36, 4);
        Batch.FillQuad(top, right, bot, left, new Color(10, 14, 16, 120));
    }

    private void DrawBuildingLiveAnimations(Vector2 w, BuildingType b, int gx, int gy)
    {
        switch (b)
        {
            case BuildingType.KantorKepalaDesa:
            case BuildingType.Sekolah:
                // Waving Indonesian Merah-Putih flag!
                float wave = MathF.Sin(_animClock * 5.2f + gx) * 2.2f;
                Vector2 poleTop = b == BuildingType.KantorKepalaDesa
                    ? new Vector2(w.X + 22f, w.Y - 30f)
                    : new Vector2(w.X + 22f, w.Y - 24f);
                Batch.FillQuad(poleTop, poleTop + new Vector2(11f, wave * 0.5f),
                    poleTop + new Vector2(11f, 3.5f + wave * 0.5f), poleTop + new Vector2(0f, 3.5f), new Color(228, 42, 42));
                Batch.FillQuad(poleTop + new Vector2(0f, 3.5f), poleTop + new Vector2(11f, 3.5f + wave * 0.5f),
                    poleTop + new Vector2(11f, 7f + wave * 0.5f), poleTop + new Vector2(0f, 7f), Color.White);
                break;

            case BuildingType.PasarMalam:
                // Live spinning colorful Bianglala (Ferris Wheel)!
                Vector2 hub = new(w.X, w.Y - 24f);
                const float radius = 14f;
                Batch.DrawCircle(hub, radius, new Color(255, 212, 92), 1.6f);
                Batch.DrawCircle(hub, radius * 0.55f, new Color(246, 134, 62), 1f);
                for (int s = 0; s < 8; s++)
                {
                    float a = _animClock * 1.1f + s * (MathF.PI / 4f);
                    Vector2 rim = hub + new Vector2(MathF.Cos(a) * radius, MathF.Sin(a) * radius);
                    Batch.DrawLine(hub, rim, new Color(255, 224, 138, 180), 1f);
                    Color cabin = (s % 3) switch
                    {
                        0 => new(246, 86, 86),
                        1 => new(76, 218, 242),
                        _ => new(255, 212, 72)
                    };
                    Batch.FillCircle(rim, 2.6f, cabin);
                }
                break;

            case BuildingType.Dangdutan:
            case BuildingType.OrganTunggal:
                // Pulsing disco spotlight beams!
                float sweep = MathF.Sin(_animClock * 4.5f + gx) * 14f;
                Color beamCol = ((int)(_animClock * 3f) % 2 == 0)
                    ? new Color(242, 78, 178, 72)
                    : new Color(78, 232, 246, 72);
                Batch.FillTriangle(w + new Vector2(0, -24), w + new Vector2(sweep - 12, -52), w + new Vector2(sweep + 8, -52), beamCol);
                break;

            case BuildingType.KuburanKeramat:
                // Drifting eerie emerald graveyard wisp
                float wy = MathF.Sin(_animClock * 1.8f + gx * 1.7f) * 3f;
                float wx = MathF.Cos(_animClock * 1.3f + gy) * 5f;
                Batch.FillCircle(w + new Vector2(wx, -10f + wy), 4.5f, new Color(86, 227, 184, 52));
                break;

            case BuildingType.PosKamling when Simulation.IsKentonganRondaActive:
                // Expanding golden Kentongan soundwave ring!
                float r = 10f + ((_animClock * 48f) % 42f);
                int alpha = Math.Clamp((int)((1f - r / 52f) * 200f), 0, 200);
                Batch.DrawCircle(w + new Vector2(0, -8), r, new Color(242, 200, 100, alpha), 2f);
                break;
        }
    }

    private void DrawVillagers(float minX, float maxX, float minY, float maxY, float nightFactor, ref int lightCount)
    {
        var list = Simulation.Villagers;
        for (int i = 0; i < list.Count; i++)
        {
            var v = list[i];
            int gx = Math.Clamp((int)v.PosX, 0, Simulation.MapSize - 1);
            int gy = Math.Clamp((int)v.PosY, 0, Simulation.MapSize - 1);
            float elev = Simulation.GetTile(gx, gy).Elevation;
            Vector2 p = IsoMath.GridToWorld(v.PosX, v.PosY, elev);

            if (p.X < minX || p.X > maxX || p.Y < minY || p.Y > maxY) continue;

            float bob = MathF.Abs(MathF.Sin(v.WalkPhase)) * 2.2f;
            Color outfit = v.Profession switch
            {
                Profession.Petani => new(94, 158, 72),
                Profession.Kyai => new(244, 246, 240),
                Profession.Hansip => new(52, 134, 72),
                Profession.Guru => new(196, 166, 112),
                Profession.Pedagang => new(226, 138, 56),
                Profession.Nelayan => new(62, 152, 206),
                Profession.Preman => new(176, 52, 58),
                Profession.Dukun => new(118, 72, 156),
                Profession.PerangkatDesa => new(198, 146, 62),
                _ => new(166, 142, 112)
            };

            // Shadow
            Batch.FillCircle(p + new Vector2(0, 1f), 3.2f, new Color(10, 12, 10, 110));
            // Body
            Batch.FillRect(new Rect(p.X - 2.3f, p.Y - 7.5f - bob, 4.6f, 6.2f), outfit);
            // Head
            Batch.FillCircle(p + new Vector2(0, -9.8f - bob), 2.3f, new Color(216, 164, 122));

            // Iconic Nusantara headgear!
            if (v.Profession == Profession.Petani)
                Batch.FillTriangle(p + new Vector2(-4.5f, -10.5f - bob), p + new Vector2(4.5f, -10.5f - bob), p + new Vector2(0, -14.2f - bob), new Color(206, 178, 114)); // Caping conical hat!
            else if (v.Profession == Profession.Kyai)
                Batch.FillRect(new Rect(p.X - 2.2f, p.Y - 12.8f - bob, 4.4f, 2f), Color.White); // White peci
            else if (v.Profession == Profession.Hansip || v.State == VillagerState.Ronda)
            {
                Batch.FillRect(new Rect(p.X - 2.5f, p.Y - 12.8f - bob, 5f, 2f), new Color(36, 98, 52));
                if (nightFactor > 0.25f && lightCount < _pointLightPool.Length)
                {
                    var l = _pointLightPool[lightCount++];
                    l.Position = p + new Vector2(0, -6);
                    l.Color = new Color(255, 224, 138);
                    l.Radius = 64f;
                    l.Intensity = 0.58f * nightFactor;
                    l.Flicker = 0.06f;
                    _lighting.Lights.Add(l);
                }
            }

            if (v.State == VillagerState.Celebrating)
            {
                Batch.FillCircle(p + new Vector2(0, -15f - bob), 1.8f, new Color(242, 72, 72));
            }
        }
    }

    private void DrawMysticalEntities(ref int lightCount)
    {
        for (int i = 0; i < Simulation.MysticalEntities.Count; i++)
        {
            var m = Simulation.MysticalEntities[i];
            if (!m.Active) continue;
            int gx = Math.Clamp((int)m.PosX, 0, Simulation.MapSize - 1);
            int gy = Math.Clamp((int)m.PosY, 0, Simulation.MapSize - 1);
            float elev = Simulation.GetTile(gx, gy).Elevation;
            Vector2 p = IsoMath.GridToWorld(m.PosX, m.PosY, elev);

            Color auraColor = m.Type switch
            {
                MysticalCreatureType.Pocong => new(88, 242, 202),
                MysticalCreatureType.Kuntilanak => new(132, 255, 198),
                MysticalCreatureType.Genderuwo => new(232, 68, 56),
                MysticalCreatureType.Tuyul => new(118, 234, 96),
                MysticalCreatureType.WeweGombel => new(176, 118, 255),
                MysticalCreatureType.Leak => new(255, 126, 48),
                _ => new(88, 242, 202)
            };

            if (m.Type == MysticalCreatureType.Pocong)
            {
                // Iconic rhythmic Pocong hop!
                float hop = MathF.Abs(MathF.Sin(m.AnimPhase)) * 11f;
                Batch.FillCircle(p, 5.5f, new Color(26, 62, 54, 115));
                Batch.FillCircle(p + new Vector2(0, -10f - hop), 10f, auraColor.WithAlpha((byte)55));
                // White shroud body + tied top knot!
                Batch.FillRect(new Rect(p.X - 3.6f, p.Y - 15f - hop, 7.2f, 13.5f), new Color(236, 246, 244));
                Batch.FillCircle(p + new Vector2(0, -15f - hop), 4.2f, new Color(244, 252, 250));
                Batch.FillTriangle(p + new Vector2(-3f, -18f - hop), p + new Vector2(3f, -18f - hop), p + new Vector2(0, -23.5f - hop), new Color(240, 248, 246));
                // Cheeky dark face + glowing eyes
                Batch.FillCircle(p + new Vector2(0, -14.8f - hop), 2.5f, new Color(34, 40, 44));
                Batch.FillCircle(p + new Vector2(-1f, -15f - hop), 0.9f, auraColor);
                Batch.FillCircle(p + new Vector2(1.2f, -15f - hop), 0.9f, auraColor);
            }
            else if (m.Type == MysticalCreatureType.Kuntilanak)
            {
                float hover = 8f + MathF.Sin(m.AnimPhase) * 4f;
                Batch.FillCircle(p + new Vector2(0, -11f - hover), 12f, auraColor.WithAlpha((byte)58));
                Batch.FillTriangle(p + new Vector2(0, -20f - hover), p + new Vector2(-6f, -3f - hover), p + new Vector2(6f, -3f - hover), new Color(224, 244, 236, 225));
                Batch.FillCircle(p + new Vector2(0, -19f - hover), 3.6f, new Color(22, 22, 28)); // flowing black hair
                Batch.FillCircle(p + new Vector2(-1f, -18.5f - hover), 0.9f, new Color(255, 84, 84));
                Batch.FillCircle(p + new Vector2(1.2f, -18.5f - hover), 0.9f, new Color(255, 84, 84));
            }
            else if (m.Type == MysticalCreatureType.Leak)
            {
                float hover = 16f + MathF.Sin(m.AnimPhase * 1.4f) * 5f;
                Batch.FillCircle(p + new Vector2(0, -hover), 9f, new Color(255, 118, 36, 110));
                Batch.FillCircle(p + new Vector2(0, -hover), 5f, new Color(255, 224, 108));
            }
            else if (m.Type == MysticalCreatureType.Tuyul)
            {
                float run = MathF.Abs(MathF.Sin(m.AnimPhase * 2f)) * 3f;
                Batch.FillRect(new Rect(p.X - 2.2f, p.Y - 7f - run, 4.4f, 5.5f), new Color(122, 206, 116));
                Batch.FillCircle(p + new Vector2(0, -9f - run), 2.5f, new Color(148, 226, 138));
                // Sparkling stolen gold coin!
                Batch.FillCircle(p + new Vector2(4f, -8f - run), 1.6f, Color.Yellow);
            }
            else
            {
                // Genderuwo / Wewe Gombel tall ominous silhouette
                float sway = MathF.Sin(m.AnimPhase) * 2f;
                Batch.FillCircle(p + new Vector2(sway, -14f), 11f, auraColor.WithAlpha((byte)55));
                Batch.FillRect(new Rect(p.X - 5.5f + sway, p.Y - 22f, 11f, 20f), new Color(36, 30, 42, 235));
                Batch.FillCircle(p + new Vector2(-2f + sway, -18f), 1.3f, new Color(255, 72, 62));
                Batch.FillCircle(p + new Vector2(2f + sway, -18f), 1.3f, new Color(255, 72, 62));
            }

            // Health/banish bar above ghost when weakened
            if (m.Health < 98f)
            {
                float pct = Math.Clamp(m.Health / 100f, 0f, 1f);
                Batch.FillRect(new Rect(p.X - 9, p.Y - 30, 18, 3), new Color(18, 22, 24, 190));
                Batch.FillRect(new Rect(p.X - 9, p.Y - 30, 18 * pct, 3), auraColor);
            }

            if (lightCount < _pointLightPool.Length)
            {
                var l = _pointLightPool[lightCount++];
                l.Position = p + new Vector2(0, -14f);
                l.Color = auraColor;
                l.Radius = 76f;
                l.Intensity = 0.72f;
                l.Flicker = 0.14f;
                _lighting.Lights.Add(l);
            }
        }
    }

    private void DrawRarePhenomenon()
    {
        var rp = Simulation.RarePhenomenon;
        if (rp.ActiveType == RarePhenomenonType.None) return;

        Vector2 ground = IsoMath.GridToWorld(rp.UfoX, rp.UfoY, 2f);
        float hover = 64f + MathF.Sin(_animClock * 3.5f) * 6f;
        Vector2 saucer = ground + new Vector2(0, -hover);

        // Volumetric emerald tractor beam!
        Batch.FillTriangle(saucer + new Vector2(0, 4), ground + new Vector2(-24, 4), ground + new Vector2(24, 4), new Color(82, 255, 172, 62));
        Batch.FillTriangle(saucer + new Vector2(0, 4), ground + new Vector2(-11, 2), ground + new Vector2(11, 2), new Color(158, 255, 212, 85));

        // Levitating cow inside tractor beam!
        if (rp.ActiveType == RarePhenomenonType.UfoAbduction)
        {
            float cowLift = rp.BeamProgress * (hover - 14f);
            Vector2 cowPos = ground + new Vector2(MathF.Sin(_animClock * 5f) * 3f, -cowLift);
            Batch.FillRect(new Rect(cowPos.X - 5, cowPos.Y - 4, 10, 6), new Color(242, 238, 228));
            Batch.FillRect(new Rect(cowPos.X - 2, cowPos.Y - 3, 4, 3), new Color(46, 38, 34));
        }

        // Classic metallic UFO saucer + glowing dome + spinning rim lights
        Batch.FillCircle(saucer + new Vector2(0, -5), 11f, new Color(132, 246, 255, 220));
        Batch.FillQuad(saucer + new Vector2(-24, 0), saucer + new Vector2(0, -8), saucer + new Vector2(24, 0), saucer + new Vector2(0, 8), new Color(172, 184, 198));
        for (int k = 0; k < 5; k++)
        {
            float ox = -16f + k * 8f + MathF.Sin(_animClock * 8f + k) * 1.5f;
            Batch.FillCircle(saucer + new Vector2(ox, 1f), 2.1f, k % 2 == 0 ? new Color(92, 255, 178) : new Color(255, 224, 86));
        }

        _ufoBeamLight.Position = saucer;
        _ufoBeamLight.Direction = MathF.PI * 0.5f;
        _lighting.Lights.Add(_ufoBeamLight);
    }

    private void DrawSelectionAndHover(float minX, float maxX, float minY, float maxY)
    {
        if (Simulation.InBounds(SelectedTile.X, SelectedTile.Y))
        {
            var st = Simulation.GetTile(SelectedTile.X, SelectedTile.Y);
            Vector2 sp = IsoMath.GridToWorld(SelectedTile.X, SelectedTile.Y, st.Elevation);
            DrawIsoDiamondOutline(sp, 32f, 16f, new Color(242, 200, 100, 235), 2f);
        }

        if (!Simulation.InBounds(HoveredTile.X, HoveredTile.Y)) return;
        var ht = Simulation.GetTile(HoveredTile.X, HoveredTile.Y);
        Vector2 hp = IsoMath.GridToWorld(HoveredTile.X, HoveredTile.Y, ht.Elevation);

        if (ActiveTool == ToolMode.Build && SelectedBuilding != BuildingType.None)
        {
            bool canPlace = Simulation.CanPlaceBuilding(HoveredTile.X, HoveredTile.Y, SelectedBuilding, out _, out _);
            Color tint = canPlace ? new Color(102, 232, 148, 175) : new Color(238, 82, 72, 175);
            DrawIsoDiamondWorld(hp, 31f, 15.5f, tint.WithAlpha((byte)70));
            DrawIsoDiamondOutline(hp, 32f, 16f, tint, 2f);

            // Show coverage radius ring for lamps, Pos Kamling, Masjid, Irigasi!
            var def = BuildingCatalog.Get(SelectedBuilding);
            if (def is not null)
            {
                float rTiles = MathF.Max(def.LightRadius, MathF.Max(def.SecurityRadius, MathF.Max(def.MysticalWardRadius, def.IrrigationRadius)));
                if (rTiles > 1.5f)
                {
                    Color ringCol = def.IrrigationRadius > 0 ? new Color(72, 198, 242, 140)
                        : def.MysticalWardRadius > 0 ? new Color(92, 232, 186, 140)
                        : new Color(255, 214, 102, 140);
                    Batch.DrawCircle(hp, rTiles * 34f, ringCol, 1.5f);
                }
            }

            // Ghost building silhouette preview
            if (Atlas.Buildings.TryGetValue(SelectedBuilding, out var previewTex))
            {
                Batch.Draw(previewTex, new Vector2(hp.X - VillageSpriteAtlas.BldgAnchorX, hp.Y - VillageSpriteAtlas.BldgAnchorY), tint);
            }
        }
        else if (ActiveTool == ToolMode.Bulldoze)
        {
            DrawIsoDiamondWorld(hp, 31f, 15.5f, new Color(236, 72, 58, 95));
            DrawIsoDiamondOutline(hp, 32f, 16f, new Color(246, 98, 82, 235), 2f);
        }
        else
        {
            DrawIsoDiamondOutline(hp, 32f, 16f, new Color(255, 244, 214, 185), 1.6f);
        }
    }

    private void DrawDataOverlayTile(Vector2 w, in TileData t)
    {
        Color c = OverlayMode switch
        {
            MapOverlayMode.RtRw => t.RwId switch
            {
                1 => new Color(236, 184, 72, 85),
                2 => new Color(82, 198, 108, 85),
                3 => new Color(76, 178, 236, 85),
                _ => new Color(186, 104, 236, 95)
            },
            MapOverlayMode.SecurityLighting => Color.Lerp(new Color(42, 34, 62, 95), new Color(255, 218, 92, 125), Math.Clamp((t.LightCoverage + t.SecurityCoverage) / 140f, 0f, 1f)),
            MapOverlayMode.MysticalAura => t.MysticalAura > 8f ? new Color(82, 246, 196, Math.Clamp((int)(t.MysticalAura * 1.9f), 35, 185)) : new Color(20, 32, 28, 35),
            MapOverlayMode.EconomyIrrigation => Color.Lerp(new Color(148, 108, 62, 55), new Color(56, 206, 236, 130), t.IrrigationCoverage / 100f),
            MapOverlayMode.LandValue => Color.Lerp(new Color(168, 72, 58, 75), new Color(92, 226, 128, 125), t.LandValue / 100f),
            _ => Color.Transparent
        };
        if (c.A > 0) DrawIsoDiamondWorld(w, 30f, 15f, c);
    }

    private void DrawIsoDiamondWorld(Vector2 c, float hw, float hh, Color col)
        => Batch.FillQuad(c + new Vector2(0, -hh), c + new Vector2(hw, 0), c + new Vector2(0, hh), c + new Vector2(-hw, 0), col);

    private void DrawIsoDiamondOutline(Vector2 c, float hw, float hh, Color col, float thickness)
    {
        var t = c + new Vector2(0, -hh);
        var r = c + new Vector2(hw, 0);
        var b = c + new Vector2(0, hh);
        var l = c + new Vector2(-hw, 0);
        Batch.DrawLine(t, r, col, thickness);
        Batch.DrawLine(r, b, col, thickness);
        Batch.DrawLine(b, l, col, thickness);
        Batch.DrawLine(l, t, col, thickness);
    }

    private void TryEmitBuildingLight(Vector2 w, BuildingType b, ref int lightCount, float nightFactor)
    {
        var def = BuildingCatalog.Get(b);
        if (def is null || def.LightRadius < 2.4f) return;

        var light = _pointLightPool[lightCount++];
        light.Position = w + new Vector2(0, -18f);
        light.Radius = def.LightRadius * 28f;
        light.Intensity = (b == BuildingType.LampuJalan ? 0.85f : 0.62f) * nightFactor;
        light.Flicker = b is BuildingType.PosKamling or BuildingType.WarungKopi ? 0.08f : 0.03f;
        light.Color = b switch
        {
            BuildingType.Masjid or BuildingType.Pesantren or BuildingType.Musholla => new Color(164, 255, 206),
            BuildingType.PasarMalam => new Color(255, 198, 92),
            BuildingType.Dangdutan or BuildingType.Lokalisasi => new Color(255, 108, 196),
            BuildingType.KonterHp => new Color(118, 228, 255),
            _ => new Color(255, 214, 128)
        };
        _lighting.Lights.Add(light);
    }

    private void ApplyAtmosphericLighting(float nightFactor)
    {
        if (nightFactor <= 0.04f && Simulation.Weather != WeatherType.KabutMistis)
            return;

        Color dayAmbient = new(255, 248, 232);
        Color duskAmbient = new(226, 152, 106);
        Color nightAmbient = Simulation.IsJumatKliwon ? new(42, 68, 66) : new(48, 56, 84);

        Color amb = nightFactor < 0.45f
            ? Color.Lerp(dayAmbient, duskAmbient, nightFactor / 0.45f)
            : Color.Lerp(duskAmbient, nightAmbient, (nightFactor - 0.45f) / 0.55f);

        _lighting.Ambient = amb;
        _lighting.AmbientIntensity = 1f;
        _lighting.Update(0.016f);
        _lighting.Apply(Framebuffer, Camera);
    }

    private void DrawCanvasLiveBadges()
    {
        // Only render crisp diegetic world-canvas indicators when a dramatic world event is live
        if (!Simulation.IsJumatKliwon && !Simulation.CulturalEvent.IsActive && Simulation.RarePhenomenon.ActiveType == RarePhenomenonType.None && Simulation.ActiveDisaster.Type == DisasterType.None)
            return;

        Batch.Begin(Framebuffer);
        int y = 78;
        if (Simulation.IsJumatKliwon && Simulation.IsNight)
        {
            Batch.FillRect(new Rect(Width / 2f - 122, y, 244, 24), new Color(16, 36, 32, 220));
            Batch.DrawRect(new Rect(Width / 2f - 122, y, 244, 24), new Color(86, 227, 184, 220), 1f);
            Batch.DrawString("MALAM JUMAT KLIWON - RW 04 SIAGA", new Vector2(Width / 2f - 110, y + 7), new Color(138, 255, 220));
            y += 28;
        }
        if (Simulation.CulturalEvent.IsActive)
        {
            Batch.FillRect(new Rect(Width / 2f - 108, y, 216, 24), new Color(46, 28, 16, 220));
            Batch.DrawRect(new Rect(Width / 2f - 108, y, 216, 24), new Color(242, 200, 100, 220), 1f);
            Batch.DrawString("EVENT BUDAYA DESA BERLANGSUNG!", new Vector2(Width / 2f - 96, y + 7), new Color(255, 226, 132));
        }
        Batch.End();
    }

    // ==================== AMBIENT PARTICLES ====================

    private void SpawnBuildDust(int gx, int gy)
    {
        Vector2 p = IsoMath.GridToWorld(gx, gy, Simulation.GetTile(gx, gy).Elevation);
        for (int i = 0; i < 12; i++)
        {
            float a = i * (MathF.Tau / 12f);
            SpawnParticle(p, new Vector2(MathF.Cos(a) * 32f, MathF.Sin(a) * 18f - 14f), 0.55f, 3.2f, new Color(232, 212, 168, 210));
        }
    }

    private void SpawnParticle(Vector2 pos, Vector2 vel, float life, float size, Color color)
    {
        _particles[_particleCursor] = new AmbientParticle
        {
            Pos = pos, Vel = vel, Life = life, MaxLife = life, Size = size, Color = color
        };
        _particleCursor = (_particleCursor + 1) % _particles.Length;
    }

    private void UpdateAmbientParticles(float dt)
    {
        for (int i = 0; i < _particles.Length; i++)
        {
            if (_particles[i].Life <= 0f) continue;
            _particles[i].Life -= dt;
            _particles[i].Pos += _particles[i].Vel * dt;
        }

        Rect vis = Camera.VisibleBounds;

        // Heavy tropical rain streaks
        if (Simulation.Weather == WeatherType.HujanDeras)
        {
            for (int i = 0; i < 6; i++)
            {
                float rx = vis.X + Random.Shared.NextSingle() * vis.Width;
                float ry = vis.Y + Random.Shared.NextSingle() * vis.Height * 0.4f;
                SpawnParticle(new Vector2(rx, ry), new Vector2(-95f, 260f), 0.7f, 2f, new Color(168, 214, 246, 165));
            }
        }
        // Nighttime golden fireflies (Kunang-Kunang!)
        else if (Simulation.IsNight && Random.Shared.NextDouble() < 0.35)
        {
            float rx = vis.X + Random.Shared.NextSingle() * vis.Width;
            float ry = vis.Y + Random.Shared.NextSingle() * vis.Height;
            Color glow = Simulation.IsJumatKliwon ? new Color(102, 255, 206, 215) : new Color(255, 236, 118, 215);
            SpawnParticle(new Vector2(rx, ry), new Vector2((Random.Shared.NextSingle() - 0.5f) * 16f, -8f), 1.8f, 2.4f, glow);
        }

        // Festival confetti during Karnaval 17 Agustus / Hajatan!
        if (Simulation.CulturalEvent.IsActive && Random.Shared.NextDouble() < 0.7)
        {
            Vector2 center = IsoMath.GridToWorld(Simulation.CulturalEvent.CenterX, Simulation.CulturalEvent.CenterY, 2f);
            Color col = (Random.Shared.Next(3)) switch
            {
                0 => new Color(238, 52, 52),
                1 => Color.White,
                _ => new Color(255, 208, 68)
            };
            SpawnParticle(center + new Vector2((Random.Shared.NextSingle() - 0.5f) * 260f, -90f),
                new Vector2((Random.Shared.NextSingle() - 0.5f) * 28f, 44f), 1.9f, 3f, col);
        }

        // Volcanic eruption glowing ash embers!
        if (Simulation.ActiveDisaster.Type == DisasterType.LetusanGunung)
        {
            float rx = vis.X + Random.Shared.NextSingle() * vis.Width;
            SpawnParticle(new Vector2(rx, vis.Y), new Vector2(36f, 88f), 1.5f, 3f, new Color(255, 116, 48, 220));
        }
    }

    private void DrawAmbientParticles()
    {
        for (int i = 0; i < _particles.Length; i++)
        {
            ref readonly var p = ref _particles[i];
            if (p.Life <= 0f) continue;
            float alpha = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            var col = p.Color.WithAlpha((byte)(p.Color.A * alpha));
            if (Simulation.Weather == WeatherType.HujanDeras && p.Vel.Y > 150f)
                Batch.DrawLine(p.Pos, p.Pos - new Vector2(-4f, 12f), col, 1.2f);
            else
                Batch.FillCircle(p.Pos, p.Size, col);
        }
    }

    // ==================== MINIMAP RENDER ====================

    public void RefreshMinimap()
    {
        int s = Simulation.MapSize;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                ref readonly var t = ref Simulation.GetTileRef(x, y);
                Color col = t.Building != BuildingType.None
                    ? Color.FromHex(BuildingCatalog.ByType[t.Building].AccentHex)
                    : t.Terrain switch
                    {
                        TerrainType.River => new Color(46, 138, 178),
                        TerrainType.FertileSoil => new Color(88, 134, 62),
                        TerrainType.Forest => new Color(48, 96, 48),
                        TerrainType.Highland => new Color(116, 126, 86),
                        TerrainType.VolcanoSlope => new Color(96, 86, 84),
                        TerrainType.Sand => new Color(188, 166, 114),
                        _ => new Color(76, 128, 64)
                    };

                uint pm = col.Premultiplied();
                int px = x * 2;
                int py = y * 2;
                MinimapTexture.Pixels[py * 72 + px] = pm;
                MinimapTexture.Pixels[py * 72 + px + 1] = pm;
                MinimapTexture.Pixels[(py + 1) * 72 + px] = pm;
                MinimapTexture.Pixels[(py + 1) * 72 + px + 1] = pm;
            }
        }

        // Mark supernatural spirits in vivid spectral cyan on minimap!
        for (int i = 0; i < Simulation.MysticalEntities.Count; i++)
        {
            var m = Simulation.MysticalEntities[i];
            int px = Math.Clamp((int)m.PosX * 2, 0, 70);
            int py = Math.Clamp((int)m.PosY * 2, 0, 70);
            uint pm = new Color(86, 255, 212).Premultiplied();
            MinimapTexture.Pixels[py * 72 + px] = pm;
            MinimapTexture.Pixels[py * 72 + px + 1] = pm;
        }

        MinimapTexture.MarkDirty();
    }

    private static float ComputeNightFactor(float hour)
    {
        if (hour >= 7.5f && hour <= 16.5f) return 0f;
        if (hour > 16.5f && hour < 19.5f) return (hour - 16.5f) / 3f;
        if (hour >= 19.5f || hour <= 4.5f) return 1f;
        return 1f - (hour - 4.5f) / 3f;
    }

    private static Color ComputeSkyColor(float hour, bool jumatKliwon)
    {
        float nf = ComputeNightFactor(hour);
        Color day = new(34, 52, 56);
        Color dusk = new(44, 32, 34);
        Color night = jumatKliwon ? new(10, 24, 24) : new(14, 18, 28);
        return nf < 0.5f ? Color.Lerp(day, dusk, nf * 2f) : Color.Lerp(dusk, night, (nf - 0.5f) * 2f);
    }

    public override void Dispose()
    {
        Audio.Dispose();
        base.Dispose();
    }
}
