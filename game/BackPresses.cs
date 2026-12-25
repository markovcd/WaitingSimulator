namespace WaitingSimulator.Game;

/// <summary>
/// Whether a press of Android's back button or a back swipe leaves the level for the menu. The swipe starts at the
/// screen's edge, where the walking thumb is, so in a running level it takes a second press soon after the first.
/// </summary>
internal sealed class BackPresses
{
    /// <summary>How long after the first press a second one leaves, in seconds.</summary>
    public const double AgainSeconds = 2.0;

    /// <summary>What the first press says.</summary>
    public const string Again = "BACK AGAIN FOR THE MENU";

    private double? last;

    /// <summary>Whether a press at <paramref name="now"/>, in seconds, leaves the level, which has <paramref name="ended"/> or not.</summary>
    public bool Leaves(double now, bool ended)
    {
        var again = last is { } before && now - before <= AgainSeconds;
        last = now;
        return ended || again;
    }
}
