using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum BlockArrowKind
{
    [Display(Name = nameof(Strings.BlockArrowKind_Right), ResourceType = typeof(Strings))]
    Right,

    [Display(Name = nameof(Strings.BlockArrowKind_Left), ResourceType = typeof(Strings))]
    Left,

    [Display(Name = nameof(Strings.BlockArrowKind_Up), ResourceType = typeof(Strings))]
    Up,

    [Display(Name = nameof(Strings.BlockArrowKind_Down), ResourceType = typeof(Strings))]
    Down,

    [Display(Name = nameof(Strings.BlockArrowKind_LeftRight), ResourceType = typeof(Strings))]
    LeftRight,

    [Display(Name = nameof(Strings.BlockArrowKind_UpDown), ResourceType = typeof(Strings))]
    UpDown,

    [Display(Name = nameof(Strings.BlockArrowKind_Quad), ResourceType = typeof(Strings))]
    Quad,

    [Display(Name = nameof(Strings.BlockArrowKind_LeftRightUp), ResourceType = typeof(Strings))]
    LeftRightUp,

    [Display(Name = nameof(Strings.BlockArrowKind_Notched), ResourceType = typeof(Strings))]
    Notched,

    [Display(Name = nameof(Strings.BlockArrowKind_Striped), ResourceType = typeof(Strings))]
    Striped,

    [Display(Name = nameof(Strings.BlockArrowKind_Pentagon), ResourceType = typeof(Strings))]
    Pentagon,

    [Display(Name = nameof(Strings.BlockArrowKind_Chevron), ResourceType = typeof(Strings))]
    Chevron,
}

[Display(Name = nameof(Strings.BlockArrowShape), ResourceType = typeof(Strings))]
public sealed partial class BlockArrowGeometry : Geometry
{
    public BlockArrowGeometry()
    {
        ScanProperties<BlockArrowGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(300);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(160);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<BlockArrowKind> Kind { get; } = Property.CreateAnimatable(BlockArrowKind.Right);

    [Display(Name = nameof(Strings.ShaftThickness), Description = nameof(Strings.ShaftThickness_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> ShaftThickness { get; } = Property.CreateAnimatable<float>(50);

    [Display(Name = nameof(Strings.HeadLength), Description = nameof(Strings.HeadLength_Description), ResourceType = typeof(Strings))]
    [Range(0, 1000)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> HeadLength { get; } = Property.CreateAnimatable<float>(50);

    [Display(Name = nameof(Strings.HeadWidth), Description = nameof(Strings.HeadWidth_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> HeadWidth { get; } = Property.CreateAnimatable<float>(100);

    internal const float MultiDirectionalHeadWidth = 0.45f;

    // A head of an arrow with several heads ends this many head widths short of the middle of the box, which keeps a
    // gap of a tenth of the head width to the head beside it. Heads that touched would close the room between the
    // arms into a hole.
    private const float HeadClearance = 0.6f;

    internal static bool IsMultiDirectional(BlockArrowKind kind) => kind is BlockArrowKind.Quad or BlockArrowKind.LeftRightUp;

    internal static bool IsVertical(BlockArrowKind kind) => kind is BlockArrowKind.Up or BlockArrowKind.Down or BlockArrowKind.UpDown;

    internal static SKPath Build(float width, float height, BlockArrowKind kind, float shaftThickness, float headLength,
        float headWidth)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        float shaft = PathKit.Clamp01(shaftThickness / 100);
        float head = Math.Max(PathKit.Sanitize(headLength) / 100, 0);
        float spread = PathKit.Clamp01(headWidth / 100);

        using var path = new SKPathBuilder();
        if (IsMultiDirectional(kind))
        {
            BuildMultiDirectional(path, w, h, kind, shaft, head, spread);
        }
        else
        {
            BuildAlongAxis(path, w, h, kind, shaft, head, spread);
        }

        return path.Detach();
    }

    // An arrow along one axis, laid out with u running from the tail to the head and v across it, centred on 0.
    private static void BuildAlongAxis(SKPathBuilder path, float w, float h, BlockArrowKind kind, float shaft,
        float head, float spread)
    {
        bool vertical = IsVertical(kind);
        float length = vertical ? h : w;
        float cross = vertical ? w : h;
        float H = cross * spread;
        float T = H * shaft;
        float L = Math.Min(H * head, length);

        SKPoint Map(float u, float v) => kind switch
        {
            BlockArrowKind.Left => new SKPoint(w - u, h / 2 + v),
            BlockArrowKind.Up or BlockArrowKind.UpDown => new SKPoint(w / 2 + v, h - u),
            BlockArrowKind.Down => new SKPoint(w / 2 - v, u),
            _ => new SKPoint(u, h / 2 + v),
        };

        void AddMapped(ReadOnlySpan<(float U, float V)> points)
        {
            Span<SKPoint> mapped = stackalloc SKPoint[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                mapped[i] = Map(points[i].U, points[i].V);
            }

            PathKit.AddPolygon(path, mapped);
        }

        switch (kind)
        {
            case BlockArrowKind.LeftRight:
            case BlockArrowKind.UpDown:
                L = Math.Min(H * head, length / 2);
                AddMapped([
                    (0, 0), (L, -H / 2), (L, -T / 2), (length - L, -T / 2), (length - L, -H / 2),
                    (length, 0), (length - L, H / 2), (length - L, T / 2), (L, T / 2), (L, H / 2),
                ]);
                break;

            case BlockArrowKind.Notched:
            {
                // The notch runs parallel to the head, as in presentation software.
                float notch = H > 0 ? Math.Min(T * L / H, length - L) : 0;
                AddMapped([
                    (0, -T / 2), (length - L, -T / 2), (length - L, -H / 2), (length, 0),
                    (length - L, H / 2), (length - L, T / 2), (0, T / 2), (notch, 0),
                ]);
                break;
            }

            case BlockArrowKind.Striped:
            {
                float stripe = Math.Min(length, cross) / 32;
                float bodyStart = Math.Min(stripe * 5, length);
                L = Math.Min(H * head, length - bodyStart);
                AddMapped([(0, -T / 2), (stripe, -T / 2), (stripe, T / 2), (0, T / 2)]);
                AddMapped([(stripe * 2, -T / 2), (stripe * 4, -T / 2), (stripe * 4, T / 2), (stripe * 2, T / 2)]);
                AddMapped([
                    (bodyStart, -T / 2), (length - L, -T / 2), (length - L, -H / 2), (length, 0),
                    (length - L, H / 2), (length - L, T / 2), (bodyStart, T / 2),
                ]);
                break;
            }

            case BlockArrowKind.Pentagon:
                AddMapped([(0, -H / 2), (length - L, -H / 2), (length, 0), (length - L, H / 2), (0, H / 2)]);
                break;

            case BlockArrowKind.Chevron:
                AddMapped([(0, -H / 2), (length - L, -H / 2), (length, 0), (length - L, H / 2), (0, H / 2), (L, 0)]);
                break;

            default:
                AddMapped([
                    (0, -T / 2), (length - L, -T / 2), (length - L, -H / 2), (length, 0),
                    (length - L, H / 2), (length - L, T / 2), (0, T / 2),
                ]);
                break;
        }
    }

    // Arrows with several heads share the short side of the box: a full-width head takes 45% of it, as in
    // presentation software, which leaves room between neighbouring heads.
    private static void BuildMultiDirectional(SKPathBuilder path, float w, float h, BlockArrowKind kind, float shaft,
        float head, float spread)
    {
        float H = Math.Min(w, h) * MultiDirectionalHeadWidth * spread;
        float T = H * shaft;
        float hc = w / 2;

        if (kind == BlockArrowKind.Quad)
        {
            float vc = h / 2;
            float L = Math.Clamp(H * head, 0, Math.Max(Math.Min(hc, vc) - H * HeadClearance, 0));
            PathKit.AddPolygon(path,
                new SKPoint(0, vc), new SKPoint(L, vc - H / 2), new SKPoint(L, vc - T / 2),
                new SKPoint(hc - T / 2, vc - T / 2), new SKPoint(hc - T / 2, L), new SKPoint(hc - H / 2, L),
                new SKPoint(hc, 0), new SKPoint(hc + H / 2, L), new SKPoint(hc + T / 2, L),
                new SKPoint(hc + T / 2, vc - T / 2), new SKPoint(w - L, vc - T / 2), new SKPoint(w - L, vc - H / 2),
                new SKPoint(w, vc), new SKPoint(w - L, vc + H / 2), new SKPoint(w - L, vc + T / 2),
                new SKPoint(hc + T / 2, vc + T / 2), new SKPoint(hc + T / 2, h - L), new SKPoint(hc + H / 2, h - L),
                new SKPoint(hc, h), new SKPoint(hc - H / 2, h - L), new SKPoint(hc - T / 2, h - L),
                new SKPoint(hc - T / 2, vc + T / 2), new SKPoint(L, vc + T / 2), new SKPoint(L, vc + H / 2));
        }
        else
        {
            // The left and right heads run along the bottom of the box, the third head points up from its middle.
            float y0 = h - H / 2;
            float L = Math.Clamp(H * head, 0, Math.Max(Math.Min(hc - H * HeadClearance, y0 - T / 2), 0));
            PathKit.AddPolygon(path,
                new SKPoint(0, y0), new SKPoint(L, y0 - H / 2), new SKPoint(L, y0 - T / 2),
                new SKPoint(hc - T / 2, y0 - T / 2), new SKPoint(hc - T / 2, L), new SKPoint(hc - H / 2, L),
                new SKPoint(hc, 0), new SKPoint(hc + H / 2, L), new SKPoint(hc + T / 2, L),
                new SKPoint(hc + T / 2, y0 - T / 2), new SKPoint(w - L, y0 - T / 2), new SKPoint(w - L, y0 - H / 2),
                new SKPoint(w, y0), new SKPoint(w - L, y0 + H / 2), new SKPoint(w - L, y0 + T / 2),
                new SKPoint(L, y0 + T / 2), new SKPoint(L, y0 + H / 2));
        }
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind, ShaftThickness, HeadLength, HeadWidth);
            PathKit.Emit(path, context);
        }
    }
}
