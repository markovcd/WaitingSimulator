using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class StageMarkTests
{
    private static readonly Stage[] Shown = [Stage.Restless, Stage.Annoyed, Stage.Confronting, Stage.FedUp];

    [Fact]
    public void Easy_marks_every_stage_past_calm_and_each_differently()
    {
        var marks = Shown.Select(stage => StageMark.Of(stage, Difficulty.Easy)).ToList();

        Assert.All(marks, mark => Assert.NotNull(mark));
        Assert.Equal(marks.Count, marks.Distinct().Count());
    }

    [Fact]
    public void A_calm_agent_and_one_without_patience_carry_no_mark()
    {
        Assert.Null(StageMark.Of(Stage.Calm, Difficulty.Easy));
        Assert.Null(StageMark.Of(null, Difficulty.Easy));
    }

    [Fact]
    public void Normal_and_hard_leave_every_stage_to_the_cues()
    {
        Assert.All((Difficulty[])[Difficulty.Normal, Difficulty.Hard], difficulty =>
            Assert.All(Enum.GetValues<Stage>(), stage => Assert.Null(StageMark.Of(stage, difficulty))));
    }

    [Fact]
    public void A_mark_floats_above_the_tallest_figure_s_head()
    {
        Assert.True(StageMark.Height > Figure.Height * 1.05f);
    }
}
