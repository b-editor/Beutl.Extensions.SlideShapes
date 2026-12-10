using Beutl.Graphics;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Paths;

/// <summary>
/// Builds shape outlines with Skia and hands them to Beutl's <see cref="IGeometryContext"/>.
/// </summary>
/// <remarks>
/// The builders work in the box [0, width] x [0, height] with y pointing down, so a positive angle turns clockwise
/// on screen and 0 degrees points to 3 o'clock. Each builder fills the box unless the shape reaches out of it on
/// purpose, such as a callout's tail.
/// </remarks>
internal static class PathKit
{
    // The weight of a conic that draws a quarter of a circle.
    public const float QuarterConicWeight = 0.70710677f;

    private const float Epsilon = 1e-4f;

    public static float Sanitize(float value, float fallback = 0)
    {
        return float.IsFinite(value) ? value : fallback;
    }

    public static float Clamp01(float value)
    {
        return Math.Clamp(Sanitize(value), 0, 1);
    }

    /// <summary>A length that is finite and not negative.</summary>
    public static float Extent(float value)
    {
        return Math.Max(Sanitize(value), 0);
    }

    public static float DegToRad(float degrees) => degrees * (MathF.PI / 180f);

    public static SKPoint Lerp(SKPoint a, SKPoint b, float t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    public static float Length(SKPoint v) => MathF.Sqrt(v.X * v.X + v.Y * v.Y);

    public static SKPoint Normalize(SKPoint v)
    {
        float length = Length(v);
        return length > Epsilon ? new SKPoint(v.X / length, v.Y / length) : new SKPoint(1, 0);
    }

    public static SKPoint Scale(SKPoint v, float factor) => new(v.X * factor, v.Y * factor);

    /// <summary>The vector a quarter turn clockwise on screen from <paramref name="v"/>.</summary>
    public static SKPoint Perpendicular(SKPoint v) => new(-v.Y, v.X);

    /// <summary>The point at <paramref name="degrees"/> on the ellipse centred on (cx, cy).</summary>
    public static SKPoint OnEllipse(float cx, float cy, float rx, float ry, float degrees)
    {
        float radians = DegToRad(degrees);
        return new SKPoint(cx + rx * MathF.Cos(radians), cy + ry * MathF.Sin(radians));
    }

    public static SKRect Oval(float cx, float cy, float rx, float ry) => new(cx - rx, cy - ry, cx + rx, cy + ry);

    public static void AddPolygon(SKPathBuilder path, params ReadOnlySpan<SKPoint> points)
    {
        if (points.Length < 2) return;

        path.MoveTo(points[0]);
        for (int i = 1; i < points.Length; i++)
        {
            path.LineTo(points[i]);
        }

        path.Close();
    }

    /// <summary>Adds an open line through <paramref name="points"/>, which a pen draws and a fill leaves out.</summary>
    public static void AddPolyline(SKPathBuilder path, params ReadOnlySpan<SKPoint> points)
    {
        if (points.Length < 2) return;

        path.MoveTo(points[0]);
        for (int i = 1; i < points.Length; i++)
        {
            path.LineTo(points[i]);
        }
    }

    /// <summary>Adds a closed polygon whose corners are rounded with circular arcs of <paramref name="radius"/>.</summary>
    /// <remarks>An arc that does not fit takes half of the shorter neighbouring edge, so corners never overlap.</remarks>
    public static void AddRoundedPolygon(SKPathBuilder path, ReadOnlySpan<SKPoint> points, float radius)
    {
        int count = points.Length;
        radius = Sanitize(radius);
        if (count < 3 || radius <= Epsilon)
        {
            AddPolygon(path, points);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            SKPoint corner = points[i];
            SKPoint previous = points[(i + count - 1) % count];
            SKPoint next = points[(i + 1) % count];

            SKPoint toPrevious = previous - corner;
            SKPoint toNext = next - corner;
            float previousLength = Length(toPrevious);
            float nextLength = Length(toNext);

            float angle = 0;
            float tanHalf = 0;
            if (previousLength > Epsilon && nextLength > Epsilon)
            {
                float cos = (toPrevious.X * toNext.X + toPrevious.Y * toNext.Y) / (previousLength * nextLength);
                angle = MathF.Acos(Math.Clamp(cos, -1f, 1f));
                tanHalf = MathF.Tan(angle / 2);
            }

            // A corner on a straight line, or between edges of no length, has nothing to round.
            if (tanHalf <= Epsilon || angle >= MathF.PI - 1e-3f)
            {
                if (i == 0) path.MoveTo(corner);
                else path.LineTo(corner);
                continue;
            }

            float distance = Math.Min(radius / tanHalf, Math.Min(previousLength, nextLength) / 2);
            SKPoint start = corner + Scale(toPrevious, distance / previousLength);
            SKPoint end = corner + Scale(toNext, distance / nextLength);

            if (i == 0) path.MoveTo(start);
            else path.LineTo(start);

            // A conic through the corner with this weight is the circular arc tangent to both edges.
            path.ConicTo(corner, end, MathF.Sin(angle / 2));
        }

        path.Close();
    }

    /// <summary>Adds a whole ellipse in <paramref name="oval"/>, turning clockwise on screen from 3 o'clock.</summary>
    public static void AddOval(SKPathBuilder path, SKRect oval, bool clockwise = true)
    {
        path.AddOval(oval, clockwise ? SKPathDirection.Clockwise : SKPathDirection.CounterClockwise);
    }

    public static void AddRect(SKPathBuilder path, SKRect rect, bool clockwise = true)
    {
        path.AddRect(rect, clockwise ? SKPathDirection.Clockwise : SKPathDirection.CounterClockwise);
    }

    /// <summary>
    /// Continues along the ellipse in <paramref name="oval"/> from <paramref name="startDegrees"/> through
    /// <paramref name="sweepDegrees"/>, joining the current point with a line, or starting a new contour there.
    /// </summary>
    public static void ArcTo(SKPathBuilder path, SKRect oval, float startDegrees, float sweepDegrees, bool moveTo = false)
    {
        path.ArcTo(oval, startDegrees, sweepDegrees, moveTo);
    }

    /// <summary>Scales and moves <paramref name="points"/> so that their bounds fill, or fit inside, the box.</summary>
    public static void FitPoints(Span<SKPoint> points, float width, float height, bool keepAspectRatio)
    {
        if (points.Length == 0) return;

        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (SKPoint point in points)
        {
            minX = MathF.Min(minX, point.X);
            minY = MathF.Min(minY, point.Y);
            maxX = MathF.Max(maxX, point.X);
            maxY = MathF.Max(maxY, point.Y);
        }

        float spanX = maxX - minX;
        float spanY = maxY - minY;
        float scaleX = spanX > Epsilon ? width / spanX : 0;
        float scaleY = spanY > Epsilon ? height / spanY : 0;

        if (keepAspectRatio)
        {
            float scale = spanX > Epsilon && spanY > Epsilon ? MathF.Min(scaleX, scaleY) : MathF.Max(scaleX, scaleY);
            scaleX = scaleY = scale;
        }

        float offsetX = (width - spanX * scaleX) / 2;
        float offsetY = (height - spanY * scaleY) / 2;
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new SKPoint(
                offsetX + (points[i].X - minX) * scaleX,
                offsetY + (points[i].Y - minY) * scaleY);
        }
    }

    /// <summary>Scales and moves <paramref name="path"/> so that its tight bounds fill the box.</summary>
    public static void FitPath(SKPath path, float width, float height)
    {
        SKRect bounds = path.TightBounds;
        if (bounds.Width <= Epsilon || bounds.Height <= Epsilon) return;

        SKMatrix matrix = SKMatrix.CreateTranslation(-bounds.Left, -bounds.Top)
            .PostConcat(SKMatrix.CreateScale(width / bounds.Width, height / bounds.Height));
        path.Transform(matrix);
    }

    /// <summary>The outline of <paramref name="centerline"/> drawn with a pen of <paramref name="width"/>.</summary>
    public static SKPath Stroke(SKPath centerline, float width, SKStrokeCap cap = SKStrokeCap.Butt,
        SKStrokeJoin join = SKStrokeJoin.Round, float miterLimit = 4)
    {
        if (width <= Epsilon || centerline.IsEmpty)
            return new SKPath();

        using var paint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = width,
            StrokeCap = cap,
            StrokeJoin = join,
            StrokeMiter = miterLimit,
            IsAntialias = true,
        };

        using var builder = new SKPathBuilder();
        if (!paint.GetFillPath(centerline, builder))
            return new SKPath();

        // The stroker overlaps itself at sharp turns, and a pen would draw those inner edges.
        SKPath outline = builder.Detach();
        SKPath? simple = outline.Simplify();
        if (simple == null)
            return outline;

        outline.Dispose();
        return simple;
    }

    /// <summary>
    /// Combines <paramref name="parts"/> into one outline, so that a pen draws only the outside. Falls back to the parts
    /// side by side if Skia cannot combine them.
    /// </summary>
    /// <remarks>
    /// The parts are combined one at a time. Skia's <see cref="SKPath.OpBuilder"/> reports success while dropping the
    /// hole of a ring that another part crosses, which a single <see cref="SKPath.Op(SKPath, SKPathOp)"/> keeps.
    /// </remarks>
    public static SKPath Union(params ReadOnlySpan<SKPath> parts)
    {
        SKPath? combined = null;
        foreach (SKPath part in parts)
        {
            if (part.IsEmpty) continue;
            if (combined == null)
            {
                combined = new SKPath(part);
                continue;
            }

            SKPath? next = combined.Op(part, SKPathOp.Union);
            if (next == null)
            {
                combined.Dispose();
                return SideBySide(parts);
            }

            combined.Dispose();
            combined = next;
        }

        return combined ?? new SKPath();
    }

    private static SKPath SideBySide(ReadOnlySpan<SKPath> parts)
    {
        using var builder = new SKPathBuilder();
        foreach (SKPath part in parts)
        {
            builder.AddPath(part);
        }

        return builder.Detach();
    }

    /// <summary>The area of <paramref name="path"/> without that of <paramref name="cut"/>.</summary>
    public static SKPath Difference(SKPath path, SKPath cut)
    {
        return path.Op(cut, SKPathOp.Difference) ?? new SKPath(path);
    }

    /// <summary>The area <paramref name="path"/> shares with <paramref name="mask"/>.</summary>
    public static SKPath Intersect(SKPath path, SKPath mask)
    {
        return path.Op(mask, SKPathOp.Intersect) ?? new SKPath();
    }

    /// <summary>
    /// Puts <paramref name="parts"/>, which must not overlap, into one path side by side, so that a pen draws the
    /// outline of each.
    /// </summary>
    public static SKPath Combine(params ReadOnlySpan<SKPath> parts)
    {
        using var builder = new SKPathBuilder { FillType = SKPathFillType.EvenOdd };
        foreach (SKPath part in parts)
        {
            if (!part.IsEmpty) builder.AddPath(part);
        }

        return builder.Detach();
    }

    /// <summary>Writes <paramref name="path"/> into <paramref name="context"/>.</summary>
    /// <remarks>
    /// Skia's path operations return contours that do not overlap, with holes turning either way, under the even-odd
    /// rule. Such a path keeps that rule, which fills it as the non-zero rule would fill the same area. A path built
    /// with overlapping contours, such as the rim drawn across a can, keeps the geometry's own fill type.
    /// </remarks>
    public static void Emit(SKPath path, IGeometryContext context)
    {
        if (path.IsEmpty) return;

        if (path.FillType == SKPathFillType.EvenOdd)
            context.FillType = PathFillType.EvenOdd;

        using SKPath.RawIterator iterator = path.CreateRawIterator();
        Span<SKPoint> points = stackalloc SKPoint[4];
        SKPathVerb verb;
        while ((verb = iterator.Next(points)) != SKPathVerb.Done)
        {
            switch (verb)
            {
                case SKPathVerb.Move:
                    context.MoveTo(ToPoint(points[0]));
                    break;
                case SKPathVerb.Line:
                    context.LineTo(ToPoint(points[1]));
                    break;
                case SKPathVerb.Quad:
                    context.QuadraticTo(ToPoint(points[1]), ToPoint(points[2]));
                    break;
                case SKPathVerb.Conic:
                    context.ConicTo(ToPoint(points[1]), ToPoint(points[2]), iterator.ConicWeight());
                    break;
                case SKPathVerb.Cubic:
                    context.CubicTo(ToPoint(points[1]), ToPoint(points[2]), ToPoint(points[3]));
                    break;
                case SKPathVerb.Close:
                    context.Close();
                    break;
            }
        }
    }

    /// <summary>Builds a path with <paramref name="build"/> and writes it into <paramref name="context"/>.</summary>
    public static void Emit(IGeometryContext context, Func<SKPath> build)
    {
        using SKPath path = build();
        Emit(path, context);
    }

    private static Point ToPoint(SKPoint point) => new(point.X, point.Y);
}
