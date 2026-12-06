namespace WaitingSim;

/// <summary>What a campaign day does after a stop.</summary>
public enum DayNext
{
    /// <summary>On to the next errand.</summary>
    NextErrand,

    /// <summary>The same errand again: the player failed there and starts at the back.</summary>
    Again,

    /// <summary>The same errand again: served, the clerk said the twist instead.</summary>
    Twisted,

    /// <summary>Everything closed before the day's errands were done.</summary>
    Closed,

    /// <summary>Every errand is done.</summary>
    Done,
}
