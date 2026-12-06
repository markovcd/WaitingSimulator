using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class DayScreenTests
{
    private static readonly DayPlan Plan = new("A Day of Errands", 540, 1020, 40, 0.5f, [new("post-office", "Wrong window."), new("pharmacy", null)]);

    [Fact]
    public void After_a_twist_the_clock_shows_and_the_player_goes_back_to_the_same_line()
    {
        var text = DayScreen.Text(Day.Start(Plan).After(StopOutcome.Served, 120 * TickRate.PerSecond, 1000), Title, best: null);

        Assert.Contains("A DAY OF ERRANDS        10:00\n", text, StringComparison.Ordinal);
        Assert.Contains("BACK OF THE LINE: POST OFFICE\n", text, StringComparison.Ordinal);
        Assert.EndsWith("R OR START: GO ON    ESC: GIVE UP THE DAY", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Served_the_screen_names_the_next_stop_and_how_far_away_it_is()
    {
        var day = Day.Start(Plan).After(StopOutcome.Served, 60, 1000).After(StopOutcome.Served, 60, 1000);

        Assert.Contains("NEXT: PHARMACY (40 MIN AWAY)\n", DayScreen.Text(day, Title, best: null), StringComparison.Ordinal);
    }

    [Fact]
    public void A_day_done_shows_its_points_against_the_best_and_goes_back_to_the_menu()
    {
        var day = Day.Start(Plan with { Errands = [new("pharmacy", null)] }).After(StopOutcome.Served, 60, 1050);

        var text = DayScreen.Text(day, Title, best: 900);

        Assert.Contains("ALL ERRANDS DONE.\nDAY'S POINTS             1050\nNEW BEST\n", text, StringComparison.Ordinal);
        Assert.EndsWith("R OR START: BACK TO THE MENU", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_closed_day_says_to_come_back_tomorrow() =>
        Assert.Contains("EVERYTHING IS CLOSED. COME BACK TOMORROW.", DayScreen.Text(Day.Start(Plan).After(StopOutcome.Failed, 3600 * TickRate.PerSecond, 0), Title, best: null), StringComparison.Ordinal);

    [Fact]
    public void A_stop_starts_with_the_time_the_errand_and_closing_time() =>
        Assert.Equal("09:00  ERRAND 1 OF 2: POST OFFICE. CLOSES 17:00.", DayScreen.Heading(Day.Start(Plan), Title));

    private static string Title(string level) => Dressing.Titled(level);
}
