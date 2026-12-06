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
        Assert.True(sw.Elapsed.TotalSeconds < 10.0, $"30 headless frames took {sw.Elapsed.TotalSeconds:0.##}s");
    }
}
