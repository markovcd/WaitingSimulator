namespace WaitingSim.Tests;

public sealed class DayTests
{
    private const int Second = TickRate.PerSecond;

    // Two errands, 09:00 to 10:00, ten minutes between stops, a minute of the day for each second in line.
    private static readonly DayPlan Plan = new("Test day", 540, 600, 10, 1f, [new("post-office", "Wrong window."), new("pharmacy", null)]);

    [Fact]
    public void A_day_starts_at_its_first_errand_when_the_clock_starts() =>
        Assert.Equal((0, 540, 0, false), (Day.Start(Plan).Errand, Day.Start(Plan).Clock, Day.Start(Plan).Points, Day.Start(Plan).Over));

    [Fact]
    public void Time_in_line_moves_the_clock_on_at_the_day_s_rate() =>
        Assert.Equal(545, Day.Start(Plan).After(StopOutcome.Failed, 5 * Second, 0).Clock);

    [Fact]
    public void Failing_a_stop_sends_the_player_to_the_back_of_the_same_line_with_the_time_gone()
    {
        var day = Day.Start(Plan).After(StopOutcome.Failed, 5 * Second, 0);

        Assert.Equal((DayNext.Again, 0, 0), (day.Next, day.Errand, day.Points));
    }

    [Fact]
    public void A_twist_turns_the_player_away_the_first_time_they_are_served_and_only_the_first()
    {
        var twisted = Day.Start(Plan).After(StopOutcome.Served, 5 * Second, 1000);
        var served = twisted.After(StopOutcome.Served, 5 * Second, 900);

        Assert.Equal((DayNext.Twisted, 0, 0), (twisted.Next, twisted.Errand, twisted.Points));
        Assert.Equal((DayNext.NextErrand, 1, 900), (served.Next, served.Errand, served.Points));
    }

    [Fact]
    public void Getting_to_the_next_stop_takes_the_travel_time()
    {
        var day = Day.Start(Plan with { Errands = [new("post-office", null), new("pharmacy", null)] }).After(StopOutcome.Served, 5 * Second, 1000);

        Assert.Equal(540 + 5 + 10, day.Clock);
    }

    [Fact]
    public void Served_at_the_last_errand_the_day_is_done_with_every_stop_s_points()
    {
        var day = Day.Start(Plan with { Errands = [new("post-office", null), new("pharmacy", null)] })
            .After(StopOutcome.Served, Second, 1000)
            .After(StopOutcome.Served, Second, 800);

        Assert.Equal((DayNext.Done, 1800, true), (day.Next, day.Points, day.Over));
    }

    [Fact]
    public void A_stop_that_ends_after_closing_closes_the_day_whatever_happened_in_it()
    {
        var day = Day.Start(Plan).After(StopOutcome.Served, 61 * Second, 1000);

        Assert.Equal((DayNext.Closed, 0, true), (day.Next, day.Points, day.Over));
    }

    [Fact]
    public void Arriving_at_the_next_stop_after_closing_closes_the_day_and_keeps_the_points_earned()
    {
        var day = Day.Start(Plan with { Errands = [new("post-office", null), new("pharmacy", null)] }).After(StopOutcome.Served, 55 * Second, 1000);

        Assert.Equal((DayNext.Closed, 1000), (day.Next, day.Points));
    }

    [Fact]
    public void There_is_no_stop_after_a_day_is_over() =>
        Assert.Throws<InvalidOperationException>(() => Day.Start(Plan).After(StopOutcome.Served, 61 * Second, 0).After(StopOutcome.Served, 0, 0));

    [Fact]
    public void The_shipped_day_reads_without_problems_and_runs_through_shipped_levels()
    {
        var data = Path.Combine(AppContext.BaseDirectory, "data");
        var levels = Directory.GetFiles(Path.Combine(data, "levels"), "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>().ToList();

        var parsed = DayPlan.Parse(File.ReadAllText(Path.Combine(data, "days", "errands.json")), levels);

        Assert.Empty(parsed.Problems);
        Assert.Equal(("09:00", "17:00"), (DayPlan.Clock(parsed.Value!.StartsAt), DayPlan.Clock(parsed.Value.ClosesAt)));
    }

    private const string Valid = """
        { "version": 1, "title": "Errands", "startsAt": "09:00", "closesAt": "17:00", "travelMinutes": 30, "minutesPerSecond": 0.5,
          "errands": [ { "level": "post-office", "twist": "Wrong queue." }, { "level": "pharmacy" } ] }
        """;

    [Fact]
    public void A_day_file_reads_into_its_values()
    {
        var plan = DayPlan.Parse(Valid, ["post-office", "pharmacy"]).Value!;

        Assert.Equal(("Errands", 540, 1020, 30, 0.5f), (plan.Title, plan.StartsAt, plan.ClosesAt, plan.TravelMinutes, plan.MinutesPerSecond));
        Assert.Equal([new Errand("post-office", "Wrong queue."), new Errand("pharmacy", null)], plan.Errands);
    }

    [Theory]
    [InlineData("\"09:00\", \"closesAt\"", "\"9am\", \"closesAt\"", "startsAt: \"9am\" is not a time of day written HH:MM")]
    [InlineData("\"17:00\"", "\"08:00\"", "closesAt: must be after startsAt")]
    [InlineData("\"17:00\"", "\"24:00\"", "closesAt: \"24:00\" is not a time of day written HH:MM")]
    [InlineData("\"travelMinutes\": 30", "\"travelMinutes\": -1", "travelMinutes: must not be negative")]
    [InlineData("\"level\": \"pharmacy\"", "\"level\": \"bank\"", "errands[1].level: \"bank\" is not a level")]
    [InlineData("\"twist\": \"Wrong queue.\"", "\"twist\": \"\"", "errands[0].twist: missing, or not a non-empty string")]
    public void A_bad_day_field_is_reported_by_name(string field, string replacement, string problem) =>
        Assert.Equal([problem], DayPlan.Parse(Valid.Replace(field, replacement, StringComparison.Ordinal), ["post-office", "pharmacy"]).Problems);

    [Fact]
    public void A_day_without_errands_is_refused() =>
        Assert.Equal(["errands: a day has at least one"], DayPlan.Parse(Valid.Replace("""[ { "level": "post-office", "twist": "Wrong queue." }, { "level": "pharmacy" } ]""", "[]", StringComparison.Ordinal), []).Problems);
}
