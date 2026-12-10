using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.BasicShape), ResourceType = typeof(Strings))]
public sealed partial class BasicShape : SlideShape
{
    public BasicShape()
    {
        ScanProperties<BasicShape>();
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

    public partial class Resource
    {
        private readonly BasicShapeGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(BasicShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Kind.Value = Kind;
            _geometry.Adjustment.Value = Adjustment;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
