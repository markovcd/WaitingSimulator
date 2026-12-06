namespace WaitingSimulator.Game;

/// <summary>
/// How one arm is held, in radians on top of its walking swing: <paramref name="Raise"/> lifts it forward at the shoulder,
/// <paramref name="Out"/> away from the body, <paramref name="Elbow"/> bends the forearm forward and <paramref name="Fold"/>
/// turns the bent forearm across the body.
/// </summary>
internal readonly record struct Bend(float Raise, float Out, float Elbow, float Fold)
{
    /// <summary>Hanging at the side.</summary>
    public static Bend Hanging { get; }

    /// <summary>This bend <paramref name="weight"/> of the way from hanging.</summary>
    public Bend Times(float weight) => new(Raise * weight, Out * weight, Elbow * weight, Fold * weight);

    /// <summary>The bend from <paramref name="from"/> <paramref name="weight"/> of the way to <paramref name="to"/>.</summary>
    public static Bend Blend(Bend from, Bend to, float weight) => from.Times(1f - weight) + to.Times(weight);

    /// <summary>Two bends added.</summary>
    public static Bend operator +(Bend a, Bend b) => new(a.Raise + b.Raise, a.Out + b.Out, a.Elbow + b.Elbow, a.Fold + b.Fold);
}
