namespace WaitingSim;

/// <summary>
/// A campaign day in progress: which errand is next, what the clock says, and the points earned so far. Each stop's time
/// in line moves the clock on, and so does getting to the next one, so a bad morning pushes the rest of the day later.
/// Failing a stop sends the player to the back of the same line with the time lost. An errand with a twist turns the
/// player away the first time they are served there. Once the clock passes closing, the day is over.
/// </summary>
/// <param name="Plan">The day's plan.</param>
/// <param name="Errand">The index of the errand being run.</param>
/// <param name="Clock">The minute of the day it is now.</param>
/// <param name="Points">The points of every stop served so far.</param>
/// <param name="Twisted">The errands whose twist has been said.</param>
/// <param name="Next">What happened after the last stop; null before the first.</param>
public sealed record Day(DayPlan Plan, int Errand, int Clock, int Points, IReadOnlySet<int> Twisted, DayNext? Next)
{
    /// <summary>The morning of <paramref name="plan"/>, at its first errand.</summary>
    public static Day Start(DayPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new(plan, 0, plan.StartsAt, 0, new HashSet<int>(), null);
    }

    /// <summary>How a stop ended for <paramref name="player"/>: served at the counter, or kicked out or turned away.</summary>
    public static StopOutcome Outcome(AgentSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return player is { ReachedCounterAt: not null, KickedOutAt: null, TurnedAwayAt: null } ? StopOutcome.Served : StopOutcome.Failed;
    }

    /// <summary>Whether the day is over: every errand done, or closed.</summary>
    public bool Over => Next is DayNext.Done or DayNext.Closed;

    /// <summary>The errand being run; past the last once the day is done.</summary>
    public Errand Current => Plan.Errands[Math.Min(Errand, Plan.Errands.Count - 1)];

    /// <summary>
    /// The day after the current stop ended in <paramref name="outcome"/> after <paramref name="ticks"/> in line, worth
    /// <paramref name="points"/> if served. A stop that ends after closing counts as closed, whatever happened in it.
    /// </summary>
    public Day After(StopOutcome outcome, long ticks, int points)
    {
        if (Over)
        {
            throw new InvalidOperationException("The day is over; there is no stop after it.");
        }

        var clock = Clock + (int)MathF.Ceiling(ticks / (float)TickRate.PerSecond * Plan.MinutesPerSecond);
        if (clock > Plan.ClosesAt)
        {
            return this with { Clock = clock, Next = DayNext.Closed };
        }

        if (outcome == StopOutcome.Failed)
        {
            return this with { Clock = clock, Next = DayNext.Again };
        }

        if (Current.Twist is not null && !Twisted.Contains(Errand))
        {
            return this with { Clock = clock, Twisted = new HashSet<int>(Twisted) { Errand }, Next = DayNext.Twisted };
        }

        var errand = Errand + 1;
        if (errand == Plan.Errands.Count)
        {
            return this with { Errand = errand, Clock = clock, Points = Points + points, Next = DayNext.Done };
        }

        clock += Plan.TravelMinutes;
        return clock > Plan.ClosesAt
            ? this with { Errand = errand, Clock = clock, Points = Points + points, Next = DayNext.Closed }
            : this with { Errand = errand, Clock = clock, Points = Points + points, Next = DayNext.NextErrand };
    }
}
