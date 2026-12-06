using System.Text.Json;

namespace WaitingSim;

/// <summary>
/// A campaign day as <c>data/days/</c> sets it out: its errands in order, when the clock starts, when everything closes,
/// how long getting from one stop to the next takes, and how many minutes of the day a second in line is worth.
/// </summary>
/// <param name="Title">What the day is called.</param>
/// <param name="StartsAt">The minute of the day the first errand starts, from midnight.</param>
/// <param name="ClosesAt">The minute of the day every counter closes, from midnight.</param>
/// <param name="TravelMinutes">How long getting to the next stop takes.</param>
/// <param name="MinutesPerSecond">How many minutes of the day pass for each second spent in line.</param>
/// <param name="Errands">The stops, in order.</param>
public sealed record DayPlan(string Title, int StartsAt, int ClosesAt, int TravelMinutes, float MinutesPerSecond, IReadOnlyList<Errand> Errands)
{
    /// <summary>The newest day format this sim reads.</summary>
    public const int FormatVersion = 1;

    private const int MinutesPerDay = 24 * 60;

    /// <summary>Reads a day file's text; each errand's level must be one of <paramref name="levels"/>. Problems name the field.</summary>
    public static Parsed<DayPlan> Parse(string json, IReadOnlyCollection<string> levels)
    {
        ArgumentNullException.ThrowIfNull(levels);
        return JsonFile.Read(json, "day", FormatVersion, (root, problems) => Read(root, levels, problems));
    }

    private static DayPlan Read(JsonElement root, IReadOnlyCollection<string> levels, List<string> problems)
    {
        var title = JsonFile.Text(root, "title", problems);
        var startsAt = Minute(root, "startsAt", problems);
        var closesAt = Minute(root, "closesAt", problems);
        if (closesAt <= startsAt && problems.Count == 0)
        {
            problems.Add("closesAt: must be after startsAt");
        }

        var travel = JsonFile.Integer(root, "travelMinutes", problems);
        if (travel < 0)
        {
            problems.Add("travelMinutes: must not be negative");
        }

        var rate = JsonFile.Positive(root, "minutesPerSecond", problems);
        var errands = new List<Errand>();
        var items = JsonFile.Items(root, "errands", problems);
        if (items.Count == 0 && problems.Count == 0)
        {
            problems.Add("errands: a day has at least one");
        }

        for (var i = 0; i < items.Count; i++)
        {
            var path = JsonFile.Invariant($"errands[{i}]");
            var level = JsonFile.Text(items[i], $"{path}.level", problems);
            if (level.Length > 0 && !levels.Contains(level))
            {
                problems.Add($"{path}.level: \"{level}\" is not a level");
            }

            var twist = items[i].ValueKind == JsonValueKind.Object && items[i].TryGetProperty("twist", out _) ? JsonFile.Text(items[i], $"{path}.twist", problems) : (string?)null;
            errands.Add(new(level, twist));
        }

        return new(title, startsAt, closesAt, travel, rate, errands);
    }

    /// <summary>The time of day written <c>"HH:MM"</c> at <paramref name="path"/>, as minutes from midnight, or 0 with a problem.</summary>
    private static int Minute(JsonElement root, string path, List<string> problems)
    {
        var text = JsonFile.Text(root, path, problems);
        if (text.Length == 0)
        {
            return 0;
        }

        if (text.Length == 5 && text[2] == ':' && int.TryParse(text[..2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var hours)
            && int.TryParse(text[3..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var minutes)
            && hours < 24 && minutes < 60)
        {
            return (hours * 60) + minutes;
        }

        problems.Add($"{path}: \"{text}\" is not a time of day written HH:MM");
        return 0;
    }

    /// <summary>A minute of the day as a clock reads it, "09:05".</summary>
    public static string Clock(int minute) =>
        JsonFile.Invariant($"{minute % MinutesPerDay / 60:00}:{minute % 60:00}");
}
