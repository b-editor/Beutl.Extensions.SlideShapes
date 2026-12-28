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

        // Adding a keyframe raises no Edited. Writing its value does, so the preview shows the first move of a drag too.
        AddKeyFrame(animation, keyTime).Value.Value = value;
    }

    /// <summary>
    /// Adds a keyframe with the value the animation makes at <paramref name="keyTime"/>, as the property panel does: a
    /// spline is cut in two there, which leaves the movement as it was. Another easing cannot be cut, so both parts move
    /// as the whole did, and what holds goes on to hold.
    /// </summary>
    private static KeyFrame<T> AddKeyFrame<T>(KeyFrameAnimation<T> animation, MediaTime keyTime)
    {
        (IKeyFrame? previous, IKeyFrame? next) = animation.GetPreviousAndNextKeyFrame(keyTime);
        Easing easing = new SplineEasing();
        SplineEasing? rest = null;
        if (previous is not null && next?.Easing.Value is { } whole)
        {
            if (whole is SplineEasing spline)
            {
                double elapsed = (keyTime - previous.KeyTime.Value).ToSeconds();
                double duration = (next.KeyTime.Value - previous.KeyTime.Value).ToSeconds();
                (easing, rest) = Cut(spline, (float)(elapsed / duration));
            }
            else if (whole is not LinearEasing)
            {
                easing = whole.Copy();
            }
        }

        var key = new KeyFrame<T>
        {
            Easing = { Value = easing },
            KeyTime = { Value = keyTime },
            Value = { Value = animation.Interpolate(keyTime) },
        };
        animation.KeyFrames.Add(key, out _);
        if (rest is not null) next!.Easing.Value = rest;
        return key;
    }

    /// <summary>
    /// Cuts a spline in two. <see cref="SplineEasingHelper.SplitByT"/> throws where one of the parts is no spline, as in a
    /// steep S such as (0.87, 0, 0.13, 1) (b-editor/beutl#6484). The arms of its control points are then shortened bit by
    /// bit, by a fifth at most, until it can be cut.
    /// </summary>
    private static (SplineEasing Left, SplineEasing Right) Cut(SplineEasing spline, float progress)
    {
        for (float arm = 1; ; arm -= 0.02f)
        {
            var shortened = new SplineEasing(
                spline.X1 * arm, spline.Y1 * arm, 1 - (1 - spline.X2) * arm, 1 - (1 - spline.Y2) * arm);
            try
            {
                return SplineEasingHelper.SplitByT(shortened, progress);
            }
            catch (ArgumentException) when (arm > 0.7f)
            {
            }
        }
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
