using System.Collections.Frozen;
using SimNdeso.Core.Models;

namespace SimNdeso.Core.Catalog;

public sealed record BuildingDefinition(
    BuildingType Type,
    ZoneCategory Category,
    string NameId,
    string NameEn,
    string DescId,
    string DescEn,
    long Cost,
    long DailyUpkeep,
    long BaseDailyIncome,
    int HousingCapacity,
    int JobCapacity,
    CommodityType? ProducesCommodity,
    float HappinessImpact,
    float MoralityImpact,
    float SecurityPower,
    float SecurityRadius,
    float MysticalWardPower,
    float MysticalWardRadius,
    float MysticalAttractPower,
    float LightRadius,
    float IrrigationRadius,
    float EducationBonus,
    float HealthBonus,
    float EntertainmentBonus,
    float LandValueBonus,
    bool RequiresWaterAdjacent = false,
    bool IsRoad = false,
    bool IsRemovable = true,
    string AccentHex = "#D9A441",
    string Glyph = "🏠")
{
    public string GetName(Language lang) => lang == Language.Indonesian ? NameId : NameEn;
    public string GetDescription(Language lang) => lang == Language.Indonesian ? DescId : DescEn;
}

public static class BuildingCatalog
{
    public static readonly IReadOnlyList<BuildingDefinition> All;
    public static readonly FrozenDictionary<BuildingType, BuildingDefinition> ByType;
    public static readonly FrozenDictionary<ZoneCategory, IReadOnlyList<BuildingDefinition>> ByCategory;

    static BuildingCatalog()
    {
        BuildingDefinition[] list =
        [
            // ==================== ZONA PEMUKIMAN ====================
            new(BuildingType.GubukBambu, ZoneCategory.Pemukiman,
                "Gubuk Bambu", "Bamboo Hut",
                "Hunian murah berdinding gedek bambu bagi warga baru.",
                "Affordable woven-bamboo dwelling for newcomers.",
                180_000, 5_000, 14_000, HousingCapacity: 4, JobCapacity: 0, null,
                HappinessImpact: 1f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 1.2f, 0, 0, 0, 0, LandValueBonus: 2f,
                AccentHex: "#A8885C", Glyph: "🛖"),

            new(BuildingType.RumahSederhana, ZoneCategory.Pemukiman,
                "Rumah Sederhana", "Modest Home",
                "Rumah tembok beratap genteng soka khas kampung.",
                "Terracotta-roofed plastered village home.",
                420_000, 12_000, 34_000, HousingCapacity: 8, JobCapacity: 0, null,
                HappinessImpact: 3f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 1.8f, 0, 0, 1f, 0, LandValueBonus: 5f,
                AccentHex: "#C96A44", Glyph: "🏡"),

            new(BuildingType.RumahPermanen, ZoneCategory.Pemukiman,
                "Rumah Permanen", "Permanent House",
                "Rumah keluarga mapan dengan teras luas dan motor parkir.",
                "Two-story brick family home with porch and motorbike.",
                900_000, 24_000, 75_000, HousingCapacity: 14, JobCapacity: 1, null,
                HappinessImpact: 5f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 2.3f, 0, 1f, 2f, 0, LandValueBonus: 9f,
                AccentHex: "#4D8D9E", Glyph: "🏠"),

            new(BuildingType.RumahMewah, ZoneCategory.Pemukiman,
                "Rumah Mewah", "Luxury Residence",
                "Kediaman juragan desa; pajak tinggi namun incaran Tuyul!",
                "Affluent manor; high tax yield, prime Tuyul target!",
                2_100_000, 50_000, 185_000, HousingCapacity: 18, JobCapacity: 2, null,
                HappinessImpact: 8f, MoralityImpact: 0f, 0, 0, 0, 0, MysticalAttractPower: 4f, LightRadius: 3.0f, 0, 2f, 3f, 1f, LandValueBonus: 16f,
                AccentHex: "#D9A441", Glyph: "🏛️"),

            new(BuildingType.VillaPensiunan, ZoneCategory.Pemukiman,
                "Villa Pensiunan", "Retiree Villa",
                "Villa asri bernuansa resort; mendongkrak Desa Wisata.",
                "Serene resort-style villa boosting Tourism Village path.",
                2_800_000, 65_000, 220_000, HousingCapacity: 10, JobCapacity: 3, null,
                HappinessImpact: 10f, MoralityImpact: 2f, 0, 0, 0, 0, 0, LightRadius: 3.2f, 0, 1f, 4f, 4f, LandValueBonus: 22f,
                AccentHex: "#55B37E", Glyph: "🌴"),

            // ==================== ZONA USAHA ====================
            new(BuildingType.WarungKopi, ZoneCategory.Usaha,
                "Warung Kopi", "Coffee Stall",
                "Pusat nongkrong & gosip hangat warga setiap sore.",
                "Beloved village hangout and lively rumor hub.",
                320_000, 15_000, 62_000, 0, JobCapacity: 3, null,
                HappinessImpact: 6f, MoralityImpact: 0f, SecurityPower: 4f, SecurityRadius: 3f, 0, 0, 0, LightRadius: 3.0f, 0, 0, 0, EntertainmentBonus: 5f, LandValueBonus: 5f,
                AccentHex: "#C98B42", Glyph: "☕"),

            new(BuildingType.Kelontong, ZoneCategory.Usaha,
                "Toko Kelontong", "Sundries Shop",
                "Menyediakan sembako harian & melancarkan distribusi desa.",
                "Daily groceries shop improving local market supply.",
                450_000, 20_000, 88_000, 0, JobCapacity: 4, null,
                HappinessImpact: 4f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 2.6f, 0, 0, 1f, 0, LandValueBonus: 6f,
                AccentHex: "#5696C4", Glyph: "🏪"),

            new(BuildingType.Warteg, ZoneCategory.Usaha,
                "Warteg Bahari", "Warteg Eatery",
                "Lauk rumahan terjangkau; menambah kesehatan & energi pekerja.",
                "Affordable home-cooked meals raising worker health.",
                520_000, 22_000, 102_000, 0, JobCapacity: 5, null,
                HappinessImpact: 6f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 2.8f, 0, 0, HealthBonus: 4f, EntertainmentBonus: 2f, LandValueBonus: 7f,
                AccentHex: "#3AA89A", Glyph: "🍛"),

            new(BuildingType.Bengkel, ZoneCategory.Usaha,
                "Bengkel Motor", "Motorbike Workshop",
                "Servis motor & traktor; pendorong ekonomi Desa Industri.",
                "Motorbike & tractor repair shop powering industry.",
                680_000, 28_000, 130_000, 0, JobCapacity: 6, null,
                HappinessImpact: 1f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 2.5f, 0, 0, -1f, 0, LandValueBonus: 4f,
                AccentHex: "#8D99AE", Glyph: "🔧"),

            new(BuildingType.KonterHp, ZoneCategory.Usaha,
                "Konter HP & WiFi", "Phone & WiFi Shop",
                "Pulsa, paket data & titik WiFi desa — syarat Smart Village!",
                "Mobile data & village WiFi node — key for Smart Village!",
                740_000, 30_000, 145_000, 0, JobCapacity: 4, null,
                HappinessImpact: 5f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 3.4f, 0, EducationBonus: 4f, 0, EntertainmentBonus: 4f, LandValueBonus: 9f,
                AccentHex: "#49C6E5", Glyph: "📱"),

            new(BuildingType.TokoBangunan, ZoneCategory.Usaha,
                "Toko Bangunan", "Hardware & Timber",
                "Material semen & kayu; mendorong pertumbuhan konstruksi.",
                "Bricks, cement & timber accelerating village industry.",
                1_100_000, 42_000, 205_000, 0, JobCapacity: 8, null,
                HappinessImpact: 0f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 2.6f, 0, 0, 0, 0, LandValueBonus: 7f,
                AccentHex: "#D9793B", Glyph: "🧱"),

            new(BuildingType.BaksoMieAyam, ZoneCategory.Usaha,
                "Bakso & Mie Ayam", "Bakso & Noodle Stall",
                "Kuliner favorit malam hari; ramai pembeli dan bikin bahagia!",
                "Beloved evening meatball & noodle cart boosting morale!",
                460_000, 18_000, 96_000, 0, JobCapacity: 4, null,
                HappinessImpact: 7f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 3.0f, 0, 0, HealthBonus: 2f, EntertainmentBonus: 4f, LandValueBonus: 7f,
                AccentHex: "#E05A47", Glyph: "🍜"),

            // ==================== ZONA PERTANIAN ====================
            new(BuildingType.Sawah, ZoneCategory.Pertanian,
                "Sawah Padi", "Rice Paddy",
                "Penghasil beras utama kampung; panen berlipat di dekat irigasi.",
                "Core rice paddy; yields soar near irrigation canals.",
                260_000, 10_000, 72_000, 0, JobCapacity: 5, CommodityType.Beras,
                HappinessImpact: 3f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 0f, 0, 0, 1f, 0, LandValueBonus: 5f,
                AccentHex: "#62B85D", Glyph: "🌾"),

            new(BuildingType.Jagung, ZoneCategory.Pertanian,
                "Ladang Jagung", "Corn Field",
                "Tahan musim kemarau dengan panen stabil.",
                "Drought-tolerant sweet corn field with steady yield.",
                240_000, 9_000, 68_000, 0, JobCapacity: 4, CommodityType.Jagung,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, 0, 0, 0, 1f, 0, LandValueBonus: 4f,
                AccentHex: "#E5B942", Glyph: "🌽"),

            new(BuildingType.Singkong, ZoneCategory.Pertanian,
                "Kebun Singkong", "Cassava Plot",
                "Biaya murah, tangguh di segala cuaca, bahan kripik desa.",
                "Low-cost, weather-resilient cassava staple crop.",
                190_000, 7_000, 56_000, 0, JobCapacity: 4, CommodityType.Singkong,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, 0, 0, 0, 1f, 0, LandValueBonus: 3f,
                AccentHex: "#87A84E", Glyph: "🥔"),

            new(BuildingType.Cabai, ZoneCategory.Pertanian,
                "Kebun Cabai", "Chili Farm",
                "Harga super fluktuatif — bisa mendadak bikin kaya raya!",
                "Wildly volatile price — can skyrocket village profits!",
                360_000, 14_000, 98_000, 0, JobCapacity: 5, CommodityType.Cabai,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, LandValueBonus: 5f,
                AccentHex: "#DF453A", Glyph: "🌶️"),

            new(BuildingType.Bawang, ZoneCategory.Pertanian,
                "Kebun Bawang Merah", "Shallot Farm",
                "Komoditas unggulan dapur Nusantara bernilai jual tinggi.",
                "High-margin shallot spice crop prized in markets.",
                340_000, 13_000, 92_000, 0, JobCapacity: 5, CommodityType.Bawang,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, LandValueBonus: 5f,
                AccentHex: "#B55D8C", Glyph: "🧅"),

            new(BuildingType.Tebu, ZoneCategory.Pertanian,
                "Perkebunan Tebu", "Sugarcane Estate",
                "Bahan baku gula; cocok menopang Agropolitan & Industri.",
                "Tall sugarcane crop supporting Agro & Industry goals.",
                390_000, 15_000, 108_000, 0, JobCapacity: 6, CommodityType.Tebu,
                HappinessImpact: 1f, MoralityImpact: 0f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, LandValueBonus: 4f,
                AccentHex: "#7FB862", Glyph: "🎋"),

            // ==================== ZONA PETERNAKAN ====================
            new(BuildingType.Sapi, ZoneCategory.Peternakan,
                "Kandang Sapi", "Cattle Barn",
                "Susu & daging bernilai tinggi; hati-hati UFO penculik sapi!",
                "High-value dairy & beef; watch out for cattle-abducting UFOs!",
                620_000, 24_000, 138_000, 0, JobCapacity: 4, CommodityType.Ternak,
                HappinessImpact: 2f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 1.5f, 0, 0, 1f, 0, LandValueBonus: 4f,
                AccentHex: "#B57B52", Glyph: "🐄"),

            new(BuildingType.Kambing, ZoneCategory.Peternakan,
                "Kandang Kambing", "Goat Pen",
                "Laris manis saat musim hajatan dan Idul Adha.",
                "Booming demand during village feasts and holidays.",
                410_000, 15_000, 94_000, 0, JobCapacity: 3, CommodityType.Ternak,
                HappinessImpact: 2f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 1.2f, 0, 0, 0, 0, LandValueBonus: 3f,
                AccentHex: "#A68A64", Glyph: "🐐"),

            new(BuildingType.Kerbau, ZoneCategory.Peternakan,
                "Kandang Kerbau", "Water Buffalo Pen",
                "Membantu membajak sawah sekitar & meningkatkan hasil panen.",
                "Traditional plow buffaloes boosting nearby paddy output.",
                540_000, 18_000, 110_000, 0, JobCapacity: 4, CommodityType.Ternak,
                HappinessImpact: 3f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 1.2f, IrrigationRadius: 2.5f, 0, 0, 0, LandValueBonus: 4f,
                AccentHex: "#6F7378", Glyph: "🐃"),

            new(BuildingType.AyamKampung, ZoneCategory.Peternakan,
                "Ternak Ayam Kampung", "Free-Range Poultry",
                "Telur & ayam kampung; cepat panen dengan modal ringan.",
                "Fast-turnover eggs & poultry with modest upkeep.",
                290_000, 11_000, 74_000, 0, JobCapacity: 3, CommodityType.Ternak,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 1.2f, 0, 0, 1f, 0, LandValueBonus: 3f,
                AccentHex: "#D9923B", Glyph: "🐓"),

            new(BuildingType.Bebek, ZoneCategory.Peternakan,
                "Ternak Bebek", "Duck Farm",
                "Penghasil telur asin khas kampung di dekat perairan.",
                "Produces prized salted duck eggs near waterways.",
                330_000, 12_000, 82_000, 0, JobCapacity: 3, CommodityType.Ternak,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 1.2f, 0, 0, 1f, 0, LandValueBonus: 4f,
                AccentHex: "#64A88B", Glyph: "🦆"),

            // ==================== ZONA PERIKANAN ====================
            new(BuildingType.EmpangPemancingan, ZoneCategory.Perikanan,
                "Empang Pemancingan", "Fishing Pond Resort",
                "Rekreasi pemancingan saung bambu; ikan sekaligus wisata!",
                "Bamboo fishing huts combining fish yield with tourism!",
                560_000, 20_000, 115_000, 0, JobCapacity: 4, CommodityType.Ikan,
                HappinessImpact: 7f, MoralityImpact: 1f, 0, 0, 0, 0, 0, LightRadius: 2.5f, IrrigationRadius: 2f, 0, 1f, EntertainmentBonus: 6f, LandValueBonus: 9f,
                AccentHex: "#3C99B8", Glyph: "🎣"),

            new(BuildingType.KolamLele, ZoneCategory.Perikanan,
                "Kolam Lele", "Catfish Pond",
                "Budidaya pecel lele hemat lahan dengan panen cepat.",
                "Compact high-yield catfish pond supplying local stalls.",
                320_000, 12_000, 86_000, 0, JobCapacity: 3, CommodityType.Ikan,
                HappinessImpact: 1f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 1.2f, IrrigationRadius: 1.5f, 0, 0, 0, LandValueBonus: 3f,
                AccentHex: "#437B8C", Glyph: "🐟"),

            new(BuildingType.KolamNila, ZoneCategory.Perikanan,
                "Kolam Ikan Nila", "Tilapia Pond",
                "Ikan nila air mengalir; hasil melimpah dekat sungai/irigasi.",
                "Freshwater tilapia pond thriving near rivers & canals.",
                440_000, 16_000, 106_000, 0, JobCapacity: 4, CommodityType.Ikan,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 1.5f, IrrigationRadius: 2f, 0, 1f, 0, LandValueBonus: 5f,
                AccentHex: "#4AA9C2", Glyph: "🐠"),

            new(BuildingType.Tambak, ZoneCategory.Perikanan,
                "Tambak Bandeng", "Brackish Fishpond",
                "Tambak skala besar penghasil bandeng & udang ekspor.",
                "Large-scale milkfish & prawn aquaculture pond.",
                820_000, 28_000, 178_000, 0, JobCapacity: 6, CommodityType.Ikan,
                HappinessImpact: 2f, MoralityImpact: 0f, 0, 0, 0, 0, 0, LightRadius: 1.8f, IrrigationRadius: 2.5f, 0, 0, 0, LandValueBonus: 6f,
                AccentHex: "#2F86A6", Glyph: "🦐"),

            // ==================== ZONA SOSIAL & PEMERINTAHAN ====================
            new(BuildingType.KantorKepalaDesa, ZoneCategory.Sosial,
                "Kantor Kepala Desa", "Village Hall (Joglo)",
                "Pusat pemerintahan desa, administrasi warga & pelayanan KTP.",
                "Joglo civic center governing taxes, decrees & village pride.",
                1_600_000, 55_000, 45_000, 0, JobCapacity: 6, null,
                HappinessImpact: 8f, MoralityImpact: 5f, SecurityPower: 18f, SecurityRadius: 6f, MysticalWardPower: 8f, MysticalWardRadius: 4f, 0, LightRadius: 4.5f, 0, 2f, 2f, 2f, LandValueBonus: 18f,
                AccentHex: "#D9A441", Glyph: "🏛️"),

            new(BuildingType.PosKamling, ZoneCategory.Sosial,
                "Pos Kamling", "Night Watch Post",
                "Markas Ronda Malam & kentongan — mengusir maling, tawuran & pocong!",
                "Ronda guard hut with kentongan — deters thugs & roaming spirits!",
                360_000, 16_000, 0, 0, JobCapacity: 3, null,
                HappinessImpact: 4f, MoralityImpact: 3f, SecurityPower: 28f, SecurityRadius: 6.5f, MysticalWardPower: 18f, MysticalWardRadius: 5.5f, 0, LightRadius: 4.2f, 0, 0, 0, 1f, LandValueBonus: 7f,
                AccentHex: "#4E9F65", Glyph: "🏮"),

            new(BuildingType.BalaiWarga, ZoneCategory.Sosial,
                "Balai Warga", "Community Hall",
                "Tempat musyawarah RT/RW, klarifikasi hoax WA & hajatan.",
                "Forum for RT/RW consensus, hoax briefings & feasts.",
                780_000, 28_000, 15_000, 0, JobCapacity: 3, null,
                HappinessImpact: 9f, MoralityImpact: 5f, SecurityPower: 10f, SecurityRadius: 5f, MysticalWardPower: 10f, MysticalWardRadius: 4f, 0, LightRadius: 3.6f, 0, 2f, 2f, 4f, LandValueBonus: 12f,
                AccentHex: "#C97D42", Glyph: "🏘️"),

            new(BuildingType.LapanganBola, ZoneCategory.Sosial,
                "Lapangan Bola", "Soccer Field",
                "Arena tarkam kebanggaan pemuda desa; menaikkan kesehatan.",
                "Village football pitch uniting youth and boosting fitness.",
                950_000, 25_000, 20_000, 0, JobCapacity: 2, null,
                HappinessImpact: 11f, MoralityImpact: 3f, SecurityPower: 6f, SecurityRadius: 4f, 0, 0, 0, LightRadius: 3.5f, 0, 0, HealthBonus: 8f, EntertainmentBonus: 9f, LandValueBonus: 12f,
                AccentHex: "#55B863", Glyph: "⚽"),

            new(BuildingType.LapanganVoli, ZoneCategory.Sosial,
                "Lapangan Voli", "Volleyball Court",
                "Favorit sore hari antar RT menjelang 17 Agustus.",
                "Popular twilight court for inter-RT tournaments.",
                480_000, 14_000, 10_000, 0, JobCapacity: 1, null,
                HappinessImpact: 7f, MoralityImpact: 2f, SecurityPower: 4f, SecurityRadius: 3f, 0, 0, 0, LightRadius: 3.0f, 0, 0, HealthBonus: 5f, EntertainmentBonus: 6f, LandValueBonus: 8f,
                AccentHex: "#E39B4B", Glyph: "🏐"),

            new(BuildingType.AlunAlun, ZoneCategory.Sosial,
                "Alun-Alun Desa", "Village Square",
                "Ikon kebanggaan kampung berhias beringin & lampu taman.",
                "Landmark square with twin banyans elevating tourism & pride.",
                1_850_000, 48_000, 60_000, 0, JobCapacity: 4, null,
                HappinessImpact: 16f, MoralityImpact: 6f, SecurityPower: 12f, SecurityRadius: 6f, MysticalWardPower: 12f, MysticalWardRadius: 5f, 0, LightRadius: 5.2f, 0, 1f, 3f, EntertainmentBonus: 12f, LandValueBonus: 24f,
                AccentHex: "#F2C864", Glyph: "🌳"),

            // ==================== ZONA PENDIDIKAN & AGAMA ====================
            new(BuildingType.Sekolah, ZoneCategory.PendidikanAgama,
                "Sekolah Dasar", "Village School",
                "Mencerdaskan generasi desa & kunci menuju Smart Village.",
                "Elevates citizen education — essential for Smart Village.",
                1_150_000, 45_000, 0, 0, JobCapacity: 6, null,
                HappinessImpact: 7f, MoralityImpact: 5f, 0, 0, 0, 0, 0, LightRadius: 3.2f, 0, EducationBonus: 18f, HealthBonus: 2f, 0, LandValueBonus: 14f,
                AccentHex: "#D95D39", Glyph: "🏫"),

            new(BuildingType.Pesantren, ZoneCategory.PendidikanAgama,
                "Pondok Pesantren", "Islamic Boarding School",
                "Benteng moral & pendidikan agama; penangkal mistis super kuat!",
                "Deep faith & study center; powerful ward against dark spirits!",
                1_650_000, 52_000, 25_000, HousingCapacity: 12, JobCapacity: 7, null,
                HappinessImpact: 10f, MoralityImpact: 16f, SecurityPower: 12f, SecurityRadius: 5f, MysticalWardPower: 38f, MysticalWardRadius: 8f, 0, LightRadius: 4.5f, 0, EducationBonus: 16f, 2f, 2f, LandValueBonus: 16f,
                AccentHex: "#2F9E68", Glyph: "🕌"),

            new(BuildingType.Musholla, ZoneCategory.PendidikanAgama,
                "Musholla RT", "Neighborhood Musholla",
                "Surau hangat di tiap RT; memancarkan ketenangan & menepis gangguan gaib.",
                "Cozy neighborhood prayer house calming residents & warding ghosts.",
                460_000, 14_000, 0, 0, JobCapacity: 1, null,
                HappinessImpact: 6f, MoralityImpact: 8f, SecurityPower: 5f, SecurityRadius: 3.5f, MysticalWardPower: 22f, MysticalWardRadius: 5.5f, 0, LightRadius: 3.6f, 0, EducationBonus: 3f, 0, 0, LandValueBonus: 9f,
                AccentHex: "#49B57D", Glyph: "🌙"),

            new(BuildingType.Masjid, ZoneCategory.PendidikanAgama,
                "Masjid Agung Desa", "Grand Village Mosque",
                "Kubah hijau berkilau & menara adzan; pelindung spiritual sekampung!",
                "Grand domed mosque protecting a wide radius from supernatural dread!",
                1_750_000, 48_000, 30_000, 0, JobCapacity: 4, null,
                HappinessImpact: 13f, MoralityImpact: 18f, SecurityPower: 10f, SecurityRadius: 6f, MysticalWardPower: 42f, MysticalWardRadius: 9f, 0, LightRadius: 5.5f, 0, EducationBonus: 6f, 2f, 2f, LandValueBonus: 20f,
                AccentHex: "#36C27D", Glyph: "🕌"),

            new(BuildingType.Tpq, ZoneCategory.PendidikanAgama,
                "TPQ Anak", "Youth Quran School",
                "Pendidikan mengaji & budi pekerti anak sore hari.",
                "Afternoon youth ethics & literacy school.",
                520_000, 16_000, 0, 0, JobCapacity: 3, null,
                HappinessImpact: 6f, MoralityImpact: 9f, 0, 0, MysticalWardPower: 14f, MysticalWardRadius: 4.5f, 0, LightRadius: 2.8f, 0, EducationBonus: 10f, 1f, 0, LandValueBonus: 9f,
                AccentHex: "#64C48E", Glyph: "📖"),

            // ==================== ZONA HIBURAN ====================
            new(BuildingType.PasarMalam, ZoneCategory.Hiburan,
                "Pasar Malam", "Night Market & Bianglala",
                "Bianglala menyala & jajanan meriah! Penghasilan & hiburan besar.",
                "Glowing Ferris wheel & stalls! Huge cash & tourist draw.",
                1_450_000, 45_000, 235_000, 0, JobCapacity: 8, null,
                HappinessImpact: 14f, MoralityImpact: -2f, 0, 0, MysticalWardPower: 10f, MysticalWardRadius: 4f, 0, LightRadius: 5.8f, 0, 0, 0, EntertainmentBonus: 18f, LandValueBonus: 14f,
                AccentHex: "#F4A236", Glyph: "🎡"),

            new(BuildingType.OrganTunggal, ZoneCategory.Hiburan,
                "Panggung Organ Tunggal", "Keyboard Stage",
                "Hiburan musik khas kampung; meriah namun rawan keributan jika tanpa Pos Kamling.",
                "Lively live-keyboard pavilion; fun, but watch security!",
                620_000, 22_000, 118_000, 0, JobCapacity: 4, null,
                HappinessImpact: 9f, MoralityImpact: -3f, SecurityPower: -4f, SecurityRadius: 3f, 0, 0, 0, LightRadius: 4.0f, 0, 0, 0, EntertainmentBonus: 11f, LandValueBonus: 5f,
                AccentHex: "#B56BFF", Glyph: "🎹"),

            new(BuildingType.Dangdutan, ZoneCategory.Hiburan,
                "Arena Dangdutan", "Dangdut Concert Stage",
                "Panggung koplo spektakuler! Hiburan maksimal, suara menggelegar.",
                "Electrifying dangdut stage! Peak excitement & neon spotlights.",
                1_100_000, 38_000, 195_000, 0, JobCapacity: 6, null,
                HappinessImpact: 13f, MoralityImpact: -5f, SecurityPower: -7f, SecurityRadius: 4f, 0, 0, 0, LightRadius: 5.0f, 0, 0, 0, EntertainmentBonus: 16f, LandValueBonus: 6f,
                AccentHex: "#EC5799", Glyph: "🎤"),

            // ==================== ZONA ABU-ABU ====================
            new(BuildingType.SabungAyam, ZoneCategory.ZonaAbuAbu,
                "Arena Sabung Ayam", "Cockfighting Ring",
                "Uang keamanan cepat & tinggi, tapi menurunkan moral dan memicu gosip!",
                "Fast under-the-table cash, but erodes morality & fuels rumors!",
                380_000, 12_000, 240_000, 0, JobCapacity: 4, null,
                HappinessImpact: 2f, MoralityImpact: -14f, SecurityPower: -12f, SecurityRadius: 5f, 0, 0, MysticalAttractPower: 6f, LightRadius: 2.2f, 0, 0, -2f, EntertainmentBonus: 7f, LandValueBonus: -10f,
                AccentHex: "#C44536", Glyph: "🥊"),

            new(BuildingType.JudiIlegal, ZoneCategory.ZonaAbuAbu,
                "Lapak Judi Gelap", "Back-Alley Gambling",
                "Pemasukan besar luar biasa — memicu preman, tawuran & kemarahan Kyai.",
                "Lucrative illicit income — invites thugs, brawls & cleric backlash.",
                520_000, 18_000, 340_000, 0, JobCapacity: 5, null,
                HappinessImpact: -2f, MoralityImpact: -20f, SecurityPower: -18f, SecurityRadius: 6f, 0, 0, MysticalAttractPower: 10f, LightRadius: 2.0f, 0, -2f, -2f, EntertainmentBonus: 6f, LandValueBonus: -16f,
                AccentHex: "#9E2A2B", Glyph: "🎲"),

            new(BuildingType.Lokalisasi, ZoneCategory.ZonaAbuAbu,
                "Gang Lokalisasi", "Red-Light Alley",
                "Setoran kas gelap sangat besar, tetapi berisiko krisis sosial & gosip viral.",
                "Massive grey-market revenue at severe social & political cost.",
                780_000, 26_000, 460_000, 0, JobCapacity: 7, null,
                HappinessImpact: -3f, MoralityImpact: -26f, SecurityPower: -20f, SecurityRadius: 6.5f, 0, 0, MysticalAttractPower: 12f, LightRadius: 3.4f, 0, -3f, -5f, EntertainmentBonus: 10f, LandValueBonus: -22f,
                AccentHex: "#D13B77", Glyph: "🚨"),

            // ==================== INFRASTRUKTUR & ALAM KERAMAT ====================
            new(BuildingType.JalanTanah, ZoneCategory.Infrastruktur,
                "Jalan Tanah", "Dirt Lane",
                "Akses penghubung antar RT & kebun dengan biaya hemat.",
                "Affordable unpaved path connecting houses and farms.",
                35_000, 1_000, 0, 0, 0, null,
                HappinessImpact: 0.5f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, LandValueBonus: 1.5f,
                IsRoad: true, AccentHex: "#A6845B", Glyph: "🛤️"),

            new(BuildingType.JalanAspal, ZoneCategory.Infrastruktur,
                "Jalan Aspal Mulus", "Asphalt Road",
                "Memenuhi tuntutan RT/RW, mempercepat warga & distribusi pasar!",
                "Fulfills RT/RW demands, speeds commuters & raises trade yield!",
                110_000, 3_500, 0, 0, 0, null,
                HappinessImpact: 1.8f, 0.5f, SecurityPower: 2f, SecurityRadius: 2f, 0, 0, 0, 0, 0, 0, 0, 0, LandValueBonus: 5f,
                IsRoad: true, AccentHex: "#6D7682", Glyph: "🛣️"),

            new(BuildingType.LampuJalan, ZoneCategory.Infrastruktur,
                "Lampu Jalan PJU", "Street Lamp",
                "Menerangi gang di malam hari — efektif menghalau Pocong & Kuntilanak!",
                "Warm sodium streetlamp — strongly repels Pocong & Kuntilanak at night!",
                145_000, 4_500, 0, 0, 0, null,
                HappinessImpact: 2f, 0.5f, SecurityPower: 10f, SecurityRadius: 4.5f, MysticalWardPower: 20f, MysticalWardRadius: 4.8f, 0, LightRadius: 5.5f, 0, 0, 0, 0, LandValueBonus: 4f,
                AccentHex: "#FFD166", Glyph: "💡"),

            new(BuildingType.SaluranIrigasi, ZoneCategory.Infrastruktur,
                "Saluran Irigasi", "Irrigation Canal",
                "Mengairi sawah/kebun sekitar (+40% panen) & meredam risiko banjir!",
                "Irrigates surrounding crops (+40% yield) & mitigates flood damage!",
                160_000, 4_000, 0, 0, 0, null,
                HappinessImpact: 1.5f, 0, 0, 0, 0, 0, 0, 0, IrrigationRadius: 4.2f, 0, 1f, 0, LandValueBonus: 4f,
                AccentHex: "#3DA5D9", Glyph: "🌊"),

            new(BuildingType.PohonBeringin, ZoneCategory.Infrastruktur,
                "Pohon Beringin", "Sacred Banyan Tree",
                "Peneduh alami penambah nilai estetika — tapi angker bila gelap!",
                "Lush scenic banyan boosting beauty — haunted if left unlit at night!",
                95_000, 1_500, 0, 0, 0, null,
                HappinessImpact: 3.5f, 0, 0, 0, 0, 0, MysticalAttractPower: 5f, 0, 0, 0, HealthBonus: 2f, 0, LandValueBonus: 7f,
                AccentHex: "#3C8D50", Glyph: "🌳"),

            new(BuildingType.KuburanKeramat, ZoneCategory.Infrastruktur,
                "Kuburan Keramat RW 04", "RW 04 Ancestral Graveyard",
                "Makam leluhur penuh bunga kamboja — asal mula kisah Pocong RW 04!",
                "Frangipani-lined ancestral cemetery — home of the RW 04 Pocong!",
                250_000, 3_000, 0, 0, 0, null,
                HappinessImpact: -1f, MoralityImpact: 2f, 0, 0, 0, 0, MysticalAttractPower: 26f, 0, 0, 0, 0, 0, LandValueBonus: -4f,
                IsRemovable: false, AccentHex: "#56E3B8", Glyph: "🪦")
        ];

        All = list;
        ByType = list.ToFrozenDictionary(static b => b.Type);
        ByCategory = list
            .GroupBy(static b => b.Category)
            .ToFrozenDictionary(
                static g => g.Key,
                static g => (IReadOnlyList<BuildingDefinition>)g.ToArray());
    }

    public static BuildingDefinition? Get(BuildingType type)
        => type == BuildingType.None ? null : ByType.GetValueOrDefault(type);
}
