using System.Numerics;
using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class FootfallsTests
{
    [Fact]
    public void A_walking_agent_puts_a_foot_down_every_step_length()
    {
        var footfalls = new Footfalls();

        var steps = Enumerable.Range(0, 301).Count(frame => footfalls.Stepped(new AgentId(1), new Vector2(0f, frame * 0.01f)));

        Assert.Equal((int)(3f / Footfalls.StepLength), steps);
    }

    [Fact]
    public void Standing_or_swaying_in_place_makes_no_footsteps()
    {
        var footfalls = new Footfalls();

        var steps = Enumerable.Range(0, 600).Count(frame => footfalls.Stepped(new AgentId(1), new Vector2(0.0001f * (frame % 2), 0f)));

        Assert.Equal(0, steps);
    }

    [Fact]
    public void The_first_sighting_of_an_agent_is_not_a_step() =>
        Assert.False(new Footfalls().Stepped(new AgentId(4), new Vector2(10f, 10f)));
}
