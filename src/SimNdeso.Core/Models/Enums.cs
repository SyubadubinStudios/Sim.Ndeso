namespace SimNdeso.Core.Models;

public enum Language
{
    Indonesian,
    English
}

public enum TerrainType : byte
{
    Grass,
    FertileSoil,
    River,
    Sand,
    Highland,
    Forest,
    VolcanoSlope
}

public enum ZoneCategory : byte
{
    Pemukiman,
    Usaha,
    Pertanian,
    Peternakan,
    Perikanan,
    Sosial,
    PendidikanAgama,
    Hiburan,
    ZonaAbuAbu,
    Infrastruktur
}

public enum BuildingType : byte
{
    None = 0,

    // Zona Pemukiman
    GubukBambu,
    RumahSederhana,
    RumahPermanen,
    RumahMewah,
    VillaPensiunan,

    // Zona Usaha
    WarungKopi,
    Kelontong,
    Warteg,
    Bengkel,
    KonterHp,
    TokoBangunan,
    BaksoMieAyam,

    // Zona Pertanian
    Sawah,
    Jagung,
    Singkong,
    Cabai,
    Bawang,
    Tebu,

    // Zona Peternakan
    Sapi,
    Kambing,
    Kerbau,
    AyamKampung,
    Bebek,

    // Zona Perikanan
    EmpangPemancingan,
    KolamLele,
    KolamNila,
    Tambak,

    // Zona Sosial dan Pemerintahan
    KantorKepalaDesa,
    PosKamling,
    BalaiWarga,
    LapanganBola,
    LapanganVoli,
    AlunAlun,

    // Zona Pendidikan dan Agama
    Sekolah,
    Pesantren,
    Musholla,
    Masjid,
    Tpq,

    // Zona Hiburan
    PasarMalam,
    OrganTunggal,
    Dangdutan,

    // Zona Abu-Abu
    SabungAyam,
    JudiIlegal,
    Lokalisasi,

    // Infrastruktur & Landmark Keramat
    JalanTanah,
    JalanAspal,
    LampuJalan,
    SaluranIrigasi,
    KuburanKeramat,
    PohonBeringin
}

public enum Profession : byte
{
    Petani,
    Guru,
    Kyai,
    Pedagang,
    Nelayan,
    TukangBangunan,
    Preman,
    Dukun,
    PerangkatDesa,
    Hansip
}

public enum VillagerState : byte
{
    Walking,
    Working,
    Resting,
    Ngopi,
    Praying,
    Ronda,
    Celebrating,
    Fleeing
}

public enum WeatherType : byte
{
    Cerah,
    Mendung,
    HujanDeras,
    Kemarau,
    KabutMistis
}

public enum SeasonType : byte
{
    Penghujan,
    Kemarau,
    MasaPanen,
    BulanKemerdekaan
}

public enum WetonPasaran : byte
{
    Legi,
    Pahing,
    Pon,
    Wage,
    Kliwon
}

public enum CommodityType : byte
{
    Beras,
    Jagung,
    Singkong,
    Cabai,
    Bawang,
    Tebu,
    Ternak,
    Ikan
}

public enum CulturalEventType : byte
{
    Karnaval17Agustus,
    Hajatan,
    Pernikahan,
    Pengajian,
    WayangKulit,
    Sunatan
}

public enum MysticalCreatureType : byte
{
    Pocong,
    Kuntilanak,
    Genderuwo,
    Tuyul,
    WeweGombel,
    Leak
}

public enum RarePhenomenonType : byte
{
    None,
    UfoAbduction,
    CropCircle,
    AlienInvasion
}

public enum DisasterType : byte
{
    None,
    Banjir,
    Longsor,
    Gempa,
    Tsunami,
    LetusanGunung,
    Tawuran,
    KorupsiPerangkat,
    HoaxWhatsApp,
    PenyakitTernak
}

public enum CandidateArchetype : byte
{
    Petahana,
    Ulama,
    Pengusaha,
    Aktivis,
    Birokrat
}

public enum EndGamePath : byte
{
    DesaWisata,
    DesaAgropolitan,
    DesaSantri,
    DesaIndustri,
    SmartVillage
}

public enum MapOverlayMode : byte
{
    Normal,
    RtRw,
    SecurityLighting,
    MysticalAura,
    EconomyIrrigation,
    LandValue
}

public enum ScenarioId : byte
{
    Sukamaju,
    KeramatRw04,
    TaniMakmur,
    SandboxSultan
}

public enum ToolMode : byte
{
    Build,
    Inspect,
    Bulldoze
}

public enum GossipCategory : byte
{
    Sosial,
    Ekonomi,
    Mistis,
    Politik,
    Budaya,
    Bencana,
    Langka
}

public enum SimSoundCue : byte
{
    None,
    Build,
    Bulldoze,
    Coin,
    Kentongan,
    GamelanGong,
    GhostHowl,
    GhostBanish,
    UfoHum,
    DisasterAlarm,
    Click,
    ElectionFanfare
}
