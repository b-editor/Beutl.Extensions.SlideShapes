using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum ArrowHeadStyle
{
    [Display(Name = nameof(Strings.ArrowHeadStyle_None), ResourceType = typeof(Strings))]
    None,

    [Display(Name = nameof(Strings.ArrowHeadStyle_Triangle), ResourceType = typeof(Strings))]
    Triangle,

    [Display(Name = nameof(Strings.ArrowHeadStyle_Stealth), ResourceType = typeof(Strings))]
    Stealth,

    [Display(Name = nameof(Strings.ArrowHeadStyle_Open), ResourceType = typeof(Strings))]
    Open,

    [Display(Name = nameof(Strings.ArrowHeadStyle_Circle), ResourceType = typeof(Strings))]
    Circle,

    [Display(Name = nameof(Strings.ArrowHeadStyle_Square), ResourceType = typeof(Strings))]
    Square,

    [Display(Name = nameof(Strings.ArrowHeadStyle_Diamond), ResourceType = typeof(Strings))]
    Diamond,
}

/// <summary>A line or a curve from one point to another, with a head at either end, drawn as one filled outline.</summary>
[Display(Name = nameof(Strings.LineArrowShape), ResourceType = typeof(Strings))]
public sealed partial class LineArrowGeometry : Geometry
{
    private const int Samples = 64;

    public LineArrowGeometry()
    {
        ScanProperties<LineArrowGeometry>();
    }

    [Display(Name = nameof(Strings.StartPoint), ResourceType = typeof(Strings))]
    public IExpressionProperty<Point> StartPoint { get; } = Property.CreateAnimatable(new Point(-200, 0));

    [Display(Name = nameof(Strings.EndPoint), ResourceType = typeof(Strings))]
    public IExpressionProperty<Point> EndPoint { get; } = Property.CreateAnimatable(new Point(200, 0));

    [Display(Name = nameof(Strings.Curvature), Description = nameof(Strings.Curvature_Description), ResourceType = typeof(Strings))]
    [Range(-100, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Curvature { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.LineThickness), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Thickness { get; } = Property.CreateAnimatable<float>(12);

    [Display(Name = nameof(Strings.StartHead), ResourceType = typeof(Strings))]
    public IExpressionProperty<ArrowHeadStyle> StartHead { get; } = Property.CreateAnimatable(ArrowHeadStyle.None);

    [Display(Name = nameof(Strings.EndHead), ResourceType = typeof(Strings))]
    public IExpressionProperty<ArrowHeadStyle> EndHead { get; } = Property.CreateAnimatable(ArrowHeadStyle.Triangle);

    [Display(Name = nameof(Strings.HeadSize), Description = nameof(Strings.HeadSize_Description), ResourceType = typeof(Strings))]
    [Range(0, 2000)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> HeadSize { get; } = Property.CreateAnimatable<float>(350);

    [Display(Name = nameof(Strings.RoundCaps), Description = nameof(Strings.RoundCaps_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<bool> RoundCaps { get; } = Property.CreateAnimatable(false);

    /// <summary>The control point of the curve: Curvature bends its middle sideways by half the chord at 100%.</summary>
    internal static SKPoint GetControlPoint(SKPoint start, SKPoint end, float curvature)
    {
        SKPoint chord = end - start;
        SKPoint middle = PathKit.Lerp(start, end, 0.5f);
        return middle + PathKit.Scale(PathKit.Perpendicular(chord), PathKit.Sanitize(curvature) / 100);
    }

    internal static SKPath Build(Point startPoint, Point endPoint, float curvature, float thickness,
        ArrowHeadStyle startHead, ArrowHeadStyle endHead, float headSize, bool roundCaps)
    {
        var start = new SKPoint(PathKit.Sanitize(startPoint.X), PathKit.Sanitize(startPoint.Y));
        var end = new SKPoint(PathKit.Sanitize(endPoint.X), PathKit.Sanitize(endPoint.Y));
        float t = PathKit.Extent(thickness);
        float headWidth = t * Math.Max(PathKit.Sanitize(headSize), 0) / 100;
        float headLength = headWidth * 0.9f;
        SKPoint control = GetControlPoint(start, end, curvature);

        // Sample the curve once, so that each end can find where a head of its length begins.
        Span<SKPoint> samples = stackalloc SKPoint[Samples + 1];
        Span<float> distances = stackalloc float[Samples + 1];
        for (int i = 0; i <= Samples; i++)
        {
            float s = i / (float)Samples;
            float u = 1 - s;
            samples[i] = new SKPoint(
                u * u * start.X + 2 * u * s * control.X + s * s * end.X,
                u * u * start.Y + 2 * u * s * control.Y + s * s * end.Y);
            distances[i] = i == 0 ? 0 : distances[i - 1] + PathKit.Length(samples[i] - samples[i - 1]);
        }

        float total = distances[Samples];
        if (total < 1e-3f)
            return new SKPath();

        // Two heads share the line, so neither takes more than half of it.
        float startLength = startHead == ArrowHeadStyle.None ? 0 : Math.Min(headLength, total / 2);
        float endLength = endHead == ArrowHeadStyle.None ? 0 : Math.Min(headLength, total / 2);
        float startScale = headLength > 0 ? startLength / headLength : 0;
        float endScale = headLength > 0 ? endLength / headLength : 0;

        // Each head points along the chord from where it begins to its tip.
        SKPoint startDirection = PathKit.Normalize(start - PointAt(samples, distances, startLength));
        SKPoint endDirection = PathKit.Normalize(end - PointAt(samples, distances, total - endLength));

        float trimStart = Trim(startHead, startLength, t, headWidth * startScale);
        float trimEnd = Trim(endHead, endLength, t, headWidth * endScale);

        var parts = new List<SKPath>(3);
        try
        {
            if (total - trimStart - trimEnd > 1e-3f && t > 0)
            {
                using var centerline = new SKPathBuilder();
                bool first = true;
                for (int i = 0; i <= Samples; i++)
                {
                    float distance = distances[i];
                    if (distance <= trimStart) continue;
                    if (first)
                    {
                        centerline.MoveTo(PointAt(samples, distances, trimStart));
                        first = false;
                    }

                    if (distance >= total - trimEnd)
                    {
                        centerline.LineTo(PointAt(samples, distances, total - trimEnd));
                        break;
                    }

                    centerline.LineTo(samples[i]);
                }

                using SKPath line = centerline.Detach();
                bool round = roundCaps && startHead == ArrowHeadStyle.None && endHead == ArrowHeadStyle.None;
                parts.Add(PathKit.Stroke(line, t, round ? SKStrokeCap.Round : SKStrokeCap.Butt, SKStrokeJoin.Round));
                if (roundCaps && !round)
                {
                    // A cap is rounded only at an end without a head.
                    if (startHead == ArrowHeadStyle.None) parts.Add(Disc(start, t / 2));
                    if (endHead == ArrowHeadStyle.None) parts.Add(Disc(end, t / 2));
                }
            }

            if (startLength > 0)
                parts.Add(Head(startHead, start, startDirection, startLength, headWidth * startScale, t));
            if (endLength > 0)
                parts.Add(Head(endHead, end, endDirection, endLength, headWidth * endScale, t));

            return PathKit.Union(parts.ToArray());
        }
        finally
        {
            foreach (SKPath part in parts)
            {
                part.Dispose();
            }
        }
    }

    /// <summary>
    /// Where the origin lies from the corner of the smallest box around <paramref name="bounds"/> that is centred on it.
    /// </summary>
    internal static Vector FindBoxOrigin(SKRect bounds)
    {
        return new Vector(HalfExtent(bounds.Left, bounds.Right), HalfExtent(bounds.Top, bounds.Bottom));
    }

    private static float HalfExtent(float min, float max)
    {
        float extent = Math.Max(MathF.Abs(PathKit.Sanitize(min)), MathF.Abs(PathKit.Sanitize(max)));
        return Math.Max(extent, 0.5f);
    }

    // How far the line stops short of its end, so that it ends inside the head rather than poking out of it.
    private static float Trim(ArrowHeadStyle style, float length, float thickness, float width)
    {
        return style switch
        {
            ArrowHeadStyle.Triangle => length * 0.9f,
            ArrowHeadStyle.Stealth => length * 0.6f,
            // The line ends where the strokes of the head meet, which covers its corners whichever way it bends.
            ArrowHeadStyle.Open => OpenHeadShift(length, width, thickness),
            ArrowHeadStyle.Circle or ArrowHeadStyle.Square => Math.Min(width / 2, length),
            ArrowHeadStyle.Diamond => length / 2,
            _ => 0,
        };
    }

    // How far the strokes of an open head meet behind its tip, so that the outside of their mitred corner is on the
    // tip.
    private static float OpenHeadShift(float length, float width, float thickness)
    {
        float halfAngle = MathF.Atan2(width / 2, length);
        return Math.Min(thickness / 2 / Math.Max(MathF.Sin(halfAngle), 0.05f), length);
    }

    // The point on the sampled curve at the given distance from its start.
    private static SKPoint PointAt(ReadOnlySpan<SKPoint> samples, ReadOnlySpan<float> distances, float distance)
    {
        if (distance <= 0) return samples[0];

        for (int i = 1; i < samples.Length; i++)
        {
            if (distances[i] >= distance)
            {
                float span = distances[i] - distances[i - 1];
                float s = span > 1e-6f ? (distance - distances[i - 1]) / span : 0;
                return PathKit.Lerp(samples[i - 1], samples[i], s);
            }
        }

        return samples[^1];
    }

    private static SKPath Disc(SKPoint center, float radius)
    {
        using var path = new SKPathBuilder();
        path.AddCircle(center.X, center.Y, radius, SKPathDirection.Clockwise);
        return path.Detach();
    }

    // A head whose tip is at tip and which points along direction.
    private static SKPath Head(ArrowHeadStyle style, SKPoint tip, SKPoint direction, float length, float width,
        float thickness)
    {
        SKPoint n = PathKit.Perpendicular(direction);
        SKPoint back = tip - PathKit.Scale(direction, length);

        using var path = new SKPathBuilder();
        switch (style)
        {
            case ArrowHeadStyle.Triangle:
                PathKit.AddPolygon(path, tip, back + PathKit.Scale(n, width / 2), back - PathKit.Scale(n, width / 2));
                break;

            case ArrowHeadStyle.Stealth:
                PathKit.AddPolygon(path,
                    tip, back + PathKit.Scale(n, width / 2), tip - PathKit.Scale(direction, length * 0.6f),
                    back - PathKit.Scale(n, width / 2));
                break;

            case ArrowHeadStyle.Open:
            {
                // Two strokes as thick as the line, moved back so that the outside of their mitred tip is on the end.
                SKPoint inner = tip - PathKit.Scale(direction, OpenHeadShift(length, width, thickness));
                SKPoint innerBack = inner - PathKit.Scale(direction, length);
                using var chevron = new SKPathBuilder();
                PathKit.AddPolyline(chevron,
                    innerBack + PathKit.Scale(n, width / 2), inner, innerBack - PathKit.Scale(n, width / 2));
                using SKPath line = chevron.Detach();
                return PathKit.Stroke(line, thickness, SKStrokeCap.Butt, SKStrokeJoin.Miter, 20);
            }

            case ArrowHeadStyle.Circle:
                path.AddCircle(tip.X, tip.Y, width / 2, SKPathDirection.Clockwise);
                break;

            case ArrowHeadStyle.Square:
            {
                SKPoint u = PathKit.Scale(direction, width / 2);
                SKPoint v = PathKit.Scale(n, width / 2);
                PathKit.AddPolygon(path, tip + u + v, tip + u - v, tip - u - v, tip - u + v);
                break;
            }

            case ArrowHeadStyle.Diamond:
            {
                SKPoint u = PathKit.Scale(direction, length / 2);
                SKPoint v = PathKit.Scale(n, width / 2);
                PathKit.AddPolygon(path, tip + u, tip + v, tip - u, tip - v);
                break;
            }
        }

        return path.Detach();
    }

    public partial class Resource
    {
        /// <summary>
        /// Lays the outline out from the corner of the box around the origin, which a <see cref="Shapes.LineArrowShape"/>
        /// draws. Beutl puts the line of a gradient on a shape where its outline is.
        /// </summary>
        internal bool IsBoxed { get; set; }

        /// <summary>The origin in a boxed outline, known once the outline is built.</summary>
        internal Vector BoxOrigin { get; private set; }

        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(StartPoint, EndPoint, Curvature, Thickness, StartHead, EndHead, HeadSize, RoundCaps);
            if (IsBoxed)
            {
                BoxOrigin = FindBoxOrigin(path.TightBounds);
                path.Transform(SKMatrix.CreateTranslation(BoxOrigin.X, BoxOrigin.Y));
            }

            PathKit.Emit(path, context);
        }
    }
}
