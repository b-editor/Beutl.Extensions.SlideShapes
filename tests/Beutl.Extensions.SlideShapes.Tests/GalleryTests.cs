using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Shapes;
using Beutl.Graphics;
using Beutl.Graphics.Shapes;
using Beutl.Graphics.Transformation;
using Beutl.Media;
using Beutl.ProjectSystem;

namespace Beutl.Extensions.SlideShapes.Tests;

// Renders every kind of shape in a grid, for a human to look at. The images are saved in bin/Debug/net11.0/rendered/.
[Category("Gallery")]
public class GalleryTests
{
    private static readonly Color s_background = Color.FromArgb(255, 244, 246, 250);
    private static readonly Color s_fill = Color.FromArgb(255, 74, 144, 226);
    private static readonly Color s_outline = Color.FromArgb(255, 27, 42, 65);

    // Lays the shapes out in a grid of the given number of columns, each in the middle of its cell, and saves them.
    private static void Save(string name, int columns, params Shape[] shapes)
    {
        int rows = (shapes.Length + columns - 1) / columns;
        float cellWidth = 1920f / columns;
        float cellHeight = 1080f / rows;
        for (int i = 0; i < shapes.Length; i++)
        {
            Shape shape = shapes[i];
            shape.Fill.Value = new SolidColorBrush(s_fill);
            var pen = new Pen();
            pen.Thickness.Value = 3;
            pen.Brush.Value = new SolidColorBrush(s_outline);
            shape.Pen.Value = pen;
            shape.Transform.Value = new TranslateTransform(
                (i % columns + 0.5f) * cellWidth - 960,
                (i / columns + 0.5f) * cellHeight - 540);
        }

        Scene scene = HeadlessScene.Create([HeadlessScene.Background(s_background), .. shapes]);
        using Bitmap frame = HeadlessScene.Render(scene, TimeSpan.Zero);
        HeadlessScene.SaveForInspection(frame, name);
    }

    private static T Make<T>(Action<T> setup) where T : Shape, new()
    {
        var shape = new T();
        setup(shape);
        return shape;
    }

    [Test]
    public void BasicShapes()
    {
        Save("basic.png", 9, Enum.GetValues<BasicShapeKind>()
            .Select(kind => (Shape)Make<BasicShape>(s =>
            {
                s.Kind.Value = kind;
                s.Width.Value = 160;
                s.Height.Value = 160;
            }))
            .ToArray());
    }

    [Test]
    public void BlockArrows()
    {
        Save("block-arrows.png", 6, Enum.GetValues<BlockArrowKind>()
            .Select(kind => (Shape)Make<BlockArrowShape>(s =>
            {
                s.Kind.Value = kind;
                (float width, float height) = kind switch
                {
                    BlockArrowKind.Up or BlockArrowKind.Down or BlockArrowKind.UpDown => (130f, 220f),
                    BlockArrowKind.Quad or BlockArrowKind.LeftRightUp => (220f, 220f),
                    _ => (260f, 130f),
                };
                s.Width.Value = width;
                s.Height.Value = height;
            }))
            .ToArray());
    }

    [Test]
    public void CalloutsAndCorners()
    {
        Shape[] callouts = Enum.GetValues<CalloutKind>()
            .Select(kind => (Shape)Make<CalloutShape>(s =>
            {
                s.Kind.Value = kind;
                s.Width.Value = 300;
                s.Height.Value = 180;
                s.TailTip.Value = new Point(-70, 160);
            }))
            .ToArray();
        Shape[] corners = Enum.GetValues<CornerStyle>()
            .Select(style => (Shape)Make<CornerRectShape>(s => s.CornerStyle.Value = style))
            .ToArray();
        Save("callouts-and-corners.png", 4, [.. callouts, .. corners]);
    }

    [Test]
    public void ArcsPolygonsAndStars()
    {
        Shape[] arcs = Enum.GetValues<ArcKind>()
            .Select(kind => (Shape)Make<ArcShape>(s =>
            {
                s.Kind.Value = kind;
                s.Width.Value = 170;
                s.Height.Value = 170;
            }))
            .ToArray();
        Save("arcs-polygons-stars.png", 6,
        [
            .. arcs,
            Make<ArcShape>(s =>
            {
                s.Kind.Value = ArcKind.BlockArc;
                s.RoundedEnds.Value = true;
                s.StartAngle.Value = 20;
                s.SweepAngle.Value = 250;
            }),
            Make<ArcShape>(s =>
            {
                s.Kind.Value = ArcKind.BlockArc;
                s.SweepAngle.Value = 360;
                s.Thickness.Value = 30;
            }),
            Make<PolygonShape>(s => s.Sides.Value = 3),
            Make<PolygonShape>(s =>
            {
                s.Sides.Value = 5;
                s.CornerRadius.Value = 16;
            }),
            Make<PolygonShape>(s => s.Rotation.Value = 30),
            Make<PolygonShape>(s => s.Sides.Value = 8),
            Make<StarShape>(_ => { }),
            Make<StarShape>(s =>
            {
                s.Points.Value = 6;
                s.InnerRadius.Value = 57.7f;
            }),
            Make<StarShape>(s =>
            {
                s.Points.Value = 8;
                s.InnerRadius.Value = 60;
                s.CornerRadius.Value = 10;
            }),
            Make<StarShape>(s =>
            {
                s.Points.Value = 12;
                s.InnerRadius.Value = 62;
                s.Irregularity.Value = 70;
                s.Seed.Value = 3;
                s.Width.Value = 220;
                s.Height.Value = 170;
                s.KeepAspectRatio.Value = false;
            }),
            Make<StarShape>(s =>
            {
                s.Points.Value = 4;
                s.InnerRadius.Value = 25;
            }),
            Make<StarShape>(s =>
            {
                s.Points.Value = 24;
                s.InnerRadius.Value = 80;
            }),
        ]);
    }

    [Test]
    public void Flowchart()
    {
        Save("flowchart.png", 7, Enum.GetValues<FlowchartKind>()
            .Select(kind => (Shape)Make<FlowchartShape>(s =>
            {
                s.Kind.Value = kind;
                s.Width.Value = 200;
                s.Height.Value = 130;
            }))
            .ToArray());
    }

    [Test]
    public void EquationsBracketsAndLines()
    {
        Shape[] equations = Enum.GetValues<EquationKind>()
            .Select(kind => (Shape)Make<EquationShape>(s =>
            {
                s.Kind.Value = kind;
                s.Width.Value = 170;
                s.Height.Value = 170;
            }))
            .ToArray();
        Shape[] brackets = Enum.GetValues<BracketKind>()
            .Select(kind => (Shape)Make<BracketShape>(s =>
            {
                s.Kind.Value = kind;
                s.Width.Value = kind is BracketKind.BracketPair or BracketKind.BracePair ? 220 : 70;
            }))
            .ToArray();
        (ArrowHeadStyle Start, ArrowHeadStyle End, float Curvature)[] lines =
        [
            (ArrowHeadStyle.None, ArrowHeadStyle.Triangle, 0), (ArrowHeadStyle.Stealth, ArrowHeadStyle.Stealth, 30),
            (ArrowHeadStyle.Circle, ArrowHeadStyle.Open, -40), (ArrowHeadStyle.Square, ArrowHeadStyle.Diamond, 60),
            (ArrowHeadStyle.None, ArrowHeadStyle.None, 0), (ArrowHeadStyle.Triangle, ArrowHeadStyle.Triangle, -100),
        ];
        Shape[] arrows = lines
            .Select(line => (Shape)Make<LineArrowShape>(s =>
            {
                s.StartPoint.Value = new Point(-110, 40);
                s.EndPoint.Value = new Point(110, -40);
                s.StartHead.Value = line.Start;
                s.EndHead.Value = line.End;
                s.Curvature.Value = line.Curvature;
                s.Thickness.Value = 10;
                s.RoundCaps.Value = line.End == ArrowHeadStyle.None;
            }))
            .ToArray();
        Save("equations-brackets-lines.png", 6, [.. equations, .. brackets, .. arrows]);
    }
}
