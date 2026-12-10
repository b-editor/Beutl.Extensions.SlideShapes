using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.PolygonShape), ResourceType = typeof(Strings))]
public sealed partial class PolygonShape : SlideShape
{
    public PolygonShape()
    {
        ScanProperties<PolygonShape>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Sides), ResourceType = typeof(Strings))]
    [Range(3, 100)]
    public IExpressionProperty<int> Sides { get; } = Property.CreateAnimatable(6);

    [Display(Name = nameof(Strings.CornerRadius), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> CornerRadius { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Rotation), ResourceType = typeof(Strings))]
    [Unit(PropertyUnit.Degrees)]
    public IExpressionProperty<float> Rotation { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.KeepAspectRatio), Description = nameof(Strings.KeepAspectRatio_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<bool> KeepAspectRatio { get; } = Property.CreateAnimatable(true);

    public partial class Resource
    {
        private readonly PolygonGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(PolygonShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Sides.Value = Sides;
            _geometry.CornerRadius.Value = CornerRadius;
            _geometry.Rotation.Value = Rotation;
            _geometry.KeepAspectRatio.Value = KeepAspectRatio;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
