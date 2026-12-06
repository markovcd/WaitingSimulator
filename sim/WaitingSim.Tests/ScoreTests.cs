using System.Numerics;

namespace WaitingSim.Tests;

public sealed class ScoreTests
{
    private static readonly ScoreTuning Scoring = new(
        1000,
        new Dictionary<ScoreItem, int> { [ScoreItem.Bumps] = -25, [ScoreItem.CutIns] = -200, [ScoreItem.TalksListened] = 50 },
        [new(1000, "CORRECT"), new(500, "NOTED"), new(0, "IRREGULAR")],
        "VOID");

    [Fact]
    public void A_run_still_in_line_has_no_score() =>
        Assert.Null(Score.Of(Player(new Tally()), Scoring));

    [Fact]
    public void A_clean_run_scores_the_points_for_being_served()
    {
        var score = Scored(new Tally());

        Assert.Equal((1000, "CORRECT"), (score.Points, score.Stamp));
        Assert.Equal([new ScoreLine(ScoreItem.Served, 1, 1000)], score.Lines);
    }

    [Fact]
    public void Each_mistake_costs_its_price_and_each_courtesy_earns_its_reward()
    {
        var score = Scored(new Tally(Bumps: 2, 0, 0, 0, 0, CutIns: 1, TalksListened: 3));

        Assert.Equal(1000 - 50 - 200 + 150, score.Points);
        Assert.Equal(
            [new ScoreLine(ScoreItem.Served, 1, 1000), new(ScoreItem.Bumps, 2, -50), new(ScoreItem.CutIns, 1, -200), new(ScoreItem.TalksListened, 3, 150)],
            score.Lines);
    }

    [Fact]
    public void An_item_the_tuning_does_not_price_is_listed_and_worth_nothing() =>
        Assert.Contains(new ScoreLine(ScoreItem.PlacesLost, 1, 0), Scored(new Tally(0, 0, PlacesLost: 1, 0, 0, 0)).Lines);

    [Theory]
    [InlineData(0, "CORRECT")]
    [InlineData(20, "NOTED")]
    [InlineData(39, "IRREGULAR")]
    public void The_stamp_is_the_highest_one_the_score_reaches(int bumps, string stamp) =>
        Assert.Equal(stamp, Scored(new Tally(bumps, 0, 0, 0, 0, 0)).Stamp);

    [Fact]
    public void A_score_never_goes_below_nothing() =>
        Assert.Equal(0, Scored(new Tally(Bumps: 100, 0, 0, 0, 0, 0)).Points);

    [Fact]
    public void A_kick_out_scores_nothing_and_is_void()
    {
        var score = Score.Of(Player(new Tally(), kickedOutAt: 10), Scoring)!;

        Assert.Equal((0, "VOID"), (score.Points, score.Stamp));
        Assert.Empty(score.Lines);
    }

    [Fact]
    public void Being_turned_away_scores_nothing_and_is_void() =>
        Assert.Equal("VOID", Score.Of(Player(new Tally(), turnedAwayAt: 10), Scoring)!.Stamp);

    [Fact]
    public void Kicked_out_the_moment_the_counter_is_reached_is_void() =>
        Assert.Equal("VOID", Score.Of(Player(new Tally(), reachedCounterAt: 10, kickedOutAt: 10), Scoring)!.Stamp);

    [Fact]
    public void The_shipped_tuning_scores_runs() =>
        Assert.NotNull(Tuning.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tuning.json"))).Value!.Score);

    private static Score Scored(Tally tally) => Score.Of(Player(tally, reachedCounterAt: 600), Scoring)!;

    private static AgentSnapshot Player(Tally tally, long? reachedCounterAt = null, long? kickedOutAt = null, long? turnedAwayAt = null) =>
        new(new AgentId(0), Vector2.Zero, Vector2.Zero, true, null, null, null, null, null, null, null, LineStep.Standing, null, false, tally, reachedCounterAt, kickedOutAt, TurnedAwayAt: turnedAwayAt);
}
