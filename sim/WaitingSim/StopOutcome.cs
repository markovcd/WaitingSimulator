namespace WaitingSim;

/// <summary>How a stop of a campaign day ended for the player.</summary>
public enum StopOutcome
{
    /// <summary>Reached the counter and was served.</summary>
    Served,

    /// <summary>Pushed past by the person behind, or turned away without a ticket: back of the line, and the time is gone.</summary>
    Failed,
}
