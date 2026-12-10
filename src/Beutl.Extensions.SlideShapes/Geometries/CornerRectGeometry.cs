using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum CornerStyle
{
    [Display(Name = nameof(Strings.CornerStyle_Round), ResourceType = typeof(Strings))]
    Round,

    [Display(Name = nameof(Strings.CornerStyle_Snip), ResourceType = typeof(Strings))]
    Snip,

    [Display(Name = nameof(Strings.CornerStyle_Scoop), ResourceType = typeof(Strings))]
    Scoop,

    [Display(Name = nameof(Strings.CornerStyle_Notch), ResourceType = typeof(Strings))]
    Notch,
}

[Display(Name = nameof(Strings.CornerRectShape), ResourceType = typeof(Strings))]
public sealed partial class CornerRectGeometry : Geometry
{
    public CornerRectGeometry()
    {
        ScanProperties<CornerRectGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(300);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.CornerStyle), ResourceType = typeof(Strings))]
    public IExpressionProperty<CornerStyle> CornerStyle { get; } = Property.CreateAnimatable(Geometries.CornerStyle.Snip);

    [Display(Name = nameof(Strings.CornerSize), Description = nameof(Strings.CornerSize_Description), ResourceType = typeof(Strings))]
    [Range(typeof(CornerRadius), "0", "max")]
    public IExpressionProperty<CornerRadius> CornerSize { get; } = Property.CreateAnimatable(new CornerRadius(40));

    internal static SKPath Build(float width, float height, CornerStyle style, CornerRadius size)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        float limit = Math.Min(w, h) / 2;
        float tl = Math.Clamp(PathKit.Sanitize(size.TopLeft), 0, limit);
        float tr = Math.Clamp(PathKit.Sanitize(size.TopRight), 0, limit);
        float br = Math.Clamp(PathKit.Sanitize(size.BottomRight), 0, limit);
        float bl = Math.Clamp(PathKit.Sanitize(size.BottomLeft), 0, limit);

        using var path = new SKPathBuilder();
        path.MoveTo(tl, 0);
        path.LineTo(w - tr, 0);
        Corner(path, style, tr, new SKPoint(w, 0), new SKPoint(w - tr, tr), new SKPoint(w, tr));
        path.LineTo(w, h - br);
        Corner(path, style, br, new SKPoint(w, h), new SKPoint(w - br, h - br), new SKPoint(w - br, h));
        path.LineTo(bl, h);
        Corner(path, style, bl, new SKPoint(0, h), new SKPoint(bl, h - bl), new SKPoint(0, h - bl));
        path.LineTo(0, tl);
        Corner(path, style, tl, new SKPoint(0, 0), new SKPoint(tl, tl), new SKPoint(tl, 0));
        path.Close();
        return path.Detach();
    }

    // Goes round one corner from the current point to end. inner is the corner of the square of the corner's size that
    // lies inside the rectangle.
    private static void Corner(SKPathBuilder path, CornerStyle style, float size, SKPoint corner, SKPoint inner, SKPoint end)
    {
        if (size <= 0) return;

        switch (style)
        {
            case Geometries.CornerStyle.Round:
                path.ConicTo(corner, end, PathKit.QuarterConicWeight);
                break;
            case Geometries.CornerStyle.Scoop:
                path.ConicTo(inner, end, PathKit.QuarterConicWeight);
                break;
            case Geometries.CornerStyle.Notch:
                path.LineTo(inner);
                path.LineTo(end);
                break;
            default:
                path.LineTo(end);
                break;
        }
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, CornerStyle, CornerSize);
            PathKit.Emit(path, context);
        }
    }
}
