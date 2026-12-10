using System.ComponentModel.DataAnnotations;
using Beutl.Composition;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Graphics;
using Beutl.Media;

namespace Beutl.Extensions.SlideShapes.Shapes;

[Display(Name = nameof(Strings.CornerRectShape), ResourceType = typeof(Strings))]
public sealed partial class CornerRectShape : SlideShape
{
    public CornerRectShape()
    {
        ScanProperties<CornerRectShape>();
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

    public partial class Resource
    {
        private readonly CornerRectGeometry _geometry = new();

        protected override Size GetBoxSize() => new(Width, Height);

        partial void PostReconcile(CornerRectShape obj, CompositionContext context)
        {
            _geometry.Width.Value = Width;
            _geometry.Height.Value = Height;
            _geometry.CornerStyle.Value = CornerStyle;
            _geometry.CornerSize.Value = CornerSize;
            ReconcileOwnedGeometry(_geometry, context);
        }
    }
}
