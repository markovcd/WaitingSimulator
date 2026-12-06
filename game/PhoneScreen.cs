using System.Globalization;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// What the player's phone shows while it is up: the newest unread message, or, with none, an endless feed that changes
/// every few seconds. Each message is picked by how many have been read, so a replay shows the same.
/// </summary>
internal static class PhoneScreen
{
    /// <summary>How long one feed item stays up.</summary>
    private const int FeedTicks = 3 * TickRate.PerSecond;

    private static readonly string[] Messages =
    [
        "MOM: did you get the stamps",
        "BANK: Your card ending 0042 was used at POST OFFICE.",
        "GROUP CHAT (14): ok but who's bringing chairs",
        "UNKNOWN: Your parcel is waiting. Click here",
        "BOSS: quick question",
        "MOM: call me when you're out",
        "GYM: We miss you! 3 weeks since your last visit.",
        "GROUP CHAT (31): lol",
        "DENTIST: Reminder: your appointment is TODAY.",
        "BOSS: never mind",
        "MOM: also bread",
        "DELIVERY: We tried to deliver your parcel. Nobody was home.",
    ];

    private static readonly string[] Feed =
    [
        "10 QUEUES YOU WON'T BELIEVE ARE REAL",
        "LOCAL MAN WAITS. MORE AT 11.",
        "THIS CAT HAS NEVER STOOD IN LINE",
        "OPINION: THE BACK OF THE LINE IS UNDERRATED",
        "WEATHER: OVERCAST, AS EXPECTED",
        "SCIENTISTS CONFIRM WAITING TAKES TIME",
        "YOU HAVE REACHED THE END OF YOUR FEED. KEEP SCROLLING.",
    ];

    /// <summary>The phone's screen for <paramref name="player"/> at <paramref name="tick"/>.</summary>
    public static string Text(AgentSnapshot player, long tick)
    {
        ArgumentNullException.ThrowIfNull(player);
        var clock = string.Create(CultureInfo.InvariantCulture, $"{9 + (tick / TickRate.PerSecond / 3600 % 12):0}:{tick / TickRate.PerSecond / 60 % 60:00}");
        if (player.Unread > 0)
        {
            var message = Messages[player.Tally.MessagesRead % Messages.Length];
            return string.Create(CultureInfo.InvariantCulture, $"{clock}\n\n{player.Unread} UNREAD\n\n{message}\n\nREADING...");
        }

        return $"{clock}\n\nNO NEW MESSAGES\n\n{Feed[(int)(tick / FeedTicks % Feed.Length)]}";
    }
}
