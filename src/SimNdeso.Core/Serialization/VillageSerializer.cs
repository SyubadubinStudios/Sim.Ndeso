using System.Text.Json;
using SimNdeso.Core.Models;

namespace SimNdeso.Core.Serialization;

public sealed class TileSaveDto
{
    public byte T { get; set; }   // Terrain
    public byte E { get; set; }   // Elevation
    public byte Rw { get; set; }  // RwId
    public byte Rt { get; set; }  // RtId
    public byte B { get; set; }   // Building
    public byte L { get; set; }   // BuildingLevel
    public byte C { get; set; }   // Condition
    public bool Cc { get; set; }  // HasCropCircle
}

public sealed class VillageSaveDto
{
    public int Version { get; set; } = 1;
    public string VillageName { get; set; } = "Desa Sukamaju";
    public ScenarioId Scenario { get; set; }
    public int MapSize { get; set; }
    public long Money { get; set; }
    public int TotalDays { get; set; }
    public float TimeOfDay { get; set; }
    public WeatherType Weather { get; set; }
    public SeasonType Season { get; set; }
    public float PlayerApproval { get; set; }
    public int TermsWon { get; set; }
    public int NextElectionYear { get; set; }
    public int SpiritsBanished { get; set; }
    public int CulturalEventsHeld { get; set; }
    public List<TileSaveDto> Tiles { get; set; } = [];
}

public static class VillageSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    public static string Serialize(Simulation.VillageSimulation sim)
    {
        var dto = new VillageSaveDto
        {
            VillageName = sim.VillageName,
            Scenario = sim.Scenario,
            MapSize = sim.MapSize,
            Money = sim.Money,
            TotalDays = sim.TotalDays,
            TimeOfDay = sim.TimeOfDay,
            Weather = sim.Weather,
            Season = sim.Season,
            PlayerApproval = sim.Pilkades.PlayerApproval,
            TermsWon = sim.Pilkades.TermsWon,
            NextElectionYear = sim.Pilkades.NextElectionYear,
            SpiritsBanished = sim.SpiritsBanishedTotal,
            CulturalEventsHeld = sim.CulturalEventsHeldTotal,
            Tiles = new List<TileSaveDto>(sim.MapSize * sim.MapSize)
        };

        var span = sim.TilesSpan;
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var t = ref span[i];
            dto.Tiles.Add(new TileSaveDto
            {
                T = (byte)t.Terrain,
                E = t.Elevation,
                Rw = t.RwId,
                Rt = t.RtId,
                B = (byte)t.Building,
                L = t.BuildingLevel,
                C = t.Condition,
                Cc = t.HasCropCircle
            });
        }

        return JsonSerializer.Serialize(dto, Options);
    }

    public static bool TryDeserialize(string json, Simulation.VillageSimulation target)
    {
        var dto = JsonSerializer.Deserialize<VillageSaveDto>(json, Options);
        if (dto is null || dto.MapSize <= 0 || dto.Tiles.Count != dto.MapSize * dto.MapSize)
            return false;

        target.ApplySaveDto(dto);
        return true;
    }
}
