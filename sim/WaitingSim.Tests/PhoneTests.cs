using System.Numerics;
using static WaitingSim.Tests.SimTests;

namespace WaitingSim.Tests;

public sealed class PhoneTests
{
    private const int BuzzTicks = 60;
    private const int ReadTicks = 30;
    private const int MaxUnread = 2;

    private static readonly Trait Plain = new("plain", 1, 1, 1, new HashSet<Stage>(Enum.GetValues<Stage>()));

    private static readonly Tuning Buzzing = Snappy with
    {
        Distractions = new DistractionTuning(Phone: new PhoneTuning(new(BuzzTicks, BuzzTicks), ReadTicks, MaxUnread)),
    };

    [Fact]
    public void The_phone_buzzes_with_a_message_when_one_is_due()
    {
        var (sim, player) = Line(Buzzing);

        var events = Run(sim, BuzzTicks, _ => Held(player, up: false));

        var buzzed = Assert.Single(events.OfType<PhoneBuzzed>());
        Assert.Equal((BuzzTicks, player, 1), (buzzed.Tick, buzzed.Agent, buzzed.Unread));
        Assert.Equal(1, Agent(sim, player).Unread);
    }

    [Fact]
    public void Unread_messages_pile_up_only_to_the_most_the_phone_keeps()
    {
        var (sim, player) = Line(Buzzing);

        var events = Run(sim, BuzzTicks * (MaxUnread + 2), _ => Held(player, up: false));

        Assert.Equal(MaxUnread, events.OfType<PhoneBuzzed>().Count());
        Assert.Equal(MaxUnread, Agent(sim, player).Unread);
    }

    [Fact]
    public void Holding_the_phone_up_long_enough_reads_one_message()
    {
        var (sim, player) = Line(Buzzing);
        Run(sim, BuzzTicks, _ => Held(player, up: false));

        var events = Run(sim, ReadTicks, _ => Held(player, up: true));

        Assert.Equal(0, Assert.Single(events.OfType<MessageRead>()).Unread);
        Assert.Equal((0, 1), (Agent(sim, player).Unread, Agent(sim, player).Tally.MessagesRead));
    }

    [Fact]
    public void Lowering_the_phone_before_a_message_is_read_starts_the_reading_over()
    {
        var (sim, player) = Line(Buzzing);
        Run(sim, BuzzTicks, _ => Held(player, up: false));

        var events = Run(sim, (ReadTicks * 2) - 2, snapshot => Held(player, up: snapshot.Tick != BuzzTicks + ReadTicks - 1));

        Assert.Empty(events.OfType<MessageRead>());
    }

    [Fact]
    public void Looking_at_the_phone_in_the_line_counts_toward_screen_time_with_or_without_a_message()
    {
        var (sim, player) = Line(Buzzing);

        Run(sim, 10, _ => Held(player, up: true));

        Assert.Equal(10, Agent(sim, player).Tally.PhoneTicks);
        Assert.True(Agent(sim, player).PhoneUp);
    }

    [Fact]
    public void Looking_at_the_phone_out_of_the_line_is_not_screen_time()
    {
        var sim = new Sim(Buzzing, Straight, seed: 1);
        var player = sim.Spawn(new(3f, 3f));
        sim.GivePhone(player);

        Run(sim, 10, _ => Held(player, up: true));

        Assert.Equal(0, Agent(sim, player).Tally.PhoneTicks);
    }

    [Fact]
    public void Looking_at_the_phone_outranks_glancing_back_so_it_never_stares()
    {
        var (sim, player) = Line(Buzzing with { Staring = new StaringTuning(1, 60) });

        var events = Run(sim, 30, _ => new() { [player] = new Command(Vector2.Zero, GlancingBack: true, Phone: true) });

        Assert.Empty(events.OfType<StaredAt>());
    }

    [Fact]
    public void The_phone_stops_buzzing_once_the_level_is_over_for_its_holder()
    {
        var sim = new Sim(Buzzing, Straight, seed: 1);
        var player = sim.Spawn(new(0.1f, 0f));
        sim.GivePhone(player);
        Run(sim, 1, _ => Held(player, up: false));
        Assert.NotNull(Agent(sim, player).ReachedCounterAt);

        var events = Run(sim, BuzzTicks * 2, _ => Held(player, up: true));

        Assert.Empty(events.OfType<PhoneBuzzed>());
        Assert.False(Agent(sim, player).PhoneUp);
    }

    [Fact]
    public void A_tuning_without_a_phone_gives_none() =>
        Assert.Empty(Run(Line(Snappy).Sim, BuzzTicks * 2, _ => []).OfType<PhoneBuzzed>());

    [Fact]
    public void The_phone_s_state_is_in_the_state_hash()
    {
        var (quiet, quietPlayer) = Line(Buzzing);
        var (reading, readingPlayer) = Line(Buzzing);

        Run(quiet, 5, _ => Held(quietPlayer, up: false));
        Run(reading, 5, _ => Held(readingPlayer, up: true));

        Assert.NotEqual(quiet.StateHash(), reading.StateHash());
    }

    [Fact]
    public void A_tuning_with_a_phone_reads_into_its_values()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tuning.json"));

        Assert.NotNull(Tuning.Parse(text).Value!.Distractions!.Phone);
    }

    private static (Sim Sim, AgentId Player) Line(Tuning tuning)
    {
        var sim = new Sim(tuning, Straight, seed: 1);
        sim.Spawn(new(2, 0), Plain);
        var player = sim.Spawn(new(3f, 0));
        sim.Spawn(new(4f, 0), Plain);
        sim.GivePhone(player);
        return (sim, player);
    }

    private static Dictionary<AgentId, Command> Held(AgentId player, bool up) =>
        new() { [player] = new Command(Vector2.Zero, Phone: up) };
}
