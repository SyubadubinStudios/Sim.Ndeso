using SimNdeso.Core.Models;

namespace SimNdeso.Core.Simulation;

/// <summary>
/// Generates authentic Nusantara village terrain with a winding river, fertile lowlands,
/// volcano foothills, 4 RW districts, ancestral Kuburan RW 04, and scenario starter layouts.
/// </summary>
public static class MapGenerator
{
    public const int DefaultSize = 36;

    public static void Generate(VillageSimulation sim, ScenarioId scenario, int seed)
    {
        var rng = new Random(seed);
        int size = sim.MapSize;

        // 1. Base terrain, elevation & RW quadrants
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                ref var tile = ref sim.GetTileRef(x, y);
                tile = default;
                tile.Condition = 100;
                tile.BuildingLevel = 1;
                tile.GrowthProgress = 1f;

                // Divide map into 4 distinct RWs:
                // RW 01 Krajan (NW-center), RW 02 Sawah Kulon (SW),
                // RW 03 Pasar Lor (NE), RW 04 Kuburan Keramat (SE)
                bool east = x >= size / 2;
                bool south = y >= size / 2;
                tile.RwId = (east, south) switch
                {
                    (false, false) => 1,
                    (false, true) => 2,
                    (true, false) => 3,
                    (true, true) => 4
                };
                tile.RtId = (byte)((tile.RwId - 1) * 2 + (((x + y) % 8 < 4) ? 1 : 2));

                // Winding river (Kali Ndeso) sweeping from north-east to south-west
                float riverCenterX = 11.5f + MathF.Sin(y * 0.22f) * 2.8f + MathF.Cos(y * 0.11f) * 1.4f;
                float distRiver = MathF.Abs(x - riverCenterX);

                // Volcano slope / highland at far northwest corner (x+y < 8)
                float mountainDist = x * 0.9f + y * 1.1f;

                if (distRiver < 1.15f)
                {
                    tile.Terrain = TerrainType.River;
                    tile.Elevation = 0;
                }
                else if (distRiver < 2.1f)
                {
                    tile.Terrain = rng.NextDouble() < 0.35 ? TerrainType.Sand : TerrainType.FertileSoil;
                    tile.Elevation = 1;
                }
                else if (mountainDist < 6.8f)
                {
                    tile.Terrain = mountainDist < 3.6f ? TerrainType.VolcanoSlope : TerrainType.Highland;
                    tile.Elevation = (byte)(mountainDist < 3.6f ? 4 : 3);
                }
                else if (distRiver < 6.5f)
                {
                    tile.Terrain = TerrainType.FertileSoil;
                    tile.Elevation = 1;
                }
                else
                {
                    double roll = rng.NextDouble();
                    tile.Terrain = roll < 0.14 ? TerrainType.Forest : TerrainType.Grass;
                    tile.Elevation = 2;
                }
            }
        }

        // 2. Always establish iconic Kuburan Keramat RW 04 in SE quadrant!
        PlaceStarter(sim, 27, 26, BuildingType.KuburanKeramat);
        PlaceStarter(sim, 28, 26, BuildingType.KuburanKeramat);
        PlaceStarter(sim, 27, 27, BuildingType.KuburanKeramat);
        PlaceStarter(sim, 28, 27, BuildingType.PohonBeringin);
        PlaceStarter(sim, 26, 28, BuildingType.PohonBeringin);

        // 3. Scenario-specific starting village & funds
        switch (scenario)
        {
            case ScenarioId.Sukamaju:
                sim.VillageName = "Desa Sukamaju";
                sim.Money = 12_500_000;
                BuildCoreKampung(sim, asphaltMainRoad: true);
                break;

            case ScenarioId.KeramatRw04:
                sim.VillageName = "Desa Keramat RW 04";
                sim.Money = 10_000_000;
                sim.TimeOfDay = 19.2f; // Starts at eerie dusk!
                sim.TotalDays = 4;     // Jumat Kliwon!
                BuildCoreKampung(sim, asphaltMainRoad: false);
                PlaceStarter(sim, 29, 26, BuildingType.KuburanKeramat);
                PlaceStarter(sim, 26, 25, BuildingType.PohonBeringin);
                PlaceStarter(sim, 24, 24, BuildingType.PosKamling);
                break;

            case ScenarioId.TaniMakmur:
                sim.VillageName = "Desa Tani Makmur";
                sim.Money = 14_000_000;
                BuildCoreKampung(sim, asphaltMainRoad: true);
                for (int y = 18; y <= 24; y++)
                {
                    PlaceStarter(sim, 7, y, BuildingType.Sawah);
                    PlaceStarter(sim, 8, y, BuildingType.SaluranIrigasi);
                }
                PlaceStarter(sim, 6, 20, BuildingType.Cabai);
                PlaceStarter(sim, 6, 21, BuildingType.Bawang);
                PlaceStarter(sim, 6, 22, BuildingType.Sapi);
                PlaceStarter(sim, 15, 22, BuildingType.KolamLele);
                break;

            case ScenarioId.SandboxSultan:
                sim.VillageName = "Desa Sultan Nusantara";
                sim.Money = 99_900_000;
                BuildCoreKampung(sim, asphaltMainRoad: true);
                PlaceStarter(sim, 21, 14, BuildingType.AlunAlun);
                PlaceStarter(sim, 22, 13, BuildingType.Masjid);
                PlaceStarter(sim, 24, 15, BuildingType.PasarMalam);
                PlaceStarter(sim, 22, 17, BuildingType.VillaPensiunan);
                PlaceStarter(sim, 23, 17, BuildingType.KonterHp);
                break;
        }

        // Scatter a few scenic trees on untouched forest tiles
        for (int y = 2; y < size - 2; y++)
        {
            for (int x = 2; x < size - 2; x++)
            {
                ref var tile = ref sim.GetTileRef(x, y);
                if (!tile.HasBuilding && tile.Terrain == TerrainType.Forest && rng.NextDouble() < 0.08)
                {
                    tile.Building = BuildingType.PohonBeringin;
                    tile.Condition = 100;
                }
            }
        }
    }

    private static void BuildCoreKampung(VillageSimulation sim, bool asphaltMainRoad)
    {
        var mainRoad = asphaltMainRoad ? BuildingType.JalanAspal : BuildingType.JalanTanah;

        // Main east-west village road crossing Kali Ndeso bridge at y = 16
        for (int x = 7; x <= 26; x++)
            PlaceStarter(sim, x, 16, mainRoad, allowOnRiver: true);

        // North-south boulevard in Krajan/Pasar Lor
        for (int y = 9; y <= 25; y++)
            PlaceStarter(sim, 18, y, mainRoad);

        // Secondary dirt lane toward RW 04 & Kuburan
        for (int x = 18; x <= 26; x++)
            PlaceStarter(sim, x, 24, BuildingType.JalanTanah);

        // Civic heart (RW 01 / RW 03 crossroads)
        PlaceStarter(sim, 17, 14, BuildingType.KantorKepalaDesa);
        PlaceStarter(sim, 19, 14, BuildingType.BalaiWarga);
        PlaceStarter(sim, 19, 15, BuildingType.Musholla);
        PlaceStarter(sim, 16, 15, BuildingType.PosKamling);
        PlaceStarter(sim, 25, 24, BuildingType.PosKamling); // Guarding RW 04 graveyard!

        // Streetlamps along main junction
        PlaceStarter(sim, 17, 15, BuildingType.LampuJalan);
        PlaceStarter(sim, 20, 15, BuildingType.LampuJalan);
        PlaceStarter(sim, 17, 17, BuildingType.LampuJalan);
        PlaceStarter(sim, 24, 23, BuildingType.LampuJalan);

        // Housing cluster
        PlaceStarter(sim, 15, 14, BuildingType.RumahSederhana);
        PlaceStarter(sim, 14, 15, BuildingType.RumahSederhana);
        PlaceStarter(sim, 16, 17, BuildingType.RumahPermanen);
        PlaceStarter(sim, 15, 17, BuildingType.GubukBambu);
        PlaceStarter(sim, 20, 14, BuildingType.RumahSederhana);
        PlaceStarter(sim, 21, 15, BuildingType.RumahPermanen);
        PlaceStarter(sim, 19, 18, BuildingType.RumahSederhana);
        PlaceStarter(sim, 20, 18, BuildingType.GubukBambu);

        // Bustling commerce (Warung Kopi, Kelontong, Bakso, Warteg)
        PlaceStarter(sim, 19, 17, BuildingType.WarungKopi);
        PlaceStarter(sim, 20, 17, BuildingType.Kelontong);
        PlaceStarter(sim, 17, 18, BuildingType.BaksoMieAyam);
        PlaceStarter(sim, 21, 17, BuildingType.Warteg);

        // Agriculture, irrigation & livestock west of the river (RW 02 Sawah Kulon)
        PlaceStarter(sim, 9, 15, BuildingType.Sawah);
        PlaceStarter(sim, 8, 15, BuildingType.Sawah);
        PlaceStarter(sim, 9, 17, BuildingType.Sawah);
        PlaceStarter(sim, 8, 17, BuildingType.Jagung);
        PlaceStarter(sim, 7, 17, BuildingType.Cabai);
        PlaceStarter(sim, 10, 17, BuildingType.SaluranIrigasi);
        PlaceStarter(sim, 10, 18, BuildingType.SaluranIrigasi);
        PlaceStarter(sim, 9, 18, BuildingType.Sawah);
        PlaceStarter(sim, 8, 19, BuildingType.Sapi);
        PlaceStarter(sim, 15, 20, BuildingType.KolamLele);

        // Education & recreation starter
        PlaceStarter(sim, 16, 12, BuildingType.Sekolah);
        PlaceStarter(sim, 20, 12, BuildingType.LapanganVoli);
    }

    private static void PlaceStarter(VillageSimulation sim, int x, int y, BuildingType type, bool allowOnRiver = false)
    {
        if (!sim.InBounds(x, y)) return;
        ref var tile = ref sim.GetTileRef(x, y);
        if (tile.Terrain == TerrainType.River && !allowOnRiver)
            tile.Terrain = TerrainType.FertileSoil;
        if (tile.Terrain == TerrainType.VolcanoSlope)
            return;
        tile.Building = type;
        tile.BuildingLevel = 1;
        tile.Condition = 100;
        tile.GrowthProgress = 1f;
    }
}
