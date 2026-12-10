using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum ArcKind
{
    [Display(Name = nameof(Strings.ArcKind_Pie), ResourceType = typeof(Strings))]
    Pie,

    [Display(Name = nameof(Strings.ArcKind_Chord), ResourceType = typeof(Strings))]
    Chord,

    [Display(Name = nameof(Strings.ArcKind_BlockArc), ResourceType = typeof(Strings))]
    BlockArc,

    [Display(Name = nameof(Strings.ArcKind_CircularArrow), ResourceType = typeof(Strings))]
    CircularArrow,
}

[Display(Name = nameof(Strings.ArcShape), ResourceType = typeof(Strings))]
public sealed partial class ArcGeometry : Geometry
{
    public ArcGeometry()
    {
        ScanProperties<ArcGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<ArcKind> Kind { get; } = Property.CreateAnimatable(ArcKind.Pie);

    [Display(Name = nameof(Strings.StartAngle), Description = nameof(Strings.StartAngle_Description), ResourceType = typeof(Strings))]
    [Unit(PropertyUnit.Degrees)]
    public IExpressionProperty<float> StartAngle { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.SweepAngle), Description = nameof(Strings.SweepAngle_Description), ResourceType = typeof(Strings))]
    [Range(-360, 360)]
    [Unit(PropertyUnit.Degrees)]
    public IExpressionProperty<float> SweepAngle { get; } = Property.CreateAnimatable<float>(270);

    [Display(Name = nameof(Strings.Thickness), Description = nameof(Strings.ArcThickness_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Thickness { get; } = Property.CreateAnimatable<float>(25);

    [Display(Name = nameof(Strings.RoundedEnds), Description = nameof(Strings.RoundedEnds_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<bool> RoundedEnds { get; } = Property.CreateAnimatable(false);

    // The angles are measured clockwise from 12 o'clock, as on a clock face; Skia measures them from 3 o'clock.
    internal static float ToSkiaDegrees(float startAngle) => PathKit.Sanitize(startAngle) - 90;

    // A circular arrow's head reaches this far out, as a fraction of the outer edge of its band.
    private static float HeadReach(float band) => 1 - band / 2 + band * 1.1f;

    /// <summary>
    /// Where the handles for the angles sit, as a fraction of the box's half size: on the outline of a pie or a chord,
    /// and along the middle of a band.
    /// </summary>
    internal static float HandleRadius(ArcKind kind, float thickness)
    {
        float band = PathKit.Clamp01(thickness / 100);
        return kind switch
        {
            ArcKind.BlockArc => 1 - band / 2,
            ArcKind.CircularArrow => (1 - band / 2) / Math.Max(HeadReach(band), 1),
            _ => 1,
        };
    }

    internal static SKPath Build(float width, float height, ArcKind kind, float startAngle, float sweepAngle,
        float thickness, bool roundedEnds)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        float start = ToSkiaDegrees(startAngle);
        float sweep = Math.Clamp(PathKit.Sanitize(sweepAngle), -360, 360);
        float band = PathKit.Clamp01(thickness / 100);
        bool full = MathF.Abs(sweep) >= 359.99f;

        using var path = new SKPathBuilder();
        if (w <= 0 || h <= 0 || MathF.Abs(sweep) < 1e-3f)
            return path.Detach();

        var oval = new SKRect(0, 0, w, h);
        float cx = w / 2, cy = h / 2, rx = w / 2, ry = h / 2;
        SKRect inner = PathKit.Oval(cx, cy, rx * (1 - band), ry * (1 - band));

        switch (kind)
        {
            case ArcKind.Pie when full:
            case ArcKind.Chord when full:
                PathKit.AddOval(path, oval);
                break;

            case ArcKind.Pie:
                path.MoveTo(cx, cy);
                PathKit.ArcTo(path, oval, start, sweep);
                path.Close();
                break;

            case ArcKind.Chord:
                PathKit.ArcTo(path, oval, start, sweep, moveTo: true);
                path.Close();
                break;

            case ArcKind.BlockArc when full:
                // A whole ring: the inner ellipse turns the other way so that it stays open.
                PathKit.AddOval(path, oval);
                if (band < 1) PathKit.AddOval(path, inner, clockwise: false);
                break;

            case ArcKind.BlockArc:
                AddBand(path, oval, inner, cx, cy, rx, ry, band, start, sweep, roundedEnds);
                break;

            case ArcKind.CircularArrow:
                AddCircularArrow(path, cx, cy, rx, ry, band, start, Math.Clamp(sweep, -350, 350));
                break;
        }

        return path.Detach();
    }

    private static void AddBand(SKPathBuilder path, SKRect oval, SKRect inner, float cx, float cy, float rx, float ry,
        float band, float start, float sweep, bool roundedEnds)
    {
        float end = start + sweep;
        var direction = sweep > 0 ? SKPathDirection.Clockwise : SKPathDirection.CounterClockwise;

        PathKit.ArcTo(path, oval, start, sweep, moveTo: true);
        if (roundedEnds && band > 0)
        {
            // Each cap is half a circle across the band, bulging past the end of the arc.
            SKPoint outerEnd = PathKit.OnEllipse(cx, cy, rx, ry, end);
            SKPoint innerEnd = PathKit.OnEllipse(cx, cy, rx * (1 - band), ry * (1 - band), end);
            float capEnd = PathKit.Length(outerEnd - innerEnd) / 2;
            path.ArcTo(new SKPoint(capEnd, capEnd), 0, SKPathArcSize.Small, direction, innerEnd);
        }

        if (band < 1)
        {
            PathKit.ArcTo(path, inner, end, -sweep);
        }
        else
        {
            path.LineTo(cx, cy);
        }

        if (roundedEnds && band > 0)
        {
            SKPoint outerStart = PathKit.OnEllipse(cx, cy, rx, ry, start);
            SKPoint innerStart = PathKit.OnEllipse(cx, cy, rx * (1 - band), ry * (1 - band), start);
            float capStart = PathKit.Length(outerStart - innerStart) / 2;
            path.ArcTo(new SKPoint(capStart, capStart), 0, SKPathArcSize.Small, direction, outerStart);
        }

        path.Close();
    }

    private static void AddCircularArrow(SKPathBuilder path, float cx, float cy, float rx, float ry, float band,
        float start, float sweep)
    {
        // Radii as fractions of the outer edge of the band. The head reaches out past both edges of the band, so the
        // band shrinks until the head fits in the box.
        float middle = 1 - band / 2;
        float halfHead = band * 1.1f;
        float headOuter = HeadReach(band);
        float headInner = Math.Max(middle - halfHead, 0);
        float fit = 1 / Math.Max(headOuter, 1);
        rx *= fit;
        ry *= fit;

        float sign = MathF.Sign(sweep);
        float headDegrees = Math.Min(band * 1.6f / Math.Max(middle, 1e-3f) * (180 / MathF.PI), MathF.Abs(sweep));
        float end = start + sweep;
        float bodyEnd = end - sign * headDegrees;

        PathKit.ArcTo(path, PathKit.Oval(cx, cy, rx, ry), start, bodyEnd - start, moveTo: true);
        path.LineTo(PathKit.OnEllipse(cx, cy, rx * headOuter, ry * headOuter, bodyEnd));
        path.LineTo(PathKit.OnEllipse(cx, cy, rx * middle, ry * middle, end));
        path.LineTo(PathKit.OnEllipse(cx, cy, rx * headInner, ry * headInner, bodyEnd));
        if (band < 1)
        {
            PathKit.ArcTo(path, PathKit.Oval(cx, cy, rx * (1 - band), ry * (1 - band)), bodyEnd, start - bodyEnd);
        }
        else
        {
            path.LineTo(cx, cy);
        }

        path.Close();
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind, StartAngle, SweepAngle, Thickness, RoundedEnds);
            PathKit.Emit(path, context);
        }
    }
}
