using System.Globalization;
using System.Text.Json;

namespace WaitingSim.Runner;

/// <summary>
/// <c>day</c>: plays a campaign day with a scripted player bot, stop by stop, as the game would: a failed stop or a twist
/// sends the bot to the back of the same line, and the day ends when its errands are done or everything has closed.
/// Reports each stop and the clock after it, and how the day ended.
/// </summary>
internal static class DayCommand
{
    private const int MaxSeconds = 3600;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        var dataFolder = "data";
        var dayName = "errands";
        var bot = PlayerBot.Attentive;
        var json = false;
        for (var i = 0; i < args.Count; i++)
        {
            var value = i + 1 < args.Count ? args[i + 1] : null;
            switch (args[i])
            {
                case "--data" when value is not null:
                    dataFolder = value;
                    i++;
                    break;
                case "--day" when value is not null && PlayCommand.IsLevelName(value):
                    dayName = value;
                    i++;
                    break;
                case "--bot" when PlayCommand.Bot(value) is { } named:
                    bot = named;
                    i++;
                    break;
                case "--json":
                    json = true;
                    break;
                default:
                    error.WriteLine($"day: {args[i]} is not an option, or its value is missing (--day takes a day file's name, --bot one of {string.Join(", ", Enum.GetNames<PlayerBot>()).ToLowerInvariant()}).");
                    return ExitCode.Usage;
            }
        }

        var tuning = DataFile.Load(dataFolder, "tuning.json", Tuning.Parse, error);
        var traits = DataFile.Load(dataFolder, "traits.json", Traits.Parse, error);
        var levels = Directory.Exists(Path.Combine(dataFolder, "levels"))
            ? Directory.GetFiles(Path.Combine(dataFolder, "levels"), "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>().ToList()
            : [];
        var path = Path.Combine(dataFolder, "days", dayName + ".json");
        var plan = DataFile.Text(path, error) is { } text ? DataFile.Report(path, DayPlan.Parse(text, levels), error) : null;
        if (tuning is null || traits is null || plan is null)
        {
            return ExitCode.DataProblem;
        }

        var day = Day.Start(plan);
        var stops = new List<(string Level, string Clock, DayNext Next, int? Points)>();
        while (!day.Over)
        {
            var level = day.Current.Level;
            if (PlayCommand.Played(dataFolder, level, bot, MaxSeconds, tuning, traits, [], error) is not var (player, _))
            {
                return ExitCode.DataProblem;
            }

            var points = tuning.Score is { } scoring ? Score.Of(player, scoring)?.Points ?? 0 : 0;
            var ended = player.ReachedCounterAt ?? player.KickedOutAt ?? player.TurnedAwayAt ?? (MaxSeconds * TickRate.PerSecond);
            day = day.After(Day.Outcome(player), ended, points);
            stops.Add((level, DayPlan.Clock(day.Clock), day.Next!.Value, Day.Outcome(player) == StopOutcome.Served && day.Next != DayNext.Twisted ? points : null));
        }

        var botName = bot.ToString().ToLowerInvariant();
        if (json)
        {
            output.WriteLine(JsonSerializer.Serialize(
                new
                {
                    day = dayName,
                    bot = botName,
                    stops = stops.Select(stop => new { level = stop.Level, clock = stop.Clock, next = JsonNamingPolicy.CamelCase.ConvertName(stop.Next.ToString()), points = stop.Points }),
                    ended = day.Next == DayNext.Done ? "done" : "closed",
                    clock = DayPlan.Clock(day.Clock),
                    points = day.Points,
                },
                JsonOptions));
        }
        else
        {
            foreach (var stop in stops)
            {
                output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{stop.Clock}  {stop.Level,-20} {(stop.Points is { } p ? $"served, {p}" : stop.Next == DayNext.Twisted ? "turned away" : "failed"),-14} then {stop.Next}"));
            }

            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{dayName}: the {botName} bot {(day.Next == DayNext.Done ? "ran every errand" : "found everything closed")} at {DayPlan.Clock(day.Clock)} with {day.Points} points."));
        }

        return ExitCode.Success;
    }
}
