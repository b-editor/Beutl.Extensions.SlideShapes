using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Graphics;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Tests;

// The outlines are built from the evaluated values alone, so they are tested without rendering.
public class GeometryTests
{
    private static int Contours(SKPath path)
    {
        int count = 0;
        using SKPath.RawIterator iterator = path.CreateRawIterator();
        Span<SKPoint> points = stackalloc SKPoint[4];
        SKPathVerb verb;
        while ((verb = iterator.Next(points)) != SKPathVerb.Done)
        {
            if (verb == SKPathVerb.Move)
                count++;
        }

        return count;
    }

    private static void AssertFillsBox(SKPath path, float width, float height, string because, float tolerance = 1)
    {
        SKRect bounds = path.TightBounds;
        Assert.That(bounds.Left, Is.EqualTo(0).Within(tolerance), because);
        Assert.That(bounds.Top, Is.EqualTo(0).Within(tolerance), because);
        Assert.That(bounds.Right, Is.EqualTo(width).Within(tolerance), because);
        Assert.That(bounds.Bottom, Is.EqualTo(height).Within(tolerance), because);
    }

    private static void AssertStaysInBox(SKPath path, float width, float height, string because, float tolerance = 0.5f)
    {
        SKRect bounds = path.TightBounds;
        Assert.That(path.IsEmpty, Is.False, because);
        Assert.That(bounds.Left, Is.GreaterThanOrEqualTo(-tolerance), because);
        Assert.That(bounds.Top, Is.GreaterThanOrEqualTo(-tolerance), because);
        Assert.That(bounds.Right, Is.LessThanOrEqualTo(width + tolerance), because);
        Assert.That(bounds.Bottom, Is.LessThanOrEqualTo(height + tolerance), because);
    }

    [Test]
    public void EveryBasicShapeFillsItsBox()
    {
        foreach (BasicShapeKind kind in Enum.GetValues<BasicShapeKind>())
        {
            using SKPath path = BasicShapeGeometry.Build(160, 160, kind, 50);
            AssertFillsBox(path, 160, 160, kind.ToString());
        }
    }

    [Test]
    public void EveryBlockArrowFillsItsBox()
    {
        foreach (BlockArrowKind kind in Enum.GetValues<BlockArrowKind>())
        {
            using SKPath path = BlockArrowGeometry.Build(300, 160, kind, 50, 50, 100);
            AssertFillsBox(path, 300, 160, kind.ToString());
        }
    }

    [Test]
    public void TheHeadsOfAQuadArrowLeaveRoomBetweenThem()
    {
        using SKPath path = BlockArrowGeometry.Build(220, 220, BlockArrowKind.Quad, 50, 100, 100);
        SKPoint[] points = path.Points;

        // The outline goes from the left tip round the top left corner of the left head to the left corner of the
        // up head. Were they to touch, the room between the arms would close into a hole.
        SKPoint leftHead = points[1];
        SKPoint upHead = points[5];
        Assert.That(leftHead.X, Is.LessThan(upHead.X));
        Assert.That(upHead.Y, Is.LessThan(leftHead.Y));
    }

    [Test]
    public void ACrossedRingKeepsItsHoles()
    {
        using SKPath path = BasicShapeGeometry.Build(160, 160, BasicShapeKind.NoSymbol, 50);

        // The outer edge and the two halves of the hole either side of the bar.
        Assert.That(Contours(path), Is.EqualTo(3));
        Assert.That(path.Contains(80, 80), Is.True, "the middle of the bar");
        Assert.That(path.Contains(80, 5), Is.True, "the ring");
        Assert.That(path.Contains(105, 55), Is.False, "the hole above the bar");
        Assert.That(path.Contains(55, 105), Is.False, "the hole below the bar");
    }

    [Test]
    public void ADonutKeepsItsHole()
    {
        using SKPath path = BasicShapeGeometry.Build(160, 160, BasicShapeKind.Donut, 50);

        Assert.That(path.Contains(80, 80), Is.False);
        Assert.That(path.Contains(80, 10), Is.True);
    }

    [Test]
    public void ACheckMarkIsOneOutline()
    {
        // The stroker overlaps itself where the strokes meet; a pen would draw that loop.
        using SKPath path = BasicShapeGeometry.Build(160, 160, BasicShapeKind.CheckMark, 50);

        Assert.That(Contours(path), Is.EqualTo(1));
    }

    [Test]
    public void ACalloutTailReachesItsTip()
    {
        using SKPath path = CalloutGeometry.Build(320, 200, CalloutKind.RoundedRectangle, new Point(-60, 170), 48, 32);
        SKRect bounds = path.TightBounds;

        Assert.That(Contours(path), Is.EqualTo(1), "the tail and the body make one outline");
        Assert.That(bounds.Bottom, Is.EqualTo(270).Within(0.5));
        Assert.That(bounds.Left, Is.EqualTo(0).Within(0.5));
        Assert.That(bounds.Right, Is.EqualTo(320).Within(0.5));
    }

    [Test]
    public void ATipInsideTheBodyDrawsNoTail()
    {
        using SKPath path = CalloutGeometry.Build(320, 200, CalloutKind.Ellipse, new Point(20, 10), 48, 32);

        AssertFillsBox(path, 320, 200, "the body alone");
    }

    [Test]
    public void AThoughtBubbleTrailsOffInSeparatePuffs()
    {
        using SKPath path = CalloutGeometry.Build(300, 180, CalloutKind.Cloud, new Point(-70, 160), 48, 32);

        // The last puff sits on the tip, and reaches a little below it where the trail runs at a slant.
        Assert.That(Contours(path), Is.EqualTo(4), "the cloud and three puffs");
        Assert.That(path.TightBounds.Bottom, Is.EqualTo(250).Within(1.5));
    }

    [Test]
    public void APieCoversItsSweepClockwiseFromTwelve()
    {
        using SKPath clockwise = ArcGeometry.Build(200, 200, ArcKind.Pie, 0, 90, 25, false);
        Assert.That(clockwise.Contains(150, 50), Is.True);
        Assert.That(clockwise.Contains(50, 50), Is.False);
        Assert.That(clockwise.Contains(50, 150), Is.False);

        using SKPath counterclockwise = ArcGeometry.Build(200, 200, ArcKind.Pie, 0, -90, 25, false);
        Assert.That(counterclockwise.Contains(50, 50), Is.True);
        Assert.That(counterclockwise.Contains(150, 50), Is.False);
    }

    [Test]
    public void AWholeBlockArcIsARing()
    {
        using SKPath path = ArcGeometry.Build(200, 200, ArcKind.BlockArc, 0, 360, 25, false);

        Assert.That(Contours(path), Is.EqualTo(2));
        Assert.That(path.Contains(100, 100), Is.False);
        Assert.That(path.Contains(100, 10), Is.True);
    }

    [Test]
    public void RoundedEndsBulgePastTheEndsOfTheBand()
    {
        using SKPath square = ArcGeometry.Build(200, 200, ArcKind.BlockArc, 0, 90, 25, false);
        using SKPath rounded = ArcGeometry.Build(200, 200, ArcKind.BlockArc, 0, 90, 25, true);

        // The band starts at 12 o'clock, so its start is the line x = 100 until a cap rounds it off to the left.
        Assert.That(square.TightBounds.Left, Is.EqualTo(100).Within(0.5));
        Assert.That(rounded.TightBounds.Left, Is.EqualTo(100 - 12.5f).Within(0.5));
    }

    [Test]
    public void ACircularArrowFitsItsHeadInItsBox()
    {
        foreach (float sweep in new[] { 270f, -270f, 90f })
        {
            using SKPath path = ArcGeometry.Build(200, 200, ArcKind.CircularArrow, 0, sweep, 25, false);
            AssertStaysInBox(path, 200, 200, $"sweep {sweep}");
        }
    }

    [Test]
    public void AStarHasTwoCornersForEachPoint()
    {
        using SKPath path = StarGeometry.Build(200, 200, 7, 50, 0, 0, 0, 0, true);

        Assert.That(path.PointCount, Is.EqualTo(14));
    }

    [Test]
    public void TheSeedDecidesTheShapeOfABurst()
    {
        using SKPath a = StarGeometry.Build(200, 200, 12, 60, 0, 0, 70, 3, true);
        using SKPath same = StarGeometry.Build(200, 200, 12, 60, 0, 0, 70, 3, true);
        using SKPath other = StarGeometry.Build(200, 200, 12, 60, 0, 0, 70, 4, true);

        Assert.That(a.Points, Is.EqualTo(same.Points));
        Assert.That(a.Points, Is.Not.EqualTo(other.Points));
    }

    [Test]
    public void ARegularPolygonKeepsItsShapeInAWideBox()
    {
        using SKPath regular = PolygonGeometry.Build(300, 150, 6, 0, 0, true);
        SKRect bounds = regular.TightBounds;
        Assert.That(bounds.Height, Is.EqualTo(150).Within(0.5));
        Assert.That(bounds.Width, Is.EqualTo(150 * MathF.Sqrt(3) / 2).Within(0.5));
        Assert.That(bounds.MidX, Is.EqualTo(150).Within(0.5));

        using SKPath stretched = PolygonGeometry.Build(300, 150, 6, 0, 0, false);
        AssertFillsBox(stretched, 300, 150, "a stretched hexagon");
    }

    [Test]
    public void EachCornerTakesItsOwnSize()
    {
        using SKPath snipped = CornerRectGeometry.Build(300, 200, CornerStyle.Snip, new CornerRadius(0, 40, 0, 0));
        Assert.That(snipped.Contains(297, 3), Is.False, "the snipped top right corner");
        Assert.That(snipped.Contains(3, 3), Is.True, "the square top left corner");
        Assert.That(snipped.Contains(297, 197), Is.True, "the square bottom right corner");

        using SKPath scooped = CornerRectGeometry.Build(300, 200, CornerStyle.Scoop, new CornerRadius(40));
        Assert.That(scooped.Contains(10, 10), Is.False, "inside the scoop");
        Assert.That(scooped.Contains(45, 45), Is.True, "past the scoop");
    }

    [Test]
    public void EquationSignsStayInTheirBox()
    {
        foreach (EquationKind kind in Enum.GetValues<EquationKind>())
        {
            using SKPath path = EquationGeometry.Build(200, 200, kind, 23.5f);
            AssertStaysInBox(path, 200, 200, kind.ToString());
        }
    }

    [Test]
    public void BracketsAreStrokesInsideTheirBox()
    {
        foreach (BracketKind kind in Enum.GetValues<BracketKind>())
        {
            bool pair = kind is BracketKind.BracketPair or BracketKind.BracePair;
            float width = pair ? 300 : 80;
            using SKPath path = BracketGeometry.Build(width, 200, kind, 10, 8);
            AssertStaysInBox(path, width, 200, kind.ToString());
            Assert.That(Contours(path), Is.EqualTo(pair ? 2 : 1), kind.ToString());
        }
    }

    [Test]
    public void EveryFlowchartSymbolStaysInItsBox()
    {
        foreach (FlowchartKind kind in Enum.GetValues<FlowchartKind>())
        {
            using SKPath path = FlowchartGeometry.Build(240, 160, kind);
            AssertStaysInBox(path, 240, 160, kind.ToString());
        }
    }

    [Test]
    public void ALineArrowRunsFromItsStartToTheTipOfItsHead()
    {
        using SKPath path = LineArrowGeometry.Build(new Point(-200, 0), new Point(200, 0), 0, 12,
            ArrowHeadStyle.None, ArrowHeadStyle.Triangle, 350, false);
        SKRect bounds = path.TightBounds;

        Assert.That(Contours(path), Is.EqualTo(1), "the line and its head make one outline");
        Assert.That(bounds.Left, Is.EqualTo(-200).Within(0.5));
        Assert.That(bounds.Right, Is.EqualTo(200).Within(0.5));
        Assert.That(bounds.Top, Is.EqualTo(-21).Within(0.5), "a head three and a half lines wide");
    }

    [Test]
    public void EveryHeadJoinsTheLineAlongACurve()
    {
        foreach (ArrowHeadStyle style in Enum.GetValues<ArrowHeadStyle>())
        {
            using SKPath path = LineArrowGeometry.Build(new Point(-110, 40), new Point(110, -40), -40, 10, style,
                style, 350, false);
            Assert.That(Contours(path), Is.EqualTo(1), style.ToString());
        }
    }
}
