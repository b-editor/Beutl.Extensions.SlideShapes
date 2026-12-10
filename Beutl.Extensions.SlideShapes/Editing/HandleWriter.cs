using Beutl.Animation;
using Beutl.Animation.Easings;
using Beutl.Engine;
using Beutl.ProjectSystem;

namespace Beutl.Extensions.SlideShapes.Editing;

/// <summary>Writes a value an editing handle sets, as the host does for a handle bound to a point property.</summary>
internal static class HandleWriter
{
    /// <summary>
    /// Sets <paramref name="property"/> to <paramref name="value"/> at <paramref name="time"/>: the value itself when the
    /// property is not animated, or the keyframe on that frame, added when there is none. A property driven by an
    /// expression is left alone.
    /// </summary>
    public static void Write<T>(EngineObject owner, IExpressionProperty<T> property, T value, MediaTime time)
    {
        if (property.HasExpression) return;

        if (property.GetKeyFrameAnimation() is not { } animation)
        {
            property.Value = value;
            return;
        }

        Rational rate = owner.FindHierarchicalParent<Scene>()?.FrameRate.Value ?? new Rational(30);
        if (rate.Numerator <= 0 || rate.Denominator <= 0) rate = new Rational(30);

        MediaTime keyTime = animation.ToLocal(time).RoundToFrame(rate, MidpointRounding.AwayFromZero);
        foreach (IKeyFrame item in animation.KeyFrames)
        {
            if (item is KeyFrame<T> key
                && key.KeyTime.Value.RoundToFrame(rate, MidpointRounding.AwayFromZero) == keyTime)
            {
                key.Value.Value = value;
                return;
            }
        }

        animation.KeyFrames.Add(new KeyFrame<T>
        {
            Easing = { Value = new SplineEasing() },
            KeyTime = { Value = keyTime },
            Value = { Value = value },
        }, out _);
    }

    /// <summary>The change from <paramref name="from"/> to <paramref name="to"/> in degrees, the short way round.</summary>
    public static float AngleDelta(float from, float to)
    {
        float delta = (to - from) % 360;
        if (delta > 180) delta -= 360;
        if (delta <= -180) delta += 360;
        return delta;
    }
}
