using System.Globalization;
using System.Text;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>What the result screen adds in the campaign: the clock, what the day does next, the day's points once it is over, and how to go on.</summary>
internal static class DayScreen
{
    /// <summary>What the player is told as a stop starts: the time, the errand, and when everything closes.</summary>
    public static string Heading(Day day, Func<string, string> title)
    {
        ArgumentNullException.ThrowIfNull(day);
        ArgumentNullException.ThrowIfNull(title);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{DayPlan.Clock(day.Clock)}  ERRAND {day.Errand + 1} OF {day.Plan.Errands.Count}: {title(day.Current.Level).ToUpperInvariant()}. CLOSES {DayPlan.Clock(day.Plan.ClosesAt)}.");
    }

    /// <summary>The day's lines after a stop; <paramref name="title"/> names a level, and <paramref name="best"/> is the day's best before this one.</summary>
    public static string Text(Day day, Func<string, string> title, int? best)
    {
        ArgumentNullException.ThrowIfNull(day);
        ArgumentNullException.ThrowIfNull(title);
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"\n{day.Plan.Title.ToUpperInvariant(),-24}{DayPlan.Clock(day.Clock)}\n");
        text.Append(day.Next switch
        {
            DayNext.Again => $"BACK OF THE LINE: {title(day.Current.Level).ToUpperInvariant()}\n",
            DayNext.Twisted => $"BACK OF THE LINE: {title(day.Current.Level).ToUpperInvariant()}\n",
            DayNext.NextErrand => string.Create(CultureInfo.InvariantCulture, $"NEXT: {title(day.Current.Level).ToUpperInvariant()} ({day.Plan.TravelMinutes} MIN AWAY)\n"),
            DayNext.Closed => "EVERYTHING IS CLOSED. COME BACK TOMORROW.\n",
            DayNext.Done => "ALL ERRANDS DONE.\n",
            _ => "",
        });
        if (day.Over)
        {
            text.Append(CultureInfo.InvariantCulture, $"{"DAY'S POINTS",-24}{day.Points,5}\n");
            if (day.Next == DayNext.Done)
            {
                text.Append(day.Points > best || best is null ? "NEW BEST\n" : string.Create(CultureInfo.InvariantCulture, $"{"BEST",-24}{best,5}\n"));
            }
        }

        text.Append(day.Over ? "\nR OR START: BACK TO THE MENU" : "\nR OR START: GO ON    ESC: GIVE UP THE DAY");
        return text.ToString();
    }
}
