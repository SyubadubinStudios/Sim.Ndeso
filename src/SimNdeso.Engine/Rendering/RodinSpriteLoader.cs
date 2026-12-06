using System.Reflection;
using Blitz.Net.Graphics;

namespace SimNdeso.Engine.Rendering;

/// <summary>
/// Loads embedded hand-painted transparent PNG isometric sprites generated via
/// Rodin MCP (GPT Image Flare) directly into Blitz.Net Texture2D objects.
/// </summary>
internal static class RodinSpriteLoader
{
    private static readonly Assembly EngineAssembly = typeof(RodinSpriteLoader).Assembly;
    private static readonly Dictionary<string, string> ResourceMap = BuildResourceMap();

    private static Dictionary<string, string> BuildResourceMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string res in EngineAssembly.GetManifestResourceNames())
        {
            const string marker = ".Assets.Sprites.";
            int idx = res.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0 && res.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                string key = res.Substring(idx + marker.Length);
                key = key[..^4]; // strip .png
                map[key] = res;
            }
        }
        return map;
    }

    public static Texture2D? TryLoad(string spriteKey)
    {
        if (!ResourceMap.TryGetValue(spriteKey, out string? resName))
            return null;
        using var stream = EngineAssembly.GetManifestResourceStream(resName);
        if (stream is null) return null;
        var tex = Texture2D.LoadPng(stream);
        tex.Name = spriteKey;
        return tex;
    }

    public static Texture2D FlipHorizontal(Texture2D src)
    {
        var dst = new Texture2D(src.Width, src.Height) { Name = $"{src.Name}_flip" };
        int w = src.Width, h = src.Height;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
                dst.Pixels[row + (w - 1 - x)] = src.Pixels[row + x];
        }
        dst.MarkDirty();
        return dst;
    }
}
