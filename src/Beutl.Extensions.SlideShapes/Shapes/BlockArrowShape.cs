using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.BlockArrowShape), ResourceType = typeof(Strings))]
public sealed partial class BlockArrowShape : SlideShape
{
    public BlockArrowShape()
    {
        ScanProperties<BlockArrowShape>();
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

    public partial class Resource
    {
        private readonly BlockArrowGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(BlockArrowShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Kind.Value = Kind;
            _geometry.ShaftThickness.Value = ShaftThickness;
            _geometry.HeadLength.Value = HeadLength;
            _geometry.HeadWidth.Value = HeadWidth;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
