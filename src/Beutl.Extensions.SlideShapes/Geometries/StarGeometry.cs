using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

[Display(Name = nameof(Strings.StarShape), ResourceType = typeof(Strings))]
public sealed partial class StarGeometry : Geometry
{
    public StarGeometry()
    {
        ScanProperties<StarGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Points), ResourceType = typeof(Strings))]
    [Range(3, 100)]
    public IExpressionProperty<int> Points { get; } = Property.CreateAnimatable(5);

    [Display(Name = nameof(Strings.InnerRadius), Description = nameof(Strings.InnerRadius_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> InnerRadius { get; } = Property.CreateAnimatable(38.2f);

    [Display(Name = nameof(Strings.CornerRadius), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> CornerRadius { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Rotation), ResourceType = typeof(Strings))]
    [Unit(PropertyUnit.Degrees)]
    public IExpressionProperty<float> Rotation { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Irregularity), Description = nameof(Strings.Irregularity_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Irregularity { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Seed), ResourceType = typeof(Strings))]
    public IExpressionProperty<int> Seed { get; } = Property.CreateAnimatable(0);

    [Display(Name = nameof(Strings.KeepAspectRatio), Description = nameof(Strings.KeepAspectRatio_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<bool> KeepAspectRatio { get; } = Property.CreateAnimatable(true);

    /// <summary>The corners of the star before it is fitted to its box, alternating outer and inner ones.</summary>
    internal static void GetCorners(Span<SKPoint> corners, int points, float innerRadius, float rotation,
        float irregularity, int seed)
    {
        float ratio = PathKit.Clamp01(innerRadius / 100);
        float jitter = PathKit.Clamp01(irregularity / 100);
        float step = 180f / points;
        rotation = PathKit.Sanitize(rotation);

        for (int k = 0; k < points * 2; k++)
        {
            bool outer = k % 2 == 0;
            float radius = outer ? 1 : ratio;
            float angle = -90 + rotation + k * step;

            if (jitter > 0)
            {
                // A burst varies the length of its spikes more than the depth between them.
                radius *= 1 + jitter * (outer ? 0.5f : 0.35f) * Noise(seed, k, 0);
                angle += jitter * step * 0.45f * Noise(seed, k, 1);
            }

            corners[k] = PathKit.OnEllipse(0, 0, Math.Max(radius, 0), Math.Max(radius, 0), angle);
        }
    }

    internal static SKPath Build(float width, float height, int points, float innerRadius, float cornerRadius,
        float rotation, float irregularity, int seed, bool keepAspectRatio)
    {
        points = Math.Clamp(points, 3, 100);
        Span<SKPoint> corners = stackalloc SKPoint[points * 2];
        GetCorners(corners, points, innerRadius, rotation, irregularity, seed);
        PathKit.FitPoints(corners, PathKit.Extent(width), PathKit.Extent(height), keepAspectRatio);

        using var path = new SKPathBuilder();
        PathKit.AddRoundedPolygon(path, corners, cornerRadius);
        return path.Detach();
    }

    // A value in [-1, 1] that stays the same for the same seed, corner and channel.
    private static float Noise(int seed, int index, int channel)
    {
        uint hash = unchecked((uint)seed * 0x9E3779B1u ^ (uint)index * 0x85EBCA77u ^ (uint)(channel + 1) * 0xC2B2AE3Du);
        hash ^= hash >> 15;
        hash = unchecked(hash * 0x2C1B3C6Du);
        hash ^= hash >> 12;
        hash = unchecked(hash * 0x297A2D39u);
        hash ^= hash >> 15;
        return hash / (float)uint.MaxValue * 2 - 1;
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Points, InnerRadius, CornerRadius, Rotation, Irregularity, Seed,
                KeepAspectRatio);
            PathKit.Emit(path, context);
        }
    }
}
