using Beutl.Extensibility;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Extensions.SlideShapes.Shapes;
using Beutl.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Beutl.Extensions.SlideShapes;

[Export]
public sealed class SlideShapesExtension : Extension
{
    public const string LibraryGroupId = "Beutl.Extensions.SlideShapes";

    public override string Name => "SlideShapes";

    public override string DisplayName => Strings.ExtensionDisplayName;

    public override void Load(IExtensionContext context)
    {
        base.Load(context);
        LibraryService library = context.Services.GetRequiredService<LibraryService>();

        // BindDrawable also binds the EngineObject format, which the timeline requires to accept a drop. BindGeometry
        // offers the outline wherever a geometry is chosen, such as a geometry shape, text on a path or a path to
        // follow.
        library.RegisterGroup(Strings.LibraryGroup, Strings.LibraryGroup_Description, LibraryGroupId, group => group
            .AddMultiple(Strings.BasicShape, Strings.BasicShape_LibraryDescription, m => m
                .BindDrawable<BasicShape>()
                .BindGeometry<BasicShapeGeometry>())
            .AddMultiple(Strings.CornerRectShape, Strings.CornerRectShape_LibraryDescription, m => m
                .BindDrawable<CornerRectShape>()
                .BindGeometry<CornerRectGeometry>())
            .AddMultiple(Strings.PolygonShape, Strings.PolygonShape_LibraryDescription, m => m
                .BindDrawable<PolygonShape>()
                .BindGeometry<PolygonGeometry>())
            .AddMultiple(Strings.StarShape, Strings.StarShape_LibraryDescription, m => m
                .BindDrawable<StarShape>()
                .BindGeometry<StarGeometry>())
            .AddMultiple(Strings.ArcShape, Strings.ArcShape_LibraryDescription, m => m
                .BindDrawable<ArcShape>()
                .BindGeometry<ArcGeometry>())
            .AddMultiple(Strings.BlockArrowShape, Strings.BlockArrowShape_LibraryDescription, m => m
                .BindDrawable<BlockArrowShape>()
                .BindGeometry<BlockArrowGeometry>())
            .AddMultiple(Strings.LineArrowShape, Strings.LineArrowShape_LibraryDescription, m => m
                .BindDrawable<LineArrowShape>()
                .BindGeometry<LineArrowGeometry>())
            .AddMultiple(Strings.CalloutShape, Strings.CalloutShape_LibraryDescription, m => m
                .BindDrawable<CalloutShape>()
                .BindGeometry<CalloutGeometry>())
            .AddMultiple(Strings.EquationShape, Strings.EquationShape_LibraryDescription, m => m
                .BindDrawable<EquationShape>()
                .BindGeometry<EquationGeometry>())
            .AddMultiple(Strings.FlowchartShape, Strings.FlowchartShape_LibraryDescription, m => m
                .BindDrawable<FlowchartShape>()
                .BindGeometry<FlowchartGeometry>())
            .AddMultiple(Strings.BracketShape, Strings.BracketShape_LibraryDescription, m => m
                .BindDrawable<BracketShape>()
                .BindGeometry<BracketGeometry>())
        );
    }
}
