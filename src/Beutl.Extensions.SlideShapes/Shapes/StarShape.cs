using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.StarShape), ResourceType = typeof(Strings))]
public sealed partial class StarShape : SlideShape
{
    public StarShape()
    {
        ScanProperties<StarShape>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(200);

    [Display(Name = nameof(Strings.Points), ResourceType = typeof(Strings))]
    [Range(3, 100)]
    public IExpressionProperty<int> Points { get; } = Property.CreateAnimatable(5);

    [Display(Name = nameof(Strings.InnerRadius), Description = nameof(Strings.InnerRadius_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> InnerRadius { get; } = Property.CreateAnimatable(38.2f);

    [Display(Name = nameof(Strings.CornerRadius), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> CornerRadius { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Rotation), ResourceType = typeof(Strings))]
    [Unit(PropertyUnit.Degrees)]
    public IExpressionProperty<float> Rotation { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Irregularity), Description = nameof(Strings.Irregularity_Description), ResourceType = typeof(Strings))]
    [Range(0, 100)]
    [Unit(PropertyUnit.Percent)]
    public IExpressionProperty<float> Irregularity { get; } = Property.CreateAnimatable<float>(0);

    [Display(Name = nameof(Strings.Seed), ResourceType = typeof(Strings))]
    public IExpressionProperty<int> Seed { get; } = Property.CreateAnimatable(0);

    [Display(Name = nameof(Strings.KeepAspectRatio), Description = nameof(Strings.KeepAspectRatio_Description), ResourceType = typeof(Strings))]
    public IExpressionProperty<bool> KeepAspectRatio { get; } = Property.CreateAnimatable(true);

    public partial class Resource
    {
        private readonly StarGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(StarShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Points.Value = Points;
            _geometry.InnerRadius.Value = InnerRadius;
            _geometry.CornerRadius.Value = CornerRadius;
            _geometry.Rotation.Value = Rotation;
            _geometry.Irregularity.Value = Irregularity;
            _geometry.Seed.Value = Seed;
            _geometry.KeepAspectRatio.Value = KeepAspectRatio;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
