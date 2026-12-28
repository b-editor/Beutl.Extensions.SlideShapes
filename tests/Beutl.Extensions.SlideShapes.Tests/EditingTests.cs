using System.Text.Json.Nodes;
using Beutl.Animation;
using Beutl.Animation.Easings;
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

    private static readonly Easing[] s_easingsThatCannotBeCut =
        [new HoldEasing(), new CubicEaseInOut(), new SpringEasing(1, 50, 5)];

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

    [TestCase("start")]
    [TestCase("end")]
    public void AnArcHandleThatAddsAKeyFrameLeavesTheRestOfTheMovement(string id)
    {
        var pie = new ArcShape();
        KeyFrameAnimation<float> start = Animate(pie.StartAngle, 0, 90, new SplineEasing(0.42f, 0, 0.58f, 1));
        KeyFrameAnimation<float> sweep = Animate(pie.SweepAngle, 90, 270, new SplineEasing(0.1f, 0.9f, 0.3f, 1));
        HeadlessScene.Create(pie);
        float[] startBefore = Sample(start);
        float[] sweepBefore = Sample(sweep);

        DragAwayAndBack(pie, id, MediaTime.FromSeconds(1.5));

        Assert.That(start.KeyFrames, Has.Count.EqualTo(id == "start" ? 3 : 2));
        Assert.That(sweep.KeyFrames, Has.Count.EqualTo(3));
        Assert.That(Sample(start), Is.EqualTo(startBefore).Within(0.5));
        Assert.That(Sample(sweep), Is.EqualTo(sweepBefore).Within(0.5));
    }

    [Test]
    public void TheBendHandleThatAddsAKeyFrameLeavesTheRestOfTheMovement()
    {
        var arrow = new LineArrowShape();
        KeyFrameAnimation<float> bend = Animate(arrow.Curvature, -50, 50, new SplineEasing(0.42f, 0, 0.58f, 1));
        HeadlessScene.Create(arrow);
        float[] before = Sample(bend);

        DragAwayAndBack(arrow, "bend", MediaTime.FromSeconds(1.5));

        Assert.That(bend.KeyFrames, Has.Count.EqualTo(3));
        Assert.That(Sample(bend), Is.EqualTo(before).Within(0.5));
    }

    // One part of a steep S cannot be a spline easing, so the movement stays only about as it was.
    [TestCase(0.87f, 0.13f, 5)]
    [TestCase(1, 0, 22)]
    public void ASteepSplineCanBeCutOnEveryFrame(float x1, float x2, float tolerance)
    {
        for (int frame = 31; frame < 90; frame++)
        {
            var arrow = new LineArrowShape();
            KeyFrameAnimation<float> bend = Animate(arrow.Curvature, -50, 50, new SplineEasing(x1, 0, x2, 1));
            HeadlessScene.Create(arrow);
            float[] before = Sample(bend);

            DragAwayAndBack(arrow, "bend", MediaTime.FromFrames(frame, new Rational(30)));

            Assert.That(bend.KeyFrames, Has.Count.EqualTo(3));
            Assert.That(Sample(bend), Is.EqualTo(before).Within(tolerance), $"Cut on frame {frame}");
        }
    }

    [TestCaseSource(nameof(s_easingsThatCannotBeCut))]
    public void BothPartsOfAnEasingThatCannotBeCutMoveAsTheWholeDid(Easing easing)
    {
        var arrow = new LineArrowShape();
        KeyFrameAnimation<float> bend = Animate(arrow.Curvature, -50, 50, easing);
        HeadlessScene.Create(arrow);

        DragAwayAndBack(arrow, "bend", MediaTime.FromSeconds(1.5));

        Assert.That(bend.KeyFrames, Has.Count.EqualTo(3));
        Easing added = bend.KeyFrames[1].Easing.Value;
        Assert.That(added.ValuesEqual(easing), Is.True);
        Assert.That(bend.KeyFrames[2].Easing.Value, Is.SameAs(easing));
        // One with parameters is a copy, so that editing one part leaves the other alone.
        if (easing.ParameterNames.Count > 0)
            Assert.That(added, Is.Not.SameAs(easing));
    }

    [TestCase(0.5, 0)]
    [TestCase(3.5, 2)]
    public void AKeyFrameAddedOutsideTheOthersLeavesTheirEasings(double seconds, int index)
    {
        var arrow = new LineArrowShape();
        var easing = new SplineEasing(0.42f, 0, 0.58f, 1);
        KeyFrameAnimation<float> bend = Animate(arrow.Curvature, -50, 50, easing);
        HeadlessScene.Create(arrow);
        IKeyFrame[] others = bend.KeyFrames.ToArray();

        DragAwayAndBack(arrow, "bend", MediaTime.FromSeconds(seconds));

        Assert.That(bend.KeyFrames, Has.Count.EqualTo(3));
        Assert.That(bend.KeyFrames[index].Easing.Value.ValuesEqual(new SplineEasing()), Is.True);
        Assert.That(others.Select(key => key.Easing.Value), Is.All.SameAs(easing));
    }

    [Test]
    public void TheMoveThatAddsAKeyFrameRedrawsThePreview()
    {
        var arrow = new LineArrowShape();
        Animate(arrow.Curvature, -50, 50, new LinearEasing());
        Scene scene = HeadlessScene.Create(arrow);
        int edits = 0;
        scene.Edited += (_, _) => edits++;

        arrow.BeginEditingHandleDrag("bend", new EditingHandleQuery(MediaTime.FromSeconds(1.5)))(new Point(200, 121));

        // The host draws the frame again on every edit of the scene.
        Assert.That(edits, Is.Positive);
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

    // Moves the property from one value to the other between 1 and 3 seconds.
    private static KeyFrameAnimation<float> Animate(IExpressionProperty<float> property, float from, float to, Easing easing)
    {
        var animation = new KeyFrameAnimation<float>();
        foreach ((double seconds, float value) in new[] { (1.0, from), (3.0, to) })
        {
            animation.KeyFrames.Add(new KeyFrame<float>
            {
                KeyTime = { Value = MediaTime.FromSeconds(seconds) },
                Value = { Value = value },
                Easing = { Value = easing },
            });
        }

        property.SetKeyFrameAnimation(animation);
        return animation;
    }

    // Adds a keyframe with the value the property has at that time anyway.
    private static void DragAwayAndBack(IEditingHandleProvider shape, string id, MediaTime time)
    {
        var query = new EditingHandleQuery(time);
        Point position = shape.GetEditingHandles(query).Single(handle => handle.Id == id).Position;
        Action<Point> drag = shape.BeginEditingHandleDrag(id, query);

        drag(new Point(position.X + 20, position.Y + 30));
        drag(position);
    }

    // What the animation makes on each frame of the first four seconds.
    private static float[] Sample(KeyFrameAnimation<float> animation)
    {
        var rate = new Rational(30);
        return Enumerable.Range(0, 121).Select(frame => animation.Interpolate(MediaTime.FromFrames(frame, rate))).ToArray();
    }
}
