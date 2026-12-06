using System.Globalization;
using System.Text;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// The screen shown once the level ends, at the counter, turned away there without a ticket or kicked out of the line:
/// the clerk's line or the push past, the time in line, every mistake counted and, in arcade, the score and its stamp;
/// in a crowd, served or moved out.
/// </summary>
internal static class ResultScreen
{
    /// <summary>What ends an arcade result: how to play the level again, or go back to the menu.</summary>
    public const string Again = "\nR OR START: LINE UP AGAIN    ESC: MENU";

    /// <summary>
    /// The result of <paramref name="player"/>'s run, with its <paramref name="score"/> beside <paramref name="best"/>, the
    /// best before it, if there was one. A <paramref name="twist"/> is what the clerk said instead of serving them.
    /// </summary>
    public static string Text(AgentSnapshot player, Score? score, int? best, string? twist = null)
    {
        ArgumentNullException.ThrowIfNull(player);
        var kicked = player.KickedOutAt is { } kickedAt && !(player.ReachedCounterAt < kickedAt);
        var turned = !kicked && player.TurnedAwayAt is not null;
        if ((kicked ? player.KickedOutAt : turned ? player.TurnedAwayAt : player.ReachedCounterAt) is not { } ended)
        {
            throw new ArgumentException("The player has neither reached the counter nor been kicked out.", nameof(player));
        }

        var tally = player.Tally;
        var text = new StringBuilder();
        text.Append(kicked
            ? "\"EXCUSE ME.\" THE PERSON BEHIND PUSHES PAST YOU.\n\nKICKED OUT\n"
            : string.Create(CultureInfo.InvariantCulture, $"CLERK: \"{twist ?? ClerkLines.For(tally.Worst)}\"\n\n{(turned ? "NO TICKET" : twist is not null ? "QUEUE AGAIN" : "SERVED")}\n"));
        Time(text, "TIME IN LINE", ended);
        Row(text, "BUMPS", tally.Bumps);
        Row(text, "GAPS LEFT OPEN", tally.GapsLeftOpen);
        Row(text, "PLACES LOST", tally.PlacesLost);
        Row(text, "CUTTERS LET IN", tally.CuttersLetIn);
        Row(text, "TIMES FAILED TO CUT IN", tally.MissedCutIns);
        Row(text, "TIMES CUT IN", tally.CutIns);
        if (score is not null)
        {
            Scored(text, score, best);
        }

        return text.ToString();
    }

    /// <summary>The label of a score line.</summary>
    public static string Label(ScoreItem item) => item switch
    {
        ScoreItem.Served => "SERVED",
        ScoreItem.Bumps => "BUMPS",
        ScoreItem.GapsLeftOpen => "GAPS LEFT OPEN",
        ScoreItem.PlacesLost => "PLACES LOST",
        ScoreItem.CuttersLetIn => "CUTTERS LET IN",
        ScoreItem.MissedCutIns => "FAILED CUT INS",
        ScoreItem.CutIns => "CUT INS",
        ScoreItem.ServedAhead => "SERVED AHEAD",
        ScoreItem.FalseClaims => "FALSE CLAIMS",
        ScoreItem.TalksListened => "SMALL TALK LISTENED TO",
        ScoreItem.TalksIgnored => "SMALL TALK IGNORED",
        ScoreItem.PeopleLetPast => "PEOPLE LET PAST",
        ScoreItem.MessagesRead => "MESSAGES READ",
        ScoreItem.PhoneSeconds => "SECONDS ON PHONE",
        _ => throw new ArgumentOutOfRangeException(nameof(item), item, "Every score item has a label."),
    };

    /// <summary>The score's lines, its total and its stamp, under the tally.</summary>
    private static void Scored(StringBuilder text, Score score, int? best)
    {
        text.Append('\n');
        foreach (var line in score.Lines)
        {
            var label = line.Count > 1 ? string.Create(CultureInfo.InvariantCulture, $"{Label(line.Item)} x{line.Count}") : Label(line.Item);
            text.Append(CultureInfo.InvariantCulture, $"{label,-24}{line.Points,5:+0;-0;0}\n");
        }

        text.Append(CultureInfo.InvariantCulture, $"{"SCORE",-24}{score.Points,5}\n");
        text.Append(CultureInfo.InvariantCulture, $"{"STAMP",-24}{score.Stamp}\n");
        text.Append(score.Points > best || (best is null && score.Lines.Count > 0)
            ? "NEW BEST\n"
            : string.Create(CultureInfo.InvariantCulture, $"{"BEST",-24}{best,5}\n"));
    }

    /// <summary>The same for a crowd: served, or moved out by staff someone called on the player, and the crowd's mistakes.</summary>
    public static string CrowdText(AgentSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var movedOut = player.ReachedCounterAt is null;
        if ((player.ReachedCounterAt ?? player.KickedOutAt) is not { } ended)
        {
            throw new ArgumentException("The player has neither been served nor moved out.", nameof(player));
        }

        var tally = player.Tally;
        var text = new StringBuilder();
        text.Append(movedOut
            ? "STAFF: \"I'M GOING TO HAVE TO ASK YOU TO LEAVE.\"\n\nMOVED OUT\n"
            : string.Create(CultureInfo.InvariantCulture, $"CLERK: \"{ClerkLines.For(tally.Worst)}\"\n\nSERVED\n"));
        Time(text, "TIME IN THE CROWD", ended);
        Row(text, "SERVED AHEAD OF SOMEONE", tally.ServedAhead);
        Row(text, "FALSE \"I WAS HERE FIRST\"", tally.FalseClaims);
        text.Append(Again);
        return text.ToString();
    }

    private static void Time(StringBuilder text, string label, long ticks)
    {
        var seconds = ticks / TickRate.PerSecond;
        text.Append(CultureInfo.InvariantCulture, $"{label,-24}{seconds / 60:00}:{seconds % 60:00}\n");
    }

    private static void Row(StringBuilder text, string label, int count) =>
        text.Append(CultureInfo.InvariantCulture, $"{label,-24}{count,5}\n");
}
