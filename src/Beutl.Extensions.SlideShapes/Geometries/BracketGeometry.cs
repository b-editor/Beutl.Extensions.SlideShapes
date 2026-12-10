using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum BracketKind
{
    [Display(Name = nameof(Strings.BracketKind_BracketPair), ResourceType = typeof(Strings))]
    BracketPair,

    [Display(Name = nameof(Strings.BracketKind_BracePair), ResourceType = typeof(Strings))]
    BracePair,

    [Display(Name = nameof(Strings.BracketKind_LeftBracket), ResourceType = typeof(Strings))]
    LeftBracket,

    [Display(Name = nameof(Strings.BracketKind_RightBracket), ResourceType = typeof(Strings))]
    RightBracket,

    [Display(Name = nameof(Strings.BracketKind_LeftBrace), ResourceType = typeof(Strings))]
    LeftBrace,

    [Display(Name = nameof(Strings.BracketKind_RightBrace), ResourceType = typeof(Strings))]
    RightBrace,
}

/// <summary>Brackets drawn as filled strokes, so that the fill colours them like any other shape.</summary>
[Display(Name = nameof(Strings.BracketShape), ResourceType = typeof(Strings))]
public sealed partial class BracketGeometry : Geometry
{
    public BracketGeometry()
    {
        ScanProperties<BracketGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(300);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<BracketKind> Kind { get; } = Property.CreateAnimatable(BracketKind.BracketPair);

    [Display(Name = nameof(Strings.Curl), Description = nameof(Strings.Curl_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Curl { get; } = Property.CreateAnimatable<float>(10);

    [Display(Name = nameof(Strings.LineThickness), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Thickness { get; } = Property.CreateAnimatable<float>(8);

    internal static SKPath Build(float width, float height, BracketKind kind, float curl, float thickness)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        float t = Math.Min(PathKit.Extent(thickness), Math.Min(w, h));
        float c = PathKit.Clamp01(curl / 100);

        // The centre line runs half a stroke inside the box, so the stroke fills the box without leaving it.
        float x0 = t / 2, y0 = t / 2, x1 = w - t / 2, y1 = h - t / 2;
        float innerW = Math.Max(x1 - x0, 0), innerH = Math.Max(y1 - y0, 0);
        float cy = (y0 + y1) / 2;
        float ss = Math.Min(innerW, innerH);
        const float k = PathKit.QuarterConicWeight;

        using var line = new SKPathBuilder();
        switch (kind)
        {
            case BracketKind.BracketPair:
            {
                float r = Math.Min(ss * c * 2, Math.Min(innerW, innerH) / 2);
                line.MoveTo(x0 + r, y1);
                line.ConicTo(x0, y1, x0, y1 - r, k);
                line.LineTo(x0, y0 + r);
                line.ConicTo(x0, y0, x0 + r, y0, k);
                line.MoveTo(x1 - r, y0);
                line.ConicTo(x1, y0, x1, y0 + r, k);
                line.LineTo(x1, y1 - r);
                line.ConicTo(x1, y1, x1 - r, y1, k);
                break;
            }

            case BracketKind.BracePair:
            {
                float r = Math.Min(ss * c, Math.Min(innerW / 4, innerH / 4));
                AddBrace(line, x0, x0 + r, x0 + r * 2, y0, cy, y1, r);
                AddBrace(line, x1, x1 - r, x1 - r * 2, y0, cy, y1, r);
                break;
            }

            case BracketKind.LeftBracket:
            case BracketKind.RightBracket:
            {
                // The corners are quarter ellipses as wide as the bracket.
                float r = Math.Min(innerH * c, innerH / 2);
                float near = kind == BracketKind.LeftBracket ? x0 : x1;
                float far = kind == BracketKind.LeftBracket ? x1 : x0;
                line.MoveTo(far, y1);
                line.ConicTo(near, y1, near, y1 - r, k);
                line.LineTo(near, y0 + r);
                line.ConicTo(near, y0, far, y0, k);
                break;
            }

            case BracketKind.LeftBrace:
            case BracketKind.RightBrace:
            {
                float r = Math.Min(innerH * c, innerH / 4);
                float mid = (x0 + x1) / 2;
                if (kind == BracketKind.LeftBrace)
                    AddBrace(line, x0, mid, x1, y0, cy, y1, r);
                else
                    AddBrace(line, x1, mid, x0, y0, cy, y1, r);
                break;
            }
        }

        using SKPath centerline = line.Detach();
        return PathKit.Stroke(centerline, t, SKStrokeCap.Butt, SKStrokeJoin.Round);
    }

    // A curly brace whose point is at x = point, whose spine runs down x = spine and whose ends reach x = end. The
    // curls are quarter ellipses r tall.
    private static void AddBrace(SKPathBuilder line, float point, float spine, float end, float top, float middle,
        float bottom, float r)
    {
        const float k = PathKit.QuarterConicWeight;
        line.MoveTo(end, top);
        line.ConicTo(spine, top, spine, top + r, k);
        line.LineTo(spine, middle - r);
        line.ConicTo(spine, middle, point, middle, k);
        line.ConicTo(spine, middle, spine, middle + r, k);
        line.LineTo(spine, bottom - r);
        line.ConicTo(spine, bottom, end, bottom, k);
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind, Curl, Thickness);
            PathKit.Emit(path, context);
        }
    }
}
