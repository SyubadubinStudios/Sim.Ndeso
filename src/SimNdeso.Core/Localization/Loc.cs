using SimNdeso.Core.Models;

namespace SimNdeso.Core.Localization;

/// <summary>
/// Bilingual localization helper (Bahasa Indonesia &amp; English).
/// </summary>
public static class Loc
{
    public static string T(Language lang, string id, string en)
        => lang == Language.Indonesian ? id : en;

    public static string CategoryName(ZoneCategory cat, Language lang) => cat switch
    {
        ZoneCategory.Pemukiman => T(lang, "Pemukiman", "Housing"),
        ZoneCategory.Usaha => T(lang, "Usaha & Warung", "Commerce"),
        ZoneCategory.Pertanian => T(lang, "Pertanian", "Agriculture"),
        ZoneCategory.Peternakan => T(lang, "Peternakan", "Livestock"),
        ZoneCategory.Perikanan => T(lang, "Perikanan", "Fisheries"),
        ZoneCategory.Sosial => T(lang, "Sosial & Desa", "Civic & Social"),
        ZoneCategory.PendidikanAgama => T(lang, "Didik & Agama", "Edu & Faith"),
        ZoneCategory.Hiburan => T(lang, "Hiburan", "Entertainment"),
        ZoneCategory.ZonaAbuAbu => T(lang, "Zona Abu-Abu", "Grey Zone"),
        ZoneCategory.Infrastruktur => T(lang, "Infrastruktur", "Infrastructure"),
        _ => cat.ToString()
    };

    public static string ProfessionName(Profession p, Language lang) => p switch
    {
        Profession.Petani => T(lang, "Petani", "Farmer"),
        Profession.Guru => T(lang, "Guru", "Teacher"),
        Profession.Kyai => T(lang, "Kyai / Ustadz", "Cleric / Kyai"),
        Profession.Pedagang => T(lang, "Pedagang", "Merchant"),
        Profession.Nelayan => T(lang, "Nelayan", "Fisherman"),
        Profession.TukangBangunan => T(lang, "Tukang Bangunan", "Builder"),
        Profession.Preman => T(lang, "Preman Kampung", "Local Thug"),
        Profession.Dukun => T(lang, "Mbah Dukun", "Mystic Shaman"),
        Profession.PerangkatDesa => T(lang, "Perangkat Desa", "Village Official"),
        Profession.Hansip => T(lang, "Satgas / Hansip", "Night Watch"),
        _ => p.ToString()
    };

    public static string WeatherName(WeatherType w, Language lang) => w switch
    {
        WeatherType.Cerah => T(lang, "Cerah", "Sunny"),
        WeatherType.Mendung => T(lang, "Mendung", "Overcast"),
        WeatherType.HujanDeras => T(lang, "Hujan Deras", "Heavy Rain"),
        WeatherType.Kemarau => T(lang, "Kemarau Terik", "Dry Heat"),
        WeatherType.KabutMistis => T(lang, "Kabut Kliwon", "Mystic Fog"),
        _ => w.ToString()
    };

    public static string SeasonName(SeasonType s, Language lang) => s switch
    {
        SeasonType.Penghujan => T(lang, "Musim Hujan", "Rainy Season"),
        SeasonType.Kemarau => T(lang, "Musim Kemarau", "Dry Season"),
        SeasonType.MasaPanen => T(lang, "Masa Panen Raya", "Harvest Season"),
        SeasonType.BulanKemerdekaan => T(lang, "Bulan 17-an", "Independence Month"),
        _ => s.ToString()
    };

    public static string CommodityName(CommodityType c, Language lang) => c switch
    {
        CommodityType.Beras => T(lang, "Beras Padi", "Paddy Rice"),
        CommodityType.Jagung => T(lang, "Jagung Manis", "Sweet Corn"),
        CommodityType.Singkong => T(lang, "Singkong", "Cassava"),
        CommodityType.Cabai => T(lang, "Cabai Rawit", "Bird's Eye Chili"),
        CommodityType.Bawang => T(lang, "Bawang Merah", "Shallots"),
        CommodityType.Tebu => T(lang, "Tebu Gula", "Sugarcane"),
        CommodityType.Ternak => T(lang, "Daging & Telur", "Livestock & Eggs"),
        CommodityType.Ikan => T(lang, "Ikan Air Tawar", "Freshwater Fish"),
        _ => c.ToString()
    };

    public static string CreatureName(MysticalCreatureType m, Language lang) => m switch
    {
        MysticalCreatureType.Pocong => T(lang, "Pocong RW 04", "Shrouded Pocong"),
        MysticalCreatureType.Kuntilanak => T(lang, "Kuntilanak", "Kuntilanak"),
        MysticalCreatureType.Genderuwo => T(lang, "Genderuwo", "Genderuwo"),
        MysticalCreatureType.Tuyul => T(lang, "Tuyul Pencuri", "Coin-Stealing Tuyul"),
        MysticalCreatureType.WeweGombel => T(lang, "Wewe Gombel", "Wewe Gombel"),
        MysticalCreatureType.Leak => T(lang, "Leak Api", "Fiery Leak"),
        _ => m.ToString()
    };

    public static string EventName(CulturalEventType e, Language lang) => e switch
    {
        CulturalEventType.Karnaval17Agustus => T(lang, "Karnaval 17 Agustus", "Aug 17th Carnival"),
        CulturalEventType.Hajatan => T(lang, "Hajatan Warga", "Village Feast"),
        CulturalEventType.Pernikahan => T(lang, "Pernikahan Adat", "Traditional Wedding"),
        CulturalEventType.Pengajian => T(lang, "Pengajian Akbar", "Grand Pengajian"),
        CulturalEventType.WayangKulit => T(lang, "Pagelaran Wayang Kulit", "Wayang Shadow Play"),
        CulturalEventType.Sunatan => T(lang, "Sunatan Massal", "Sunatan Celebration"),
        _ => e.ToString()
    };

    public static string DisasterName(DisasterType d, Language lang) => d switch
    {
        DisasterType.Banjir => T(lang, "Banjir Bandang", "Flash Flood"),
        DisasterType.Longsor => T(lang, "Tanah Longsor", "Landslide"),
        DisasterType.Gempa => T(lang, "Gempa Bumi", "Earthquake"),
        DisasterType.Tsunami => T(lang, "Gelombang Pasang / Tsunami", "Tidal Tsunami"),
        DisasterType.LetusanGunung => T(lang, "Erupsi Gunung Berapi", "Volcanic Eruption"),
        DisasterType.Tawuran => T(lang, "Tawuran Antar RT", "Neighborhood Brawl"),
        DisasterType.KorupsiPerangkat => T(lang, "Korupsi Perangkat Desa", "Official Corruption"),
        DisasterType.HoaxWhatsApp => T(lang, "Wabah Hoax WhatsApp", "WhatsApp Hoax Panic"),
        DisasterType.PenyakitTernak => T(lang, "Wabah Penyakit Ternak", "Livestock Disease"),
        _ => T(lang, "Aman Terkendali", "All Clear")
    };

    public static string EndGameName(EndGamePath p, Language lang) => p switch
    {
        EndGamePath.DesaWisata => T(lang, "Desa Wisata Nusantara", "Cultural Tourism Village"),
        EndGamePath.DesaAgropolitan => T(lang, "Desa Agropolitan", "Agropolitan Breadbasket"),
        EndGamePath.DesaSantri => T(lang, "Desa Santri Berkah", "Sanctuary Santri Village"),
        EndGamePath.DesaIndustri => T(lang, "Desa Industri Mandiri", "Industrial Enterprise Village"),
        EndGamePath.SmartVillage => T(lang, "Smart Village Digital", "Digital Smart Village"),
        _ => p.ToString()
    };

    public static string OverlayName(MapOverlayMode m, Language lang) => m switch
    {
        MapOverlayMode.Normal => T(lang, "Normal", "Normal"),
        MapOverlayMode.RtRw => T(lang, "Wilayah RT/RW", "RT/RW Zones"),
        MapOverlayMode.SecurityLighting => T(lang, "Lampu & Ronda", "Lights & Watch"),
        MapOverlayMode.MysticalAura => T(lang, "Aura Mistis", "Mystic Aura"),
        MapOverlayMode.EconomyIrrigation => T(lang, "Irigasi & Tani", "Irrigation & Farm"),
        MapOverlayMode.LandValue => T(lang, "Nilai Lahan", "Land Value"),
        _ => m.ToString()
    };

    public static string DayName(int dayIndex, Language lang)
    {
        int dow = dayIndex % 7;
        return lang == Language.Indonesian
            ? dow switch { 0 => "Senin", 1 => "Selasa", 2 => "Rabu", 3 => "Kamis", 4 => "Jumat", 5 => "Sabtu", _ => "Minggu" }
            : dow switch { 0 => "Mon", 1 => "Tue", 2 => "Wed", 3 => "Thu", 4 => "Fri", 5 => "Sat", _ => "Sun" };
    }

    public static string FormatRupiah(long amount)
    {
        bool neg = amount < 0;
        long abs = Math.Abs(amount);
        string text = abs switch
        {
            >= 1_000_000_000 => $"{abs / 1_000_000_000.0:0.##} M",
            >= 1_000_000 => $"{abs / 1_000_000.0:0.##} jt",
            >= 1_000 => $"{abs / 1_000.0:0.#} rb",
            _ => abs.ToString()
        };
        return neg ? $"-Rp {text}" : $"Rp {text}";
    }

    public static string FormatRupiahFull(long amount)
    {
        bool neg = amount < 0;
        string s = Math.Abs(amount).ToString("#,0").Replace(',', '.');
        return neg ? $"-Rp {s}" : $"Rp {s}";
    }
}
