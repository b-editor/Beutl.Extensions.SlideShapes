using System.Text.Json.Nodes;
using Beutl.Animation;
using Beutl.Engine;
using Beutl.Extensibility;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Shapes;
using Beutl.Graphics;
using Beutl.Media;
using Beutl.ProjectSystem;
using Beutl.Serialization;
using Beutl.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Beutl.Extensions.SlideShapes.Tests;

public class EditingTests
{
    private static readonly EditingHandleQuery s_atStart = new(MediaTime.Zero);

    internal static readonly Type[] ShapeTypes =
    [
        typeof(BasicShape), typeof(CornerRectShape), typeof(PolygonShape), typeof(StarShape), typeof(ArcShape),
        typeof(BlockArrowShape), typeof(LineArrowShape), typeof(CalloutShape), typeof(EquationShape),
        typeof(FlowchartShape), typeof(BracketShape),
    ];

    internal static readonly Type[] GeometryTypes =
    [
        typeof(BasicShapeGeometry), typeof(CornerRectGeometry), typeof(PolygonGeometry), typeof(StarGeometry),
        typeof(ArcGeometry), typeof(BlockArrowGeometry), typeof(LineArrowGeometry), typeof(CalloutGeometry),
        typeof(EquationGeometry), typeof(FlowchartGeometry), typeof(BracketGeometry),
    ];

    [Test]
    public void TheTailHandleSitsOnTheTipAndEditsIt()
    {
        var callout = new CalloutShape();

        EditingHandle handle = callout.GetEditingHandles(s_atStart).Single();

        // The tip is given from the centre of the 320x200 bubble.
        Assert.That(handle.Position, Is.EqualTo(new Point(100, 270)));
        Assert.That(handle.Property, Is.SameAs(callout.TailTip));
    }

    [Test]
    public void HandlesMoveWithThePen()
    {
        var callout = new CalloutShape();
        var pen = new Pen();
        pen.Thickness.Value = 8;
        callout.Pen.Value = pen;

        // A centred pen reaches out half its thickness, and the shape is drawn that much further in.
        Assert.That(callout.GetEditingHandles(s_atStart).Single().Position, Is.EqualTo(new Point(104, 274)));
    }

    [Test]
    public void TheArcHandlesSitOnItsEnds()
    {
        var pie = new ArcShape();

        EditingHandle[] handles = pie.GetEditingHandles(s_atStart).ToArray();

        // The default pie runs clockwise from 12 o'clock to 9 o'clock.
        Assert.That(handles.Select(handle => handle.Id), Is.EqualTo(new[] { "start", "end" }));
        Assert.That(handles[0].Position.X, Is.EqualTo(100).Within(0.01));
        Assert.That(handles[0].Position.Y, Is.EqualTo(0).Within(0.01));
        Assert.That(handles[1].Position.X, Is.EqualTo(0).Within(0.01));
        Assert.That(handles[1].Position.Y, Is.EqualTo(100).Within(0.01));
    }

    [Test]
    public void DraggingTheStartOfAnArcKeepsItsEnd()
    {
        var pie = new ArcShape();
        Action<Point> drag = pie.BeginEditingHandleDrag("start", s_atStart);

        drag(new Point(170.71f, 29.29f));
        drag(new Point(200, 100));

        Assert.That(pie.StartAngle.Value, Is.EqualTo(90).Within(0.01));
        Assert.That(pie.SweepAngle.Value, Is.EqualTo(180).Within(0.01));
    }

    [Test]
    public void DraggingTheEndOfAnArcTurnsItsSweep()
    {
        var pie = new ArcShape();
        Action<Point> drag = pie.BeginEditingHandleDrag("end", s_atStart);

        drag(new Point(100, 200));

        Assert.That(pie.StartAngle.Value, Is.Zero);
        Assert.That(pie.SweepAngle.Value, Is.EqualTo(180).Within(0.01));
    }

    [Test]
    public void TheHandlesOfACircularArrowSitOnItsBand()
    {
        var arrow = new ArcShape();
        arrow.Kind.Value = ArcKind.CircularArrow;

        EditingHandle start = arrow.GetEditingHandles(s_atStart).First();

        // The band shrinks until the head fits the box; the handle sits on its middle line.
        float radius = 100 * ArcGeometry.HandleRadius(ArcKind.CircularArrow, 25);
        Assert.That(radius, Is.LessThan(100 * 0.875f));
        Assert.That(start.Position.X, Is.EqualTo(100).Within(0.01));
        Assert.That(start.Position.Y, Is.EqualTo(100 - radius).Within(0.01));
    }

    [Test]
    public void DraggingAnAnimatedAngleWritesAKeyFrameAtTheDisplayedTime()
    {
        var pie = new ArcShape();
        var animation = new KeyFrameAnimation<float>();
        animation.KeyFrames.Add(new KeyFrame<float> { KeyTime = { Value = MediaTime.Zero }, Value = { Value = 90 } });
        animation.KeyFrames.Add(new KeyFrame<float> { KeyTime = { Value = MediaTime.FromSeconds(2) }, Value = { Value = 270 } });
        pie.SweepAngle.SetKeyFrameAnimation(animation);
        HeadlessScene.Create(pie);
        var query = new EditingHandleQuery(MediaTime.FromSeconds(1));

        Action<Point> drag = pie.BeginEditingHandleDrag("end", query);
        drag(new Point(0, 100));

        KeyFrame<float>[] keyFrames = animation.KeyFrames.OfType<KeyFrame<float>>().ToArray();
        Assert.That(keyFrames.Select(key => key.KeyTime.Value),
            Is.EqualTo(new[] { MediaTime.Zero, MediaTime.FromSeconds(1), MediaTime.FromSeconds(2) }));
        Assert.That(keyFrames[1].Value.Value, Is.EqualTo(270).Within(0.01));
        Assert.That(keyFrames[0].Value.Value, Is.EqualTo(90));
        Assert.That(keyFrames[2].Value.Value, Is.EqualTo(270));
    }

    [Test]
    public void TheEndsOfALineArrowAreHandlesFromItsOrigin()
    {
        var arrow = new LineArrowShape();

        EditingHandle[] handles = arrow.GetEditingHandles(s_atStart).ToArray();

        // The content is drawn shifted so that the origin is in the middle of the box: 200 across and half the head
        // width down.
        Assert.That(handles.Select(handle => handle.Id), Is.EqualTo(new[] { "start", "end", "bend" }));
        Assert.That(handles[0].Position, Is.EqualTo(new Point(0, 21)));
        Assert.That(handles[0].Property, Is.SameAs(arrow.StartPoint));
        Assert.That(handles[1].Position, Is.EqualTo(new Point(400, 21)));
        Assert.That(handles[1].Property, Is.SameAs(arrow.EndPoint));
        Assert.That(handles[2].Position, Is.EqualTo(new Point(200, 21)));
        Assert.That(handles[2].Property, Is.Null);
    }

    [Test]
    public void DraggingTheMiddleOfALineArrowBendsIt()
    {
        var arrow = new LineArrowShape();
        Action<Point> drag = arrow.BeginEditingHandleDrag("bend", s_atStart);

        // Pulling the middle of a 400 long line 100 down bends it by half its length.
        drag(new Point(200, 121));

        Assert.That(arrow.Curvature.Value, Is.EqualTo(50).Within(0.01));
    }

    [Test]
    public void EveryShapeCanBeDroppedOnTheTimelineAndUsedAsAGeometry()
    {
        using var library = new LibraryService();
        using ServiceProvider services = new ServiceCollection().AddSingleton(library).BuildServiceProvider();
        new SlideShapesExtension().Load(new ExtensionContext(services));

        // The timeline only accepts library items that carry the EngineObject format; the Drawable format alone
        // shows in the library but is refused on drop.
        Assert.That(library.GetTypesFromFormat(KnownLibraryItemFormats.EngineObject), Is.SupersetOf(ShapeTypes));
        Assert.That(library.GetTypesFromFormat(KnownLibraryItemFormats.Drawable), Is.SupersetOf(ShapeTypes));
        Assert.That(library.GetTypesFromFormat(KnownLibraryItemFormats.Geometry), Is.SupersetOf(GeometryTypes));
    }

    [Test]
    public void ValuesSurviveSaving()
    {
        var basic = new BasicShape();
        basic.Kind.Value = BasicShapeKind.Heart;
        basic.Adjustment.Value = 30;
        var corners = new CornerRectShape();
        corners.CornerStyle.Value = CornerStyle.Scoop;
        corners.CornerSize.Value = new CornerRadius(1, 2, 3, 4);
        var polygon = new PolygonShape();
        polygon.Sides.Value = 8;
        polygon.KeepAspectRatio.Value = false;
        var star = new StarShape();
        star.Points.Value = 9;
        star.Irregularity.Value = 40;
        star.Seed.Value = 7;
        var arc = new ArcShape();
        arc.Kind.Value = ArcKind.CircularArrow;
        arc.StartAngle.Value = 45;
        arc.SweepAngle.Value = -120;
        arc.RoundedEnds.Value = true;
        var block = new BlockArrowShape();
        block.Kind.Value = BlockArrowKind.Chevron;
        block.HeadLength.Value = 80;
        var line = new LineArrowShape();
        line.StartPoint.Value = new Point(-50, 20);
        line.EndHead.Value = ArrowHeadStyle.Stealth;
        line.Curvature.Value = -35;
        var callout = new CalloutShape();
        callout.Kind.Value = CalloutKind.Cloud;
        callout.TailTip.Value = new Point(10, -300);
        var equation = new EquationShape();
        equation.Kind.Value = EquationKind.NotEqual;
        var flowchart = new FlowchartShape();
        flowchart.Kind.Value = FlowchartKind.Document;
        var bracket = new BracketShape();
        bracket.Kind.Value = BracketKind.RightBrace;
        bracket.Thickness.Value = 4;

        var element = new Element { Length = { Value = MediaTime.FromSeconds(5) } };
        Drawable[] drawables = [basic, corners, polygon, star, arc, block, line, callout, equation, flowchart, bracket];
        foreach (Drawable drawable in drawables)
            element.AddObject(drawable);

        JsonObject json = CoreSerializer.SerializeToJsonObject(element);
        var restored = (Element)CoreSerializer.DeserializeFromJsonObject(json, typeof(Element));
        Drawable[] objects = restored.Objects.OfType<Drawable>().ToArray();

        Assert.That(objects.Select(obj => obj.GetType()), Is.EqualTo(drawables.Select(obj => obj.GetType())));
        Assert.That(((BasicShape)objects[0]).Kind.Value, Is.EqualTo(BasicShapeKind.Heart));
        Assert.That(((BasicShape)objects[0]).Adjustment.Value, Is.EqualTo(30));
        Assert.That(((CornerRectShape)objects[1]).CornerStyle.Value, Is.EqualTo(CornerStyle.Scoop));
        Assert.That(((CornerRectShape)objects[1]).CornerSize.Value, Is.EqualTo(new CornerRadius(1, 2, 3, 4)));
        Assert.That(((PolygonShape)objects[2]).Sides.Value, Is.EqualTo(8));
        Assert.That(((PolygonShape)objects[2]).KeepAspectRatio.Value, Is.False);
        Assert.That(((StarShape)objects[3]).Points.Value, Is.EqualTo(9));
        Assert.That(((StarShape)objects[3]).Irregularity.Value, Is.EqualTo(40));
        Assert.That(((StarShape)objects[3]).Seed.Value, Is.EqualTo(7));
        Assert.That(((ArcShape)objects[4]).Kind.Value, Is.EqualTo(ArcKind.CircularArrow));
        Assert.That(((ArcShape)objects[4]).StartAngle.Value, Is.EqualTo(45));
        Assert.That(((ArcShape)objects[4]).SweepAngle.Value, Is.EqualTo(-120));
        Assert.That(((ArcShape)objects[4]).RoundedEnds.Value, Is.True);
        Assert.That(((BlockArrowShape)objects[5]).Kind.Value, Is.EqualTo(BlockArrowKind.Chevron));
        Assert.That(((BlockArrowShape)objects[5]).HeadLength.Value, Is.EqualTo(80));
        Assert.That(((LineArrowShape)objects[6]).StartPoint.Value, Is.EqualTo(new Point(-50, 20)));
        Assert.That(((LineArrowShape)objects[6]).EndHead.Value, Is.EqualTo(ArrowHeadStyle.Stealth));
        Assert.That(((LineArrowShape)objects[6]).Curvature.Value, Is.EqualTo(-35));
        Assert.That(((CalloutShape)objects[7]).Kind.Value, Is.EqualTo(CalloutKind.Cloud));
        Assert.That(((CalloutShape)objects[7]).TailTip.Value, Is.EqualTo(new Point(10, -300)));
        Assert.That(((EquationShape)objects[8]).Kind.Value, Is.EqualTo(EquationKind.NotEqual));
        Assert.That(((FlowchartShape)objects[9]).Kind.Value, Is.EqualTo(FlowchartKind.Document));
        Assert.That(((BracketShape)objects[10]).Kind.Value, Is.EqualTo(BracketKind.RightBrace));
        Assert.That(((BracketShape)objects[10]).Thickness.Value, Is.EqualTo(4));
        Assert.That(((BasicShape)objects[0]).Fill.Value, Is.InstanceOf<SolidColorBrush>());
    }
}
