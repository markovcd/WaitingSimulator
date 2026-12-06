using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>The campaign day being played, if one is: which day file it is and where it has got to. It outlives the scenes of its stops.</summary>
internal static class Campaign
{
    /// <summary>The day file played, without <c>.json</c>.</summary>
    public const string DayName = "errands";

    /// <summary>The day in progress; null in arcade.</summary>
    public static Day? Running { get; private set; }

    /// <summary>Reads <c>days/<see cref="DayName"/>.json</c> in <paramref name="folder"/>; the plan, or the problems naming the file and field.</summary>
    public static Parsed<DayPlan> Plan(string folder)
    {
        var problems = new List<string>();
        var plan = GameData.Read(Path.Combine(folder, "days", DayName + ".json"), json => DayPlan.Parse(json, Levels.All(folder)), problems);
        return new(plan, problems);
    }

    /// <summary>Starts <paramref name="plan"/> in the morning; returns the level of its first errand.</summary>
    public static string Start(DayPlan plan)
    {
        Running = Day.Start(plan);
        return Running.Current.Level;
    }

    /// <summary>Moves the day on past a stop that ended in <paramref name="outcome"/>; returns the day as it stands after it.</summary>
    public static Day Finish(StopOutcome outcome, long ticks, int points)
    {
        Running = (Running ?? throw new InvalidOperationException("No day is running.")).After(outcome, ticks, points);
        return Running;
    }

    /// <summary>Ends the day, finished or given up; the game is in arcade again.</summary>
    public static void Stop() => Running = null;
}
