using System.Globalization;

namespace WaitingSimulator.Game;

/// <summary>The title menu's entries: the campaign day, every level for arcade with the best on this difficulty, the difficulty, and quit.</summary>
internal static class MenuItems
{
    public const string Day = "day";
    public const string LevelPrefix = "level:";
    public const string Difficulty = "difficulty";
    public const string Quit = "quit";

    private const int Column = 26;

    /// <summary>The menu for <paramref name="levels"/> (each a name and title), <paramref name="dayTitle"/> if a day can be played, <paramref name="bests"/> and <paramref name="difficulty"/>.</summary>
    public static IReadOnlyList<MenuItem> For(IReadOnlyList<(string Name, string Title)> levels, string? dayTitle, Bests bests, Game.Difficulty difficulty)
    {
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(bests);
        var items = new List<MenuItem>();
        if (dayTitle is not null)
        {
            items.Add(new(Day, Entry($"CAMPAIGN: {dayTitle.ToUpperInvariant()}", bests.Of(Campaign.DayName, difficulty))));
        }

        items.AddRange(levels.Select(level => new MenuItem(LevelPrefix + level.Name, Entry($"ARCADE: {level.Title.ToUpperInvariant()}", bests.Of(level.Name, difficulty)))));
        items.Add(new(Difficulty, $"DIFFICULTY: {Difficulties.Name(difficulty).ToUpperInvariant()}"));
        items.Add(new(Quit, "QUIT"));
        return items;
    }

    private static string Entry(string label, Best? best) =>
        best is null ? label : string.Create(CultureInfo.InvariantCulture, $"{label.PadRight(Column)}BEST {best.Points,5} {best.Stamp}");
}
