using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Editing;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;
using Beutl.Graphics.Rendering;
using Beutl.Graphics.Shapes;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Shapes;

/// <summary>
/// An arrow between two points given from the shape's origin, which the default centre alignment puts at the centre
/// of the frame. Moving one end leaves the other where it is.
/// </summary>
[Display(Name = nameof(Strings.LineArrowShape), ResourceType = typeof(Strings))]
public sealed partial class LineArrowShape : Shape, IEditingHandleProvider
{
    private const string StartHandle = "start";
    private const string EndHandle = "end";
    private const string BendHandle = "bend";

    public LineArrowShape()
    {
        ScanProperties<LineArrowShape>();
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

    // The content is drawn shifted by this much, so that the origin lands in the middle of the measured box.
    private static Vector GetContentOffset(Rect bounds, float strokeOffset)
    {
        return new Vector(HalfExtent(bounds.Left, bounds.Right) + strokeOffset, HalfExtent(bounds.Top, bounds.Bottom) + strokeOffset);
    }

    private static float HalfExtent(float min, float max)
    {
        float extent = Math.Max(MathF.Abs(PathKit.Sanitize(min)), MathF.Abs(PathKit.Sanitize(max)));
        return Math.Max(extent, 0.5f);
    }

    private (Point Start, Point End, float Curvature, Vector Offset) EvaluateLayout(MediaTime time)
    {
        var context = new EvaluationContext(time);
        Point start = StartPoint.Evaluate(context);
        Point end = EndPoint.Evaluate(context);
        float curvature = Curvature.Evaluate(context);
        using SKPath path = LineArrowGeometry.Build(start, end, curvature, Thickness.Evaluate(context),
            StartHead.Evaluate(context), EndHead.Evaluate(context), HeadSize.Evaluate(context), RoundCaps.Evaluate(context));
        SKRect bounds = path.TightBounds;

        float strokeOffset = 0;
        if (Pen.Evaluate(context) is { } pen)
        {
            strokeOffset = PenHelper.GetRealThickness(pen.StrokeAlignment.Evaluate(context), pen.Thickness.Evaluate(context));
        }

        var rect = new Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
        return (start, end, curvature, GetContentOffset(rect, strokeOffset));
    }

    public IReadOnlyList<EditingHandle> GetEditingHandles(EditingHandleQuery query)
    {
        (Point start, Point end, float curvature, Vector offset) = EvaluateLayout(query.Time);
        var s = new SKPoint(start.X, start.Y);
        var e = new SKPoint(end.X, end.Y);
        SKPoint control = LineArrowGeometry.GetControlPoint(s, e, curvature);
        SKPoint middle = new(
            0.25f * s.X + 0.5f * control.X + 0.25f * e.X,
            0.25f * s.Y + 0.5f * control.Y + 0.25f * e.Y);

        return
        [
            new EditingHandle(StartHandle, start + offset, Strings.StartPoint) { Property = StartPoint },
            new EditingHandle(EndHandle, end + offset, Strings.EndPoint) { Property = EndPoint },
            new EditingHandle(BendHandle, new Point(middle.X + offset.X, middle.Y + offset.Y), Strings.Curvature),
        ];
    }

    public IReadOnlyList<EditingGuideLine> GetEditingGuides(EditingHandleQuery query) => [];

    public Action<Point> BeginEditingHandleDrag(string id, EditingHandleQuery query)
    {
        if (id != BendHandle) return static _ => { };

        (Point start, Point end, _, Vector offset) = EvaluateLayout(query.Time);
        var s = new SKPoint(start.X, start.Y);
        var e = new SKPoint(end.X, end.Y);
        SKPoint chord = e - s;
        float length = PathKit.Length(chord);
        if (length < 1e-3f) return static _ => { };

        SKPoint normal = PathKit.Scale(PathKit.Perpendicular(chord), 1 / length);
        SKPoint middle = PathKit.Lerp(s, e, 0.5f);

        return position =>
        {
            // The middle of the curve sits half the control point's offset away from the chord.
            var pointer = new SKPoint(position.X - offset.X, position.Y - offset.Y);
            SKPoint fromMiddle = pointer - middle;
            float side = fromMiddle.X * normal.X + fromMiddle.Y * normal.Y;
            float curvature = Math.Clamp(side * 2 / length * 100, -100, 100);
            HandleWriter.Write(this, Curvature, curvature, query.Time);
        };
    }

    public partial class Resource
    {
        private readonly LineArrowGeometry _geometry = new();
        private Geometry.Resource? _geometryResource;

        public override Geometry.Resource? GetGeometry() => _geometryResource;

        partial void PostReconcile(LineArrowShape obj, CompositionContext context)
        {
            _geometry.StartPoint.Value = StartPoint;
            _geometry.EndPoint.Value = EndPoint;
            _geometry.Curvature.Value = Curvature;
            _geometry.Thickness.Value = Thickness;
            _geometry.StartHead.Value = StartHead;
            _geometry.EndHead.Value = EndHead;
            _geometry.HeadSize.Value = HeadSize;
            _geometry.RoundCaps.Value = RoundCaps;

            bool changed = false;
            ResourceReconciler.ReconcileResource(context, _geometry, ref _geometryResource, ref changed);
            if (changed)
                Version++;
        }

        private Vector GetOffset(Geometry.Resource geometry)
        {
            return GetContentOffset(geometry.Bounds, SlideShape.GetStrokeOffset(Pen));
        }

        protected override Size MeasureCore(Size availableSize)
        {
            if (GetGeometry() is not { } geometry)
                return default;

            Vector offset = GetOffset(geometry);
            return new Size(offset.X * 2, offset.Y * 2);
        }

        protected override void OnDraw(GraphicsContext2D context)
        {
            if (GetGeometry() is not { } geometry)
                return;

            Vector offset = GetOffset(geometry);
            using (context.PushTransform(Matrix.CreateTranslation(offset.X, offset.Y)))
            {
                context.DrawGeometry(geometry, Fill, Pen);
            }
        }

        partial void PreDispose(bool disposing)
        {
            _geometryResource?.Dispose();
            _geometryResource = null;
        }
    }
}
