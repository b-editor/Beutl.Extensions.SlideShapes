using System.ComponentModel.DataAnnotations;
using Beutl.Engine;
using Beutl.Extensions.SlideShapes.Paths;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Media;
using SkiaSharp;

namespace Beutl.Extensions.SlideShapes.Geometries;

public enum FlowchartKind
{
    [Display(Name = nameof(Strings.FlowchartKind_Process), ResourceType = typeof(Strings))]
    Process,

    [Display(Name = nameof(Strings.FlowchartKind_AlternateProcess), ResourceType = typeof(Strings))]
    AlternateProcess,

    [Display(Name = nameof(Strings.FlowchartKind_Decision), ResourceType = typeof(Strings))]
    Decision,

    [Display(Name = nameof(Strings.FlowchartKind_Data), ResourceType = typeof(Strings))]
    Data,

    [Display(Name = nameof(Strings.FlowchartKind_PredefinedProcess), ResourceType = typeof(Strings))]
    PredefinedProcess,

    [Display(Name = nameof(Strings.FlowchartKind_InternalStorage), ResourceType = typeof(Strings))]
    InternalStorage,

    [Display(Name = nameof(Strings.FlowchartKind_Document), ResourceType = typeof(Strings))]
    Document,

    [Display(Name = nameof(Strings.FlowchartKind_MultiDocument), ResourceType = typeof(Strings))]
    MultiDocument,

    [Display(Name = nameof(Strings.FlowchartKind_Terminator), ResourceType = typeof(Strings))]
    Terminator,

    [Display(Name = nameof(Strings.FlowchartKind_Preparation), ResourceType = typeof(Strings))]
    Preparation,

    [Display(Name = nameof(Strings.FlowchartKind_ManualInput), ResourceType = typeof(Strings))]
    ManualInput,

    [Display(Name = nameof(Strings.FlowchartKind_ManualOperation), ResourceType = typeof(Strings))]
    ManualOperation,

    [Display(Name = nameof(Strings.FlowchartKind_Connector), ResourceType = typeof(Strings))]
    Connector,

    [Display(Name = nameof(Strings.FlowchartKind_OffPageConnector), ResourceType = typeof(Strings))]
    OffPageConnector,

    [Display(Name = nameof(Strings.FlowchartKind_Card), ResourceType = typeof(Strings))]
    Card,

    [Display(Name = nameof(Strings.FlowchartKind_PunchedTape), ResourceType = typeof(Strings))]
    PunchedTape,

    [Display(Name = nameof(Strings.FlowchartKind_SummingJunction), ResourceType = typeof(Strings))]
    SummingJunction,

    [Display(Name = nameof(Strings.FlowchartKind_Or), ResourceType = typeof(Strings))]
    Or,

    [Display(Name = nameof(Strings.FlowchartKind_Collate), ResourceType = typeof(Strings))]
    Collate,

    [Display(Name = nameof(Strings.FlowchartKind_Sort), ResourceType = typeof(Strings))]
    Sort,

    [Display(Name = nameof(Strings.FlowchartKind_Extract), ResourceType = typeof(Strings))]
    Extract,

    [Display(Name = nameof(Strings.FlowchartKind_Merge), ResourceType = typeof(Strings))]
    Merge,

    [Display(Name = nameof(Strings.FlowchartKind_StoredData), ResourceType = typeof(Strings))]
    StoredData,

    [Display(Name = nameof(Strings.FlowchartKind_Delay), ResourceType = typeof(Strings))]
    Delay,

    [Display(Name = nameof(Strings.FlowchartKind_SequentialAccessStorage), ResourceType = typeof(Strings))]
    SequentialAccessStorage,

    [Display(Name = nameof(Strings.FlowchartKind_MagneticDisk), ResourceType = typeof(Strings))]
    MagneticDisk,

    [Display(Name = nameof(Strings.FlowchartKind_DirectAccessStorage), ResourceType = typeof(Strings))]
    DirectAccessStorage,

    [Display(Name = nameof(Strings.FlowchartKind_Display), ResourceType = typeof(Strings))]
    Display,
}

[Display(Name = nameof(Strings.FlowchartShape), ResourceType = typeof(Strings))]
public sealed partial class FlowchartGeometry : Geometry
{
    public FlowchartGeometry()
    {
        ScanProperties<FlowchartGeometry>();
    }

    [Display(Name = nameof(Strings.Width), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    [CombinedEditor(nameof(Height), Name = nameof(Strings.Size), ResourceType = typeof(Strings))]
    public IExpressionProperty<float> Width { get; } = Property.CreateAnimatable<float>(240);

    [Display(Name = nameof(Strings.Height), ResourceType = typeof(Strings))]
    [Range(0, float.MaxValue)]
    public IExpressionProperty<float> Height { get; } = Property.CreateAnimatable<float>(160);

    [Display(Name = nameof(Strings.Kind), ResourceType = typeof(Strings))]
    public IExpressionProperty<FlowchartKind> Kind { get; } = Property.CreateAnimatable(FlowchartKind.Process);

    internal static SKPath Build(float width, float height, FlowchartKind kind)
    {
        float w = PathKit.Extent(width);
        float h = PathKit.Extent(height);
        var box = new SKRect(0, 0, w, h);

        if (kind == FlowchartKind.MultiDocument)
            return MultiDocument(w, h);

        using var path = new SKPathBuilder();
        switch (kind)
        {
            case FlowchartKind.Process:
                PathKit.AddRect(path, box);
                break;

            case FlowchartKind.AlternateProcess:
            {
                float radius = Math.Min(w, h) / 6;
                path.AddRoundRect(box, radius, radius, SKPathDirection.Clockwise);
                break;
            }

            case FlowchartKind.Decision:
                PathKit.AddPolygon(path, new(w / 2, 0), new(w, h / 2), new(w / 2, h), new(0, h / 2));
                break;

            case FlowchartKind.Data:
                PathKit.AddPolygon(path, new(w / 5, 0), new(w, 0), new(w * 4 / 5, h), new(0, h));
                break;

            case FlowchartKind.PredefinedProcess:
                PathKit.AddRect(path, box);
                PathKit.AddPolyline(path, new(w / 8, 0), new(w / 8, h));
                PathKit.AddPolyline(path, new(w * 7 / 8, 0), new(w * 7 / 8, h));
                break;

            case FlowchartKind.InternalStorage:
                PathKit.AddRect(path, box);
                PathKit.AddPolyline(path, new(w / 8, 0), new(w / 8, h));
                PathKit.AddPolyline(path, new(0, h / 8), new(w, h / 8));
                break;

            case FlowchartKind.Document:
                AddDocument(path, 0, 0, w, h);
                break;

            case FlowchartKind.Terminator:
                path.AddRoundRect(box, Math.Min(w * 0.161f, w / 2), h / 2, SKPathDirection.Clockwise);
                break;

            case FlowchartKind.Preparation:
                PathKit.AddPolygon(path,
                    new(w / 5, 0), new(w * 4 / 5, 0), new(w, h / 2), new(w * 4 / 5, h), new(w / 5, h), new(0, h / 2));
                break;

            case FlowchartKind.ManualInput:
                PathKit.AddPolygon(path, new(0, h / 5), new(w, 0), new(w, h), new(0, h));
                break;

            case FlowchartKind.ManualOperation:
                PathKit.AddPolygon(path, new(0, 0), new(w, 0), new(w * 4 / 5, h), new(w / 5, h));
                break;

            case FlowchartKind.Connector:
                PathKit.AddOval(path, box);
                break;

            case FlowchartKind.OffPageConnector:
                PathKit.AddPolygon(path, new(0, 0), new(w, 0), new(w, h * 0.8f), new(w / 2, h), new(0, h * 0.8f));
                break;

            case FlowchartKind.Card:
                PathKit.AddPolygon(path, new(w / 5, 0), new(w, 0), new(w, h), new(0, h), new(0, h / 5));
                break;

            case FlowchartKind.PunchedTape:
            {
                // Both edges are the same wave of two half ellipses, so the tape looks cut from a strip.
                float ry = h / 10;
                path.MoveTo(0, ry);
                PathKit.ArcTo(path, PathKit.Oval(w / 4, ry, w / 4, ry), 180, -180);
                PathKit.ArcTo(path, PathKit.Oval(w * 3 / 4, ry, w / 4, ry), 180, 180);
                path.LineTo(w, h - ry);
                PathKit.ArcTo(path, PathKit.Oval(w * 3 / 4, h - ry, w / 4, ry), 0, -180);
                PathKit.ArcTo(path, PathKit.Oval(w / 4, h - ry, w / 4, ry), 0, 180);
                path.Close();
                break;
            }

            case FlowchartKind.SummingJunction:
            {
                PathKit.AddOval(path, box);
                SKPoint a = PathKit.OnEllipse(w / 2, h / 2, w / 2, h / 2, 225);
                SKPoint b = PathKit.OnEllipse(w / 2, h / 2, w / 2, h / 2, 45);
                SKPoint c = PathKit.OnEllipse(w / 2, h / 2, w / 2, h / 2, 315);
                SKPoint d = PathKit.OnEllipse(w / 2, h / 2, w / 2, h / 2, 135);
                PathKit.AddPolyline(path, a, b);
                PathKit.AddPolyline(path, c, d);
                break;
            }

            case FlowchartKind.Or:
                PathKit.AddOval(path, box);
                PathKit.AddPolyline(path, new(w / 2, 0), new(w / 2, h));
                PathKit.AddPolyline(path, new(0, h / 2), new(w, h / 2));
                break;

            case FlowchartKind.Collate:
                // Two triangles that meet at the centre.
                PathKit.AddPolygon(path, new(0, 0), new(w, 0), new(w / 2, h / 2));
                PathKit.AddPolygon(path, new(w / 2, h / 2), new(w, h), new(0, h));
                break;

            case FlowchartKind.Sort:
                PathKit.AddPolygon(path, new(w / 2, 0), new(w, h / 2), new(w / 2, h), new(0, h / 2));
                PathKit.AddPolyline(path, new(0, h / 2), new(w, h / 2));
                break;

            case FlowchartKind.Extract:
                PathKit.AddPolygon(path, new(w / 2, 0), new(w, h), new(0, h));
                break;

            case FlowchartKind.Merge:
                PathKit.AddPolygon(path, new(0, 0), new(w, 0), new(w / 2, h));
                break;

            case FlowchartKind.StoredData:
            {
                float rx = w / 6;
                path.MoveTo(rx, 0);
                path.LineTo(w, 0);
                PathKit.ArcTo(path, PathKit.Oval(w, h / 2, rx, h / 2), 270, -180);
                path.LineTo(rx, h);
                PathKit.ArcTo(path, PathKit.Oval(rx, h / 2, rx, h / 2), 90, 180);
                path.Close();
                break;
            }

            case FlowchartKind.Delay:
                path.MoveTo(0, 0);
                path.LineTo(w / 2, 0);
                PathKit.ArcTo(path, PathKit.Oval(w / 2, h / 2, w / 2, h / 2), 270, 180);
                path.LineTo(0, h);
                path.Close();
                break;

            case FlowchartKind.SequentialAccessStorage:
            {
                // A reel of tape: a circle whose tape runs off along the bottom.
                SKPoint corner = PathKit.OnEllipse(w / 2, h / 2, w / 2, h / 2, 45);
                path.MoveTo(w / 2, h);
                PathKit.ArcTo(path, box, 90, 315);
                path.LineTo(w, corner.Y);
                path.LineTo(w, h);
                path.Close();
                break;
            }

            case FlowchartKind.MagneticDisk:
            {
                float e = h / 3;
                var top = new SKRect(0, 0, w, e);
                path.MoveTo(0, e / 2);
                PathKit.ArcTo(path, top, 180, 180);
                path.LineTo(w, h - e / 2);
                PathKit.ArcTo(path, new SKRect(0, h - e, w, h), 0, 180);
                path.Close();
                PathKit.AddOval(path, top);
                break;
            }

            case FlowchartKind.DirectAccessStorage:
            {
                // A drum lying on its side, its near end on the right.
                float e = w / 3;
                var end = new SKRect(w - e, 0, w, h);
                path.MoveTo(e / 2, 0);
                path.LineTo(w - e / 2, 0);
                PathKit.ArcTo(path, end, 270, 180);
                path.LineTo(e / 2, h);
                PathKit.ArcTo(path, new SKRect(0, 0, e, h), 90, 180);
                path.Close();
                PathKit.AddOval(path, end);
                break;
            }

            case FlowchartKind.Display:
            {
                float rx = w / 6;
                path.MoveTo(0, h / 2);
                path.LineTo(rx, 0);
                path.LineTo(w - rx, 0);
                PathKit.ArcTo(path, PathKit.Oval(w - rx, h / 2, rx, h / 2), 270, 180);
                path.LineTo(rx, h);
                path.Close();
                break;
            }
        }

        return path.Detach();
    }

    // A sheet whose bottom edge is a wave, in the box at (x, y).
    private static void AddDocument(SKPathBuilder path, float x, float y, float w, float h)
    {
        path.MoveTo(x, y);
        path.LineTo(x + w, y);
        path.LineTo(x + w, y + h * 0.802f);
        path.CubicTo(x + w / 2, y + h * 0.802f, x + w / 2, y + h * 1.1075f, x, y + h * 0.9339f);
        path.Close();
    }

    // Three documents stacked from the back right to the front left. Each keeps the part the ones in front leave
    // showing, so a pen draws every visible edge once.
    private static SKPath MultiDocument(float w, float h)
    {
        float step = Math.Min(w, h) * 0.08f;
        float sheetW = Math.Max(w - step * 2, 0);
        float sheetH = Math.Max(h - step * 2, 0);

        SKPath Sheet(float x, float y)
        {
            using var builder = new SKPathBuilder();
            AddDocument(builder, x, y, sheetW, sheetH);
            return builder.Detach();
        }

        using SKPath back = Sheet(step * 2, 0);
        using SKPath middle = Sheet(step, step);
        using SKPath front = Sheet(0, step * 2);
        using SKPath frontAndMiddle = PathKit.Union(front, middle);
        using SKPath middleShowing = PathKit.Difference(middle, front);
        using SKPath backShowing = PathKit.Difference(back, frontAndMiddle);
        return PathKit.Combine(front, middleShowing, backShowing);
    }

    public partial class Resource
    {
        public override void ApplyTo(IGeometryContext context)
        {
            using SKPath path = Build(Width, Height, Kind);
            PathKit.Emit(path, context);
        }
    }
}
