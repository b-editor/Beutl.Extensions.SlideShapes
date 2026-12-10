using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum BasicShapeKind
{
    [Display(Name = nameof(Strings.BasicShapeKind_IsoscelesTriangle), ResourceType = typeof(Strings))]
    IsoscelesTriangle,

    [Display(Name = nameof(Strings.BasicShapeKind_RightTriangle), ResourceType = typeof(Strings))]
    RightTriangle,

    [Display(Name = nameof(Strings.BasicShapeKind_Parallelogram), ResourceType = typeof(Strings))]
    Parallelogram,

    [Display(Name = nameof(Strings.BasicShapeKind_Trapezoid), ResourceType = typeof(Strings))]
    Trapezoid,

    [Display(Name = nameof(Strings.BasicShapeKind_Diamond), ResourceType = typeof(Strings))]
    Diamond,

    [Display(Name = nameof(Strings.BasicShapeKind_Hexagon), ResourceType = typeof(Strings))]
    Hexagon,

    [Display(Name = nameof(Strings.BasicShapeKind_Octagon), ResourceType = typeof(Strings))]
    Octagon,

    [Display(Name = nameof(Strings.BasicShapeKind_Cross), ResourceType = typeof(Strings))]
    Cross,

    [Display(Name = nameof(Strings.BasicShapeKind_Frame), ResourceType = typeof(Strings))]
    Frame,

    [Display(Name = nameof(Strings.BasicShapeKind_LShape), ResourceType = typeof(Strings))]
    LShape,

    [Display(Name = nameof(Strings.BasicShapeKind_DiagonalStripe), ResourceType = typeof(Strings))]
    DiagonalStripe,

    [Display(Name = nameof(Strings.BasicShapeKind_Donut), ResourceType = typeof(Strings))]
    Donut,

    [Display(Name = nameof(Strings.BasicShapeKind_NoSymbol), ResourceType = typeof(Strings))]
    NoSymbol,

    [Display(Name = nameof(Strings.BasicShapeKind_Can), ResourceType = typeof(Strings))]
    Can,

    [Display(Name = nameof(Strings.BasicShapeKind_Cube), ResourceType = typeof(Strings))]
    Cube,

    [Display(Name = nameof(Strings.BasicShapeKind_Bevel), ResourceType = typeof(Strings))]
    Bevel,

    [Display(Name = nameof(Strings.BasicShapeKind_FoldedCorner), ResourceType = typeof(Strings))]
    FoldedCorner,

    [Display(Name = nameof(Strings.BasicShapeKind_Teardrop), ResourceType = typeof(Strings))]
    Teardrop,

    [Display(Name = nameof(Strings.BasicShapeKind_Heart), ResourceType = typeof(Strings))]
    Heart,

    [Display(Name = nameof(Strings.BasicShapeKind_LightningBolt), ResourceType = typeof(Strings))]
    LightningBolt,

    [Display(Name = nameof(Strings.BasicShapeKind_Sun), ResourceType = typeof(Strings))]
    Sun,

    [Display(Name = nameof(Strings.BasicShapeKind_Moon), ResourceType = typeof(Strings))]
    Moon,

    [Display(Name = nameof(Strings.BasicShapeKind_Cloud), ResourceType = typeof(Strings))]
    Cloud,

    [Display(Name = nameof(Strings.BasicShapeKind_SmileyFace), ResourceType = typeof(Strings))]
    SmileyFace,

    [Display(Name = nameof(Strings.BasicShapeKind_Wave), ResourceType = typeof(Strings))]
    Wave,

    [Display(Name = nameof(Strings.BasicShapeKind_DoubleWave), ResourceType = typeof(Strings))]
    DoubleWave,

    [Display(Name = nameof(Strings.BasicShapeKind_CheckMark), ResourceType = typeof(Strings))]
    CheckMark,
}

[Display(Name = nameof(Strings.BasicShape), ResourceType = typeof(Strings))]
public sealed partial class BasicShapeGeometry : Geometry
{
    // The lightning bolt of presentation software, in a unit box.
    private static readonly SKPoint[] s_lightningBolt =
    [
        new(0.3922f, 0f), new(0f, 0.1801f), new(0.3519f, 0.3881f), new(0.2325f, 0.4493f),
        new(0.5658f, 0.6434f), new(0.4635f, 0.6905f), new(1f, 1f), new(0.6837f, 0.5962f),
        new(0.7675f, 0.5559f), new(0.5116f, 0.3147f), new(0.5954f, 0.2815f),
    ];

    public BasicShapeGeometry()
    {
        ScanProperties<BasicShapeGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<BasicShapeKind> Kind { get; } = Property.CreateAnimatable(BasicShapeKind.IsoscelesTriangle);

    [Display(Name = nameof(Strings.Adjustment), Description = nameof(Strings.Adjustment_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Adjustment { get; } = Property.CreateAnimatable<float>(50);

    /// <summary>Builds the outline. Adjustment runs from 0 to 1, and 0.5 gives each shape its usual look.</summary>
    internal static SKPath Build(float width, float height, BasicShapeKind kind, float adjustment)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        float a = PathKit.Clamp01(adjustment / 100);
        float ss = Math.Min(w, h);

        switch (kind)
        {
            case BasicShapeKind.Heart:
                return Heart(w, h);
            case BasicShapeKind.Cloud:
                return CloudPath.Build(w, h);
            case BasicShapeKind.NoSymbol:
                return NoSymbol(w, h, ss * a * 0.375f);
            case BasicShapeKind.SmileyFace:
                return SmileyFace(w, h, a);
            case BasicShapeKind.CheckMark:
                return CheckMark(w, h, ss * a * 0.4f);
        }

        using var path = new SKPathBuilder();
        switch (kind)
        {
            case BasicShapeKind.IsoscelesTriangle:
                PathKit.AddPolygon(path, new(w * a, 0), new(w, h), new(0, h));
                break;

            case BasicShapeKind.RightTriangle:
                PathKit.AddPolygon(path, new(0, 0), new(w, h), new(0, h));
                break;

            case BasicShapeKind.Parallelogram:
            {
                float offset = w * a * 0.5f;
                PathKit.AddPolygon(path, new(offset, 0), new(w, 0), new(w - offset, h), new(0, h));
                break;
            }

            case BasicShapeKind.Trapezoid:
            {
                float inset = w * a * 0.5f;
                PathKit.AddPolygon(path, new(inset, 0), new(w - inset, 0), new(w, h), new(0, h));
                break;
            }

            case BasicShapeKind.Diamond:
                PathKit.AddPolygon(path, new(w / 2, 0), new(w, h / 2), new(w / 2, h), new(0, h / 2));
                break;

            case BasicShapeKind.Hexagon:
            {
                float inset = w * a * 0.5f;
                PathKit.AddPolygon(path,
                    new(inset, 0), new(w - inset, 0), new(w, h / 2), new(w - inset, h), new(inset, h), new(0, h / 2));
                break;
            }

            case BasicShapeKind.Octagon:
            {
                // At 0.5 the corners are cut as a regular octagon's are.
                float cut = Math.Min(ss * a * 0.5858f, ss / 2);
                PathKit.AddPolygon(path,
                    new(cut, 0), new(w - cut, 0), new(w, cut), new(w, h - cut),
                    new(w - cut, h), new(cut, h), new(0, h - cut), new(0, cut));
                break;
            }

            case BasicShapeKind.Cross:
            {
                float i = Math.Min(ss * a * 0.5f, ss / 2 - 0.5f);
                i = Math.Max(i, 0);
                PathKit.AddPolygon(path,
                    new(i, 0), new(w - i, 0), new(w - i, i), new(w, i), new(w, h - i), new(w - i, h - i),
                    new(w - i, h), new(i, h), new(i, h - i), new(0, h - i), new(0, i), new(i, i));
                break;
            }

            case BasicShapeKind.Frame:
            {
                float t = Math.Min(ss * a * 0.25f, ss / 2);
                PathKit.AddRect(path, new SKRect(0, 0, w, h));
                if (t < ss / 2) PathKit.AddRect(path, new SKRect(t, t, w - t, h - t), clockwise: false);
                break;
            }

            case BasicShapeKind.LShape:
            {
                float t = Math.Min(ss * a, ss);
                PathKit.AddPolygon(path, new(0, 0), new(t, 0), new(t, h - t), new(w, h - t), new(w, h), new(0, h));
                break;
            }

            case BasicShapeKind.DiagonalStripe:
                PathKit.AddPolygon(path, new(0, h * a), new(w * a, 0), new(w, 0), new(0, h));
                break;

            case BasicShapeKind.Donut:
            {
                float t = Math.Min(ss * a * 0.5f, ss / 2);
                PathKit.AddOval(path, new SKRect(0, 0, w, h));
                if (t < ss / 2) PathKit.AddOval(path, new SKRect(t, t, w - t, h - t), clockwise: false);
                break;
            }

            case BasicShapeKind.Can:
            {
                // The rim of the top shows as a pen line across the body.
                float e = Math.Min(ss * a * 0.5f, h);
                var top = new SKRect(0, 0, w, e);
                path.MoveTo(0, e / 2);
                PathKit.ArcTo(path, top, 180, 180);
                path.LineTo(w, h - e / 2);
                PathKit.ArcTo(path, new SKRect(0, h - e, w, h), 0, 180);
                path.Close();
                PathKit.AddOval(path, top);
                break;
            }

            case BasicShapeKind.Cube:
            {
                float d = Math.Min(ss * a * 0.5f, ss);
                PathKit.AddPolygon(path, new(0, d), new(d, 0), new(w, 0), new(w, h - d), new(w - d, h), new(0, h));
                PathKit.AddRect(path, new SKRect(0, d, w - d, h));
                PathKit.AddPolyline(path, new(w - d, d), new(w, 0));
                break;
            }

            case BasicShapeKind.Bevel:
            {
                float b = Math.Min(ss * a * 0.25f, ss / 2);
                PathKit.AddRect(path, new SKRect(0, 0, w, h));
                PathKit.AddRect(path, new SKRect(b, b, w - b, h - b));
                PathKit.AddPolyline(path, new(0, 0), new(b, b));
                PathKit.AddPolyline(path, new(w, 0), new(w - b, b));
                PathKit.AddPolyline(path, new(w, h), new(w - b, h - b));
                PathKit.AddPolyline(path, new(0, h), new(b, h - b));
                break;
            }

            case BasicShapeKind.FoldedCorner:
            {
                float f = Math.Min(ss * a / 3, ss);
                PathKit.AddPolygon(path, new(0, 0), new(w, 0), new(w, h - f), new(w - f, h), new(0, h));
                PathKit.AddPolygon(path, new(w - f, h), new(w - f * 0.8f, h - f * 0.8f), new(w, h - f));
                break;
            }

            case BasicShapeKind.Teardrop:
                Teardrop(path, w, h, a * 2);
                break;

            case BasicShapeKind.LightningBolt:
            {
                Span<SKPoint> points = stackalloc SKPoint[s_lightningBolt.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = new SKPoint(s_lightningBolt[i].X * w, s_lightningBolt[i].Y * h);
                }

                PathKit.AddPolygon(path, points);
                break;
            }

            case BasicShapeKind.Sun:
                Sun(path, w, h, a);
                break;

            case BasicShapeKind.Moon:
            {
                float innerRx = w * (1 - a);
                path.MoveTo(w, 0);
                PathKit.ArcTo(path, new SKRect(0, 0, w * 2, h), 270, -180);
                if (innerRx > 1e-3f)
                {
                    PathKit.ArcTo(path, new SKRect(w - innerRx, 0, w + innerRx, h), 90, 180);
                }

                path.Close();
                break;
            }

            case BasicShapeKind.Wave:
                Wave(path, w, h, h * a * 0.25f, 1);
                break;

            case BasicShapeKind.DoubleWave:
                Wave(path, w, h, h * a * 0.125f, 2);
                break;
        }

        return path.Detach();
    }

    private static SKPath Heart(float w, float h)
    {
        using var path = new SKPathBuilder();
        path.MoveTo(w / 2, h / 4);
        path.CubicTo(w / 2 + w * 10 / 48, -h / 3, w / 2 + w * 49 / 48, h / 4, w / 2, h);
        path.CubicTo(w / 2 - w * 49 / 48, h / 4, w / 2 - w * 10 / 48, -h / 3, w / 2, h / 4);
        path.Close();
        SKPath heart = path.Detach();
        PathKit.FitPath(heart, w, h);
        return heart;
    }

    // A circle with one corner drawn to a point. tip is how far the point reaches, as a fraction of the half size: 1
    // puts it on the corner of the box, and below the circle's own reach the shape is a plain circle.
    private static void Teardrop(SKPathBuilder path, float w, float h, float tip)
    {
        var oval = new SKRect(0, 0, w, h);
        float cx = w / 2, cy = h / 2, rx = w / 2, ry = h / 2;
        if (tip <= PathKit.QuarterConicWeight + 1e-3f)
        {
            PathKit.AddOval(path, oval);
            return;
        }

        var point = new SKPoint(cx + rx * tip, cy - ry * tip);
        path.MoveTo(0, cy);
        PathKit.ArcTo(path, oval, 180, 90);
        path.QuadTo(cx + rx * tip * 0.5f, 0, point.X, point.Y);
        path.QuadTo(w, cy - ry * tip * 0.5f, w, cy);
        PathKit.ArcTo(path, oval, 0, 180);
        path.Close();
    }

    // A disc with eight rays around it. adjustment makes the disc smaller and the rays longer.
    private static void Sun(SKPathBuilder path, float w, float h, float adjustment)
    {
        float inset = 0.125f + adjustment * 0.25f;
        float disc = 1 - 2 * inset;
        float rayBase = disc + (1 - disc) * 0.18f;
        float halfWidth = (1 - disc) * 0.32f;
        float spread = MathF.Atan2(halfWidth, rayBase) * (180 / MathF.PI);

        SKPoint Map(SKPoint unit) => new((unit.X + 1) / 2 * w, (unit.Y + 1) / 2 * h);

        PathKit.AddOval(path, new SKRect((1 - disc) / 2 * w, (1 - disc) / 2 * h, (1 + disc) / 2 * w, (1 + disc) / 2 * h));
        for (int k = 0; k < 8; k++)
        {
            float angle = k * 45 - 90;
            float baseRadius = rayBase / MathF.Cos(PathKit.DegToRad(spread));
            PathKit.AddPolygon(path,
                Map(PathKit.OnEllipse(0, 0, 1, 1, angle)),
                Map(PathKit.OnEllipse(0, 0, baseRadius, baseRadius, angle + spread)),
                Map(PathKit.OnEllipse(0, 0, baseRadius, baseRadius, angle - spread)));
        }
    }

    // A band whose top and bottom edges are the same wave, periods times across the width.
    private static void Wave(SKPathBuilder path, float w, float h, float amplitude, int periods)
    {
        amplitude = Math.Min(amplitude, h / 2);
        // A cubic with these handles swings by exactly the amplitude either side of its ends.
        float k = amplitude * 3.4641f;
        float step = w / periods;
        float top = amplitude, bottom = h - amplitude;

        path.MoveTo(0, top);
        for (int i = 0; i < periods; i++)
        {
            float x = i * step;
            path.CubicTo(x + step / 3, top - k, x + step * 2 / 3, top + k, x + step, top);
        }

        path.LineTo(w, bottom);
        for (int i = periods - 1; i >= 0; i--)
        {
            float x = i * step;
            path.CubicTo(x + step * 2 / 3, bottom + k, x + step / 3, bottom - k, x, bottom);
        }

        path.Close();
    }

    private static SKPath NoSymbol(float w, float h, float thickness)
    {
        float ss = Math.Min(w, h);
        thickness = Math.Min(thickness, ss / 2);
        using var ring = new SKPathBuilder();
        PathKit.AddOval(ring, new SKRect(0, 0, w, h));
        if (thickness < ss / 2)
            PathKit.AddOval(ring, new SKRect(thickness, thickness, w - thickness, h - thickness), clockwise: false);
        using SKPath ringPath = ring.Detach();

        // The bar runs from the top left to the bottom right, as on a prohibition sign.
        var center = new SKPoint(w / 2, h / 2);
        SKPoint d = PathKit.Normalize(new SKPoint(w, h));
        SKPoint n = PathKit.Perpendicular(d);
        float half = PathKit.Length(new SKPoint(w, h)) / 2;
        using var bar = new SKPathBuilder();
        PathKit.AddPolygon(bar,
            center - PathKit.Scale(d, half) - PathKit.Scale(n, thickness / 2),
            center + PathKit.Scale(d, half) - PathKit.Scale(n, thickness / 2),
            center + PathKit.Scale(d, half) + PathKit.Scale(n, thickness / 2),
            center - PathKit.Scale(d, half) + PathKit.Scale(n, thickness / 2));
        using SKPath barPath = bar.Detach();

        // The bar is cut off half way through the ring. Ending it on the outer edge would lay its ends on that edge,
        // which Skia's path operations cannot always combine.
        float inset = thickness / 2;
        using var disc = new SKPathBuilder();
        PathKit.AddOval(disc, new SKRect(inset, inset, w - inset, h - inset));
        using SKPath discPath = disc.Detach();
        using SKPath clippedBar = PathKit.Intersect(barPath, discPath);
        return PathKit.Union(ringPath, clippedBar);
    }

    // A face with the eyes and the mouth cut out, so that they show in any fill. adjustment turns the mouth from a
    // frown at 0 through a straight line at 0.25 to a broad smile at 1.
    private static SKPath SmileyFace(float w, float h, float adjustment)
    {
        using var face = new SKPathBuilder();
        PathKit.AddOval(face, new SKRect(0, 0, w, h));
        using SKPath facePath = face.Detach();

        using var features = new SKPathBuilder();
        PathKit.AddOval(features, PathKit.Oval(w * 0.35f, h * 0.38f, w * 0.06f, h * 0.075f));
        PathKit.AddOval(features, PathKit.Oval(w * 0.65f, h * 0.38f, w * 0.06f, h * 0.075f));

        float bend = (adjustment - 0.25f) * h * 0.4f;
        float y = h * 0.66f - bend / 2;
        float thickness = h * 0.045f;
        features.MoveTo(w * 0.28f, y);
        features.QuadTo(w * 0.5f, y + bend * 2, w * 0.72f, y);
        features.LineTo(w * 0.72f, y + thickness);
        // The lower edge bends a little further, so the mouth is fuller in the middle than at the corners.
        features.QuadTo(w * 0.5f, y + bend * 2 + thickness * 1.6f, w * 0.28f, y + thickness);
        features.Close();
        using SKPath featuresPath = features.Detach();

        return PathKit.Difference(facePath, featuresPath);
    }

    private static SKPath CheckMark(float w, float h, float thickness)
    {
        thickness = Math.Min(thickness, Math.Min(w, h));
        float half = thickness / 2;
        SKPoint Map(float u, float v) => new(half + u * Math.Max(w - thickness, 0), half + v * Math.Max(h - thickness, 0));

        using var centerline = new SKPathBuilder();
        PathKit.AddPolyline(centerline, Map(0, 0.52f), Map(0.36f, 1), Map(1, 0));
        using SKPath line = centerline.Detach();
        return PathKit.Stroke(line, thickness, SKStrokeCap.Round, SKStrokeJoin.Round);
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind, Adjustment);
            PathKit.Emit(path, context);
        }
    }
}
