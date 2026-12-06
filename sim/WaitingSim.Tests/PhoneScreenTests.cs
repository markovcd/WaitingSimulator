using System.Numerics;
using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class PhoneScreenTests
{
    [Fact]
    public void With_a_message_unread_the_phone_shows_it_and_how_many_wait()
    {
        var text = PhoneScreen.Text(Player(unread: 2, read: 0), tick: 0);

        Assert.Contains("2 UNREAD", text, StringComparison.Ordinal);
        Assert.Contains("MOM: did you get the stamps", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_message_read_brings_up_the_next() =>
        Assert.NotEqual(PhoneScreen.Text(Player(unread: 1, read: 0), tick: 0), PhoneScreen.Text(Player(unread: 1, read: 1), tick: 0));

    [Fact]
    public void With_nothing_unread_the_phone_shows_the_feed_which_moves_on_every_few_seconds()
    {
        var now = PhoneScreen.Text(Player(unread: 0, read: 0), tick: 0);

        Assert.Contains("NO NEW MESSAGES", now, StringComparison.Ordinal);
        Assert.NotEqual(now, PhoneScreen.Text(Player(unread: 0, read: 0), tick: 3 * TickRate.PerSecond));
    }

    private static AgentSnapshot Player(int unread, int read) =>
        new(new AgentId(0), Vector2.Zero, Vector2.Zero, true, null, null, null, null, null, null, null, LineStep.Standing, null, false,
            new Tally(0, 0, 0, 0, 0, 0, MessagesRead: read), null, null, Unread: unread);
}
