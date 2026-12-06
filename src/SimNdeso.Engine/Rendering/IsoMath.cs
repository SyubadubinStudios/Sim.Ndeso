using System.Numerics;
using Blitz.Net.Graphics;
using SimNdeso.Core.Simulation;

namespace SimNdeso.Engine.Rendering;

/// <summary>
/// Classic 2:1 isometric projection helpers matching SimCity 2000 proportions (64x32 diamond tiles).
/// </summary>
public static class IsoMath
{
    public const float TileW = 64f;
    public const float TileH = 32f;
    public const float HalfW = TileW * 0.5f;
    public const float HalfH = TileH * 0.5f;
    public const float ElevStep = 7f;

    public static Vector2 GridToWorld(float gx, float gy, float elevation = 0f)
        => new((gx - gy) * HalfW, (gx + gy) * HalfH - elevation * ElevStep);

    public static Vector2 WorldToGrid(Vector2 world)
    {
        float gx = (world.X / HalfW + world.Y / HalfH) * 0.5f;
        float gy = (world.Y / HalfH - world.X / HalfW) * 0.5f;
        return new Vector2(gx, gy);
    }

    /// <summary>
    /// Accurate screen-to-tile picking accounting for terrain elevation offsets.
    /// </summary>
    public static (int X, int Y, bool Valid) PickTile(Camera2D camera, Vector2 screenPos, VillageSimulation sim)
    {
        Vector2 world = camera.ScreenToWorld(screenPos);
        // Refine against elevation by testing from highest to lowest elevation step
        for (int elev = 4; elev >= 0; elev--)
        {
            var g = WorldToGrid(new Vector2(world.X, world.Y + elev * ElevStep));
            int ix = (int)MathF.Floor(g.X);
            int iy = (int)MathF.Floor(g.Y);
            if (sim.InBounds(ix, iy) && sim.GetTile(ix, iy).Elevation == elev)
                return (ix, iy, true);
        }

        // Fallback flat plane pick
        var flat = WorldToGrid(new Vector2(world.X, world.Y + 2 * ElevStep));
        int fx = (int)MathF.Floor(flat.X);
        int fy = (int)MathF.Floor(flat.Y);
        return (fx, fy, sim.InBounds(fx, fy));
    }
}
