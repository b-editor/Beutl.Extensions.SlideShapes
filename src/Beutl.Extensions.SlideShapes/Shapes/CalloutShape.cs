using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.CalloutShape), ResourceType = typeof(Strings))]
public sealed partial class CalloutShape : SlideShape, IEditingHandleProvider
{
    public CalloutShape()
    {
        ScanProperties<CalloutShape>();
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

    public IReadOnlyList<EditingHandle> GetEditingHandles(EditingHandleQuery query)
    {
        var context = new EvaluationContext(query.Time);
        float offset = EvaluateStrokeOffset(query.Time);
        Point tip = TailTip.Evaluate(context);
        var position = new Point(
            Width.Evaluate(context) / 2 + tip.X + offset,
            Height.Evaluate(context) / 2 + tip.Y + offset);

        // The host moves TailTip by the drag, keyframes included.
        return [new EditingHandle("tail-tip", position, Strings.TailTip) { Property = TailTip }];
    }

    public IReadOnlyList<EditingGuideLine> GetEditingGuides(EditingHandleQuery query) => [];

    public Action<Point> BeginEditingHandleDrag(string id, EditingHandleQuery query) => static _ => { };

    public partial class Resource
    {
        private readonly CalloutGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(CalloutShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Kind.Value = Kind;
            _geometry.TailTip.Value = TailTip;
            _geometry.TailWidth.Value = TailWidth;
            _geometry.CornerRadius.Value = CornerRadius;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
