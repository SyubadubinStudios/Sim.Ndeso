using System.Diagnostics;
using SimNdeso.Core.Models;
using SimNdeso.Engine;
using SimNdeso.Engine.Rendering;
using Xunit;

namespace SimNdeso.Tests;

public sealed class EngineRenderTests
{
    [Fact]
    public void IsoMath_GridToWorldAndBack_IsAccurate()
    {
        var w = IsoMath.GridToWorld(18f, 14f, 0f);
        var g = IsoMath.WorldToGrid(w);
        Assert.InRange(g.X, 17.99f, 18.01f);
        Assert.InRange(g.Y, 13.99f, 14.01f);
    }

    [Fact]
    public void SimNdesoGame_HeadlessDayAndNightRender_IsFastAndProducesNonEmptyFrames()
    {
        using var game = new SimNdesoGame(enableHardwareAudio: false);
        game.Resize(800, 500);

        // Daylight frames
        var sw = Stopwatch.StartNew();
        game.RunHeadless(30, 1.0 / 60.0);
        sw.Stop();

        // Malam Jumat Kliwon night lighting + ghosts + UFO frames
        game.Simulation.SetTimePreset(21.5f, setJumatKliwon: true);
        game.Simulation.TriggerRarePhenomenon(RarePhenomenonType.UfoAbduction);
        game.OverlayMode = MapOverlayMode.MysticalAura;
        game.RunHeadless(20, 1.0 / 60.0);

        // Verify framebuffer actually contains rendered village pixels (not empty/uniform)
        uint first = game.Framebuffer.Pixels[0];
        bool hasVariance = false;
        var px = game.Framebuffer.Pixels;
        for (int i = 1; i < px.Length; i += 29)
        {
            if (px[i] != first)
            {
                hasVariance = true;
                break;
            }
        }

        Assert.True(hasVariance, "Rendered Blitz.Net framebuffer should contain visible village artwork.");
        Assert.True(game.Atlas.Buildings.Count >= 40);
        Assert.Equal(6, game.Atlas.ForestCanopies.Length);
        Assert.NotNull(game.Atlas.SawahPanen);
        Assert.NotNull(game.Atlas.DecoWildflowers);
        Assert.NotNull(game.Atlas.DecoHibiscus);
        Assert.True(sw.Elapsed.TotalSeconds < 10.0, $"30 headless frames took {sw.Elapsed.TotalSeconds:0.##}s");
    }

    [Fact]
    public void IsoDirectionMath_AllFourIsometricAxes_MatchScreenVelocity()
    {
        Assert.Equal(IsoDirectionMath.SE, IsoDirectionMath.FromGridDelta(1f, 0f));  // +gx -> screen (+x, +y)
        Assert.Equal(IsoDirectionMath.SW, IsoDirectionMath.FromGridDelta(0f, 1f));  // +gy -> screen (-x, +y)
        Assert.Equal(IsoDirectionMath.NW, IsoDirectionMath.FromGridDelta(-1f, 0f)); // -gx -> screen (-x, -y)
        Assert.Equal(IsoDirectionMath.NE, IsoDirectionMath.FromGridDelta(0f, -1f)); // -gy -> screen (+x, -y)

        Assert.False(IsoDirectionMath.IsFacingLeft(IsoDirectionMath.SE));
        Assert.False(IsoDirectionMath.IsFacingLeft(IsoDirectionMath.NE));
        Assert.True(IsoDirectionMath.IsFacingLeft(IsoDirectionMath.SW));
        Assert.True(IsoDirectionMath.IsFacingLeft(IsoDirectionMath.NW));
    }

    [Fact]
    public void EntitySpriteAtlas_LoadsAllFourDirectionsAndKeyframes_ForEveryMovingEntity()
    {
        var atlas = new EntitySpriteAtlas();

        foreach (Profession prof in Enum.GetValues<Profession>())
        {
            Assert.True(atlas.VillagerAnims.ContainsKey(prof));
            for (byte d = 0; d < 4; d++)
                for (int f = 0; f < EntitySpriteAtlas.AnimFrameCount; f++)
                    Assert.NotNull(atlas.GetVillagerFrame(prof, d, f));
        }

        foreach (MysticalCreatureType ghost in Enum.GetValues<MysticalCreatureType>())
        {
            Assert.True(atlas.GhostAnims.ContainsKey(ghost));
            for (byte d = 0; d < 4; d++)
                for (int f = 0; f < EntitySpriteAtlas.AnimFrameCount; f++)
                    Assert.NotNull(atlas.GetGhostFrame(ghost, d, f));
        }

        foreach (VillageVehicleKind veh in Enum.GetValues<VillageVehicleKind>())
        {
            Assert.True(atlas.VehicleDirs.ContainsKey(veh));
            for (byte d = 0; d < 4; d++)
                Assert.NotNull(atlas.GetVehicleDir(veh, d));
        }
    }

    [Fact]
    public void VillageSpriteAtlas_RoadsAndCanalsHaveSeamlessJoints_AndWaterAnimatesAcrossFrames()
    {
        var atlas = new VillageSpriteAtlas();

        // 1. Verify connected asphalt, dirt road & canal joints have ZERO white/sidewalk/stone seam at the exact tile border!
        //    For E-W straight road (mask = 2 | 8 = 10), exact SE tile border midpoint is (cx+32, cy+16) = (104, 150)
        //    and exact NW tile border midpoint is (cx-32, cy-16) = (40, 118).
        const int ex = VillageSpriteAtlas.BldgAnchorX + 32;
        const int ey = VillageSpriteAtlas.BldgAnchorY + 16;
        const int wx = VillageSpriteAtlas.BldgAnchorX - 32;
        const int wy = VillageSpriteAtlas.BldgAnchorY - 16;

        // Asphalt road at connected joint must be dark slate asphalt (R < 130), NOT cream/white sidewalk (R ~ 220)!
        var aspalE = atlas.AsphaltRoads[10].Pixels[ey * VillageSpriteAtlas.BldgTexW + ex];
        var aspalW = atlas.AsphaltRoads[10].Pixels[wy * VillageSpriteAtlas.BldgTexW + wx];
        Assert.True((aspalE & 0xFF) < 130, $"Expected dark asphalt at E joint, got R={aspalE & 0xFF}");
        Assert.True((aspalW & 0xFF) < 130, $"Expected dark asphalt at W joint, got R={aspalW & 0xFF}");

        // Irrigation canal at connected joint must be turquoise water (B > R), NOT grey stone wall!
        var canalE = atlas.IrrigationCanals[10, 0].Pixels[ey * VillageSpriteAtlas.BldgTexW + ex];
        byte cR = (byte)(canalE & 0xFF);
        byte cB = (byte)((canalE >> 16) & 0xFF);
        Assert.True(cB > cR + 40, $"Expected blue canal water at E joint, got R={cR}, B={cB}");

        // 2. Verify animated river (8 frames) and irrigation canals (4 frames) visibly animate between frames!
        for (int v = 0; v < 4; v++)
        {
            var f0 = atlas.RiverFrames[v, 0].Pixels;
            var f3 = atlas.RiverFrames[v, 3].Pixels;
            int diff = 0;
            for (int i = 0; i < f0.Length; i++)
                if (f0[i] != f3[i]) diff++;
            Assert.True(diff > 100, $"River variant {v} should animate visibly across frames (diff={diff}).");
        }

        int canalDiff = 0;
        var cf0 = atlas.IrrigationCanals[5, 0].Pixels;
        var cf2 = atlas.IrrigationCanals[5, 2].Pixels;
        for (int i = 0; i < cf0.Length; i++)
            if (cf0[i] != cf2[i]) canalDiff++;
        Assert.True(canalDiff > 20, $"Irrigation canal should animate visibly across frames (diff={canalDiff}).");
    }
}
