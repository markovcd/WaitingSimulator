using System.Numerics;
using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class ResultScreenTests
{
    [Fact]
    public void The_result_screen_shows_the_clerk_s_line_the_time_in_line_and_every_mistake_counted()
    {
        var tally = new Tally(Bumps: 2, GapsLeftOpen: 1, PlacesLost: 0, CuttersLetIn: 0, MissedCutIns: 0, CutIns: 0);

        var text = ResultScreen.Text(Player(tally, reachedAt: 83 * TickRate.PerSecond), score: null, best: null);

        Assert.StartsWith($"CLERK: \"{ClerkLines.For(Mistake.GapLeftOpen)}\"", text, StringComparison.Ordinal);
        Assert.Contains("TIME IN LINE            01:23", text, StringComparison.Ordinal);
        Assert.Contains("BUMPS                       2", text, StringComparison.Ordinal);
        Assert.Contains("GAPS LEFT OPEN              1", text, StringComparison.Ordinal);
        Assert.Contains("TIMES CUT IN                0", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_kicked_out_player_sees_the_push_past_instead_of_the_clerk()
    {
        var text = ResultScreen.Text(Player(default, reachedAt: null) with { KickedOutAt = 30 * TickRate.PerSecond }, score: null, best: null);

        Assert.StartsWith("\"EXCUSE ME.\" THE PERSON BEHIND PUSHES PAST YOU.\n\nKICKED OUT\n", text, StringComparison.Ordinal);
        Assert.Contains("TIME IN LINE            00:30", text, StringComparison.Ordinal);
        Assert.DoesNotContain("CLERK", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_player_turned_away_without_a_ticket_sees_the_clerk_send_them_off()
    {
        var text = ResultScreen.Text(Player(new Tally(0, 0, 0, 0, 0, 0, NoTickets: 1), reachedAt: null) with { TurnedAwayAt = 40 * TickRate.PerSecond }, score: null, best: null);

        Assert.StartsWith($"CLERK: \"{ClerkLines.For(Mistake.NoTicket)}\"\n\nNO TICKET\n", text, StringComparison.Ordinal);
        Assert.Contains("TIME IN LINE            00:40", text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_arcade_result_lists_what_the_score_added_up_from_its_total_and_its_stamp()
    {
        var score = new Score(950, [new(ScoreItem.Served, 1, 1000), new(ScoreItem.Bumps, 2, -50)], "ADEQUATE");

        var text = ResultScreen.Text(Player(default, reachedAt: 60), score, best: 1000);

        Assert.Contains("SERVED                  +1000\n", text, StringComparison.Ordinal);
        Assert.Contains("BUMPS x2                  -50\n", text, StringComparison.Ordinal);
        Assert.Contains("SCORE                     950\nSTAMP                   ADEQUATE\nBEST                     1000\n", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(null)]
    public void A_score_above_the_best_or_the_first_one_is_a_new_best(int? best)
    {
        var score = new Score(1050, [new(ScoreItem.Served, 1, 1000), new(ScoreItem.TalksListened, 1, 50)], "CORRECT");

        Assert.Contains("NEW BEST\n", ResultScreen.Text(Player(default, reachedAt: 60), score, best), StringComparison.Ordinal);
    }

    [Fact]
    public void A_void_run_is_never_a_new_best() =>
        Assert.DoesNotContain("NEW BEST", ResultScreen.Text(Player(default, reachedAt: null) with { KickedOutAt = 60 }, new Score(0, [], "VOID"), best: null), StringComparison.Ordinal);

    [Fact]
    public void Every_score_item_has_a_label() =>
        Assert.All(Enum.GetValues<ScoreItem>(), item => Assert.False(string.IsNullOrWhiteSpace(ResultScreen.Label(item))));

    [Fact]
    public void A_twist_has_the_clerk_say_it_and_the_player_queue_again()
    {
        var text = ResultScreen.Text(Player(default, reachedAt: 60), score: null, best: null, twist: "Window two is closed.");

        Assert.StartsWith("CLERK: \"Window two is closed.\"\n\nQUEUE AGAIN\n", text, StringComparison.Ordinal);
    }

    [Fact]
    public void There_is_no_result_before_the_counter()
    {
        Assert.Throws<ArgumentException>(() => ResultScreen.Text(Player(default, reachedAt: null), score: null, best: null));
    }

    private static AgentSnapshot Player(Tally tally, long? reachedAt) =>
        new(new AgentId(0), Vector2.Zero, Vector2.Zero, true, null, null, null, null, null, null, null, LineStep.Standing, null, false, tally, reachedAt, null);
}
