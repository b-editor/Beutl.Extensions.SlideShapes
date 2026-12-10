using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Paths;

/// <summary>A cloud drawn as the union of round puffs, stretched to fill its box.</summary>
internal static class CloudPath
{
    // Puffs in a unit box: centre x, centre y and radius. The core keeps the inside closed when the cloud is stretched.
    private static readonly (float X, float Y, float R)[] s_puffs =
    [
        (0.50f, 0.56f, 0.30f),
        (0.17f, 0.62f, 0.15f),
        (0.29f, 0.37f, 0.17f),
        (0.50f, 0.26f, 0.21f),
        (0.71f, 0.34f, 0.17f),
        (0.85f, 0.55f, 0.14f),
        (0.70f, 0.76f, 0.16f),
        (0.47f, 0.79f, 0.16f),
        (0.27f, 0.80f, 0.13f),
        (0.08f, 0.47f, 0.08f),
    ];

    public static SKPath Build(float width, float height)
    {
        var puffs = new SKPath[s_puffs.Length];
        try
        {
            for (int i = 0; i < s_puffs.Length; i++)
            {
                (float x, float y, float r) = s_puffs[i];
                using var builder = new SKPathBuilder();
                builder.AddCircle(x, y, r, SKPathDirection.Clockwise);
                puffs[i] = builder.Detach();
            }

            SKPath cloud = PathKit.Union(puffs);
            PathKit.FitPath(cloud, width, height);
            return cloud;
        }
        finally
        {
            foreach (SKPath? puff in puffs)
            {
                puff?.Dispose();
            }
        }
    }
}
