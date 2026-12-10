using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Editing;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Resources;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.ArcShape), ResourceType = typeof(Strings))]
public sealed partial class ArcShape : SlideShape, IEditingHandleProvider
{
    private const string StartHandle = "start";
    private const string EndHandle = "end";

    public ArcShape()
    {
        ScanProperties<ArcShape>();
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

    // Handles sit on the middle of the band, or on the outline of a pie or a chord.
    private (float Cx, float Cy, float Rx, float Ry, float Offset) GetHandleEllipse(EvaluationContext context, MediaTime time)
    {
        float w = PathKit.Extent(Width.Evaluate(context));
        float h = PathKit.Extent(Height.Evaluate(context));
        float factor = Kind.Evaluate(context) is ArcKind.BlockArc or ArcKind.CircularArrow
            ? 1 - PathKit.Clamp01(Thickness.Evaluate(context) / 100) / 2
            : 1;
        return (w / 2, h / 2, w / 2 * factor, h / 2 * factor, EvaluateStrokeOffset(time));
    }

    public IReadOnlyList<EditingHandle> GetEditingHandles(EditingHandleQuery query)
    {
        var context = new EvaluationContext(query.Time);
        (float cx, float cy, float rx, float ry, float offset) = GetHandleEllipse(context, query.Time);
        if (rx <= 0 || ry <= 0) return [];

        float start = ArcGeometry.ToSkiaDegrees(StartAngle.Evaluate(context));
        float sweep = Math.Clamp(PathKit.Sanitize(SweepAngle.Evaluate(context)), -360, 360);

        Point At(float degrees)
        {
            var point = PathKit.OnEllipse(cx, cy, rx, ry, degrees);
            return new Point(point.X + offset, point.Y + offset);
        }

        return
        [
            new EditingHandle(StartHandle, At(start), Strings.StartAngle),
            new EditingHandle(EndHandle, At(start + sweep), Strings.EndAngle),
        ];
    }

    public IReadOnlyList<EditingGuideLine> GetEditingGuides(EditingHandleQuery query) => [];

    public Action<Point> BeginEditingHandleDrag(string id, EditingHandleQuery query)
    {
        if (id is not (StartHandle or EndHandle)) return static _ => { };

        var context = new EvaluationContext(query.Time);
        (float cx, float cy, float rx, float ry, float offset) = GetHandleEllipse(context, query.Time);
        if (rx <= 0 || ry <= 0) return static _ => { };

        float start0 = StartAngle.Evaluate(context);
        float sweep0 = SweepAngle.Evaluate(context);
        float previous = id == StartHandle ? start0 : start0 + sweep0;
        float turned = 0;

        return position =>
        {
            // The angle of the pointer on the ellipse, measured clockwise from 12 o'clock.
            float x = (position.X - offset - cx) / rx;
            float y = (position.Y - offset - cy) / ry;
            if (MathF.Abs(x) < 1e-6f && MathF.Abs(y) < 1e-6f) return;

            float angle = MathF.Atan2(y, x) * (180 / MathF.PI) + 90;
            turned += HandleWriter.AngleDelta(previous, angle);
            previous = angle;

            if (id == StartHandle)
            {
                // The start moves and the end stays where it is.
                float sweep = Math.Clamp(sweep0 - turned, -360, 360);
                HandleWriter.Write(this, StartAngle, start0 + (sweep0 - sweep), query.Time);
                HandleWriter.Write(this, SweepAngle, sweep, query.Time);
            }
            else
            {
                HandleWriter.Write(this, SweepAngle, Math.Clamp(sweep0 + turned, -360, 360), query.Time);
            }
        };
    }

    public partial class Resource
    {
        private readonly ArcGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(ArcShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Kind.Value = Kind;
            _geometry.StartAngle.Value = StartAngle;
            _geometry.SweepAngle.Value = SweepAngle;
            _geometry.Thickness.Value = Thickness;
            _geometry.RoundedEnds.Value = RoundedEnds;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
