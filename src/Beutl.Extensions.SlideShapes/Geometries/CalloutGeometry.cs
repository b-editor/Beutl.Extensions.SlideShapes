using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum CalloutKind
{
    [Display(Name = nameof(Strings.CalloutKind_Rectangle), ResourceType = typeof(Strings))]
    Rectangle,

    [Display(Name = nameof(Strings.CalloutKind_RoundedRectangle), ResourceType = typeof(Strings))]
    RoundedRectangle,

    [Display(Name = nameof(Strings.CalloutKind_Ellipse), ResourceType = typeof(Strings))]
    Ellipse,

    [Display(Name = nameof(Strings.CalloutKind_Cloud), ResourceType = typeof(Strings))]
    Cloud,
}

[Display(Name = nameof(Strings.CalloutShape), ResourceType = typeof(Strings))]
public sealed partial class CalloutGeometry : Geometry
{
    public CalloutGeometry()
    {
        ScanProperties<CalloutGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(320);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<CalloutKind> Kind { get; } = Property.CreateAnimatable(CalloutKind.RoundedRectangle);

    [Display(Name = nameof(Strings.TailTip), Description = nameof(Strings.TailTip_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<Point> TailTip { get; } = Property.CreateAnimatable(new Point(-60, 170));

    [Display(Name = nameof(Strings.TailWidth), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> TailWidth { get; } = Property.CreateAnimatable<float>(48);

    [Display(Name = nameof(Strings.CornerRadius), Description = nameof(Strings.CalloutCornerRadius_Description), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> CornerRadius { get; } = Property.CreateAnimatable<float>(32);

    internal static SKPath Build(float width, float height, CalloutKind kind, Point tailTip, float tailWidth,
        float cornerRadius)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        using SKPath body = BuildBody(w, h, kind, PathKit.Extent(cornerRadius));
        using SKPath tail = BuildTail(w, h, kind, new SKPoint(PathKit.Sanitize(tailTip.X), PathKit.Sanitize(tailTip.Y)),
            PathKit.Extent(tailWidth));
        return tail.IsEmpty ? new SKPath(body) : PathKit.Union(body, tail);
    }

    private static SKPath BuildBody(float w, float h, CalloutKind kind, float cornerRadius)
    {
        if (kind == CalloutKind.Cloud)
            return CloudPath.Build(w, h);

        using var path = new SKPathBuilder();
        var rect = new SKRect(0, 0, w, h);
        switch (kind)
        {
            case CalloutKind.Ellipse:
                PathKit.AddOval(path, rect);
                break;
            case CalloutKind.RoundedRectangle:
                float radius = Math.Min(cornerRadius, Math.Min(w, h) / 2);
                path.AddRoundRect(rect, radius, radius, SKPathDirection.Clockwise);
                break;
            default:
                PathKit.AddRect(path, rect);
                break;
        }

        return path.Detach();
    }

    // How far the outline of the body lies from its centre in the direction of the unit vector u.
    private static float DistanceToOutline(float w, float h, CalloutKind kind, SKPoint u)
    {
        float rx = w / 2, ry = h / 2;
        if (kind is CalloutKind.Ellipse or CalloutKind.Cloud)
        {
            float k = MathF.Sqrt(Sq(u.X / Math.Max(rx, 1e-3f)) + Sq(u.Y / Math.Max(ry, 1e-3f)));
            return k > 0 ? 1 / k : 0;
        }

        float tx = MathF.Abs(u.X) > 1e-6f ? rx / MathF.Abs(u.X) : float.MaxValue;
        float ty = MathF.Abs(u.Y) > 1e-6f ? ry / MathF.Abs(u.Y) : float.MaxValue;
        return Math.Min(tx, ty);

        static float Sq(float v) => v * v;
    }

    private static SKPath BuildTail(float w, float h, CalloutKind kind, SKPoint tip, float tailWidth)
    {
        var center = new SKPoint(w / 2, h / 2);
        float distance = PathKit.Length(tip);
        if (distance < 1e-3f || w <= 0 || h <= 0)
            return new SKPath();

        SKPoint u = PathKit.Scale(tip, 1 / distance);
        SKPoint n = PathKit.Perpendicular(u);
        float toEdge = DistanceToOutline(w, h, kind, u);

        // A tip inside the body has no tail to show.
        if (distance <= toEdge * 0.98f)
            return new SKPath();

        SKPoint tipPoint = center + tip;
        using var path = new SKPathBuilder();

        if (kind == CalloutKind.Cloud)
        {
            // A thought bubble trails off in three shrinking puffs with a gap before each, the last on the tip.
            float r1 = tailWidth * 0.42f, r2 = tailWidth * 0.3f, r3 = tailWidth * 0.18f;
            float gap = tailWidth * 0.12f;
            float available = distance - toEdge;
            float needed = (r1 + r2 + r3) * 2 + gap * 3;
            if (available < needed && needed > 0)
            {
                float scale = Math.Max(available / needed, 0);
                r1 *= scale;
                r2 *= scale;
                r3 *= scale;
                gap *= scale;
            }

            // The first two puffs keep close to the cloud and the last one sits on the tip, so the trail spreads out
            // as the tip moves away.
            float d1 = toEdge + gap + r1;
            float d3 = distance - r3;
            float d2 = Math.Max(d1 + r1 + gap + r2, (d1 + d3) / 2);
            d2 = Math.Min(d2, d3 - r3 - gap - r2);
            foreach ((float along, float radius) in new[] { (d1, r1), (d2, r2), (d3, r3) })
            {
                if (radius <= 0.5f) continue;
                SKPoint c = center + PathKit.Scale(u, along);
                path.AddCircle(c.X, c.Y, radius, SKPathDirection.Clockwise);
            }

            return path.Detach();
        }

        // The wedge starts half way inside the body and is as wide as TailWidth where it leaves the outline.
        float toBase = toEdge * 0.5f;
        float halfBase = tailWidth / 2 * (distance - toBase) / Math.Max(distance - toEdge, 1e-3f);
        float across = DistanceToOutline(w, h, kind, n);
        halfBase = Math.Min(halfBase, across * 0.68f);

        SKPoint baseCenter = center + PathKit.Scale(u, toBase);
        PathKit.AddPolygon(path,
            baseCenter + PathKit.Scale(n, halfBase),
            tipPoint,
            baseCenter - PathKit.Scale(n, halfBase));
        return path.Detach();
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind, TailTip, TailWidth, CornerRadius);
            PathKit.Emit(path, context);
        }
    }
}
