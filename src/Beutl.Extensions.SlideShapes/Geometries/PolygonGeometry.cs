using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

[Display(Name = nameof(Strings.PolygonShape), ResourceType = typeof(Strings))]
public sealed partial class PolygonGeometry : Geometry
{
    public PolygonGeometry()
    {
        ScanProperties<PolygonGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Sides), ResourceType = typeof(Strings))]
    [Range(3, 100)]
    public IExpressionProperty<int> Sides { get; } = Property.CreateAnimatable(6);

    [Display(Name = nameof(Strings.CornerRadius), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> CornerRadius { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Rotation), ResourceType = typeof(Strings))]
    [Unit(PropertyUnit.Degrees)]
    public IExpressionProperty<float> Rotation { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.KeepAspectRatio), Description = nameof(Strings.KeepAspectRatio_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<bool> KeepAspectRatio { get; } = Property.CreateAnimatable(true);

    internal static SKPath Build(float width, float height, int sides, float cornerRadius, float rotation,
        bool keepAspectRatio)
    {
        width = PathKit.Extent(width);
        height = PathKit.Extent(height);
        sides = Math.Clamp(sides, 3, 100);
        rotation = PathKit.Sanitize(rotation);

        Span<SKPoint> points = stackalloc SKPoint[sides];
        for (int i = 0; i < sides; i++)
        {
            // The first corner points up, as a regular polygon in presentation software does.
            points[i] = PathKit.OnEllipse(0, 0, 1, 1, -90 + rotation + i * 360f / sides);
        }

        PathKit.FitPoints(points, width, height, keepAspectRatio);

        using var path = new SKPathBuilder();
        PathKit.AddRoundedPolygon(path, points, cornerRadius);
        return path.Detach();
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Sides, CornerRadius, Rotation, KeepAspectRatio);
            PathKit.Emit(path, context);
        }
    }
}
