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
/// Blitz.Net 2D isometric game host for Sim Ndeso (v1.1 Illustrated HD Graphics Engine).
/// Renders 128x64 seamless sunlit meadows, lush woodland canopies, timber river bridges,
/// crosswalked asphalt roads, 48 hand-inked 128x168 Nusantara structures, detailed walking
/// villagers, cruising Angkot/Motor/Pikap/Becak traffic, soaring bird flocks, glowing
/// Nusantara spirits, UFO tractor beams, dynamic 2D lighting, and Pelog Gamelan audio.
/// </summary>
public sealed class SimNdesoGame : Game
{
    public VillageSimulation Simulation { get; }
    public VillageAudioEngine Audio { get; }
    public VillageSpriteAtlas Atlas { get; private set; } = null!;
    public EntitySpriteAtlas Entities { get; private set; } = null!;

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
    public event Action<string, string, bool>? ActionFeedback;

    // Blitz.Net graphics subsystems
    private readonly LightingSystem _lighting = new() { Downscale = 2, ShadowBins = 240, ShadowSoftness = 2 };
    private readonly PostProcessor _post = new();
    private readonly BloomEffect _bloom = new() { Threshold = 0.84f, Intensity = 0.24f, Radius = 3, Passes = 1 };
    private readonly VignetteEffect _vignette = new() { Strength = 0.24f, Radius = 0.85f };

    // Pre-allocated light pool (zero per-frame GC allocation)
    private readonly PointLight2D[] _pointLightPool = new PointLight2D[48];
    private readonly SpotLight2D _ufoBeamLight = new() { Radius = 310f, ConeAngle = 0.50f, Color = new Color(82, 245, 168), Intensity = 1.05f, CastShadows = false };

    // Pooled weather & ambient particles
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

    // Pooled road-cruising Indonesian village vehicles (Angkot, Ojek, Pikap Sayur, Becak!)
    private struct RoadVehicle
    {
        public bool Active;
        public VillageVehicleKind Kind;
        public float X, Y;
        public int TargetX, TargetY;
        public int PrevX, PrevY;
        public float Speed;
        public byte FacingDir;
    }
    private readonly RoadVehicle[] _vehicles = new RoadVehicle[16];

    // Zero-allocation per-diagonal depth-sort buckets for true isometric building occlusion
    private List<int>[] _vehicleBuckets = [];
    private List<int>[] _villagerBuckets = [];
    private List<int>[] _ghostBuckets = [];

    // Pooled gliding bird flock (ref5.png overhead sky wildlife!)
    private struct SkyBird
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float FlapPhase;
    }
    private readonly SkyBird[] _birds = new SkyBird[10];

    // Camera dragging & zoom (calibrated for crisp 128x64 HD tiles)
    private bool _draggingCamera;
    private Vector2 _lastMouse;
    private float _targetZoom = 0.72f;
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
            ClearColor = new Color(42, 68, 56)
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
        Entities = new EntitySpriteAtlas();
        CenterCameraOnTile(18, 16);
        Camera.Zoom = _targetZoom;
        Camera.PixelSnap = true;
        SeedVehiclesAndBirds();
        RefreshMinimap();
    }

    public void CenterCameraOnTile(float gx, float gy)
    {
        Camera.Position = IsoMath.GridToWorld(gx, gy, 2f);
    }

    public void ZoomBy(float delta)
    {
        _targetZoom = Math.Clamp(_targetZoom + delta, 0.36f, 1.55f);
    }

    public void TriggerShake(float strength = 7f, float duration = 0.45f) => Camera.Shake(strength, duration);

    public void ResetAmbientTraffic() => SeedVehiclesAndBirds();

    private void SeedVehiclesAndBirds()
    {
        // Spawn soaring daytime bird flock over Kali Ndeso
        Vector2 origin = IsoMath.GridToWorld(12, 12, 4);
        for (int i = 0; i < _birds.Length; i++)
        {
            _birds[i] = new SkyBird
            {
                Pos = origin + new Vector2((i - 5) * 34f, MathF.Abs(i - 5) * 14f - 180f),
                Vel = new Vector2(44f, 18f),
                FlapPhase = i * 0.7f
            };
        }

        // Seed vehicles onto existing road tiles
        var roads = new List<(int X, int Y)>();
        for (int y = 0; y < Simulation.MapSize; y++)
            for (int x = 0; x < Simulation.MapSize; x++)
                if (IsRoadTile(x, y))
                    roads.Add((x, y));

        for (int i = 0; i < _vehicles.Length; i++)
        {
            if (roads.Count == 0) { _vehicles[i].Active = false; continue; }
            var r = roads[(i * 7 + 3) % roads.Count];
            _vehicles[i] = new RoadVehicle
            {
                Active = true,
                Kind = (VillageVehicleKind)(i % 4),
                X = r.X,
                Y = r.Y,
                TargetX = r.X,
                TargetY = r.Y,
                PrevX = r.X,
                PrevY = r.Y,
                Speed = (i % 4) switch
                {
                    1 => 3.2f, // Motor Ojek fast!
                    0 => 2.5f, // Angkot
                    2 => 2.2f, // Pikap Sayur
                    _ => 1.45f // Becak leisurely
                }
            };
            PickNextRoadTile(ref _vehicles[i]);
        }
    }

    private bool IsRoadTile(int x, int y)
    {
        if (!Simulation.InBounds(x, y)) return false;
        var b = Simulation.GetTile(x, y).Building;
        return b is BuildingType.JalanAspal or BuildingType.JalanTanah;
    }

    private void PickNextRoadTile(ref RoadVehicle v)
    {
        int cx = Math.Clamp((int)MathF.Round(v.X), 0, Simulation.MapSize - 1);
        int cy = Math.Clamp((int)MathF.Round(v.Y), 0, Simulation.MapSize - 1);
        Span<(int X, int Y)> dirs = [(cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)];
        Span<(int X, int Y)> valid = stackalloc (int, int)[4];
        int count = 0;

        for (int i = 0; i < 4; i++)
        {
            if (IsRoadTile(dirs[i].X, dirs[i].Y) && (dirs[i].X != v.PrevX || dirs[i].Y != v.PrevY))
                valid[count++] = dirs[i];
        }

        if (count == 0)
        {
            // Dead end: turn around
            for (int i = 0; i < 4; i++)
                if (IsRoadTile(dirs[i].X, dirs[i].Y))
                    valid[count++] = dirs[i];
        }

        if (count > 0)
        {
            var next = valid[Random.Shared.Next(count)];
            v.PrevX = cx;
            v.PrevY = cy;
            v.TargetX = next.X;
            v.TargetY = next.Y;
            v.FacingDir = IsoDirectionMath.FromGridDelta(next.X - cx, next.Y - cy, v.FacingDir);
        }
    }

    private void UpdateVehiclesAndBirds(float dt)
    {
        float simDt = dt * Math.Max(0.4f, SimulationSpeed);
        for (int i = 0; i < _vehicles.Length; i++)
        {
            ref var v = ref _vehicles[i];
            if (!v.Active) continue;
            float dx = v.TargetX - v.X;
            float dy = v.TargetY - v.Y;
            float d2 = dx * dx + dy * dy;
            if (d2 < 0.015f)
            {
                v.X = v.TargetX;
                v.Y = v.TargetY;
                PickNextRoadTile(ref v);
            }
            else
            {
                float d = MathF.Sqrt(d2);
                float step = v.Speed * simDt;
                v.X += (dx / d) * MathF.Min(step, d);
                v.Y += (dy / d) * MathF.Min(step, d);
                v.FacingDir = IsoDirectionMath.FromGridDelta(dx, dy, v.FacingDir);
            }
        }

        // Gliding birds loop lazily across the sky
        Rect vis = Camera.VisibleBounds;
        for (int i = 0; i < _birds.Length; i++)
        {
            _birds[i].Pos += _birds[i].Vel * dt;
            _birds[i].FlapPhase += dt * 7.5f;
            if (_birds[i].Pos.X > vis.Right + 500f)
                _birds[i].Pos = new Vector2(vis.X - 420f - i * 18f, vis.Y + 80f + (i % 5) * 42f);
        }
    }

    protected override void Update(in GameTime time)
    {
        float dt = time.Delta;
        _animClock += dt;

        // 1. Camera controls (WASD / Arrows + right/middle drag + scroll zoom)
        Vector2 pan = Vector2.Zero;
        if (Input.IsDown(Keys.W) || Input.IsDown(Keys.Up)) pan.Y -= 1f;
        if (Input.IsDown(Keys.S) || Input.IsDown(Keys.Down)) pan.Y += 1f;
        if (Input.IsDown(Keys.A) || Input.IsDown(Keys.Left)) pan.X -= 1f;
        if (Input.IsDown(Keys.D) || Input.IsDown(Keys.Right)) pan.X += 1f;

        if (pan.LengthSquared() > 0.01f)
            Camera.Position += Vector2.Normalize(pan) * (620f / Camera.Zoom) * dt;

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
            _targetZoom = Math.Clamp(_targetZoom + Input.WheelDelta * 0.08f, 0.36f, 1.55f);

        Camera.Zoom += (_targetZoom - Camera.Zoom) * MathF.Min(1f, dt * 11f);
        ClampCamera();
        Camera.Update(dt);

        // Quick hotkeys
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

        // 3. Advance village simulation + living traffic/wildlife
        if (!Paused && SimulationSpeed > 0f)
        {
            Simulation.Step(dt * SimulationSpeed);
            UpdateVehiclesAndBirds(dt);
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
            Math.Clamp(Camera.Position.X, minP.X - 140f, maxP.X + 140f),
            Math.Clamp(Camera.Position.Y, topP.Y - 120f, botP.Y + 120f));
    }

    // ==================== MAIN HD ILLUSTRATED RENDER PASS ====================

    protected override void Draw(in GameTime time)
    {
        float nightFactor = ComputeNightFactor(Simulation.TimeOfDay);
        Color skyColor = ComputeSkyColor(Simulation.TimeOfDay, Simulation.IsJumatKliwon);
        Framebuffer.Clear(skyColor);

        Rect vis = Camera.VisibleBounds;
        float padX = 180f;
        float padY = 230f;
        float minX = vis.X - padX, maxX = vis.Right + padX;
        float minY = vis.Y - padY, maxY = vis.Bottom + padY;

        int lightCount = 0;
        _lighting.Lights.Clear();

        Batch.Begin(Framebuffer, Camera.GetViewMatrix(), BlendMode.Alpha);

        DrawMapBorderShadow();

        // Depth-sorted painter's algorithm: diagonal sum (x + y) back-to-front
        // Interleaves vehicles, villagers & spirits per diagonal for true building occlusion!
        int size = Simulation.MapSize;
        int maxSum = (size - 1) * 2;
        PrepareDepthBuckets(maxSum);

        int riverAnimFrame = (int)(_animClock * 5.2f) & (VillageSpriteAtlas.RiverAnimFrames - 1);
        int canalAnimFrame = (int)(_animClock * 5.6f) & (VillageSpriteAtlas.CanalAnimFrames - 1);

        for (int sum = 0; sum <= maxSum; sum++)
        {
            int xStart = Math.Max(0, sum - (size - 1));
            int xEnd = Math.Min(size - 1, sum);

            for (int x = xStart; x <= xEnd; x++)
            {
                int y = sum - x;
                ref readonly var tile = ref Simulation.GetTileRef(x, y);
                Vector2 worldPos = IsoMath.GridToWorld(x, y, tile.Elevation);

                if (worldPos.X < minX || worldPos.X > maxX || worldPos.Y < minY || worldPos.Y > maxY)
                    continue;

                // 1. Multi-variant seamless organic terrain slab (with 8-frame flowing river animation!)
                Texture2D terrainTex;
                Color terrainTint = Color.White;
                if (tile.Terrain == TerrainType.River)
                {
                    terrainTex = Atlas.GetRiverFrame(x, y, riverAnimFrame);
                    float shimmer = 0.96f + 0.04f * MathF.Sin(_animClock * 3.1f + x * 0.65f + y * 0.55f);
                    terrainTint = new Color(shimmer, shimmer, 1f, 1f);
                }
                else
                {
                    terrainTex = Atlas.GetTerrainVariant(tile.Terrain, x, y);
                }
                Batch.Draw(terrainTex, new Vector2(worldPos.X - VillageSpriteAtlas.TileAnchorX, worldPos.Y - VillageSpriteAtlas.TileAnchorY), terrainTint);

                // Subtle live specular glints dancing across sunlit river surface
                if (tile.Terrain == TerrainType.River && !tile.HasBuilding && nightFactor < 0.7f)
                {
                    float gl = MathF.Sin(_animClock * 4.2f + x * 2.3f + y * 1.9f);
                    if (gl > 0.62f)
                    {
                        float gxOff = MathF.Cos(x * 3.1f + y * 1.7f) * 22f;
                        float gyOff = 6f + MathF.Sin(x * 1.9f + y * 2.7f) * 9f;
                        int ga = (int)((gl - 0.62f) / 0.38f * 190f * (1f - nightFactor * 0.6f));
                        Batch.DrawLine(
                            worldPos + new Vector2(gxOff - 4f, gyOff),
                            worldPos + new Vector2(gxOff + 4f, gyOff),
                            new Color(240, 252, 255, ga), 1.5f);
                    }
                }

                // Subtle feathered wildflower meadow accents on open sunlit grass
                if (!tile.HasBuilding && tile.Terrain is TerrainType.Grass or TerrainType.FertileSoil && OverlayMode == MapOverlayMode.Normal)
                {
                    int decoHash = Math.Abs(x * 41 + y * 29 + x * y * 3);
                    if (decoHash % 11 == 0 && Atlas.DecoWildflowers is { } wfTex)
                    {
                        Batch.Draw(wfTex,
                            new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY),
                            new Color(255, 255, 255, 220));
                    }
                    else if (decoHash % 31 == 5 && Atlas.DecoHibiscus is { } hbTex)
                    {
                        Batch.Draw(hbTex,
                            new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY),
                            Color.White);
                    }
                }

                // Flooded tile overlay with live rippling floodwater streaks
                if (tile.IsFlooded)
                {
                    DrawIsoDiamondWorld(worldPos, IsoMath.HalfW - 2f, IsoMath.HalfH - 1f, new Color(56, 152, 206, 145));
                    float fw = ((_animClock * 18f + x * 7f + y * 11f) % 28f) - 14f;
                    Batch.DrawLine(
                        worldPos + new Vector2(fw - 10f, 2f),
                        worldPos + new Vector2(fw + 10f, -2f),
                        new Color(196, 240, 255, 130), 1.6f);
                }

                // Crop Circle rare phenomenon glowing rings!
                if (tile.HasCropCircle)
                {
                    Batch.DrawCircle(worldPos, 24f, new Color(118, 255, 196, 215), 2.5f);
                    Batch.DrawCircle(worldPos, 13f, new Color(242, 218, 98, 200), 2f);
                }

                // 2. Data Overlay (SimCity 2000 heatmap)
                if (OverlayMode != MapOverlayMode.Normal)
                    DrawDataOverlayTile(worldPos, in tile);

                if (ShowTileGrid)
                    DrawIsoDiamondOutline(worldPos, IsoMath.HalfW, IsoMath.HalfH, new Color(244, 235, 220, 44), 1.2f);

                // 3. Auto-tiled Roads, Timber Bridges over River, Animated Canals, Woodland Canopies & Buildings
                if (tile.Building is BuildingType.JalanTanah or BuildingType.JalanAspal)
                {
                    if (tile.Terrain == TerrainType.River)
                    {
                        bool ew = (tile.RoadMask & (2 | 8)) != 0 || (tile.RoadMask & (1 | 4)) == 0;
                        var bridgeTex = ew ? Atlas.BridgeEW : Atlas.BridgeNS;
                        Batch.Draw(bridgeTex,
                            new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY - 6f), Color.White);
                    }
                    else
                    {
                        var roadArr = tile.Building == BuildingType.JalanAspal ? Atlas.AsphaltRoads : Atlas.DirtRoads;
                        Batch.Draw(roadArr[tile.RoadMask & 15],
                            new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY), Color.White);
                    }
                }
                else if (tile.Building == BuildingType.SaluranIrigasi)
                {
                    Batch.Draw(Atlas.IrrigationCanals[tile.IrrigationMask & 15, canalAnimFrame],
                        new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY), Color.White);
                }
                else if (tile.HasBuilding && Atlas.Buildings.TryGetValue(tile.Building, out var bTex))
                {
                    // Rich natural emerald + golden harvest paddy mosaic on mature Sawah tiles!
                    bool isGoldenHarvest = tile.Building == BuildingType.Sawah && Atlas.SawahPanen is not null
                        && tile.GrowthProgress >= 0.72f && Math.Abs(x * 7 + y * 13) % 3 == 0;
                    if (isGoldenHarvest && Atlas.SawahPanen is { } panenTex)
                    {
                        bTex = panenTex;
                    }

                    float pop = tile.BuildAnimTimer > 0f
                        ? 1f + MathF.Sin((1f - tile.BuildAnimTimer / 0.45f) * MathF.PI) * 0.14f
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

                    DrawBuildingLiveAnimations(worldPos, tile.Building, x, y, isGoldenHarvest);
                }
                else if (tile.Terrain == TerrainType.Forest)
                {
                    // 6 base-free tropical tree groves melting seamlessly into sunlit grass!
                    int fIdx = Math.Abs(x * 37 + y * 53) % Atlas.ForestCanopies.Length;
                    Batch.Draw(Atlas.ForestCanopies[fIdx],
                        new Vector2(worldPos.X - VillageSpriteAtlas.BldgAnchorX, worldPos.Y - VillageSpriteAtlas.BldgAnchorY), Color.White);
                }

                // 4. Register dynamic 2D point lights during twilight/night
                if (nightFactor > 0.12f && tile.HasBuilding && lightCount < _pointLightPool.Length - 8)
                {
                    TryEmitBuildingLight(worldPos, tile.Building, ref lightCount, nightFactor);
                }
            }

            // 5-7. Depth-interleaved dynamic entities on diagonal `sum`:
            //      Vehicles -> Villagers -> Supernatural spirits
            DrawVehicleBucket(sum, minX, maxX, minY, maxY, nightFactor, ref lightCount);
            DrawVillagerBucket(sum, minX, maxX, minY, maxY, nightFactor, ref lightCount);
            DrawMysticalBucket(sum, ref lightCount);
        }

        // 8. Rare Phenomenon UFO Saucer + Tractor Beam + Spotted Levitating Cow!
        DrawRarePhenomenon();

        // 9. Soaring Daylight Bird Flock (ref5.png sky wildlife!)
        if (!Simulation.IsNight && Simulation.Weather != WeatherType.HujanDeras)
            DrawSkyBirds();

        // 10. Selected & Hovered tile highlight + placement ghost preview
        DrawSelectionAndHover();

        // 11. Ambient Particles (rain, kunang-kunang, 17-Agustus confetti, embers, construction dust)
        DrawAmbientParticles();

        Batch.End();

        // 12. Dynamic 2D LightingSystem pass
        ApplyAtmosphericLighting(nightFactor);

        // 13. Subtle PostProcessing (warm lantern bloom + soft framing vignette)
        _bloom.Enabled = nightFactor > 0.3f || Simulation.RarePhenomenon.ActiveType != RarePhenomenonType.None;
        _bloom.Intensity = 0.16f + nightFactor * 0.14f;
        _vignette.Strength = 0.20f + nightFactor * 0.18f + (Simulation.IsJumatKliwon ? 0.06f : 0f);
        _post.Apply(Framebuffer);

        DrawCanvasLiveBadges();
    }

    private void DrawMapBorderShadow()
    {
        int s = Simulation.MapSize;
        var top = IsoMath.GridToWorld(0, 0, 0) + new Vector2(0, -32);
        var right = IsoMath.GridToWorld(s - 1, 0, 0) + new Vector2(72, 8);
        var bot = IsoMath.GridToWorld(s - 1, s - 1, 0) + new Vector2(0, 64);
        var left = IsoMath.GridToWorld(0, s - 1, 0) + new Vector2(-72, 8);
        Batch.FillQuad(top, right, bot, left, new Color(10, 18, 16, 115));
    }

    private void DrawBuildingLiveAnimations(Vector2 w, BuildingType b, int gx, int gy, bool isGoldenHarvest)
    {
        switch (b)
        {
            case BuildingType.Sawah when !isGoldenHarvest:
                // Delicate animated sunlit shimmer glints across flooded paddy water!
                for (int s = 0; s < 2; s++)
                {
                    float pulse = MathF.Sin(_animClock * 3.4f + gx * 1.9f + gy * 2.7f + s * 3.1f);
                    if (pulse > 0.35f)
                    {
                        float sx = (s == 0 ? -16f : 14f) + MathF.Sin(_animClock * 1.1f + gx + s) * 4f;
                        float sy = (s == 0 ? -4f : 5f);
                        int a = (int)((pulse - 0.35f) / 0.65f * 175f);
                        Batch.DrawLine(w + new Vector2(sx - 4f, sy), w + new Vector2(sx + 4f, sy), new Color(216, 248, 255, a), 1.4f);
                    }
                }
                break;

            case BuildingType.KolamLele:
            case BuildingType.KolamNila:
            case BuildingType.Tambak:
            case BuildingType.EmpangPemancingan:
                // Expanding concentric water ripples + sunlit fish-pond sparkles!
                float phase = (_animClock * 0.85f + (gx * 0.37f + gy * 0.61f)) % 1f;
                float rPond = 3f + phase * 15f;
                int aPond = Math.Clamp((int)((1f - phase) * 165f), 0, 165);
                Batch.DrawCircle(w + new Vector2(MathF.Sin(gx + gy) * 6f, 2f), rPond, new Color(206, 246, 255, aPond), 1.4f);
                float glint = MathF.Sin(_animClock * 4.5f + gx * 2.1f + gy);
                if (glint > 0.45f)
                {
                    int ga = (int)((glint - 0.45f) / 0.55f * 195f);
                    Batch.DrawLine(w + new Vector2(-10f, -2f), w + new Vector2(-2f, -2f), new Color(238, 254, 255, ga), 1.4f);
                }
                break;

            case BuildingType.Dangdutan:
            case BuildingType.OrganTunggal:
                float sweep = MathF.Sin(_animClock * 4.5f + gx) * 26f;
                Color beamCol = ((int)(_animClock * 3f) % 2 == 0)
                    ? new Color(242, 78, 178, 64)
                    : new Color(78, 232, 246, 64);
                Batch.FillTriangle(w + new Vector2(0, -48), w + new Vector2(sweep - 22, -96), w + new Vector2(sweep + 16, -96), beamCol);
                break;

            case BuildingType.KuburanKeramat:
                float wy = MathF.Sin(_animClock * 1.8f + gx * 1.7f) * 5f;
                float wx = MathF.Cos(_animClock * 1.3f + gy) * 9f;
                Batch.FillCircle(w + new Vector2(wx, -18f + wy), 9f, new Color(86, 227, 184, 52));
                break;

            case BuildingType.PosKamling when Simulation.IsKentonganRondaActive:
                float r = 18f + ((_animClock * 84f) % 78f);
                int alpha = Math.Clamp((int)((1f - r / 96f) * 210f), 0, 210);
                Batch.DrawCircle(w + new Vector2(0, -16), r, new Color(242, 200, 100, alpha), 3f);
                break;
        }
    }

    private void PrepareDepthBuckets(int maxSum)
    {
        int needed = maxSum + 1;
        if (_vehicleBuckets.Length != needed)
        {
            _vehicleBuckets = new List<int>[needed];
            _villagerBuckets = new List<int>[needed];
            _ghostBuckets = new List<int>[needed];
            for (int i = 0; i < needed; i++)
            {
                _vehicleBuckets[i] = new List<int>(4);
                _villagerBuckets[i] = new List<int>(6);
                _ghostBuckets[i] = new List<int>(2);
            }
        }
        else
        {
            for (int i = 0; i < needed; i++)
            {
                _vehicleBuckets[i].Clear();
                _villagerBuckets[i].Clear();
                _ghostBuckets[i].Clear();
            }
        }

        for (int i = 0; i < _vehicles.Length; i++)
        {
            if (!_vehicles[i].Active) continue;
            int b = Math.Clamp((int)MathF.Floor(_vehicles[i].X + _vehicles[i].Y + 0.55f), 0, maxSum);
            _vehicleBuckets[b].Add(i);
        }

        var villagers = Simulation.Villagers;
        for (int i = 0; i < villagers.Count; i++)
        {
            var v = villagers[i];
            int b = Math.Clamp((int)MathF.Floor(v.PosX + v.PosY + 0.55f), 0, maxSum);
            _villagerBuckets[b].Add(i);
        }

        var spirits = Simulation.MysticalEntities;
        for (int i = 0; i < spirits.Count; i++)
        {
            var m = spirits[i];
            if (!m.Active) continue;
            int b = Math.Clamp((int)MathF.Floor(m.PosX + m.PosY + 0.55f), 0, maxSum);
            _ghostBuckets[b].Add(i);
        }
    }

    private void DrawVehicleBucket(int sum, float minX, float maxX, float minY, float maxY, float nightFactor, ref int lightCount)
    {
        var bucket = _vehicleBuckets[sum];
        for (int idx = 0; idx < bucket.Count; idx++)
        {
            int i = bucket[idx];
            ref readonly var v = ref _vehicles[i];
            int gx = Math.Clamp((int)MathF.Round(v.X), 0, Simulation.MapSize - 1);
            int gy = Math.Clamp((int)MathF.Round(v.Y), 0, Simulation.MapSize - 1);
            float elev = Simulation.GetTile(gx, gy).Elevation;
            Vector2 p = IsoMath.GridToWorld(v.X, v.Y, elev);
            if (p.X < minX || p.X > maxX || p.Y < minY || p.Y > maxY) continue;

            // Indonesian Left-Hand Traffic (LHD) lane offset so opposing vehicles never collide!
            Vector2 laneOffset = v.FacingDir switch
            {
                IsoDirectionMath.SE => new Vector2(5.0f, -2.5f),
                IsoDirectionMath.NW => new Vector2(-5.0f, 2.5f),
                IsoDirectionMath.SW => new Vector2(5.0f, 2.5f),
                _ => new Vector2(-5.0f, -2.5f)
            };
            p += laneOffset;

            float bounce = MathF.Abs(MathF.Sin(_animClock * (11f + v.Speed * 2f) + i * 1.7f)) * 1.25f;
            var tex = Entities.GetVehicleDir(v.Kind, v.FacingDir);
            Batch.Draw(tex, new Vector2(p.X - EntitySpriteAtlas.VehAnchorX, p.Y - EntitySpriteAtlas.VehAnchorY - bounce), Color.White);

            if (nightFactor > 0.35f && lightCount < _pointLightPool.Length)
            {
                Vector2 headlightOffset = v.FacingDir switch
                {
                    IsoDirectionMath.SE => new Vector2(18f, 6f),
                    IsoDirectionMath.SW => new Vector2(-18f, 6f),
                    IsoDirectionMath.NW => new Vector2(-16f, -12f),
                    _ => new Vector2(16f, -12f)
                };
                var l = _pointLightPool[lightCount++];
                l.Position = p + headlightOffset;
                l.Color = new Color(255, 236, 166);
                l.Radius = 74f;
                l.Intensity = 0.48f * nightFactor;
                l.Flicker = 0.02f;
                _lighting.Lights.Add(l);
            }
        }
    }

    private void DrawVillagerBucket(int sum, float minX, float maxX, float minY, float maxY, float nightFactor, ref int lightCount)
    {
        var bucket = _villagerBuckets[sum];
        var list = Simulation.Villagers;
        for (int idx = 0; idx < bucket.Count; idx++)
        {
            var v = list[bucket[idx]];
            int gx = Math.Clamp((int)MathF.Round(v.PosX), 0, Simulation.MapSize - 1);
            int gy = Math.Clamp((int)MathF.Round(v.PosY), 0, Simulation.MapSize - 1);
            float elev = Simulation.GetTile(gx, gy).Elevation;
            Vector2 p = IsoMath.GridToWorld(v.PosX, v.PosY, elev);

            if (p.X < minX || p.X > maxX || p.Y < minY || p.Y > maxY) continue;

            byte dir = v.IsMoving
                ? IsoDirectionMath.FromGridDelta(v.TargetX - v.PosX, v.TargetY - v.PosY, v.FacingDir)
                : v.FacingDir;
            // True 4-frame keyframe stride synced with WalkPhase (calm standing pose frame 1 when idle)
            int frame = v.IsMoving ? ((int)MathF.Floor(v.WalkPhase * 1.15f) & 3) : 1;
            float strideBob = v.IsMoving ? ((frame & 1) == 0 ? 1.1f : 0f) : 0f;

            var tex = Entities.GetVillagerFrame(v.Profession, dir, frame);
            Batch.FillCircle(p + new Vector2(0, 1f), 6.5f, new Color(20, 34, 22, 62));
            Batch.Draw(tex, new Vector2(p.X - EntitySpriteAtlas.CharAnchorX, p.Y - EntitySpriteAtlas.CharAnchorY - strideBob), Color.White);

            if (v.State == VillagerState.Celebrating)
                Batch.FillCircle(p + new Vector2(0, -48f - strideBob), 3f, new Color(242, 72, 72));

            if ((v.Profession == Profession.Hansip || v.State == VillagerState.Ronda) && nightFactor > 0.25f && lightCount < _pointLightPool.Length)
            {
                var l = _pointLightPool[lightCount++];
                l.Position = p + new Vector2(0, -16);
                l.Color = new Color(255, 224, 138);
                l.Radius = 96f;
                l.Intensity = 0.56f * nightFactor;
                l.Flicker = 0.06f;
                _lighting.Lights.Add(l);
            }
        }
    }

    private void DrawMysticalBucket(int sum, ref int lightCount)
    {
        var bucket = _ghostBuckets[sum];
        for (int idx = 0; idx < bucket.Count; idx++)
        {
            var m = Simulation.MysticalEntities[bucket[idx]];
            int gx = Math.Clamp((int)MathF.Round(m.PosX), 0, Simulation.MapSize - 1);
            int gy = Math.Clamp((int)MathF.Round(m.PosY), 0, Simulation.MapSize - 1);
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

            byte dir = IsoDirectionMath.FromGridDelta(m.TargetX - m.PosX, m.TargetY - m.PosY, m.FacingDir);
            int frame;
            float hopOrFloat;
            switch (m.Type)
            {
                case MysticalCreatureType.Pocong:
                    // Sync exact 4-frame crouch -> launch -> midair apex -> land cycle!
                    float cyc = (m.AnimPhase * 0.58f) % 4f;
                    frame = (int)cyc & 3;
                    float sub = cyc - MathF.Floor(cyc);
                    hopOrFloat = frame switch
                    {
                        0 => sub * 3f,
                        1 => 5f + sub * 11f,
                        2 => 16f + MathF.Sin(sub * MathF.PI) * 5f,
                        _ => (1f - sub) * 7f
                    };
                    break;

                case MysticalCreatureType.Tuyul:
                    frame = (int)MathF.Floor(m.AnimPhase * 2.1f) & 3;
                    hopOrFloat = (frame is 1 or 3) ? 2.5f : 0f;
                    break;

                case MysticalCreatureType.Genderuwo:
                    frame = (int)MathF.Floor(m.AnimPhase * 1.25f) & 3;
                    hopOrFloat = (frame is 1 or 3) ? 1.2f : 0f;
                    break;

                default: // Kuntilanak, WeweGombel, Leak glide & hover!
                    frame = (int)MathF.Floor(m.AnimPhase * 1.4f) & 3;
                    hopOrFloat = 8f + MathF.Sin(m.AnimPhase) * 5.5f;
                    break;
            }

            var tex = Entities.GetGhostFrame(m.Type, dir, frame);
            Batch.FillCircle(p + new Vector2(0, 2f), 9.5f, new Color(18, 48, 42, 72));
            Batch.Draw(tex, new Vector2(p.X - EntitySpriteAtlas.GhostAnchorX, p.Y - EntitySpriteAtlas.GhostAnchorY - hopOrFloat), Color.White);

            // Health/banish bar above spirit when weakened
            if (m.Health < 98f)
            {
                float pct = Math.Clamp(m.Health / 100f, 0f, 1f);
                Batch.FillRect(new Rect(p.X - 16, p.Y - 64 - hopOrFloat, 32, 5), new Color(18, 22, 24, 210));
                Batch.FillRect(new Rect(p.X - 16, p.Y - 64 - hopOrFloat, 32 * pct, 5), auraColor);
            }

            if (lightCount < _pointLightPool.Length)
            {
                var l = _pointLightPool[lightCount++];
                l.Position = p + new Vector2(0, -24f - hopOrFloat * 0.5f);
                l.Color = auraColor;
                l.Radius = 115f;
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
        float hover = 116f + MathF.Sin(_animClock * 3.5f) * 9f;
        Vector2 saucer = ground + new Vector2(0, -hover);

        // Volumetric emerald tractor beam!
        Batch.FillTriangle(saucer + new Vector2(0, 8), ground + new Vector2(-42, 8), ground + new Vector2(42, 8), new Color(82, 255, 172, 62));
        Batch.FillTriangle(saucer + new Vector2(0, 8), ground + new Vector2(-18, 4), ground + new Vector2(18, 4), new Color(158, 255, 212, 85));

        // Detailed spotted levitating cow inside tractor beam!
        if (rp.ActiveType == RarePhenomenonType.UfoAbduction)
        {
            float cowLift = rp.BeamProgress * (hover - 28f);
            Vector2 cowPos = ground + new Vector2(MathF.Sin(_animClock * 5f) * 5f, -cowLift);
            Batch.Draw(Entities.CowSprite, cowPos - new Vector2(Entities.CowSprite.Width * 0.5f, Entities.CowSprite.Height * 0.5f), Color.White);
        }

        // Detailed metallic UFO Saucer sprite!
        Batch.Draw(Entities.UfoSaucer, saucer - new Vector2(Entities.UfoSaucer.Width * 0.5f, Entities.UfoSaucer.Height * 0.5f), Color.White);

        _ufoBeamLight.Position = saucer;
        _ufoBeamLight.Direction = MathF.PI * 0.5f;
        _lighting.Lights.Add(_ufoBeamLight);
    }

    private void DrawSkyBirds()
    {
        for (int i = 0; i < _birds.Length; i++)
        {
            Vector2 b = _birds[i].Pos;
            float wing = MathF.Sin(_birds[i].FlapPhase) * 4.5f;
            Color col = new(34, 42, 38, 195);
            Batch.DrawLine(b, b + new Vector2(-7, -2 + wing), col, 1.8f);
            Batch.DrawLine(b, b + new Vector2(7, -2 + wing), col, 1.8f);
        }
    }

    private void DrawSelectionAndHover()
    {
        if (Simulation.InBounds(SelectedTile.X, SelectedTile.Y))
        {
            var st = Simulation.GetTile(SelectedTile.X, SelectedTile.Y);
            Vector2 sp = IsoMath.GridToWorld(SelectedTile.X, SelectedTile.Y, st.Elevation);
            DrawIsoDiamondOutline(sp, IsoMath.HalfW, IsoMath.HalfH, new Color(246, 208, 110, 235), 2.8f);
        }

        if (!Simulation.InBounds(HoveredTile.X, HoveredTile.Y)) return;
        var ht = Simulation.GetTile(HoveredTile.X, HoveredTile.Y);
        Vector2 hp = IsoMath.GridToWorld(HoveredTile.X, HoveredTile.Y, ht.Elevation);

        if (ActiveTool == ToolMode.Build && SelectedBuilding != BuildingType.None)
        {
            bool canPlace = Simulation.CanPlaceBuilding(HoveredTile.X, HoveredTile.Y, SelectedBuilding, out _, out _);
            Color tint = canPlace ? new Color(102, 232, 148, 175) : new Color(238, 82, 72, 175);
            DrawIsoDiamondWorld(hp, IsoMath.HalfW - 2f, IsoMath.HalfH - 1f, tint.WithAlpha((byte)70));
            DrawIsoDiamondOutline(hp, IsoMath.HalfW, IsoMath.HalfH, tint, 2.6f);

            var def = BuildingCatalog.Get(SelectedBuilding);
            if (def is not null)
            {
                float rTiles = MathF.Max(def.LightRadius, MathF.Max(def.SecurityRadius, MathF.Max(def.MysticalWardRadius, def.IrrigationRadius)));
                if (rTiles > 1.5f)
                {
                    Color ringCol = def.IrrigationRadius > 0 ? new Color(72, 198, 242, 145)
                        : def.MysticalWardRadius > 0 ? new Color(92, 232, 186, 145)
                        : new Color(255, 214, 102, 145);
                    Batch.DrawCircle(hp, rTiles * 68f, ringCol, 2f);
                }
            }

            if (Atlas.Buildings.TryGetValue(SelectedBuilding, out var previewTex))
            {
                Batch.Draw(previewTex, new Vector2(hp.X - VillageSpriteAtlas.BldgAnchorX, hp.Y - VillageSpriteAtlas.BldgAnchorY), tint);
            }
        }
        else if (ActiveTool == ToolMode.Bulldoze)
        {
            DrawIsoDiamondWorld(hp, IsoMath.HalfW - 2f, IsoMath.HalfH - 1f, new Color(236, 72, 58, 95));
            DrawIsoDiamondOutline(hp, IsoMath.HalfW, IsoMath.HalfH, new Color(246, 98, 82, 235), 2.6f);
        }
        else
        {
            DrawIsoDiamondOutline(hp, IsoMath.HalfW, IsoMath.HalfH, new Color(255, 244, 214, 195), 2.2f);
        }
    }

    private void DrawDataOverlayTile(Vector2 w, in TileData t)
    {
        Color c = OverlayMode switch
        {
            MapOverlayMode.RtRw => t.RwId switch
            {
                1 => new Color(236, 184, 72, 82),
                2 => new Color(82, 198, 108, 82),
                3 => new Color(76, 178, 236, 82),
                _ => new Color(186, 104, 236, 90)
            },
            MapOverlayMode.SecurityLighting => Color.Lerp(new Color(42, 34, 62, 95), new Color(255, 218, 92, 125), Math.Clamp((t.LightCoverage + t.SecurityCoverage) / 140f, 0f, 1f)),
            MapOverlayMode.MysticalAura => t.MysticalAura > 8f ? new Color(82, 246, 196, Math.Clamp((int)(t.MysticalAura * 1.9f), 35, 185)) : new Color(20, 32, 28, 35),
            MapOverlayMode.EconomyIrrigation => Color.Lerp(new Color(148, 108, 62, 55), new Color(56, 206, 236, 130), t.IrrigationCoverage / 100f),
            MapOverlayMode.LandValue => Color.Lerp(new Color(168, 72, 58, 75), new Color(92, 226, 128, 125), t.LandValue / 100f),
            _ => Color.Transparent
        };
        if (c.A > 0) DrawIsoDiamondWorld(w, IsoMath.HalfW - 2f, IsoMath.HalfH - 1f, c);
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
        light.Position = w + new Vector2(0, -34f);
        light.Radius = def.LightRadius * 48f;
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
        Color nightAmbient = Simulation.IsJumatKliwon ? new(44, 72, 68) : new(52, 60, 88);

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
        if (!Simulation.IsJumatKliwon && !Simulation.CulturalEvent.IsActive && Simulation.RarePhenomenon.ActiveType == RarePhenomenonType.None && Simulation.ActiveDisaster.Type == DisasterType.None)
            return;

        Batch.Begin(Framebuffer);
        int y = 78;
        if (Simulation.IsJumatKliwon && Simulation.IsNight)
        {
            Batch.FillRect(new Rect(Width / 2f - 138, y, 276, 24), new Color(16, 36, 32, 224));
            Batch.DrawRect(new Rect(Width / 2f - 138, y, 276, 24), new Color(86, 227, 184, 220), 1f);
            Batch.DrawString("MALAM JUMAT KLIWON - RW 04 SIAGA", new Vector2(Width / 2f - 126, y + 7), new Color(138, 255, 220));
            y += 28;
        }
        if (Simulation.CulturalEvent.IsActive)
        {
            Batch.FillRect(new Rect(Width / 2f - 124, y, 248, 24), new Color(46, 28, 16, 224));
            Batch.DrawRect(new Rect(Width / 2f - 124, y, 248, 24), new Color(242, 200, 100, 220), 1f);
            Batch.DrawString("EVENT BUDAYA DESA BERLANGSUNG!", new Vector2(Width / 2f - 112, y + 7), new Color(255, 226, 132));
        }
        Batch.End();
    }

    // ==================== AMBIENT PARTICLES ====================

    private void SpawnBuildDust(int gx, int gy)
    {
        Vector2 p = IsoMath.GridToWorld(gx, gy, Simulation.GetTile(gx, gy).Elevation);
        for (int i = 0; i < 14; i++)
        {
            float a = i * (MathF.Tau / 14f);
            SpawnParticle(p, new Vector2(MathF.Cos(a) * 56f, MathF.Sin(a) * 32f - 22f), 0.55f, 5f, new Color(236, 218, 176, 215));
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

        if (Simulation.Weather == WeatherType.HujanDeras)
        {
            for (int i = 0; i < 6; i++)
            {
                float rx = vis.X + Random.Shared.NextSingle() * vis.Width;
                float ry = vis.Y + Random.Shared.NextSingle() * vis.Height * 0.4f;
                SpawnParticle(new Vector2(rx, ry), new Vector2(-140f, 380f), 0.7f, 2.5f, new Color(168, 214, 246, 170));
            }
        }
        else if (Simulation.IsNight && Random.Shared.NextDouble() < 0.38)
        {
            float rx = vis.X + Random.Shared.NextSingle() * vis.Width;
            float ry = vis.Y + Random.Shared.NextSingle() * vis.Height;
            Color glow = Simulation.IsJumatKliwon ? new Color(102, 255, 206, 215) : new Color(255, 236, 118, 215);
            SpawnParticle(new Vector2(rx, ry), new Vector2((Random.Shared.NextSingle() - 0.5f) * 24f, -14f), 1.8f, 3.6f, glow);
        }

        if (Simulation.CulturalEvent.IsActive && Random.Shared.NextDouble() < 0.7)
        {
            Vector2 center = IsoMath.GridToWorld(Simulation.CulturalEvent.CenterX, Simulation.CulturalEvent.CenterY, 2f);
            Color col = (Random.Shared.Next(3)) switch
            {
                0 => new Color(238, 52, 52),
                1 => Color.White,
                _ => new Color(255, 208, 68)
            };
            SpawnParticle(center + new Vector2((Random.Shared.NextSingle() - 0.5f) * 420f, -150f),
                new Vector2((Random.Shared.NextSingle() - 0.5f) * 44f, 68f), 1.9f, 4.5f, col);
        }

        if (Simulation.ActiveDisaster.Type == DisasterType.LetusanGunung)
        {
            float rx = vis.X + Random.Shared.NextSingle() * vis.Width;
            SpawnParticle(new Vector2(rx, vis.Y), new Vector2(56f, 128f), 1.5f, 4.5f, new Color(255, 116, 48, 220));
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
            if (Simulation.Weather == WeatherType.HujanDeras && p.Vel.Y > 200f)
                Batch.DrawLine(p.Pos, p.Pos - new Vector2(-6f, 18f), col, 1.8f);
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
                        TerrainType.River => new Color(56, 166, 208),
                        TerrainType.FertileSoil => new Color(116, 174, 78),
                        TerrainType.Forest => new Color(54, 122, 54),
                        TerrainType.Highland => new Color(132, 166, 92),
                        TerrainType.VolcanoSlope => new Color(108, 102, 98),
                        TerrainType.Sand => new Color(220, 196, 142),
                        _ => new Color(124, 186, 86)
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
        Color day = new(74, 118, 92);
        Color dusk = new(48, 36, 38);
        Color night = jumatKliwon ? new(10, 24, 24) : new(14, 18, 28);
        return nf < 0.5f ? Color.Lerp(day, dusk, nf * 2f) : Color.Lerp(dusk, night, (nf - 0.5f) * 2f);
    }

    public override void Dispose()
    {
        Audio.Dispose();
        base.Dispose();
    }
}
