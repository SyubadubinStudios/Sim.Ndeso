using SimNdeso.Core.Catalog;
using SimNdeso.Core.Localization;
using SimNdeso.Core.Models;
using SimNdeso.Core.Serialization;

namespace SimNdeso.Core.Simulation;

/// <summary>
/// Pure deterministic Nusantara village simulation engine powering Sim Ndeso.
/// Zero UI framework dependencies; safe for headless CI tests and high-FPS rendering.
/// </summary>
public sealed class VillageSimulation
{
    public const int MaxSimulatedVillagers = 140;
    public const int MaxMysticalEntities = 18;
    public const int MaxGossipHistory = 40;

    private TileData[] _tiles;
    private readonly Random _rng;
    private bool _coverageDirty = true;
    private float _simAccum;
    private float _economyTimer;
    private float _gossipTimer;
    private float _mysticalSpawnTimer;
    private float _eventCheckTimer;
    private float _kentonganBoostTimer;
    private int _nextEntityId = 1;
    private int _nextGossipId = 1;
    private readonly Queue<SimSoundCue> _soundQueue = new();

    public int MapSize { get; private set; }
    public string VillageName { get; set; } = "Desa Sukamaju";
    public ScenarioId Scenario { get; private set; } = ScenarioId.Sukamaju;

    // Economy & KPIs
    public long Money { get; set; } = 12_500_000;
    public BudgetLedger Ledger { get; } = new();
    public int Population { get; private set; }
    public int HousingCapacity { get; private set; }
    public int JobCapacity { get; private set; }
    public float Happiness { get; private set; } = 74f;
    public float Morality { get; private set; } = 72f;
    public float Security { get; private set; } = 68f;
    public float Education { get; private set; } = 60f;
    public float Health { get; private set; } = 75f;
    public float MysticalThreat { get; private set; } = 12f;
    public float EconomyScore { get; private set; } = 62f;

    // Calendar, Javanese Weton & Atmosphere
    public int TotalDays { get; set; }
    public float TimeOfDay { get; set; } = 9.5f; // 0..24 hours
    public float DayLengthSeconds { get; set; } = 48f;
    public WeatherType Weather { get; set; } = WeatherType.Cerah;
    public SeasonType Season { get; set; } = SeasonType.MasaPanen;

    public int Year => 1 + TotalDays / 120;
    public int Month => 1 + (TotalDays % 120) / 10;
    public int DayOfMonth => 1 + TotalDays % 10;
    public WetonPasaran Pasaran => (WetonPasaran)(TotalDays % 5);
    public bool IsNight => TimeOfDay < 5.5f || TimeOfDay >= 18.3f;
    public bool IsJumatKliwon => (TotalDays % 7 == 4) && Pasaran == WetonPasaran.Kliwon;
    public bool IsKentonganRondaActive => _kentonganBoostTimer > 0f;
    public float KentonganPulseRemaining => _kentonganBoostTimer;

    // Counters for End-Game & Telemetry
    public int SpiritsBanishedTotal { get; private set; }
    public int CulturalEventsHeldTotal { get; private set; }
    public int GreyZoneCount { get; private set; }

    // World entities & subsystems
    public List<Villager> Villagers { get; } = new(MaxSimulatedVillagers);
    public List<MysticalEntity> MysticalEntities { get; } = new(MaxMysticalEntities);
    public RarePhenomenonState RarePhenomenon { get; } = new();
    public ActiveDisasterState ActiveDisaster { get; } = new();
    public ActiveCulturalEventState CulturalEvent { get; } = new();
    public RwStatus[] RwStatuses { get; } =
    [
        new() { RwId = 1, NameId = "RW 01 Krajan", NameEn = "RW 01 Krajan Center" },
        new() { RwId = 2, NameId = "RW 02 Sawah Kulon", NameEn = "RW 02 West Paddies" },
        new() { RwId = 3, NameId = "RW 03 Pasar Lor", NameEn = "RW 03 North Market" },
        new() { RwId = 4, NameId = "RW 04 Kuburan Keramat", NameEn = "RW 04 Sacred Graveyard" }
    ];
    public Dictionary<CommodityType, CommodityMarketEntry> Market { get; } = [];
    public List<GossipEntry> GossipFeed { get; } = new(MaxGossipHistory);
    public PilkadesState Pilkades { get; } = new();
    public DecisionEvent? PendingDecision { get; private set; }
    public EndGameProgress[] EndGamePaths { get; } =
    [
        new() { Path = EndGamePath.DesaWisata },
        new() { Path = EndGamePath.DesaAgropolitan },
        new() { Path = EndGamePath.DesaSantri },
        new() { Path = EndGamePath.DesaIndustri },
        new() { Path = EndGamePath.SmartVillage }
    ];

    public event Action? StateChanged;
    public event Action<DecisionEvent>? DecisionTriggered;

    public ReadOnlySpan<TileData> TilesSpan => _tiles;

    public VillageSimulation(int mapSize = MapGenerator.DefaultSize, int seed = 2026)
    {
        MapSize = mapSize;
        _tiles = new TileData[mapSize * mapSize];
        _rng = new Random(seed);
        InitMarket();
        InitPilkades();
        LoadScenario(ScenarioId.Sukamaju, seed);
    }

    public bool InBounds(int x, int y) => (uint)x < (uint)MapSize && (uint)y < (uint)MapSize;
    public ref TileData GetTileRef(int x, int y) => ref _tiles[y * MapSize + x];
    public TileData GetTile(int x, int y) => _tiles[y * MapSize + x];

    public bool TryDequeueSound(out SimSoundCue cue)
    {
        if (_soundQueue.Count > 0)
        {
            cue = _soundQueue.Dequeue();
            return true;
        }
        cue = SimSoundCue.None;
        return false;
    }

    public void EnqueueSound(SimSoundCue cue)
    {
        if (_soundQueue.Count < 16) _soundQueue.Enqueue(cue);
    }

    public void LoadScenario(ScenarioId scenario, int? seed = null)
    {
        Scenario = scenario;
        TotalDays = 0;
        TimeOfDay = 9.5f;
        Weather = WeatherType.Cerah;
        Season = SeasonType.MasaPanen;
        SpiritsBanishedTotal = 0;
        CulturalEventsHeldTotal = 0;
        PendingDecision = null;
        ActiveDisaster.Type = DisasterType.None;
        ActiveDisaster.DurationRemaining = 0;
        RarePhenomenon.ActiveType = RarePhenomenonType.None;
        RarePhenomenon.DurationRemaining = 0;
        CulturalEvent.IsActive = false;
        _kentonganBoostTimer = 0f;

        Villagers.Clear();
        MysticalEntities.Clear();
        GossipFeed.Clear();

        InitMarket();
        InitPilkades();
        MapGenerator.Generate(this, scenario, seed ?? (2026 + (int)scenario * 137));

        _coverageDirty = true;
        RecalculateCoverageAndStats();
        SyncVillagerPool();

        AddGossip("Pak Carik Hendra", "Balai Desa",
            $"Selamat bertugas di {VillageName}, Pak Kades! Jangan lupa awasi Kuburan RW 04 menjelang malam.",
            $"Welcome to {VillageName}, Village Head! Keep an eye on RW 04 Graveyard once night falls.",
            GossipCategory.Sosial, 0.2f);

        if (scenario == ScenarioId.KeramatRw04)
        {
            SpawnMysticalEntity(MysticalCreatureType.Pocong, 27, 26);
            SpawnMysticalEntity(MysticalCreatureType.Kuntilanak, 28, 27);
            Weather = WeatherType.KabutMistis;
            AddGossip("Bang Udin Hansip", "RW 04",
                "GAWAT! Malam Jumat Kliwon baru mulai, pocong sudah lompat-lompat dekat pohon kamboja RW 04!",
                "ALERT! Jumat Kliwon night just started and a Pocong is hopping by the RW 04 frangipani trees!",
                GossipCategory.Mistis, -2f, canClarify: true);
        }

        StateChanged?.Invoke();
    }

    public void ApplySaveDto(VillageSaveDto dto)
    {
        MapSize = dto.MapSize;
        _tiles = new TileData[MapSize * MapSize];
        VillageName = dto.VillageName;
        Scenario = dto.Scenario;
        Money = dto.Money;
        TotalDays = dto.TotalDays;
        TimeOfDay = dto.TimeOfDay;
        Weather = dto.Weather;
        Season = dto.Season;
        Pilkades.PlayerApproval = dto.PlayerApproval;
        Pilkades.TermsWon = dto.TermsWon;
        Pilkades.NextElectionYear = dto.NextElectionYear;
        SpiritsBanishedTotal = dto.SpiritsBanished;
        CulturalEventsHeldTotal = dto.CulturalEventsHeld;

        for (int i = 0; i < dto.Tiles.Count; i++)
        {
            var t = dto.Tiles[i];
            _tiles[i] = new TileData
            {
                Terrain = (TerrainType)t.T,
                Elevation = t.E,
                RwId = t.Rw,
                RtId = t.Rt,
                Building = (BuildingType)t.B,
                BuildingLevel = Math.Max((byte)1, t.L),
                Condition = t.C,
                HasCropCircle = t.Cc,
                GrowthProgress = 1f
            };
        }

        Villagers.Clear();
        MysticalEntities.Clear();
        _coverageDirty = true;
        RecalculateCoverageAndStats();
        SyncVillagerPool();
        AddGossip("Pak Carik Hendra", "Arsip Desa",
            $"Data pembangunan {VillageName} berhasil dimuat kembali.",
            $"Saved village ledger for {VillageName} restored successfully.",
            GossipCategory.Sosial, 0f);
        StateChanged?.Invoke();
    }

    // ==================== BUILDING & TOOLS ====================

    public bool CanPlaceBuilding(int x, int y, BuildingType type, out string reasonId, out string reasonEn)
    {
        if (!InBounds(x, y))
        {
            reasonId = "Di luar batas peta desa.";
            reasonEn = "Outside village boundaries.";
            return false;
        }

        var def = BuildingCatalog.Get(type);
        if (def is null)
        {
            reasonId = "Jenis bangunan tidak valid.";
            reasonEn = "Invalid building type.";
            return false;
        }

        ref readonly var tile = ref GetTileRef(x, y);

        if (tile.Terrain == TerrainType.VolcanoSlope)
        {
            reasonId = "Lereng gunung terlalu terjal untuk dibangun.";
            reasonEn = "Volcano slope is too steep to build on.";
            return false;
        }

        bool isWater = tile.Terrain == TerrainType.River;
        if (isWater && !def.IsRoad && type != BuildingType.Tambak && type != BuildingType.SaluranIrigasi)
        {
            reasonId = "Tidak bisa membangun di sungai (hanya jalan/jembatan atau tambak).";
            reasonEn = "Cannot build on river (only roads/bridges or fishponds).";
            return false;
        }

        if (tile.HasBuilding)
        {
            // Allow upgrading JalanTanah directly into JalanAspal!
            if (tile.Building == BuildingType.JalanTanah && type == BuildingType.JalanAspal)
            {
                if (Money < def.Cost)
                {
                    reasonId = "Kas Desa tidak mencukupi.";
                    reasonEn = "Insufficient village treasury.";
                    return false;
                }
                reasonId = "";
                reasonEn = "";
                return true;
            }

            reasonId = "Lahan sudah ditempati bangunan lain.";
            reasonEn = "Tile is already occupied.";
            return false;
        }

        if (Money < def.Cost)
        {
            reasonId = $"Kas Desa kurang (butuh {Loc.FormatRupiah(def.Cost)}).";
            reasonEn = $"Insufficient funds (need {Loc.FormatRupiah(def.Cost)}).";
            return false;
        }

        reasonId = "";
        reasonEn = "";
        return true;
    }

    public bool TryPlaceBuilding(int x, int y, BuildingType type, out string messageId, out string messageEn)
    {
        if (!CanPlaceBuilding(x, y, type, out messageId, out messageEn))
            return false;

        var def = BuildingCatalog.ByType[type];
        Money -= def.Cost;

        ref var tile = ref GetTileRef(x, y);
        tile.Building = type;
        tile.BuildingLevel = 1;
        tile.Condition = 100;
        tile.GrowthProgress = def.Category == ZoneCategory.Pertanian ? 0.25f : 1f;
        tile.BuildAnimTimer = 0.45f;
        tile.HasCropCircle = false;

        _coverageDirty = true;
        RecalculateCoverageAndStats();
        SyncVillagerPool();
        EnqueueSound(SimSoundCue.Build);

        if (def.Category == ZoneCategory.ZonaAbuAbu)
        {
            AddGossip("Ustadz Ridwan", $"RW 0{tile.RwId}",
                $"Warga mulai membicarakan {def.NameId} baru di RW 0{tile.RwId}... mohon bijak ya Pak Kades!",
                $"Residents are murmuring about the new {def.NameEn} in RW 0{tile.RwId}... tread carefully!",
                GossipCategory.Sosial, -3f, canClarify: true);
        }
        else if (type == BuildingType.Masjid || type == BuildingType.Pesantren)
        {
            AddGossip("Bu RT Suminah", $"RW 0{tile.RwId}",
                $"Alhamdulillah! {def.NameId} berdiri megah di RW 0{tile.RwId}, suasana kampung makin adem!",
                $"Wonderful! A grand {def.NameEn} now stands in RW 0{tile.RwId}, calming the whole neighborhood!",
                GossipCategory.Budaya, 4f);
        }
        else if (type == BuildingType.PasarMalam)
        {
            AddGossip("Mas Joko", $"RW 0{tile.RwId}",
                "Bianglala Pasar Malam sudah menyala! Anak-anak sekampung langsung antre beli gulali!",
                "The Pasar Malam Ferris wheel is lit up! Kids across the village are lining up!",
                GossipCategory.Budaya, 4f);
        }

        messageId = $"{def.NameId} dibangun (-{Loc.FormatRupiah(def.Cost)}).";
        messageEn = $"{def.NameEn} built (-{Loc.FormatRupiah(def.Cost)}).";
        StateChanged?.Invoke();
        return true;
    }

    public bool TryBulldoze(int x, int y, out string messageId, out string messageEn)
    {
        if (!InBounds(x, y))
        {
            messageId = "Di luar peta.";
            messageEn = "Out of bounds.";
            return false;
        }

        ref var tile = ref GetTileRef(x, y);
        if (!tile.HasBuilding)
        {
            messageId = "Tidak ada bangunan di petak ini.";
            messageEn = "No structure on this tile.";
            return false;
        }

        var def = BuildingCatalog.ByType[tile.Building];
        if (!def.IsRemovable)
        {
            messageId = $"{def.NameId} adalah situs keramat dan tidak boleh digusur!";
            messageEn = $"{def.NameEn} is a sacred landmark and cannot be demolished!";
            return false;
        }

        long refund = def.Cost / 3;
        Money += refund;
        tile.Building = BuildingType.None;
        tile.Condition = 100;
        tile.HasCropCircle = false;

        _coverageDirty = true;
        RecalculateCoverageAndStats();
        SyncVillagerPool();
        EnqueueSound(SimSoundCue.Bulldoze);

        messageId = $"{def.NameId} dibongkar (+{Loc.FormatRupiah(refund)}).";
        messageEn = $"{def.NameEn} demolished (+{Loc.FormatRupiah(refund)}).";
        StateChanged?.Invoke();
        return true;
    }

    // ==================== PLAYER DECREES & ACTIONS ====================

    public void RingKentonganRonda()
    {
        _kentonganBoostTimer = 18f;
        EnqueueSound(SimSoundCue.Kentongan);

        // Rally Hansip/Satgas villagers toward active spirits or epicenter
        MysticalEntity? targetSpirit = MysticalEntities.FirstOrDefault(static m => m.Active);
        int rallied = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            var v = Villagers[i];
            if (v.Profession == Profession.Hansip || rallied < 6)
            {
                v.State = VillagerState.Ronda;
                v.StateTimer = 14f;
                if (targetSpirit is not null)
                {
                    v.TargetX = targetSpirit.PosX;
                    v.TargetY = targetSpirit.PosY;
                }
                rallied++;
            }
        }

        // Immediately weaken nearby spirits & calm Tawuran
        int banished = 0;
        for (int i = MysticalEntities.Count - 1; i >= 0; i--)
        {
            var m = MysticalEntities[i];
            m.Health -= 45f;
            if (m.Health <= 0f)
            {
                MysticalEntities.RemoveAt(i);
                SpiritsBanishedTotal++;
                banished++;
            }
        }

        if (ActiveDisaster.Type == DisasterType.Tawuran)
        {
            ActiveDisaster.DurationRemaining = MathF.Min(ActiveDisaster.DurationRemaining, 2f);
        }

        if (banished > 0)
        {
            EnqueueSound(SimSoundCue.GhostBanish);
            AddGossip("Bang Udin Hansip", "Pos Kamling",
                $"Kentongan titir bergema! Satgas ronda berhasil menghalau {banished} makhluk halus kembali ke alamnya!",
                $"Kentongan alarm echoed! Night watch patrols banished {banished} supernatural entities!",
                GossipCategory.Mistis, 4f);
        }
        else
        {
            AddGossip("Bang Udin Hansip", "Pos Kamling",
                "Tung-tung-tung! Ronda malam siaga penuh menyisir seluruh RW!",
                "Knock-knock-knock! Village Ronda patrol is sweeping every RW on high alert!",
                GossipCategory.Sosial, 2f);
        }

        StateChanged?.Invoke();
    }

    public bool TryTriggerCulturalEvent(CulturalEventType type, out string msgId, out string msgEn)
    {
        long cost = type switch
        {
            CulturalEventType.Karnaval17Agustus => 850_000,
            CulturalEventType.WayangKulit => 600_000,
            CulturalEventType.Pengajian => 400_000,
            CulturalEventType.Pernikahan => 500_000,
            CulturalEventType.Hajatan => 350_000,
            CulturalEventType.Sunatan => 300_000,
            _ => 400_000
        };

        if (Money < cost)
        {
            msgId = $"Dana Desa belum cukup (butuh {Loc.FormatRupiah(cost)}).";
            msgEn = $"Not enough funds (need {Loc.FormatRupiah(cost)}).";
            return false;
        }

        Money -= cost;
        CulturalEvent.Type = type;
        CulturalEvent.IsActive = true;
        CulturalEvent.DurationRemaining = 26f;
        CulturalEvent.CenterX = 18;
        CulturalEvent.CenterY = 16;
        CulturalEventsHeldTotal++;

        EnqueueSound(SimSoundCue.GamelanGong);

        if (type == CulturalEventType.Pengajian)
        {
            int count = MysticalEntities.Count;
            MysticalEntities.Clear();
            SpiritsBanishedTotal += count;
            Pilkades.PlayerApproval = Math.Clamp(Pilkades.PlayerApproval + 5f, 0f, 100f);
            AddGossip("Kyai Ahmad", "Masjid Desa",
                $"Pengajian Akbar digelar khidmat! {count} gangguan mistis lenyap dan hati warga menjadi tenang.",
                $"Grand Pengajian held! {count} haunting anomalies vanished and village morale soared.",
                GossipCategory.Budaya, 6f);
        }
        else
        {
            Pilkades.PlayerApproval = Math.Clamp(Pilkades.PlayerApproval + 4.5f, 0f, 100f);
            AddGossip("Bu Yati PKK", "Balai Warga",
                $"{Loc.EventName(type, Language.Indonesian)} meriah luar biasa! Warga tumpah ruah di jalan kampung!",
                $"{Loc.EventName(type, Language.English)} is a huge hit! Villagers are celebrating across the lanes!",
                GossipCategory.Budaya, 6f);
        }

        for (int i = 0; i < Math.Min(24, Villagers.Count); i++)
        {
            Villagers[i].State = VillagerState.Celebrating;
            Villagers[i].StateTimer = 14f;
            Villagers[i].Happiness = Math.Min(100f, Villagers[i].Happiness + 10f);
        }

        msgId = $"{Loc.EventName(type, Language.Indonesian)} dimulai!";
        msgEn = $"{Loc.EventName(type, Language.English)} started!";
        StateChanged?.Invoke();
        return true;
    }

    public bool TryRunCampaignAction(string actionId, out string msgId, out string msgEn)
    {
        (long cost, float boost, string nameId, string nameEn) = actionId switch
        {
            "blusukan" => (250_000L, 5.5f, "Blusukan ke Sawah & Warung", "Grassroots Village Tour"),
            "sembako" => (650_000L, 10f, "Bazar Sembako Murah", "Subsidized Groceries Fair"),
            "debat" => (350_000L, 7.5f, "Musyawarah Terbuka Balai Warga", "Open Town-Hall Debate"),
            _ => (200_000L, 4f, "Silaturahmi RT/RW", "RT/RW Meet & Greet")
        };

        if (Money < cost)
        {
            msgId = $"Kas kurang untuk {nameId}.";
            msgEn = $"Insufficient funds for {nameEn}.";
            return false;
        }

        Money -= cost;
        Pilkades.PlayerApproval = Math.Clamp(Pilkades.PlayerApproval + boost, 5f, 99f);
        RebalancePilkadesVotes();
        EnqueueSound(SimSoundCue.Coin);

        AddGossip("Kang Dedi", "Grup WA RT",
            $"Pak Kades menggelar {nameId}! Elektabilitas langsung naik menuju Pilkades!",
            $"Village Head hosted {nameEn}! Pilkades approval surged immediately!",
            GossipCategory.Politik, 3f);

        msgId = $"{nameId} sukses (+{boost:0.#}% dukungan).";
        msgEn = $"{nameEn} succeeded (+{boost:0.#}% approval).";
        StateChanged?.Invoke();
        return true;
    }

    public bool TryClarifyGossip(int gossipId)
    {
        var entry = GossipFeed.FirstOrDefault(g => g.Id == gossipId);
        if (entry is null || !entry.CanClarify || entry.Clarified) return false;
        if (Money < 100_000) return false;

        Money -= 100_000;
        entry.Clarified = true;
        Pilkades.PlayerApproval = Math.Clamp(Pilkades.PlayerApproval + 2.5f, 0f, 100f);
        if (ActiveDisaster.Type == DisasterType.HoaxWhatsApp)
        {
            ActiveDisaster.Type = DisasterType.None;
            ActiveDisaster.DurationRemaining = 0;
        }
        EnqueueSound(SimSoundCue.Click);
        AddGossip("Pak Carik Hendra", "Klarifikasi Resmi",
            "Klarifikasi resmi dibacakan lewat pengeras suara Balai Warga. Hoax & kepanikan warga mereda!",
            "Official clarification broadcast from the Community Hall. Rumor panic subsided!",
            GossipCategory.Sosial, 3f);
        StateChanged?.Invoke();
        return true;
    }

    public void ResolveDecision(string choiceId)
    {
        if (PendingDecision is null) return;
        var choice = PendingDecision.Choices.FirstOrDefault(c => c.Id == choiceId) ?? PendingDecision.Choices[0];

        Money += choice.MoneyDelta;
        Pilkades.PlayerApproval = Math.Clamp(Pilkades.PlayerApproval + choice.ApprovalDelta, 5f, 99f);
        foreach (var v in Villagers)
            v.Happiness = Math.Clamp(v.Happiness + choice.HappinessDelta, 5f, 100f);

        if (choice.BanishSpirits)
        {
            SpiritsBanishedTotal += MysticalEntities.Count;
            MysticalEntities.Clear();
            EnqueueSound(SimSoundCue.GhostBanish);
        }

        if (choice.ClearDisaster)
        {
            ActiveDisaster.Type = DisasterType.None;
            ActiveDisaster.DurationRemaining = 0;
        }

        AddGossip("Pak Carik Hendra", "Keputusan Kades",
            $"Keputusan ditetapkan: {choice.LabelId}. ({choice.EffectHintId})",
            $"Decree enacted: {choice.LabelEn}. ({choice.EffectHintEn})",
            GossipCategory.Politik, choice.HappinessDelta * 0.25f);

        PendingDecision = null;
        EnqueueSound(SimSoundCue.GamelanGong);
        RecalculateCoverageAndStats();
        StateChanged?.Invoke();
    }

    // ==================== SANDBOX / STORY TRIGGERS ====================

    public void SetTimePreset(float hour, bool setJumatKliwon = false)
    {
        TimeOfDay = Math.Clamp(hour, 0f, 23.9f);
        if (setJumatKliwon)
        {
            // Find nearest day where day % 7 == 4 (Jumat) and day % 5 == 4 (Kliwon) => day % 35 == 4
            TotalDays = (TotalDays / 35) * 35 + 4;
            Weather = WeatherType.KabutMistis;
            if (MysticalEntities.Count < 3)
            {
                SpawnMysticalEntity(MysticalCreatureType.Pocong, 27, 26);
                SpawnMysticalEntity(MysticalCreatureType.Kuntilanak, 28, 25);
                SpawnMysticalEntity(MysticalCreatureType.Tuyul, 21, 16);
            }
        }
        StateChanged?.Invoke();
    }

    public void TriggerMysticalSighting(MysticalCreatureType? specific = null)
    {
        var type = specific ?? (MysticalCreatureType)_rng.Next(6);
        int sx = type == MysticalCreatureType.Pocong ? 27 : _rng.Next(14, 30);
        int sy = type == MysticalCreatureType.Pocong ? 26 : _rng.Next(12, 30);
        SpawnMysticalEntity(type, sx, sy);
        EnqueueSound(SimSoundCue.GhostHowl);
        AddGossip("Mbak Siti", "Grup WA RW 04",
            $"Ya ampun! {Loc.CreatureName(type, Language.Indonesian)} terlihat melintas di dekat petak ({sx},{sy})! Nyalakan kentongan!",
            $"Oh my! A {Loc.CreatureName(type, Language.English)} was spotted near ({sx},{sy})! Sound the Kentongan!",
            GossipCategory.Mistis, -3f, canClarify: true);
        StateChanged?.Invoke();
    }

    public void TriggerRarePhenomenon(RarePhenomenonType type)
    {
        RarePhenomenon.ActiveType = type;
        RarePhenomenon.DurationRemaining = 24f;
        RarePhenomenon.BeamProgress = 0f;
        RarePhenomenon.UfoX = 6f;
        RarePhenomenon.UfoY = 18f;

        // Target cattle barn or sawah
        int tx = 8, ty = 19;
        for (int y = 0; y < MapSize; y++)
        {
            for (int x = 0; x < MapSize; x++)
            {
                var b = GetTile(x, y).Building;
                if (type == RarePhenomenonType.UfoAbduction && b is BuildingType.Sapi or BuildingType.Kambing or BuildingType.Kerbau)
                {
                    tx = x; ty = y;
                    break;
                }
                if (type == RarePhenomenonType.CropCircle && b is BuildingType.Sawah or BuildingType.Jagung)
                {
                    tx = x; ty = y;
                    ref var tile = ref GetTileRef(x, y);
                    tile.HasCropCircle = true;
                    RarePhenomenon.CropCirclesCreated++;
                    break;
                }
            }
        }

        RarePhenomenon.TargetX = tx;
        RarePhenomenon.TargetY = ty;
        EnqueueSound(SimSoundCue.UfoHum);

        string msgId = type switch
        {
            RarePhenomenonType.UfoAbduction => "FENOMENA LANGKA! Piring terbang UFO menyorot kandang ternak Pak Slamet dengan sinar hijau!",
            RarePhenomenonType.CropCircle => "HEBOH! Pola Crop Circle misterius muncul di sawah desa! Wisatawan dari kota mulai berdatangan!",
            _ => "INVASI ALIEN MINI! Skuadron cahaya aneh melayang di langit desa — Satgas siapkan kentongan!"
        };
        string msgEn = type switch
        {
            RarePhenomenonType.UfoAbduction => "RARE PHENOMENON! A glowing UFO saucer is beaming green light over village cattle!",
            RarePhenomenonType.CropCircle => "BREAKING! A mysterious Crop Circle appeared in the rice paddies! Curious tourists are flocking in!",
            _ => "MINI ALIEN INVASION! Strange saucer lights hover over the kampung — sound the Kentongan!"
        };

        AddGossip("Pak Slamet", "RW 02 Sawah", msgId, msgEn, GossipCategory.Langka, 1f);
        StateChanged?.Invoke();
    }

    public void TriggerDisaster(DisasterType type)
    {
        ActiveDisaster.Type = type;
        ActiveDisaster.DurationRemaining = 20f;
        ActiveDisaster.Severity = 1f;
        ActiveDisaster.EpicenterX = 16;
        ActiveDisaster.EpicenterY = 16;
        ActiveDisaster.HeadlineId = Loc.DisasterName(type, Language.Indonesian);
        ActiveDisaster.HeadlineEn = Loc.DisasterName(type, Language.English);
        EnqueueSound(SimSoundCue.DisasterAlarm);

        if (type == DisasterType.Banjir)
        {
            Weather = WeatherType.HujanDeras;
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (_tiles[i].Elevation <= 1 && _tiles[i].IrrigationCoverage < 35f && _tiles[i].Terrain != TerrainType.River)
                    _tiles[i].IsFlooded = true;
            }
        }
        else if (type == DisasterType.HoaxWhatsApp || type == DisasterType.KorupsiPerangkat || type == DisasterType.PenyakitTernak)
        {
            TriggerInteractiveDecision(type);
        }

        AddGossip("Siaga Desa", "Darurat",
            $"PERINGATAN: {ActiveDisaster.HeadlineId} melanda sebagian wilayah desa!",
            $"WARNING: {ActiveDisaster.HeadlineEn} is impacting parts of the village!",
            GossipCategory.Bencana, -4f, canClarify: type == DisasterType.HoaxWhatsApp);
        StateChanged?.Invoke();
    }

    // ==================== MAIN TICK LOOP ====================

    public void Step(float dt)
    {
        if (dt <= 0f) return;
        dt = MathF.Min(dt, 0.1f);

        // Advance clock
        float prevHour = TimeOfDay;
        TimeOfDay += (24f / DayLengthSeconds) * dt;
        if (TimeOfDay >= 24f)
        {
            TimeOfDay -= 24f;
            AdvanceDay();
        }

        // Entering dusk triggers Jumat Kliwon warning
        if (prevHour < 18.3f && TimeOfDay >= 18.3f && IsJumatKliwon)
        {
            Weather = WeatherType.KabutMistis;
            AddGossip("Mbah Kromo", "RW 04",
                "Malam Jumat Kliwon telah tiba! Pastikan Lampu Jalan menyala dan Pos Kamling siap berjaga!",
                "Jumat Kliwon night has fallen! Ensure streetlamps are lit and Night Watch posts are ready!",
                GossipCategory.Mistis, -2f);
            SpawnMysticalEntity(MysticalCreatureType.Pocong, 27, 26);
        }

        if (_kentonganBoostTimer > 0f)
            _kentonganBoostTimer = MathF.Max(0f, _kentonganBoostTimer - dt);

        // Pop-in build animations & crop growth
        for (int i = 0; i < _tiles.Length; i++)
        {
            ref var t = ref _tiles[i];
            if (t.BuildAnimTimer > 0f)
                t.BuildAnimTimer = MathF.Max(0f, t.BuildAnimTimer - dt);
            if (t.HasBuilding && t.GrowthProgress < 1f)
            {
                float rate = 0.05f * (1f + t.IrrigationCoverage * 0.01f);
                t.GrowthProgress = MathF.Min(1f, t.GrowthProgress + rate * dt);
            }
        }

        UpdateVillagers(dt);
        UpdateMysticalEntities(dt);
        UpdateRarePhenomenon(dt);
        UpdateDisasterAndCulture(dt);

        _simAccum += dt;
        if (_simAccum >= 1.0f)
        {
            _simAccum -= 1.0f;
            if (_coverageDirty) RecalculateCoverageAndStats();
            UpdateEndGamePaths();
            StateChanged?.Invoke();
        }

        _economyTimer += dt;
        if (_economyTimer >= 6.5f)
        {
            _economyTimer = 0f;
            UpdateCommodityMarket();
        }

        _mysticalSpawnTimer += dt;
        if (_mysticalSpawnTimer >= (IsJumatKliwon ? 4.5f : 9.5f))
        {
            _mysticalSpawnTimer = 0f;
            TryNaturalMysticalSpawn();
        }

        _gossipTimer += dt;
        if (_gossipTimer >= 13f)
        {
            _gossipTimer = 0f;
            GenerateOrganicGossip();
        }

        _eventCheckTimer += dt;
        if (_eventCheckTimer >= 28f && PendingDecision is null)
        {
            _eventCheckTimer = 0f;
            TryRandomWorldEvent();
        }
    }

    private void AdvanceDay()
    {
        TotalDays++;

        // Rotate seasons every 30 days
        Season = ((TotalDays / 30) % 4) switch
        {
            0 => SeasonType.MasaPanen,
            1 => SeasonType.Kemarau,
            2 => SeasonType.BulanKemerdekaan,
            _ => SeasonType.Penghujan
        };

        // Weather evolution
        double wRoll = _rng.NextDouble();
        Weather = Season switch
        {
            SeasonType.Penghujan => wRoll < 0.48 ? WeatherType.HujanDeras : wRoll < 0.8 ? WeatherType.Mendung : WeatherType.Cerah,
            SeasonType.Kemarau => wRoll < 0.55 ? WeatherType.Kemarau : WeatherType.Cerah,
            _ => wRoll < 0.65 ? WeatherType.Cerah : wRoll < 0.88 ? WeatherType.Mendung : WeatherType.HujanDeras
        };
        if (IsJumatKliwon && IsNight) Weather = WeatherType.KabutMistis;

        // Clear flood gradually once rain stops
        if (Weather != WeatherType.HujanDeras && ActiveDisaster.Type != DisasterType.Banjir)
        {
            for (int i = 0; i < _tiles.Length; i++)
                _tiles[i].IsFlooded = false;
        }

        // Daily village budget settlement
        RecalculateCoverageAndStats();
        Money += Ledger.NetDaily;
        if (Ledger.NetDaily > 0) EnqueueSound(SimSoundCue.Coin);

        // Automatic 17 Agustus celebration on BulanKemerdekaan!
        if (Season == SeasonType.BulanKemerdekaan && DayOfMonth == 7 && !CulturalEvent.IsActive)
        {
            CulturalEvent.Type = CulturalEventType.Karnaval17Agustus;
            CulturalEvent.IsActive = true;
            CulturalEvent.DurationRemaining = 30f;
            CulturalEvent.CenterX = 18;
            CulturalEvent.CenterY = 16;
            CulturalEventsHeldTotal++;
            AddGossip("Panitia 17-an", "Alun-Alun",
                "MERDEKA! Karnaval 17 Agustus & lomba panjat pinang desa resmi dimulai!",
                "MERDEKA! The August 17th Carnival & village parade has officially begun!",
                GossipCategory.Budaya, 7f);
        }

        // Check Pilkades election year
        if (Year >= Pilkades.NextElectionYear)
        {
            RunPilkadesElection();
        }
    }

    private void RunPilkadesElection()
    {
        RebalancePilkadesVotes();
        var winner = Pilkades.Candidates.OrderByDescending(static c => c.VoteShare).First();
        Pilkades.NextElectionYear = Year + 2;
        EnqueueSound(SimSoundCue.ElectionFanfare);

        if (winner.Archetype == CandidateArchetype.Petahana)
        {
            Pilkades.TermsWon++;
            Money += 1_500_000;
            Pilkades.LastResultId = $"Menang Pilkades Periode #{Pilkades.TermsWon} ({winner.VoteShare:0.#}% suara)! Dana Desa +Rp 1,5 jt.";
            Pilkades.LastResultEn = $"Won Pilkades Term #{Pilkades.TermsWon} ({winner.VoteShare:0.#}% votes)! Village Grant +Rp 1.5M.";
            AddGossip("Panitia Pilkades", "Balai Desa",
                $"SAH! Anda terpilih kembali sebagai Kepala Desa dengan {winner.VoteShare:0.#}% suara warga!",
                $"OFFICIAL! You were re-elected Village Head with {winner.VoteShare:0.#}% of the vote!",
                GossipCategory.Politik, 8f);
        }
        else
        {
            // Close rival coalition forces reform grant / political challenge
            Pilkades.PlayerApproval = Math.Max(42f, Pilkades.PlayerApproval);
            Pilkades.LastResultId = $"{winner.Name} unggul tipis ({winner.VoteShare:0.#}%) — koalisi BPD menuntut perbaikan RT/RW!";
            Pilkades.LastResultEn = $"{winner.Name} led narrowly ({winner.VoteShare:0.#}%) — Village Council demands RT/RW reforms!";
            AddGossip("Panitia Pilkades", "Balai Desa",
                $"Pilkades sengit! {winner.Name} menekan Balai Desa. Perbaiki kepuasan RT/RW untuk periode berikutnya!",
                $"Heated Pilkades! {winner.Name} challenges the council. Boost RT/RW satisfaction before the next vote!",
                GossipCategory.Politik, -4f);
        }
    }

    // ==================== COVERAGE & VILLAGE STATS ====================

    public void RecalculateCoverageAndStats()
    {
        _coverageDirty = false;

        int len = _tiles.Length;
        for (int i = 0; i < len; i++)
        {
            ref var t = ref _tiles[i];
            t.LightCoverage = 0f;
            t.SecurityCoverage = 0f;
            t.MysticalAura = t.Terrain == TerrainType.Forest ? 8f : 0f;
            t.IrrigationCoverage = t.Terrain == TerrainType.River ? 100f : (t.Terrain == TerrainType.FertileSoil ? 25f : 0f);
            t.LandValue = t.Terrain switch
            {
                TerrainType.FertileSoil => 42f,
                TerrainType.River => 48f,
                TerrainType.Highland => 34f,
                _ => 30f
            };
        }

        // Reset aggregates
        int housingCap = 0;
        int jobCap = 0;
        long taxHousing = 0;
        long taxCommerce = 0;
        long harvestIncome = 0;
        long greyIncome = 0;
        long tourismIncome = 0;
        long upkeep = 0;
        float happyBonus = 0f;
        float moralBonus = 0f;
        float eduBonus = 0f;
        float healthBonus = 0f;
        int greyZones = 0;

        // Per-RW tallies
        Span<int> rwTiles = stackalloc int[5];
        Span<int> rwRoadCount = stackalloc int[5];
        Span<int> rwAsphaltCount = stackalloc int[5];
        Span<float> rwLightSum = stackalloc float[5];
        Span<float> rwIrrigSum = stackalloc float[5];
        Span<float> rwMysticSum = stackalloc float[5];
        Span<int> rwBuildingCount = stackalloc int[5];
        Span<int> rwHousing = stackalloc int[5];
        Span<bool> rwHasMusholla = stackalloc bool[5];
        Span<bool> rwHasSports = stackalloc bool[5];

        // Compute auto-tile bitmasks & radiate fields
        for (int y = 0; y < MapSize; y++)
        {
            for (int x = 0; x < MapSize; x++)
            {
                ref var tile = ref GetTileRef(x, y);
                int rw = Math.Clamp(tile.RwId, (byte)1, (byte)4);
                rwTiles[rw]++;

                if (tile.Terrain == TerrainType.River)
                    RadiateIrrigation(x, y, 2.5f, 45f);

                if (!tile.HasBuilding)
                {
                    tile.RoadMask = 0;
                    tile.IrrigationMask = 0;
                    continue;
                }

                var def = BuildingCatalog.ByType[tile.Building];
                rwBuildingCount[rw]++;
                housingCap += def.HousingCapacity;
                rwHousing[rw] += def.HousingCapacity;
                jobCap += def.JobCapacity;
                upkeep += def.DailyUpkeep;
                happyBonus += def.HappinessImpact;
                moralBonus += def.MoralityImpact;
                eduBonus += def.EducationBonus;
                healthBonus += def.HealthBonus;

                if (def.IsRoad)
                {
                    rwRoadCount[rw]++;
                    if (tile.Building == BuildingType.JalanAspal) rwAsphaltCount[rw]++;
                    tile.RoadMask = ComputeRoadMask(x, y);
                }
                else tile.RoadMask = 0;

                if (tile.Building == BuildingType.SaluranIrigasi)
                    tile.IrrigationMask = ComputeIrrigationMask(x, y);
                else tile.IrrigationMask = 0;

                if (tile.Building is BuildingType.Musholla or BuildingType.Masjid or BuildingType.Pesantren)
                    rwHasMusholla[rw] = true;
                if (tile.Building is BuildingType.LapanganBola or BuildingType.LapanganVoli or BuildingType.AlunAlun)
                    rwHasSports[rw] = true;
                if (def.Category == ZoneCategory.ZonaAbuAbu)
                    greyZones++;

                // Radiate local aura fields
                if (def.LightRadius > 0f)
                    RadiateField(x, y, def.LightRadius, 85f, fieldKind: 0);
                if (def.SecurityRadius > 0f && def.SecurityPower != 0f)
                    RadiateField(x, y, def.SecurityRadius, def.SecurityPower * 2.4f, fieldKind: 1);
                if (def.MysticalAttractPower > 0f)
                    RadiateField(x, y, 6.5f, def.MysticalAttractPower * 3.2f, fieldKind: 2);
                if (def.MysticalWardRadius > 0f && def.MysticalWardPower > 0f)
                    RadiateField(x, y, def.MysticalWardRadius, -def.MysticalWardPower * 2.5f, fieldKind: 2);
                if (def.IrrigationRadius > 0f)
                    RadiateIrrigation(x, y, def.IrrigationRadius, 75f);
                if (def.LandValueBonus != 0f)
                    RadiateField(x, y, 4.0f, def.LandValueBonus * 1.4f, fieldKind: 4);
            }
        }

        // Second pass for income (after irrigation/land value is known) & RW sums
        int commerceCount = 0;
        for (int y = 0; y < MapSize; y++)
        {
            for (int x = 0; x < MapSize; x++)
            {
                ref var tile = ref GetTileRef(x, y);
                tile.LightCoverage = Math.Clamp(tile.LightCoverage, 0f, 100f);
                tile.SecurityCoverage = Math.Clamp(tile.SecurityCoverage + (_kentonganBoostTimer > 0f ? 28f : 0f), 0f, 100f);
                // Bright streetlamps suppress ambient mystical aura!
                tile.MysticalAura = Math.Clamp(tile.MysticalAura - tile.LightCoverage * 0.45f, 0f, 100f);
                tile.IrrigationCoverage = Math.Clamp(tile.IrrigationCoverage, 0f, 100f);
                tile.LandValue = Math.Clamp(tile.LandValue, 5f, 100f);

                int rw = Math.Clamp(tile.RwId, (byte)1, (byte)4);
                rwLightSum[rw] += tile.LightCoverage;
                rwIrrigSum[rw] += tile.IrrigationCoverage;
                rwMysticSum[rw] += tile.MysticalAura;

                if (!tile.HasBuilding) continue;
                var def = BuildingCatalog.ByType[tile.Building];
                float efficiency = tile.IsFlooded ? 0.35f : 1f;

                if (def.ProducesCommodity is { } comm && Market.TryGetValue(comm, out var mkt))
                {
                    float priceMult = (float)mkt.CurrentPrice / Math.Max(1, mkt.BasePrice);
                    float irrigBoost = 1f + (tile.IrrigationCoverage / 100f) * 0.45f;
                    harvestIncome += (long)(def.BaseDailyIncome * priceMult * irrigBoost * efficiency);
                }
                else if (def.Category == ZoneCategory.Pemukiman)
                {
                    taxHousing += (long)(def.BaseDailyIncome * (0.7f + tile.LandValue / 140f) * efficiency);
                }
                else if (def.Category == ZoneCategory.Usaha)
                {
                    commerceCount++;
                    taxCommerce += (long)(def.BaseDailyIncome * (0.85f + Happiness / 200f) * efficiency);
                }
                else if (def.Category == ZoneCategory.ZonaAbuAbu)
                {
                    greyIncome += (long)(def.BaseDailyIncome * efficiency);
                }
                else if (def.Category is ZoneCategory.Hiburan or ZoneCategory.Sosial)
                {
                    tourismIncome += (long)(def.BaseDailyIncome * efficiency);
                }

                if (tile.HasCropCircle) tourismIncome += 85_000; // Curious crop circle tourists!
            }
        }

        // Tuyul steals from treasury if active!
        int tuyulCount = MysticalEntities.Count(static m => m.Active && m.Type == MysticalCreatureType.Tuyul);
        long tuyulLoss = tuyulCount * 140_000L;

        HousingCapacity = housingCap;
        JobCapacity = jobCap;
        Population = Math.Max(12, (int)(housingCap * Math.Clamp(0.65f + Happiness / 240f, 0.4f, 1.05f)));
        GreyZoneCount = greyZones;

        Ledger.TaxHousing = taxHousing;
        Ledger.TaxCommerce = taxCommerce;
        Ledger.HarvestAndFish = harvestIncome;
        Ledger.GreyZoneCut = greyIncome;
        Ledger.TourismAndEvents = tourismIncome + (CulturalEvent.IsActive ? 160_000 : 0);
        Ledger.TotalUpkeep = upkeep;
        Ledger.TuyulLoss = tuyulLoss;

        // Global village indices (0..100)
        float activeSpiritPenalty = MysticalEntities.Count * 5.5f;
        float disasterPenalty = ActiveDisaster.Type != DisasterType.None ? 14f : 0f;
        float eventBoost = CulturalEvent.IsActive ? 10f : 0f;

        Morality = Math.Clamp(58f + moralBonus * 0.85f - greyZones * 7f, 5f, 100f);
        Education = Math.Clamp(35f + eduBonus * 1.15f, 5f, 100f);
        Health = Math.Clamp(58f + healthBonus * 1.1f - (ActiveDisaster.Type == DisasterType.Banjir ? 12f : 0f), 5f, 100f);

        float avgSecurity = 0f, avgMystic = 0f;
        for (int i = 0; i < len; i++)
        {
            avgSecurity += _tiles[i].SecurityCoverage;
            avgMystic += _tiles[i].MysticalAura;
        }
        Security = Math.Clamp(34f + (avgSecurity / len) * 1.9f + (_kentonganBoostTimer > 0f ? 18f : 0f) - greyZones * 5f, 5f, 100f);
        MysticalThreat = Math.Clamp((avgMystic / len) * 2.2f + activeSpiritPenalty + (IsJumatKliwon ? 18f : 0f), 0f, 100f);
        EconomyScore = Math.Clamp(38f + commerceCount * 3.5f + MathF.Min(35f, Ledger.NetDaily / 25_000f), 5f, 100f);
        Happiness = Math.Clamp(52f + happyBonus * 0.42f + (Morality - 50f) * 0.16f + (Security - 50f) * 0.22f + eventBoost - activeSpiritPenalty * 0.6f - disasterPenalty, 10f, 100f);

        // Update 4 RW status reports & unique local demands
        for (int rw = 1; rw <= 4; rw++)
        {
            var st = RwStatuses[rw - 1];
            int count = Math.Max(1, rwTiles[rw]);
            st.Population = Math.Max(4, rwHousing[rw]);
            st.BuildingCount = rwBuildingCount[rw];
            st.AsphaltCoverage = rwRoadCount[rw] == 0 ? 0f : Math.Clamp(rwAsphaltCount[rw] * 100f / rwRoadCount[rw], 0f, 100f);
            st.LightingCoverage = Math.Clamp((rwLightSum[rw] / count) * 2.6f, 0f, 100f);
            st.IrrigationCoverage = Math.Clamp((rwIrrigSum[rw] / count) * 1.8f, 0f, 100f);
            st.MysticalThreat = Math.Clamp((rwMysticSum[rw] / count) * 3.0f + MysticalEntities.Count(m => m.OriginRw == rw) * 15f, 0f, 100f);
            st.HasMushollaOrMasjid = rwHasMusholla[rw];
            st.HasSportsField = rwHasSports[rw];

            st.DemandsId.Clear();
            st.DemandsEn.Clear();
            if (st.AsphaltCoverage < 45f)
            {
                st.DemandsId.Add("Butuh Jalan Aspal");
                st.DemandsEn.Add("Needs Asphalt Road");
            }
            if (!st.HasMushollaOrMasjid)
            {
                st.DemandsId.Add("Butuh Musholla / Masjid");
                st.DemandsEn.Add("Needs Musholla / Mosque");
            }
            if (!st.HasSportsField)
            {
                st.DemandsId.Add("Butuh Lapangan Olahraga");
                st.DemandsEn.Add("Needs Sports Field");
            }
            if (rw == 2 && st.IrrigationCoverage < 55f)
            {
                st.DemandsId.Add("Butuh Saluran Irigasi");
                st.DemandsEn.Add("Needs Irrigation Canal");
            }
            if (st.LightingCoverage < 30f || st.MysticalThreat > 35f)
            {
                st.DemandsId.Add("Butuh Lampu Jalan & Ronda");
                st.DemandsEn.Add("Needs Streetlamps & Watch");
            }

            float demandPenalty = st.DemandsId.Count * 8f;
            st.Satisfaction = Math.Clamp(Happiness + 14f - demandPenalty - st.MysticalThreat * 0.25f, 15f, 100f);
        }

        // Update Pilkades live approval gently toward village health
        float targetApproval = (Happiness * 0.42f + Security * 0.18f + EconomyScore * 0.20f + RwStatuses.Average(static r => r.Satisfaction) * 0.20f);
        Pilkades.PlayerApproval = Math.Clamp(Pilkades.PlayerApproval * 0.92f + targetApproval * 0.08f, 12f, 98f);
        RebalancePilkadesVotes();
        UpdateEndGamePaths();
    }

    private void RadiateField(int cx, int cy, float radius, float amount, int fieldKind)
    {
        int r = (int)MathF.Ceiling(radius);
        float r2 = radius * radius;
        int minY = Math.Max(0, cy - r);
        int maxY = Math.Min(MapSize - 1, cy + r);
        int minX = Math.Max(0, cx - r);
        int maxX = Math.Min(MapSize - 1, cx + r);

        for (int y = minY; y <= maxY; y++)
        {
            int dy = y - cy;
            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - cx;
                float d2 = dx * dx + dy * dy;
                if (d2 > r2) continue;
                float falloff = 1f - MathF.Sqrt(d2) / (radius + 0.01f);
                float val = amount * falloff;
                ref var t = ref _tiles[y * MapSize + x];
                switch (fieldKind)
                {
                    case 0: t.LightCoverage += val; break;
                    case 1: t.SecurityCoverage += val; break;
                    case 2: t.MysticalAura += val; break;
                    case 4: t.LandValue += val; break;
                }
            }
        }
    }

    private void RadiateIrrigation(int cx, int cy, float radius, float amount)
    {
        int r = (int)MathF.Ceiling(radius);
        float r2 = radius * radius;
        int minY = Math.Max(0, cy - r);
        int maxY = Math.Min(MapSize - 1, cy + r);
        int minX = Math.Max(0, cx - r);
        int maxX = Math.Min(MapSize - 1, cx + r);

        for (int y = minY; y <= maxY; y++)
        {
            int dy = y - cy;
            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - cx;
                float d2 = dx * dx + dy * dy;
                if (d2 > r2) continue;
                float falloff = 1f - MathF.Sqrt(d2) / (radius + 0.01f);
                _tiles[y * MapSize + x].IrrigationCoverage += amount * falloff;
            }
        }
    }

    private byte ComputeRoadMask(int x, int y)
    {
        byte mask = 0;
        if (IsRoadAt(x, y - 1)) mask |= 1; // N
        if (IsRoadAt(x + 1, y)) mask |= 2; // E
        if (IsRoadAt(x, y + 1)) mask |= 4; // S
        if (IsRoadAt(x - 1, y)) mask |= 8; // W
        return mask;
    }

    private bool IsRoadAt(int x, int y)
    {
        if (!InBounds(x, y)) return false;
        var b = GetTile(x, y).Building;
        return b is BuildingType.JalanTanah or BuildingType.JalanAspal or BuildingType.AlunAlun;
    }

    private byte ComputeIrrigationMask(int x, int y)
    {
        byte mask = 0;
        if (IsWaterOrCanal(x, y - 1)) mask |= 1;
        if (IsWaterOrCanal(x + 1, y)) mask |= 2;
        if (IsWaterOrCanal(x, y + 1)) mask |= 4;
        if (IsWaterOrCanal(x - 1, y)) mask |= 8;
        return mask;
    }

    private bool IsWaterOrCanal(int x, int y)
    {
        if (!InBounds(x, y)) return false;
        ref readonly var t = ref GetTileRef(x, y);
        return t.Terrain == TerrainType.River || t.Building == BuildingType.SaluranIrigasi;
    }

    // ==================== VILLAGER AI & POOLED SIMULATION ====================

    private static readonly string[] FirstNames =
    [
        "Pak Slamet", "Bu Yati", "Mas Joko", "Mbak Siti", "Kang Ujang", "Teh Nining",
        "Mbah Kromo", "Pak Bambang", "Bu Suminah", "Mas Bayu", "Mbak Dewi", "Kang Dedi",
        "Pak RT Sugeng", "Bu Warsini", "Mas Rian", "Mbak Rina", "Bang Udin", "Ustadz Ridwan",
        "Cak Lontong", "Mbak Laila", "Pak Darman", "Bu Hartini", "Mas Fajar", "Neng Aisyah"
    ];

    private static readonly string[] FamilyNames =
    [
        "Wijaya", "Santoso", "Pratama", "Kusuma", "Hidayat", "Susanto",
        "Wibowo", "Nugroho", "Rahayu", "Setiawan", "Lestari", "Saputra"
    ];

    private void SyncVillagerPool()
    {
        int targetCount = Math.Clamp(Population / 2, 16, MaxSimulatedVillagers);

        // Gather homes and workplaces without frequent allocations
        var homes = new List<(int X, int Y, int Rw)>();
        var jobs = new List<(int X, int Y, Profession Prof)>();

        for (int y = 0; y < MapSize; y++)
        {
            for (int x = 0; x < MapSize; x++)
            {
                var t = GetTile(x, y);
                if (!t.HasBuilding) continue;
                var def = BuildingCatalog.ByType[t.Building];
                if (def.HousingCapacity > 0) homes.Add((x, y, t.RwId));
                if (def.JobCapacity > 0) jobs.Add((x, y, InferProfession(t.Building)));
            }
        }

        if (homes.Count == 0) homes.Add((18, 16, 1));
        if (jobs.Count == 0) jobs.Add((18, 16, Profession.Petani));

        while (Villagers.Count < targetCount)
        {
            var h = homes[_rng.Next(homes.Count)];
            var j = jobs[_rng.Next(jobs.Count)];
            var prof = j.Prof;
            if (Villagers.Count % 17 == 15) prof = Profession.Dukun;

            float px = h.X + (float)(_rng.NextDouble() - 0.5) * 0.4f;
            float py = h.Y + (float)(_rng.NextDouble() - 0.5) * 0.4f;
            Villagers.Add(new Villager
            {
                Id = _nextEntityId++,
                Name = FirstNames[_rng.Next(FirstNames.Length)],
                FamilyName = FamilyNames[_rng.Next(FamilyNames.Length)],
                Age = _rng.Next(19, 68),
                Profession = prof,
                HomeX = h.X,
                HomeY = h.Y,
                WorkX = j.X,
                WorkY = j.Y,
                PosX = px,
                PosY = py,
                TargetX = j.X,
                TargetY = j.Y,
                FacingDir = IsoDirectionMath.FromGridDelta(j.X - px, j.Y - py),
                IsMoving = (j.X - px) * (j.X - px) + (j.Y - py) * (j.Y - py) > 0.04f,
                Speed = 1.35f + (float)_rng.NextDouble() * 0.7f,
                Education = Math.Clamp(Education + _rng.Next(-15, 16), 15f, 100f),
                Health = Math.Clamp(Health + _rng.Next(-10, 12), 25f, 100f),
                Faith = Math.Clamp(Morality + _rng.Next(-15, 16), 20f, 100f),
                Happiness = Math.Clamp(Happiness + _rng.Next(-12, 12), 20f, 100f),
                SocialBond = _rng.Next(55, 95),
                RwId = h.Rw
            });
        }

        while (Villagers.Count > targetCount)
            Villagers.RemoveAt(Villagers.Count - 1);
    }

    private static Profession InferProfession(BuildingType b) => b switch
    {
        BuildingType.Sawah or BuildingType.Jagung or BuildingType.Singkong or BuildingType.Cabai or BuildingType.Bawang or BuildingType.Tebu or BuildingType.Sapi or BuildingType.Kambing or BuildingType.Kerbau or BuildingType.AyamKampung or BuildingType.Bebek => Profession.Petani,
        BuildingType.Sekolah or BuildingType.Tpq => Profession.Guru,
        BuildingType.Masjid or BuildingType.Musholla or BuildingType.Pesantren => Profession.Kyai,
        BuildingType.EmpangPemancingan or BuildingType.KolamLele or BuildingType.KolamNila or BuildingType.Tambak => Profession.Nelayan,
        BuildingType.TokoBangunan or BuildingType.Bengkel => Profession.TukangBangunan,
        BuildingType.SabungAyam or BuildingType.JudiIlegal or BuildingType.Lokalisasi => Profession.Preman,
        BuildingType.KantorKepalaDesa or BuildingType.BalaiWarga => Profession.PerangkatDesa,
        BuildingType.PosKamling => Profession.Hansip,
        _ => Profession.Pedagang
    };

    private void UpdateVillagers(float dt)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            var v = Villagers[i];

            // Flee nearby ghosts unless Hansip or Kyai!
            if (v.Profession is not (Profession.Hansip or Profession.Kyai or Profession.Dukun))
            {
                for (int m = 0; m < MysticalEntities.Count; m++)
                {
                    var sp = MysticalEntities[m];
                    float dxS = v.PosX - sp.PosX;
                    float dyS = v.PosY - sp.PosY;
                    if (dxS * dxS + dyS * dyS < 9f)
                    {
                        v.State = VillagerState.Fleeing;
                        v.TargetX = Math.Clamp(v.PosX + dxS * 2f, 2f, MapSize - 3f);
                        v.TargetY = Math.Clamp(v.PosY + dyS * 2f, 2f, MapSize - 3f);
                        v.StateTimer = 3f;
                        break;
                    }
                }
            }

            float dx = v.TargetX - v.PosX;
            float dy = v.TargetY - v.PosY;
            float dist2 = dx * dx + dy * dy;

            if (dist2 > 0.04f)
            {
                float dist = MathF.Sqrt(dist2);
                int tx = Math.Clamp((int)v.PosX, 0, MapSize - 1);
                int ty = Math.Clamp((int)v.PosY, 0, MapSize - 1);
                float roadMult = GetTile(tx, ty).Building switch
                {
                    BuildingType.JalanAspal => 1.55f,
                    BuildingType.JalanTanah => 1.2f,
                    _ => 0.9f
                };
                float stateMult = v.State is VillagerState.Fleeing or VillagerState.Ronda ? 1.5f : 1f;
                float step = v.Speed * roadMult * stateMult * dt;
                v.PosX += (dx / dist) * MathF.Min(step, dist);
                v.PosY += (dy / dist) * MathF.Min(step, dist);
                v.WalkPhase += dt * 7f * stateMult;
                v.FacingDir = IsoDirectionMath.FromGridDelta(dx, dy, v.FacingDir);
                v.IsMoving = true;
            }
            else
            {
                v.IsMoving = false;
                v.StateTimer -= dt;
                if (v.StateTimer <= 0f)
                {
                    AssignNextVillagerTarget(v);
                }
            }
        }
    }

    private void AssignNextVillagerTarget(Villager v)
    {
        if (IsNight && v.Profession == Profession.Hansip)
        {
            v.State = VillagerState.Ronda;
            v.TargetX = Math.Clamp(v.WorkX + _rng.Next(-5, 6), 2, MapSize - 3);
            v.TargetY = Math.Clamp(v.WorkY + _rng.Next(-5, 6), 2, MapSize - 3);
            v.StateTimer = 3f;
        }
        else if (IsNight && TimeOfDay >= 21.5f)
        {
            v.State = VillagerState.Resting;
            v.TargetX = v.HomeX;
            v.TargetY = v.HomeY;
            v.StateTimer = 5f;
        }
        else if (TimeOfDay >= 16.5f && TimeOfDay < 21.0f && _rng.NextDouble() < 0.45)
        {
            v.State = VillagerState.Ngopi;
            v.TargetX = Math.Clamp(19 + _rng.Next(-3, 4), 2, MapSize - 3);
            v.TargetY = Math.Clamp(16 + _rng.Next(-3, 4), 2, MapSize - 3);
            v.StateTimer = 4f;
        }
        else if (v.State == VillagerState.Working)
        {
            v.State = VillagerState.Walking;
            v.TargetX = v.HomeX;
            v.TargetY = v.HomeY;
            v.StateTimer = 2.5f;
        }
        else
        {
            v.State = VillagerState.Working;
            v.TargetX = v.WorkX;
            v.TargetY = v.WorkY;
            v.StateTimer = 4.5f;
        }
    }

    // ==================== MYSTICAL ENTITIES ====================

    private void TryNaturalMysticalSpawn()
    {
        if (!IsNight && !IsJumatKliwon) return;
        if (MysticalEntities.Count >= (IsJumatKliwon ? 7 : 4)) return;

        // Higher chance near Kuburan RW 04 or dark haunted tiles
        double chance = IsJumatKliwon ? 0.72 : (0.18 + MysticalThreat * 0.005);
        if (_rng.NextDouble() > chance) return;

        // Pick a tile with high mystical aura
        int bestX = 27, bestY = 26;
        float bestAura = -1f;
        for (int tries = 0; tries < 10; tries++)
        {
            int rx = _rng.Next(4, MapSize - 4);
            int ry = _rng.Next(4, MapSize - 4);
            float aura = GetTile(rx, ry).MysticalAura;
            if (aura > bestAura)
            {
                bestAura = aura;
                bestX = rx;
                bestY = ry;
            }
        }

        if (bestAura < 12f && !IsJumatKliwon) return;

        MysticalCreatureType type = bestX >= 22 && bestY >= 22
            ? (_rng.NextDouble() < 0.55 ? MysticalCreatureType.Pocong : MysticalCreatureType.Kuntilanak)
            : (MysticalCreatureType)_rng.Next(6);

        SpawnMysticalEntity(type, bestX, bestY);
        EnqueueSound(SimSoundCue.GhostHowl);

        AddGossip("Warga Ronda", $"RW 0{GetTile(bestX, bestY).RwId}",
            $"Hiiiy! {Loc.CreatureName(type, Language.Indonesian)} menampakkan diri dekat RW 0{GetTile(bestX, bestY).RwId}! Bunyikan kentongan atau gelar pengajian!",
            $"Spooky! A {Loc.CreatureName(type, Language.English)} appeared near RW 0{GetTile(bestX, bestY).RwId}! Ring the Kentongan or hold Pengajian!",
            GossipCategory.Mistis, -2.5f);
    }

    public void SpawnMysticalEntity(MysticalCreatureType type, float x, float y)
    {
        if (MysticalEntities.Count >= MaxMysticalEntities) return;
        int gx = Math.Clamp((int)x, 0, MapSize - 1);
        int gy = Math.Clamp((int)y, 0, MapSize - 1);
        float tx = Math.Clamp(x + _rng.Next(-5, 6), 2, MapSize - 3);
        float ty = Math.Clamp(y + _rng.Next(-5, 6), 2, MapSize - 3);
        MysticalEntities.Add(new MysticalEntity
        {
            Id = _nextEntityId++,
            Type = type,
            PosX = x,
            PosY = y,
            TargetX = tx,
            TargetY = ty,
            FacingDir = IsoDirectionMath.FromGridDelta(tx - x, ty - y),
            Health = 100f,
            OriginRw = GetTile(gx, gy).RwId,
            Active = true
        });
    }

    private void UpdateMysticalEntities(float dt)
    {
        for (int i = MysticalEntities.Count - 1; i >= 0; i--)
        {
            var m = MysticalEntities[i];
            m.AnimPhase += dt * (m.Type == MysticalCreatureType.Pocong ? 6.5f : 4.2f);
            m.AgeSeconds += dt;

            // Sunlight fades spirits at dawn
            if (!IsNight && !IsJumatKliwon)
            {
                m.Health -= dt * 22f;
            }

            // Move toward target
            float dx = m.TargetX - m.PosX;
            float dy = m.TargetY - m.PosY;
            float d2 = dx * dx + dy * dy;
            if (d2 > 0.09f)
            {
                float d = MathF.Sqrt(d2);
                float spd = m.Type == MysticalCreatureType.Tuyul ? 2.4f : (m.Type == MysticalCreatureType.Leak ? 2.8f : 1.15f);
                m.PosX += (dx / d) * spd * dt;
                m.PosY += (dy / d) * spd * dt;
                m.FacingDir = IsoDirectionMath.FromGridDelta(dx, dy, m.FacingDir);
            }
            else
            {
                m.TargetX = Math.Clamp(m.PosX + _rng.Next(-6, 7), 3, MapSize - 4);
                m.TargetY = Math.Clamp(m.PosY + _rng.Next(-6, 7), 3, MapSize - 4);
                m.FacingDir = IsoDirectionMath.FromGridDelta(m.TargetX - m.PosX, m.TargetY - m.PosY, m.FacingDir);
            }

            // Countermeasures: Streetlamps & Masjid/Pesantren ward + Hansip patrols hurt ghosts!
            int gx = Math.Clamp((int)m.PosX, 0, MapSize - 1);
            int gy = Math.Clamp((int)m.PosY, 0, MapSize - 1);
            ref readonly var tile = ref GetTileRef(gx, gy);

            if (tile.LightCoverage > 45f)
                m.Health -= dt * (tile.LightCoverage * 0.14f);
            if (tile.SecurityCoverage > 45f)
                m.Health -= dt * (tile.SecurityCoverage * 0.16f);

            // Active Hansip nearby banishes ghost
            for (int v = 0; v < Villagers.Count; v++)
            {
                var vil = Villagers[v];
                if (vil.Profession is Profession.Hansip or Profession.Kyai || vil.State == VillagerState.Ronda)
                {
                    float vx = vil.PosX - m.PosX;
                    float vy = vil.PosY - m.PosY;
                    if (vx * vx + vy * vy < 6.25f)
                        m.Health -= dt * 26f;
                }
            }

            if (m.Health <= 0f || m.AgeSeconds > 75f)
            {
                MysticalEntities.RemoveAt(i);
                if (m.Health <= 0f)
                {
                    SpiritsBanishedTotal++;
                    EnqueueSound(SimSoundCue.GhostBanish);
                }
            }
        }
    }

    // ==================== RARE PHENOMENA, DISASTERS & CULTURE ====================

    private void UpdateRarePhenomenon(float dt)
    {
        if (RarePhenomenon.ActiveType == RarePhenomenonType.None) return;

        RarePhenomenon.DurationRemaining -= dt;
        float dx = RarePhenomenon.TargetX - RarePhenomenon.UfoX;
        float dy = RarePhenomenon.TargetY - RarePhenomenon.UfoY;
        float d = MathF.Sqrt(dx * dx + dy * dy);
        if (d > 0.2f)
        {
            RarePhenomenon.UfoX += (dx / d) * 3.2f * dt;
            RarePhenomenon.UfoY += (dy / d) * 3.2f * dt;
        }
        else
        {
            RarePhenomenon.BeamProgress = MathF.Min(1f, RarePhenomenon.BeamProgress + dt * 0.25f);
            if (RarePhenomenon.BeamProgress >= 1f && RarePhenomenon.ActiveType == RarePhenomenonType.UfoAbduction)
            {
                RarePhenomenon.CattleAbducted++;
                RarePhenomenon.BeamProgress = 0f;
                RarePhenomenon.TargetX = _rng.Next(6, MapSize - 6);
                RarePhenomenon.TargetY = _rng.Next(6, MapSize - 6);
            }
        }

        if (RarePhenomenon.DurationRemaining <= 0f)
            RarePhenomenon.ActiveType = RarePhenomenonType.None;
    }

    private void UpdateDisasterAndCulture(float dt)
    {
        if (ActiveDisaster.Type != DisasterType.None)
        {
            ActiveDisaster.DurationRemaining -= dt;
            if (ActiveDisaster.DurationRemaining <= 0f)
            {
                ActiveDisaster.Type = DisasterType.None;
                for (int i = 0; i < _tiles.Length; i++) _tiles[i].IsFlooded = false;
            }
        }

        if (CulturalEvent.IsActive)
        {
            CulturalEvent.DurationRemaining -= dt;
            if (CulturalEvent.DurationRemaining <= 0f)
                CulturalEvent.IsActive = false;
        }
    }

    // ==================== ECONOMY & DYNAMIC COMMODITY MARKET ====================

    private void InitMarket()
    {
        Market.Clear();
        (CommodityType Type, long Base)[] defaults =
        [
            (CommodityType.Beras, 14_500),
            (CommodityType.Jagung, 8_200),
            (CommodityType.Singkong, 5_500),
            (CommodityType.Cabai, 48_000),
            (CommodityType.Bawang, 36_000),
            (CommodityType.Tebu, 9_500),
            (CommodityType.Ternak, 95_000),
            (CommodityType.Ikan, 28_000)
        ];

        foreach (var (type, basePrice) in defaults)
        {
            var entry = new CommodityMarketEntry
            {
                Type = type,
                BasePrice = basePrice,
                CurrentPrice = basePrice,
                PreviousPrice = basePrice
            };
            for (int i = 0; i < 8; i++)
                entry.PushHistory((long)(basePrice * (0.92 + _rng.NextDouble() * 0.16)));
            entry.CurrentPrice = entry.PriceHistory[entry.HistoryCount - 1];
            Market[type] = entry;
        }
    }

    private void UpdateCommodityMarket()
    {
        // Count supply per commodity
        foreach (var m in Market.Values) m.SupplyUnits = 0;
        for (int i = 0; i < _tiles.Length; i++)
        {
            if (!_tiles[i].HasBuilding) continue;
            var def = BuildingCatalog.ByType[_tiles[i].Building];
            if (def.ProducesCommodity is { } comm)
                Market[comm].SupplyUnits++;
        }

        // Distribution bonus from roads & shops
        float asphaltRatio = RwStatuses.Average(static r => r.AsphaltCoverage) / 100f;
        float distBonus = 0.92f + asphaltRatio * 0.22f;

        foreach (var entry in Market.Values)
        {
            entry.PreviousPrice = entry.CurrentPrice;

            float weatherMult = (entry.Type, Weather) switch
            {
                (CommodityType.Cabai, WeatherType.HujanDeras) => 1.38f, // Chili price spike!
                (CommodityType.Bawang, WeatherType.HujanDeras) => 1.24f,
                (CommodityType.Beras, WeatherType.Kemarau) => 1.28f,
                (CommodityType.Ikan, WeatherType.HujanDeras) => 0.92f,
                _ => 1f
            };

            float seasonMult = (entry.Type, Season) switch
            {
                (CommodityType.Beras, SeasonType.MasaPanen) => 0.90f,
                (CommodityType.Ternak, SeasonType.BulanKemerdekaan) => 1.25f,
                (CommodityType.Cabai, SeasonType.Penghujan) => 1.32f,
                _ => 1f
            };

            // Volatility: Cabai is famously wild in Indonesia!
            double vol = entry.Type == CommodityType.Cabai ? 0.34 : 0.14;
            double noise = 1.0 + (_rng.NextDouble() * 2.0 - 1.0) * vol;
            float supplyPressure = Math.Clamp(1.15f - entry.SupplyUnits * 0.03f, 0.72f, 1.35f);

            long next = (long)(entry.BasePrice * weatherMult * seasonMult * distBonus * supplyPressure * noise);
            long minP = (long)(entry.BasePrice * 0.55);
            long maxP = (long)(entry.BasePrice * (entry.Type == CommodityType.Cabai ? 2.65 : 1.75));
            entry.CurrentPrice = Math.Clamp(next, minP, maxP);
            entry.DemandFactor = weatherMult * seasonMult;
            entry.PushHistory(entry.CurrentPrice);
        }

        if (Market[CommodityType.Cabai].CurrentPrice > 82_000)
        {
            AddGossip("Bu Warsini Pasar", "Ekonomi",
                $"Geger ibu-ibu sekampung! Harga Cabai Rawit tembus {Loc.FormatRupiahFull(Market[CommodityType.Cabai].CurrentPrice)}/kg!",
                $"Market frenzy! Bird's Eye Chili just surged to {Loc.FormatRupiahFull(Market[CommodityType.Cabai].CurrentPrice)}/kg!",
                GossipCategory.Ekonomi, 1f);
        }
    }

    // ==================== PILKADES POLITICS ====================

    private void InitPilkades()
    {
        Pilkades.Candidates.Clear();
        Pilkades.NextElectionYear = 2;
        Pilkades.TermsWon = 1;
        Pilkades.PlayerApproval = 68f;
        Pilkades.Candidates.AddRange(
        [
            new CandidateInfo
            {
                Name = "Anda (Petahana)",
                Archetype = CandidateArchetype.Petahana,
                TitleId = "Kepala Desa Petahana",
                TitleEn = "Incumbent Village Head",
                SloganId = "Desa Maju, Warga Guyub, RW 04 Aman!",
                SloganEn = "Prosperous Village, United Citizens, Safe RW 04!",
                VoteShare = 46f,
                ColorHex = "#D9A441"
            },
            new CandidateInfo
            {
                Name = "K.H. Mansyur Al-Falah",
                Archetype = CandidateArchetype.Ulama,
                TitleId = "Kandidat Ulama",
                TitleEn = "Cleric Candidate",
                SloganId = "Bangun Pesantren, Tutup Zona Abu-Abu!",
                SloganEn = "Build Pesantren, Close Grey Zones!",
                VoteShare = 18f,
                ColorHex = "#4E9F65"
            },
            new CandidateInfo
            {
                Name = "H. Juragan Bambang",
                Archetype = CandidateArchetype.Pengusaha,
                TitleId = "Kandidat Pengusaha",
                TitleEn = "Tycoon Candidate",
                SloganId = "Aspal Mulus, Pasar Ramai, Cuan Deras!",
                SloganEn = "Smooth Roads, Booming Stalls, Big Profits!",
                VoteShare = 14f,
                ColorHex = "#E59A38"
            },
            new CandidateInfo
            {
                Name = "Mbak Ratna Reformasi",
                Archetype = CandidateArchetype.Aktivis,
                TitleId = "Kandidat Aktivis",
                TitleEn = "Activist Candidate",
                SloganId = "Transparansi Dana Desa & Smart Village!",
                SloganEn = "Transparent Village Budget & Smart Village!",
                VoteShare = 12f,
                ColorHex = "#49C6E5"
            },
            new CandidateInfo
            {
                Name = "Pak Sudrajat, S.IP",
                Archetype = CandidateArchetype.Birokrat,
                TitleId = "Kandidat Birokrat",
                TitleEn = "Bureaucrat Candidate",
                SloganId = "Tertib Administrasi & Keamanan Terpadu.",
                SloganEn = "Orderly Governance & Unified Security.",
                VoteShare = 10f,
                ColorHex = "#B388EB"
            }
        ]);
        RebalancePilkadesVotes();
    }

    private void RebalancePilkadesVotes()
    {
        if (Pilkades.Candidates.Count < 5) return;
        float playerWeight = Math.Max(15f, Pilkades.PlayerApproval * 1.15f);
        float ulamaWeight = 18f + Math.Max(0f, 70f - Morality) * 0.55f + GreyZoneCount * 7f;
        float bizWeight = 16f + Math.Max(0f, 65f - EconomyScore) * 0.5f;
        float activistWeight = 14f + Math.Max(0f, 65f - Education) * 0.45f;
        float bureauWeight = 12f + Math.Max(0f, 65f - Security) * 0.45f;

        float total = playerWeight + ulamaWeight + bizWeight + activistWeight + bureauWeight;
        Pilkades.Candidates[0].VoteShare = playerWeight * 100f / total;
        Pilkades.Candidates[1].VoteShare = ulamaWeight * 100f / total;
        Pilkades.Candidates[2].VoteShare = bizWeight * 100f / total;
        Pilkades.Candidates[3].VoteShare = activistWeight * 100f / total;
        Pilkades.Candidates[4].VoteShare = bureauWeight * 100f / total;
    }

    // ==================== GOSSIP & DECISION DILEMMAS ====================

    public void AddGossip(string sender, string badge, string msgId, string msgEn, GossipCategory cat, float impact, bool canClarify = false)
    {
        int hh = (int)TimeOfDay;
        int mm = (int)((TimeOfDay - hh) * 60f);
        GossipFeed.Insert(0, new GossipEntry
        {
            Id = _nextGossipId++,
            TimeLabel = $"{hh:00}:{mm:00}",
            SenderName = sender,
            SenderBadge = badge,
            MessageId = msgId,
            MessageEn = msgEn,
            Category = cat,
            ImpactHappiness = impact,
            CanClarify = canClarify
        });
        while (GossipFeed.Count > MaxGossipHistory)
            GossipFeed.RemoveAt(GossipFeed.Count - 1);
    }

    private void GenerateOrganicGossip()
    {
        int pick = _rng.Next(6);
        switch (pick)
        {
            case 0:
                AddGossip("Mas Joko", "Warung Kopi",
                    $"Kopi tubruk sore ini mantap! Warga ngobrolin elektabilitas Pak Kades yang tembus {Pilkades.Candidates[0].VoteShare:0.#}%.",
                    $"Great afternoon coffee! Folks at the stall say your Pilkades polling just hit {Pilkades.Candidates[0].VoteShare:0.#}%.",
                    GossipCategory.Politik, 1f);
                break;
            case 1:
                var lowestRw = RwStatuses.OrderBy(static r => r.Satisfaction).First();
                string demandId = lowestRw.DemandsId.FirstOrDefault() ?? "pembangunan lanjutan";
                string demandEn = lowestRw.DemandsEn.FirstOrDefault() ?? "further upgrades";
                AddGossip("Ketua RT", $"RW 0{lowestRw.RwId}",
                    $"Info Grup WA {lowestRw.NameId}: warga masih berharap {demandId.ToLowerInvariant()} segera terealisasi.",
                    $"WA Group {lowestRw.NameEn}: neighbors are still hoping for {demandEn.ToLowerInvariant()} soon.",
                    GossipCategory.Sosial, -0.5f);
                break;
            case 2:
                AddGossip("Bu Yati", "Pasar Pagi",
                    $"Harga Beras hari ini {Loc.FormatRupiahFull(Market[CommodityType.Beras].CurrentPrice)}/kg, Cabai {Loc.FormatRupiahFull(Market[CommodityType.Cabai].CurrentPrice)}/kg.",
                    $"Today's Rice is {Loc.FormatRupiahFull(Market[CommodityType.Beras].CurrentPrice)}/kg, Chili {Loc.FormatRupiahFull(Market[CommodityType.Cabai].CurrentPrice)}/kg.",
                    GossipCategory.Ekonomi, 0f);
                break;
            case 3 when IsNight || MysticalThreat > 25f:
                AddGossip("Bang Udin", "Pos Kamling",
                    "Ada yang dengar suara ketawa di dekat pohon beringin RW 04 barusan? Lampu PJU sangat membantu ronda!",
                    "Did anyone hear eerie laughter near the RW 04 banyan tree? Streetlamps really help the night watch!",
                    GossipCategory.Mistis, -1f, canClarify: true);
                break;
            case 4:
                AddGossip("Pak Slamet", "RW 02 Sawah",
                    $"Cuaca {Loc.WeatherName(Weather, Language.Indonesian)} di {Loc.SeasonName(Season, Language.Indonesian)} — petani bersiap panen bersama!",
                    $"{Loc.WeatherName(Weather, Language.English)} weather in {Loc.SeasonName(Season, Language.English)} — farmers are preparing the harvest!",
                    GossipCategory.Ekonomi, 1f);
                break;
            default:
                AddGossip("Mbak Rina", "Grup WA Pemuda",
                    "Kapan kita adakan Wayang Kulit atau Pasar Malam lagi, Pak Kades? Warga rindu hiburan!",
                    "When's the next Wayang show or Night Market, Village Head? Everyone's craving festivities!",
                    GossipCategory.Budaya, 0.5f);
                break;
        }
    }

    private void TryRandomWorldEvent()
    {
        double roll = _rng.NextDouble();
        if (roll < 0.28)
        {
            TriggerInteractiveDecision(DisasterType.HoaxWhatsApp);
        }
        else if (roll < 0.45)
        {
            TriggerInteractiveDecision(DisasterType.KorupsiPerangkat);
        }
        else if (roll < 0.56)
        {
            TriggerRarePhenomenon(_rng.NextDouble() < 0.6 ? RarePhenomenonType.UfoAbduction : RarePhenomenonType.CropCircle);
        }
        else if (roll < 0.68 && GreyZoneCount > 0)
        {
            TriggerDisaster(DisasterType.Tawuran);
        }
    }

    public void TriggerInteractiveDecision(DisasterType kind)
    {
        DecisionEvent ev = kind switch
        {
            DisasterType.KorupsiPerangkat => new DecisionEvent
            {
                Id = "korupsi",
                TagId = "KRISIS SOSIAL · AUDIT DESA",
                TagEn = "SOCIAL CRISIS · VILLAGE AUDIT",
                TitleId = "Dugaan Korupsi Bendahara Desa!",
                TitleEn = "Suspected Village Treasurer Embezzlement!",
                BodyId = "Warga memergoki Bendahara Desa membeli motor sport baru secara misterius tepat setelah pencairan Dana Aspal. Grup WA RT langsung memanas!",
                BodyEn = "Villagers spotted the Village Treasurer buying a shiny new sportbike right after asphalt funds were disbursed. The RT WhatsApp group is erupting!",
                Choices =
                {
                    new DecisionChoice
                    {
                        Id = "audit_transparan",
                        LabelId = "Bentuk Tim Audit Transparan",
                        LabelEn = "Launch Transparent Public Audit",
                        EffectHintId = "+Rp 450 rb disita · +8% Approval · +6 Moral",
                        EffectHintEn = "+Rp 450k recovered · +8% Approval · +6 Morality",
                        MoneyDelta = 450_000, HappinessDelta = 5f, MoralityDelta = 6f, ApprovalDelta = 8f, ClearDisaster = true
                    },
                    new DecisionChoice
                    {
                        Id = "damai_diam",
                        LabelId = "Selesaikan Kekeluargaan Diam-Diam",
                        LabelEn = "Settle Quietly Behind Closed Doors",
                        EffectHintId = "+Rp 900 rb setoran balik · -7% Approval · -8 Moral",
                        EffectHintEn = "+Rp 900k hush return · -7% Approval · -8 Morality",
                        MoneyDelta = 900_000, HappinessDelta = -4f, MoralityDelta = -8f, ApprovalDelta = -7f, ClearDisaster = true
                    }
                }
            },
            DisasterType.PenyakitTernak => new DecisionEvent
            {
                Id = "ternak",
                TagId = "DARURAT PETERNAKAN",
                TagEn = "LIVESTOCK OUTBREAK",
                TitleId = "Wabah Penyakit Ternak di RW 02!",
                TitleEn = "Livestock Flu Outbreak in RW 02!",
                BodyId = "Beberapa sapi dan ayam kampung milik warga mendadak lesu. Dokter hewan kecamatan siap datang dengan vaksin jika Dana Desa mencukupi.",
                BodyEn = "Several cattle and free-range chickens fell ill. District vets can deploy vaccines immediately if the village treasury funds the campaign.",
                Choices =
                {
                    new DecisionChoice
                    {
                        Id = "vaksin",
                        LabelId = "Biayai Vaksinasi Massal Ternak",
                        LabelEn = "Fund Mass Livestock Vaccination",
                        EffectHintId = "-Rp 380 rb · +7 Kebahagiaan · Wabah tuntas",
                        EffectHintEn = "-Rp 380k · +7 Happiness · Outbreak cured",
                        MoneyDelta = -380_000, HappinessDelta = 7f, MoralityDelta = 3f, ApprovalDelta = 5f, ClearDisaster = true
                    },
                    new DecisionChoice
                    {
                        Id = "jamu",
                        LabelId = "Andalkan Jamu Tradisional Mbah Dukun",
                        LabelEn = "Rely on Traditional Herbal Remedies",
                        EffectHintId = "-Rp 80 rb · Risiko ringan",
                        EffectHintEn = "-Rp 80k · Mild risk",
                        MoneyDelta = -80_000, HappinessDelta = -2f, ApprovalDelta = -1f, ClearDisaster = true
                    }
                }
            },
            _ => new DecisionEvent
            {
                Id = "hoax_pocong",
                TagId = "GOSIP VIRAL · GRUP WA RW 04",
                TagEn = "VIRAL RUMOR · RW 04 WA GROUP",
                TitleId = "Hoax WA: Pocong RW 04 Bagi-Bagi Nomor Togel!",
                TitleEn = "WhatsApp Hoax: RW 04 Pocong Hands Out Lottery Numbers!",
                BodyId = "Pesan berantai viral di Grup WA warga mengklaim Pocong Kuburan RW 04 muncul membawa tuyul pencuri uang. Banyak warga panik mengunci pintu sejak Maghrib!",
                BodyEn = "A viral chain message in the village WhatsApp group claims the RW 04 Pocong is teaming up with a coin-stealing Tuyul. Residents are locking doors at dusk!",
                UseMysticalArtwork = true,
                Choices =
                {
                    new DecisionChoice
                    {
                        Id = "pengajian_klarifikasi",
                        LabelId = "Gelar Pengajian & Klarifikasi Balai Warga",
                        LabelEn = "Host Pengajian & Official Clarification",
                        EffectHintId = "-Rp 320 rb · Usir semua makhluk gaib · +7% Approval",
                        EffectHintEn = "-Rp 320k · Banish all spirits · +7% Approval",
                        MoneyDelta = -320_000, HappinessDelta = 6f, MoralityDelta = 6f, ApprovalDelta = 7f, BanishSpirits = true, ClearDisaster = true
                    },
                    new DecisionChoice
                    {
                        Id = "wisata_mistis",
                        LabelId = "Jadikan Paket Wisata Uji Nyali RW 04!",
                        LabelEn = "Turn It Into RW 04 Ghost-Tourism Tickets!",
                        EffectHintId = "+Rp 650 rb tiket wisata · -4 Moral · Gosip makin ramai",
                        EffectHintEn = "+Rp 650k tourist tickets · -4 Morality · Buzz rises",
                        MoneyDelta = 650_000, HappinessDelta = 2f, MoralityDelta = -4f, ApprovalDelta = 2f, ClearDisaster = true
                    },
                    new DecisionChoice
                    {
                        Id = "ronda_satgas",
                        LabelId = "Kerahkan Satgas Ronda & Pasang Lampu",
                        LabelEn = "Deploy Hansip Ronda Patrols",
                        EffectHintId = "-Rp 150 rb · +8 Keamanan · Usir arwah",
                        EffectHintEn = "-Rp 150k · +8 Security · Repel spirits",
                        MoneyDelta = -150_000, HappinessDelta = 3f, SecurityDelta = 8f, ApprovalDelta = 4f, BanishSpirits = true, ClearDisaster = true
                    }
                }
            }
        };

        PendingDecision = ev;
        DecisionTriggered?.Invoke(ev);
        StateChanged?.Invoke();
    }

    // ==================== 5 END-GAME VILLAGE SPECIALIZATIONS ====================

    private void UpdateEndGamePaths()
    {
        int villasAndAttractions = 0, agroCount = 0, santriCount = 0, industryCount = 0, smartCount = 0, roadTotal = 0, asphaltCount = 0, lampCount = 0;

        for (int i = 0; i < _tiles.Length; i++)
        {
            var b = _tiles[i].Building;
            if (b == BuildingType.None) continue;
            var def = BuildingCatalog.ByType[b];

            if (b is BuildingType.VillaPensiunan or BuildingType.AlunAlun or BuildingType.PasarMalam or BuildingType.EmpangPemancingan || _tiles[i].HasCropCircle)
                villasAndAttractions++;
            if (def.Category is ZoneCategory.Pertanian or ZoneCategory.Peternakan or ZoneCategory.Perikanan)
                agroCount++;
            if (b is BuildingType.Masjid or BuildingType.Pesantren or BuildingType.Musholla or BuildingType.Tpq)
                santriCount++;
            if (b is BuildingType.Bengkel or BuildingType.TokoBangunan or BuildingType.Kelontong or BuildingType.Warteg or BuildingType.WarungKopi or BuildingType.BaksoMieAyam)
                industryCount++;
            if (b is BuildingType.KonterHp or BuildingType.Sekolah or BuildingType.KantorKepalaDesa or BuildingType.BalaiWarga)
                smartCount++;
            if (def.IsRoad)
            {
                roadTotal++;
                if (b == BuildingType.JalanAspal) asphaltCount++;
            }
            if (b == BuildingType.LampuJalan) lampCount++;
        }

        float asphaltPct = roadTotal == 0 ? 0f : asphaltCount * 100f / roadTotal;

        // 1. Desa Wisata
        SetEndGame(0,
            (MathF.Min(1f, villasAndAttractions / 6f) * 45f) +
            (MathF.Min(1f, CulturalEventsHeldTotal / 3f) * 25f) +
            (MathF.Min(1f, Happiness / 85f) * 30f),
            $"6 Ikon Wisata ({villasAndAttractions}/6) · 3 Event Budaya ({CulturalEventsHeldTotal}/3) · Bahagia 85%",
            $"6 Tourist Icons ({villasAndAttractions}/6) · 3 Cultural Events ({CulturalEventsHeldTotal}/3) · 85% Happy");

        // 2. Desa Agropolitan
        SetEndGame(1,
            (MathF.Min(1f, agroCount / 16f) * 55f) +
            (MathF.Min(1f, RwStatuses[1].IrrigationCoverage / 70f) * 25f) +
            (MathF.Min(1f, Ledger.HarvestAndFish / 1_400_000f) * 20f),
            $"16 Lahan Tani/Ternak/Ikan ({agroCount}/16) · Irigasi RW 02 70% · Panen Rp 1,4 jt/hari",
            $"16 Agro/Fish Plots ({agroCount}/16) · RW 02 Irrigation 70% · Rp 1.4M/day harvest");

        // 3. Desa Santri
        SetEndGame(2,
            (MathF.Min(1f, santriCount / 6f) * 45f) +
            (MathF.Min(1f, Morality / 88f) * 35f) +
            (GreyZoneCount == 0 ? 20f : 0f),
            $"6 Masjid/Pesantren/TPQ ({santriCount}/6) · Moral 88% · 0 Zona Abu-Abu ({GreyZoneCount})",
            $"6 Mosques/Pesantren/TPQ ({santriCount}/6) · 88% Morality · 0 Grey Zones ({GreyZoneCount})");

        // 4. Desa Industri
        SetEndGame(3,
            (MathF.Min(1f, industryCount / 12f) * 45f) +
            (MathF.Min(1f, asphaltPct / 75f) * 25f) +
            (MathF.Min(1f, EconomyScore / 85f) * 30f),
            $"12 Unit Usaha/Bengkel ({industryCount}/12) · Aspal 75% ({asphaltPct:0}%) · Ekonomi 85%",
            $"12 Shops/Workshops ({industryCount}/12) · 75% Asphalt ({asphaltPct:0}%) · 85% Economy");

        // 5. Smart Village
        SetEndGame(4,
            (MathF.Min(1f, smartCount / 6f) * 30f) +
            (MathF.Min(1f, Education / 80f) * 25f) +
            (MathF.Min(1f, lampCount / 10f) * 20f) +
            (MathF.Min(1f, RwStatuses.Average(static r => r.Satisfaction) / 80f) * 25f),
            $"6 Konter WiFi/Sekolah ({smartCount}/6) · Didik 80% · 10 Lampu PJU ({lampCount}/10) · RW Puas 80%",
            $"6 WiFi/School Nodes ({smartCount}/6) · 80% Edu · 10 Streetlamps ({lampCount}/10) · 80% RW Happy");
    }

    private void SetEndGame(int idx, float pct, string reqId, string reqEn)
    {
        var eg = EndGamePaths[idx];
        eg.ProgressPercent = Math.Clamp(pct, 0f, 100f);
        eg.RequirementSummaryId = reqId;
        eg.RequirementSummaryEn = reqEn;
        if (eg.ProgressPercent >= 100f && !eg.Unlocked)
        {
            eg.Unlocked = true;
            EnqueueSound(SimSoundCue.ElectionFanfare);
            AddGossip("Gubernur Provinsi", "Penghargaan Nasional",
                $"SELAMAT! {VillageName} resmi meraih gelar {Loc.EndGameName(eg.Path, Language.Indonesian)}!",
                $"CONGRATULATIONS! {VillageName} earned the prestigious {Loc.EndGameName(eg.Path, Language.English)} title!",
                GossipCategory.Budaya, 10f);
        }
    }
}
