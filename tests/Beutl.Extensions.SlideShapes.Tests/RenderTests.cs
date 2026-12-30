using Beutl.Composition;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Shapes;
using Beutl.Graphics;
using Beutl.Graphics.Shapes;
using Beutl.Media;

namespace Beutl.Extensions.SlideShapes.Tests;

// Renders the shapes through Beutl's own scene pipeline on a 1920x1080 scene with nothing below them. A shape is
// centred on the frame by default, so its box spans the centre (960, 540) plus or minus half its size.
public class RenderTests
{
    private static Bitmap Render(Drawable drawable)
    {
        return HeadlessScene.Render(HeadlessScene.Create(drawable), TimeSpan.Zero);
    }

    private static bool IsDrawn(Bitmap frame, float x, float y)
        => HeadlessScene.IsDrawn(HeadlessScene.GetPixel(frame, (int)MathF.Round(x), (int)MathF.Round(y)));

    [Test]
    public void AShapeIsCenteredOnItsBox()
    {
        var diamond = new BasicShape();
        diamond.Kind.Value = BasicShapeKind.Diamond;

        using Bitmap frame = Render(diamond);

        Assert.That(IsDrawn(frame, 960, 540), Is.True);
        Assert.That(IsDrawn(frame, 960 - 95, 540), Is.True);
        Assert.That(IsDrawn(frame, 960 + 94, 540), Is.True);
        Assert.That(IsDrawn(frame, 960, 540 - 95), Is.True);
        Assert.That(IsDrawn(frame, 960 - 106, 540), Is.False);
        Assert.That(IsDrawn(frame, 960 + 106, 540), Is.False);
        Assert.That(IsDrawn(frame, 960, 540 + 106), Is.False);
        // The corners of the box lie outside the diamond.
        Assert.That(IsDrawn(frame, 960 - 90, 540 - 90), Is.False);
    }

    [Test]
    public void APenWidensTheBoxOnEverySide()
    {
        var rectangle = new CornerRectShape();
        var pen = new Pen();
        pen.Thickness.Value = 20;
        pen.Brush.Value = new SolidColorBrush(Colors.Red);
        rectangle.Pen.Value = pen;

        using Bitmap frame = Render(rectangle);

        // The 300x200 box is outlined 10 px outside its edges, on both sides alike.
        Assert.That(IsDrawn(frame, 960 - 150 - 6, 540), Is.True);
        Assert.That(IsDrawn(frame, 960 - 150 - 14, 540), Is.False);
        Assert.That(IsDrawn(frame, 960 + 150 + 5, 540), Is.True);
        Assert.That(IsDrawn(frame, 960 + 150 + 13, 540), Is.False);
    }

    [Test]
    public void TheHolesOfANoSymbolStayClear()
    {
        var sign = new BasicShape();
        sign.Kind.Value = BasicShapeKind.NoSymbol;
        sign.Width.Value = 400;
        sign.Height.Value = 400;

        using Bitmap frame = Render(sign);
        HeadlessScene.SaveForInspection(frame, "no-symbol.png");

        Assert.That(IsDrawn(frame, 960, 540), Is.True, "the bar");
        Assert.That(IsDrawn(frame, 960, 540 - 180), Is.True, "the ring");
        Assert.That(IsDrawn(frame, 960 + 60, 540 - 60), Is.False, "the hole above the bar");
        Assert.That(IsDrawn(frame, 960 - 60, 540 + 60), Is.False, "the hole below the bar");
    }

    [Test]
    public void ACalloutKeepsItsBodyWhereItWasWhateverItsTail()
    {
        var callout = new CalloutShape();
        callout.TailTip.Value = new Point(-60, 300);

        using Bitmap frame = Render(callout);
        HeadlessScene.SaveForInspection(frame, "callout-long-tail.png");

        // The 320x200 body stays centred while the tail reaches out of its box.
        Assert.That(IsDrawn(frame, 960 - 160 + 4, 540), Is.True);
        Assert.That(IsDrawn(frame, 960 - 160 - 4, 540), Is.False);
        Assert.That(IsDrawn(frame, 960 + 160 - 4, 540), Is.True);
        Assert.That(IsDrawn(frame, 960 + 160 + 4, 540), Is.False);
        Assert.That(IsDrawn(frame, 912, 781), Is.True, "60 px short of the tip, on the middle of the tail");
        Assert.That(IsDrawn(frame, 960 + 100, 540 + 200), Is.False, "beside the tail");
    }

    [Test]
    public void ALineArrowRunsBetweenItsPointsFromTheCenterOfTheFrame()
    {
        var arrow = new LineArrowShape();
        arrow.StartPoint.Value = new Point(-300, -100);
        arrow.EndPoint.Value = new Point(300, 100);

        using Bitmap frame = Render(arrow);

        Assert.That(IsDrawn(frame, 960 - 150, 540 - 50), Is.True);
        Assert.That(IsDrawn(frame, 960 + 150, 540 + 50), Is.True);
        Assert.That(IsDrawn(frame, 1246, 635), Is.True, "the head, 15 px short of its tip");
        Assert.That(IsDrawn(frame, 960, 400), Is.False);
        Assert.That(IsDrawn(frame, 960 - 320, 540 - 100), Is.False, "before the start");
    }

    // Beutl puts the line of a gradient on the preview where the outline of a shape is, moved by its pen alone.
    [Test]
    public void TheOutlineOfALineArrowIsWhereItIsDrawn()
    {
        var arrow = new LineArrowShape();
        arrow.StartPoint.Value = new Point(-100, -50);
        arrow.EndPoint.Value = new Point(300, 150);

        using var resource = (Shape.Resource)arrow.ToResource(CompositionContext.Default);
        Rect outline = resource.GetGeometry()!.Bounds;
        using Bitmap frame = Render(arrow);

        // The box is centred on the frame, and its right and bottom halves reach as far as the head.
        float left = 960 - outline.Right / 2;
        float top = 540 - outline.Bottom / 2;
        Assert.That(outline.Left, Is.GreaterThan(0));
        Assert.That(FindDrawnBounds(frame), Is.EqualTo(new[] { left + outline.Left, top + outline.Top, left + outline.Right, top + outline.Bottom }).Within(2));
    }

    private static float[] FindDrawnBounds(Bitmap frame)
    {
        int left = frame.Width, top = frame.Height, right = 0, bottom = 0;
        for (int y = 0; y < frame.Height; y++)
        {
            for (int x = 0; x < frame.Width; x++)
            {
                if (!HeadlessScene.IsDrawn(HeadlessScene.GetPixel(frame, x, y))) continue;

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x + 1);
                bottom = Math.Max(bottom, y + 1);
            }
        }

        return [left, top, right, bottom];
    }

    [Test]
    public void AProgressRingShowsOnlyItsSweep()
    {
        var ring = new ArcShape();
        ring.Kind.Value = ArcKind.BlockArc;
        ring.Width.Value = 400;
        ring.Height.Value = 400;
        ring.SweepAngle.Value = 90;

        using Bitmap frame = Render(ring);

        // The band runs from 150 to 200 px out, clockwise from 12 o'clock to 3 o'clock.
        float mid = 175 * MathF.Sqrt(0.5f);
        Assert.That(IsDrawn(frame, 960 + mid, 540 - mid), Is.True, "half past one");
        Assert.That(IsDrawn(frame, 960 + mid, 540 + mid), Is.False, "half past four");
        Assert.That(IsDrawn(frame, 960 - mid, 540 - mid), Is.False, "half past ten");
        Assert.That(IsDrawn(frame, 960, 540), Is.False, "the middle");
    }
}
