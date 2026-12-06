using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class GesturesTests
{
    private const int Minute = 60 * TickRate.PerSecond;

    [Fact]
    public void A_calm_agent_looks_about_now_and_then_and_keeps_their_arms_down()
    {
        var seen = Seen(Stage.Calm, agent: 2);

        Assert.Contains(seen, gesture => MathF.Abs(gesture.HeadYaw) > 0.2f);
        Assert.True(seen.Count(gesture => gesture == Gesture.None) > seen.Count / 2, "A calm agent fidgets more than it stands still.");
        Assert.All(seen, gesture => Assert.True(gesture.Left == Bend.Hanging && gesture.Right == Bend.Hanging));
    }

    [Fact]
    public void A_restless_agent_checks_their_watch_now_and_then()
    {
        var seen = Seen(Stage.Restless, agent: 2);

        Assert.Contains(seen, gesture => gesture.Left.Elbow > 1f && gesture.HeadPitch < -0.3f);
        Assert.Contains(seen, gesture => gesture == Gesture.None);
        Assert.All(seen, gesture => Assert.Equal(Bend.Hanging, gesture.Right));
    }

    [Fact]
    public void An_annoyed_agent_keeps_their_arms_crossed() =>
        Assert.All(Seen(Stage.Annoyed, agent: 4), gesture => Assert.True(Crossed(gesture.Left) && Crossed(gesture.Right)));

    [Fact]
    public void A_fed_up_agent_reaches_out_to_tap_the_shoulder_ahead_from_crossed_arms()
    {
        var seen = Seen(Stage.FedUp, agent: 4);

        Assert.Contains(seen, gesture => gesture.Left.Raise > 1f && gesture.Left.Elbow < 0.5f);
        Assert.All(seen, gesture => Assert.True(Crossed(gesture.Right)));
    }

    [Fact]
    public void A_confronting_agent_throws_up_their_hands_and_shakes_their_head()
    {
        var seen = Seen(Stage.Confronting, agent: 4);

        Assert.Contains(seen, gesture => gesture.Left.Out > 0.4f && gesture.Right.Out > 0.4f && gesture.Left.Fold < 0f);
        Assert.Contains(seen, gesture => gesture.HeadYaw > 0.15f);
        Assert.Contains(seen, gesture => gesture.HeadYaw < -0.15f);
    }

    [Theory]
    [InlineData(Stage.Calm)]
    [InlineData(Stage.Annoyed)]
    [InlineData(Stage.FedUp)]
    public void A_walking_agent_makes_no_gesture(Stage stage) =>
        Assert.All(Enumerable.Range(0, Minute), tick => Assert.Equal(Gesture.None, Gestures.Of(stage, 3, tick, speed: 1f)));

    [Fact]
    public void An_agent_without_patience_gestures_like_a_calm_one() =>
        Assert.Equal(Seen(Stage.Calm, agent: 5), Seen(null, agent: 5));

    [Fact]
    public void Neighbors_do_not_check_their_watches_in_step()
    {
        var first = Seen(Stage.Restless, agent: 1).Select(Watching).ToList();
        var second = Seen(Stage.Restless, agent: 2).Select(Watching).ToList();

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData(Stage.Calm)]
    [InlineData(Stage.Restless)]
    [InlineData(Stage.Confronting)]
    [InlineData(Stage.FedUp)]
    public void Every_gesture_eases_in_and_out_without_a_jump(Stage stage)
    {
        var seen = Seen(stage, agent: 6);

        var jumps = seen.Zip(seen.Skip(1)).Select(pair => Jump(pair.First, pair.Second)).ToList();

        Assert.True(jumps.Max() < 0.15f, $"A gesture jumps {jumps.Max()} radians in a tick.");
    }

    private static List<Gesture> Seen(Stage? stage, int agent) =>
        [.. Enumerable.Range(0, Minute).Select(tick => Gestures.Of(stage, agent, tick, speed: 0f))];

    private static bool Watching(Gesture gesture) => gesture.Left.Elbow > 0.5f;

    private static bool Crossed(Bend bend) => bend.Elbow > 1.5f && bend.Fold > 0.9f;

    private static float Jump(Gesture a, Gesture b) => new[]
    {
        a.HeadYaw - b.HeadYaw, a.HeadPitch - b.HeadPitch,
        a.Left.Raise - b.Left.Raise, a.Left.Out - b.Left.Out, a.Left.Elbow - b.Left.Elbow, a.Left.Fold - b.Left.Fold,
        a.Right.Raise - b.Right.Raise, a.Right.Out - b.Right.Out, a.Right.Elbow - b.Right.Elbow, a.Right.Fold - b.Right.Fold,
    }.Max(MathF.Abs);
}
