using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum EquationKind
{
    [Display(Name = nameof(Strings.EquationKind_Plus), ResourceType = typeof(Strings))]
    Plus,

    [Display(Name = nameof(Strings.EquationKind_Minus), ResourceType = typeof(Strings))]
    Minus,

    [Display(Name = nameof(Strings.EquationKind_Multiply), ResourceType = typeof(Strings))]
    Multiply,

    [Display(Name = nameof(Strings.EquationKind_Divide), ResourceType = typeof(Strings))]
    Divide,

    [Display(Name = nameof(Strings.EquationKind_Equal), ResourceType = typeof(Strings))]
    Equal,

    [Display(Name = nameof(Strings.EquationKind_NotEqual), ResourceType = typeof(Strings))]
    NotEqual,
}

[Display(Name = nameof(Strings.EquationShape), ResourceType = typeof(Strings))]
public sealed partial class EquationGeometry : Geometry
{
    public EquationGeometry()
    {
        ScanProperties<EquationGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<EquationKind> Kind { get; } = Property.CreateAnimatable(EquationKind.Plus);

    [Display(Name = nameof(Strings.Thickness), Description = nameof(Strings.EquationThickness_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Thickness { get; } = Property.CreateAnimatable(23.5f);

    internal static SKPath Build(float width, float height, EquationKind kind, float thickness)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        float t = Math.Min(Math.Min(w, h) * PathKit.Clamp01(thickness / 100), Math.Min(w, h));
        float cx = w / 2, cy = h / 2;

        switch (kind)
        {
            case EquationKind.Multiply:
            {
                using SKPath first = DiagonalBar(w, h, new SKPoint(w, h), t);
                using SKPath second = DiagonalBar(w, h, new SKPoint(w, -h), t);
                return PathKit.Union(first, second);
            }

            case EquationKind.NotEqual:
            {
                float gap = t / 2;
                using var bars = new SKPathBuilder();
                PathKit.AddRect(bars, new SKRect(0, cy - gap / 2 - t, w, cy - gap / 2));
                PathKit.AddRect(bars, new SKRect(0, cy + gap / 2, w, cy + gap / 2 + t));
                using SKPath barsPath = bars.Detach();

                // The slash leans 20 degrees from upright and reaches past both bars, its square ends inside the box.
                SKPoint d = PathKit.OnEllipse(0, 0, 1, 1, -70);
                SKPoint n = PathKit.Perpendicular(d);
                float sin = MathF.Sin(PathKit.DegToRad(70)), cos = MathF.Cos(PathKit.DegToRad(70));
                float reach = Math.Min((gap / 2 + t + t * 0.9f) / sin, Math.Max((h / 2 - t / 2 * cos) / sin, 0));
                var center = new SKPoint(cx, cy);
                using var slash = new SKPathBuilder();
                PathKit.AddPolygon(slash,
                    center - PathKit.Scale(d, reach) - PathKit.Scale(n, t / 2),
                    center + PathKit.Scale(d, reach) - PathKit.Scale(n, t / 2),
                    center + PathKit.Scale(d, reach) + PathKit.Scale(n, t / 2),
                    center - PathKit.Scale(d, reach) + PathKit.Scale(n, t / 2));
                using SKPath slashPath = slash.Detach();
                return PathKit.Union(barsPath, slashPath);
            }
        }

        using var path = new SKPathBuilder();
        switch (kind)
        {
            case EquationKind.Plus:
                PathKit.AddPolygon(path,
                    new(cx - t / 2, 0), new(cx + t / 2, 0), new(cx + t / 2, cy - t / 2), new(w, cy - t / 2),
                    new(w, cy + t / 2), new(cx + t / 2, cy + t / 2), new(cx + t / 2, h), new(cx - t / 2, h),
                    new(cx - t / 2, cy + t / 2), new(0, cy + t / 2), new(0, cy - t / 2), new(cx - t / 2, cy - t / 2));
                break;

            case EquationKind.Minus:
                PathKit.AddRect(path, new SKRect(0, cy - t / 2, w, cy + t / 2));
                break;

            case EquationKind.Divide:
            {
                // The dots are half as wide as the bar, a quarter of the bar away from it.
                float radius = t / 2;
                float offset = t / 2 + t / 4 + radius;
                PathKit.AddRect(path, new SKRect(0, cy - t / 2, w, cy + t / 2));
                path.AddCircle(cx, cy - offset, radius, SKPathDirection.Clockwise);
                path.AddCircle(cx, cy + offset, radius, SKPathDirection.Clockwise);
                break;
            }

            case EquationKind.Equal:
            {
                float gap = t / 2;
                PathKit.AddRect(path, new SKRect(0, cy - gap / 2 - t, w, cy - gap / 2));
                PathKit.AddRect(path, new SKRect(0, cy + gap / 2, w, cy + gap / 2 + t));
                break;
            }
        }

        return path.Detach();
    }

    // A bar along the direction of the box's diagonal through its centre, as long as the box lets its square ends be.
    private static SKPath DiagonalBar(float w, float h, SKPoint direction, float t)
    {
        SKPoint d = PathKit.Normalize(direction);
        SKPoint n = PathKit.Perpendicular(d);
        float limitX = MathF.Abs(d.X) > 1e-6f ? (w / 2 - t / 2 * MathF.Abs(n.X)) / MathF.Abs(d.X) : float.MaxValue;
        float limitY = MathF.Abs(d.Y) > 1e-6f ? (h / 2 - t / 2 * MathF.Abs(n.Y)) / MathF.Abs(d.Y) : float.MaxValue;
        float half = Math.Max(Math.Min(limitX, limitY), 0);
        var center = new SKPoint(w / 2, h / 2);

        using var path = new SKPathBuilder();
        PathKit.AddPolygon(path,
            center - PathKit.Scale(d, half) - PathKit.Scale(n, t / 2),
            center + PathKit.Scale(d, half) - PathKit.Scale(n, t / 2),
            center + PathKit.Scale(d, half) + PathKit.Scale(n, t / 2),
            center - PathKit.Scale(d, half) + PathKit.Scale(n, t / 2));
        return path.Detach();
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind, Thickness);
            PathKit.Emit(path, context);
        }
    }
}
