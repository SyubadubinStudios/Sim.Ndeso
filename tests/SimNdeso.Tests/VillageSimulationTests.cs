using SimNdeso.Core.Catalog;
using SimNdeso.Core.Models;
using SimNdeso.Core.Serialization;
using SimNdeso.Core.Simulation;
using Xunit;

namespace SimNdeso.Tests;

public sealed class VillageSimulationTests
{
    [Fact]
    public void BuildingCatalog_ContainsAllDefinedBuildingTypesWithBilingualMetadata()
    {
        foreach (BuildingType type in Enum.GetValues<BuildingType>())
        {
            if (type == BuildingType.None) continue;
            var def = BuildingCatalog.Get(type);
            Assert.NotNull(def);
            Assert.False(string.IsNullOrWhiteSpace(def!.NameId));
            Assert.False(string.IsNullOrWhiteSpace(def.NameEn));
            Assert.False(string.IsNullOrWhiteSpace(def.DescId));
            Assert.False(string.IsNullOrWhiteSpace(def.DescEn));
            Assert.True(def.Cost > 0);
        }
        Assert.Equal(10, BuildingCatalog.ByCategory.Count);
    }

    [Theory]
    [InlineData(ScenarioId.Sukamaju)]
    [InlineData(ScenarioId.KeramatRw04)]
    [InlineData(ScenarioId.TaniMakmur)]
    [InlineData(ScenarioId.SandboxSultan)]
    public void LoadScenario_InitializesVillageWithRw04GraveyardAndVillagers(ScenarioId scenario)
    {
        var sim = new VillageSimulation();
        sim.LoadScenario(scenario);

        Assert.True(sim.Money > 0);
        Assert.True(sim.Population >= 12);
        Assert.True(sim.Villagers.Count >= 16);
        Assert.Equal(BuildingType.KuburanKeramat, sim.GetTile(27, 26).Building);
        Assert.Equal(4, sim.RwStatuses.Length);
        Assert.Equal(5, sim.EndGamePaths.Length);
    }

    [Fact]
    public void BuildUpgradeAndBulldoze_RespectsFundsAndSacredGraveyardProtection()
    {
        var sim = new VillageSimulation();
        sim.LoadScenario(ScenarioId.SandboxSultan);

        // Find an empty grass tile
        int tx = 22, ty = 20;
        ref var empty = ref sim.GetTileRef(tx, ty);
        empty.Terrain = TerrainType.Grass;
        empty.Building = BuildingType.None;

        long before = sim.Money;
        Assert.True(sim.TryPlaceBuilding(tx, ty, BuildingType.JalanTanah, out _, out _));
        Assert.Equal(BuildingType.JalanTanah, sim.GetTile(tx, ty).Building);
        Assert.True(sim.Money < before);

        // Direct upgrade from JalanTanah to JalanAspal
        Assert.True(sim.TryPlaceBuilding(tx, ty, BuildingType.JalanAspal, out _, out _));
        Assert.Equal(BuildingType.JalanAspal, sim.GetTile(tx, ty).Building);

        // Bulldoze refunds 1/3 cost
        long beforeBulldoze = sim.Money;
        Assert.True(sim.TryBulldoze(tx, ty, out _, out _));
        Assert.Equal(BuildingType.None, sim.GetTile(tx, ty).Building);
        Assert.True(sim.Money > beforeBulldoze);

        // Sacred Kuburan RW 04 cannot be bulldozed!
        Assert.False(sim.TryBulldoze(27, 26, out _, out _));
        Assert.Equal(BuildingType.KuburanKeramat, sim.GetTile(27, 26).Building);
    }

    [Fact]
    public void MysticalCountermeasures_KentonganAndPengajianBanishSpirits()
    {
        var sim = new VillageSimulation();
        sim.LoadScenario(ScenarioId.KeramatRw04);
        Assert.True(sim.MysticalEntities.Count >= 2);
        Assert.True(sim.IsJumatKliwon);

        int initial = sim.MysticalEntities.Count;
        sim.RingKentonganRonda();
        Assert.True(sim.IsKentonganRondaActive);

        // Pengajian Akbar banishes all active supernatural entities!
        Assert.True(sim.TryTriggerCulturalEvent(CulturalEventType.Pengajian, out _, out _));
        Assert.Empty(sim.MysticalEntities);
        Assert.True(sim.SpiritsBanishedTotal >= initial);
    }

    [Fact]
    public void PilkadesCampaignAndDecisions_UpdateApprovalAndResolveCleanly()
    {
        var sim = new VillageSimulation();
        float before = sim.Pilkades.PlayerApproval;
        Assert.True(sim.TryRunCampaignAction("sembako", out _, out _));
        Assert.True(sim.Pilkades.PlayerApproval > before);

        // Sum of all 5 candidates equals ~100%
        float totalShare = sim.Pilkades.Candidates.Sum(static c => c.VoteShare);
        Assert.InRange(totalShare, 99.5f, 100.5f);

        // Decision modal workflow
        sim.TriggerInteractiveDecision(DisasterType.HoaxWhatsApp);
        Assert.NotNull(sim.PendingDecision);
        sim.ResolveDecision(sim.PendingDecision!.Choices[0].Id);
        Assert.Null(sim.PendingDecision);
    }

    [Fact]
    public void RarePhenomenaAndDisasters_ExecuteAndStepWithoutErrors()
    {
        var sim = new VillageSimulation();
        sim.TriggerRarePhenomenon(RarePhenomenonType.CropCircle);
        Assert.Equal(RarePhenomenonType.CropCircle, sim.RarePhenomenon.ActiveType);

        sim.TriggerRarePhenomenon(RarePhenomenonType.UfoAbduction);
        Assert.Equal(RarePhenomenonType.UfoAbduction, sim.RarePhenomenon.ActiveType);

        sim.TriggerDisaster(DisasterType.Banjir);
        Assert.Equal(DisasterType.Banjir, sim.ActiveDisaster.Type);

        // Simulate 45 seconds of world time
        for (int i = 0; i < 450; i++)
            sim.Step(0.1f);

        Assert.True(sim.TimeOfDay is >= 0f and < 24f);
        Assert.NotEmpty(sim.GossipFeed);
    }

    [Fact]
    public void VillageSerializer_RoundTripsCompleteVillageState()
    {
        var original = new VillageSimulation();
        original.LoadScenario(ScenarioId.SandboxSultan);
        original.VillageName = "Desa Syubadubin";
        original.Money = 54_321_000;
        original.TotalDays = 42;

        string json = VillageSerializer.Serialize(original);
        Assert.False(string.IsNullOrWhiteSpace(json));

        var restored = new VillageSimulation();
        Assert.True(VillageSerializer.TryDeserialize(json, restored));
        Assert.Equal("Desa Syubadubin", restored.VillageName);
        Assert.Equal(54_321_000, restored.Money);
        Assert.Equal(42, restored.TotalDays);
        Assert.Equal(original.GetTile(27, 26).Building, restored.GetTile(27, 26).Building);
        Assert.Equal(original.GetTile(21, 14).Building, restored.GetTile(21, 14).Building);
    }
}
