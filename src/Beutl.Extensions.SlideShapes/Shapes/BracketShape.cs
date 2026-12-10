using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.BracketShape), ResourceType = typeof(Strings))]
public sealed partial class BracketShape : SlideShape
{
    public BracketShape()
    {
        ScanProperties<BracketShape>();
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

    public partial class Resource
    {
        private readonly BracketGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(BracketShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.Kind.Value = Kind;
            _geometry.Curl.Value = Curl;
            _geometry.Thickness.Value = Thickness;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
