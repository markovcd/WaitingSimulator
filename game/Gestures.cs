using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// The body language each stage shows with the head and arms, read at a glance down a line: a calm agent looks about now
/// and then, a restless one checks their watch, an annoyed one crosses their arms, a confronting one throws up their
/// hands and shakes their head, and a fed-up one reaches out to tap the shoulder ahead. Walking
/// drops every gesture. Time is in ticks and each agent keeps its own phase, so a replay shows the same and a line does
/// not move in step.
/// </summary>
internal static class Gestures
{
    /// <summary>Above this speed, in meters per second, an agent is walking and gestures nothing.</summary>
    public const float StillSpeed = 0.05f;

    private static readonly Bend Watch = new(0.55f, 0.05f, 1.35f, 0.75f);
    private static readonly Bend Crossed = new(0.3f, 0.12f, 1.7f, 1.05f);
    private static readonly Bend Reach = new(1.25f, 0.05f, 0.25f, 0f);
    private static readonly Bend Shrug = new(0.35f, 0.45f, 1.1f, -0.45f);

    /// <summary>The gesture of agent <paramref name="agent"/> showing <paramref name="stage"/> at <paramref name="tick"/>, moving at <paramref name="speed"/>.</summary>
    public static Gesture Of(Stage? stage, int agent, float tick, float speed)
    {
        if (speed > StillSpeed)
        {
            return Gesture.None;
        }

        var seconds = (tick / TickRate.PerSecond) + (agent * 3.1f);
        return stage switch
        {
            Stage.Restless => CheckWatch(seconds),
            Stage.Annoyed => new(0f, -0.05f, Crossed, Crossed),
            Stage.Confronting => Throwing(seconds),
            Stage.FedUp => Tapping(seconds),
            _ => new(0.4f * Swell(seconds, every: 12f, lasts: 2.5f) * MathF.Sin(MathF.Tau * 0.4f * seconds), 0f, Bend.Hanging, Bend.Hanging),
        };
    }

    /// <summary>A rise to a peak and back over a span, 0 outside it: how every gesture eases in and out.</summary>
    public static float Swell(float seconds, float every, float lasts)
    {
        var into = seconds % every;
        return into >= lasts ? 0f : MathF.Sin(MathF.PI * MathF.Min(1f, into / lasts * 2f) / 2f) * MathF.Sin(MathF.PI * MathF.Min(1f, (lasts - into) / lasts * 2f) / 2f);
    }

    private static Gesture CheckWatch(float seconds)
    {
        var weight = Swell(seconds, every: 7f, lasts: 1.8f);
        return new(0.25f * weight, -0.4f * weight, Watch.Times(weight), Bend.Hanging);
    }

    private static Gesture Tapping(float seconds)
    {
        var weight = Swell(seconds, every: 2.5f, lasts: 1.2f);
        return new(0f, -0.08f, Bend.Blend(Crossed, Reach, weight), Crossed);
    }

    private static Gesture Throwing(float seconds)
    {
        var weight = Swell(seconds, every: 3f, lasts: 1.4f);
        return new(0.3f * weight * MathF.Sin(MathF.Tau * 2.5f * seconds), 0.1f * weight, Shrug.Times(weight), Shrug.Times(weight));
    }
}
