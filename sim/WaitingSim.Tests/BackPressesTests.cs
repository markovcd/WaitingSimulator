using WaitingSimulator.Game;

namespace WaitingSim.Tests;

/// <summary>What Android's back does in a level: <see cref="BackPresses"/>.</summary>
public sealed class BackPressesTests
{
    [Theory]
    [InlineData(new[] { 5.0 }, false)]
    [InlineData(new[] { 5.0, 5.5 }, true)]
    [InlineData(new[] { 5.0, 9.0 }, false)]
    [InlineData(new[] { 5.0, 9.0, 9.5 }, true)]
    public void Leaving_a_running_level_takes_a_second_back_soon_after_the_first(double[] presses, bool leaves)
    {
        var back = new BackPresses();

        Assert.Equal(leaves, presses.Select(at => back.Leaves(at, ended: false)).ToList()[^1]);
    }

    [Fact]
    public void One_back_leaves_a_level_that_has_ended() => Assert.True(new BackPresses().Leaves(5.0, ended: true));

    [Fact]
    public void Android_back_is_the_games_to_answer_and_does_not_quit_it()
    {
        var project = File.ReadAllText(Path.Combine(PipelineTests.Root, "game", "project.godot"));

        Assert.Contains("config/quit_on_go_back=false", project, StringComparison.Ordinal);
    }
}
