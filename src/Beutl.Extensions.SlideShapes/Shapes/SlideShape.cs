using Beutl.Composition;
using Beutl.Engine;
using Beutl.Graphics;
using Beutl.Graphics.Rendering;
using Beutl.Graphics.Shapes;
using Beutl.Media;

namespace Beutl.Extensions.SlideShapes.Shapes;

/// <summary>
/// A shape laid out in a box of its own size, as in presentation software: alignment, the transform origin and
/// the editing handles refer to the box even where the outline stays inside it or reaches out of it.
/// </summary>
public abstract partial class SlideShape : Shape
{
    protected SlideShape()
    {
        ScanProperties<SlideShape>();
    }

    /// <summary>How far the pen reaches out of the outline, which moves the content by as much.</summary>
    internal static float GetStrokeOffset(Pen.Resource? pen)
    {
        return pen == null ? 0 : PenHelper.GetRealThickness(pen.StrokeAlignment, pen.Thickness);
    }

    /// <summary>How far the pen reaches out of the outline at <paramref name="time"/>, for editing handles.</summary>
    internal float EvaluateStrokeOffset(MediaTime time)
    {
        var context = new EvaluationContext(time);
        if (Pen.Evaluate(context) is not { } pen) return 0;

        return PenHelper.GetRealThickness(pen.StrokeAlignment.Evaluate(context), pen.Thickness.Evaluate(context));
    }

    public new abstract partial class Resource
    {
        private Geometry.Resource? _ownedGeometry;

        /// <summary>The size of the box the outline is laid out in.</summary>
        protected abstract Size GetBoxSize();

        public override Geometry.Resource? GetGeometry() => _ownedGeometry;

        /// <summary>Reconciles the geometry this shape configures from its own properties.</summary>
        protected void ReconcileOwnedGeometry(Geometry geometry, CompositionContext context)
        {
            bool changed = false;
            ResourceReconciler.ReconcileResource(context, geometry, ref _ownedGeometry, ref changed);
            if (changed)
                Version++;
        }

        protected override Size MeasureCore(Size availableSize)
        {
            Size box = GetBoxSize();
            var size = new Size(Math.Max(PathKitSanitize(box.Width), 0), Math.Max(PathKitSanitize(box.Height), 0));
            return size.Inflate(GetStrokeOffset(Pen));
        }

        protected override void OnDraw(GraphicsContext2D context)
        {
            Geometry.Resource? geometry = GetGeometry();
            if (geometry == null)
                return;

            float offset = GetStrokeOffset(Pen);
            using (context.PushTransform(Matrix.CreateTranslation(offset, offset)))
            {
                context.DrawGeometry(geometry, Fill, Pen);
            }
        }

        partial void PreDispose(bool disposing)
        {
            _ownedGeometry?.Dispose();
            _ownedGeometry = null;
        }

        private static float PathKitSanitize(float value) => float.IsFinite(value) ? value : 0;
    }
}
