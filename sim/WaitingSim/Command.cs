using System.Numerics;

namespace WaitingSim;

/// <summary>
/// One agent's input for one tick. A player's input and an NPC brain both produce this.
/// <see cref="Move"/> is the wanted walking direction on the floor plane, at most 1 long. <see cref="GlancingBack"/>
/// is looking back at the person behind, which is how small talk is listened to. <see cref="LetPast"/> waves the person
/// behind past, from out of the lane with the place held. In a crowd, <see cref="Waving"/> catches the clerk's glance from
/// further away and <see cref="CallOut"/> says "I was here first" to the clerk. <see cref="Phone"/> is looking at the phone,
/// which is looking down: it outranks glancing back.
/// </summary>
public readonly record struct Command(Vector2 Move, bool GlancingBack = false, bool LetPast = false, bool Waving = false, bool CallOut = false, bool Phone = false)
{
    /// <summary>Standing still.</summary>
    public static Command Idle { get; } = new(Vector2.Zero);

    /// <summary>The command the sim acts on: a non-finite move is standing still, a long one is cut to length 1.</summary>
    internal Command Validated()
    {
        if (Phone && GlancingBack)
        {
            return (this with { GlancingBack = false }).Validated();
        }

        if (!float.IsFinite(Move.X) || !float.IsFinite(Move.Y))
        {
            return this with { Move = Vector2.Zero };
        }

        return Move.LengthSquared() > 1f ? this with { Move = Vector2.Normalize(Move) } : this;
    }
}
