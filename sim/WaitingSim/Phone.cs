namespace WaitingSim;

/// <summary>
/// The phone an agent carries: it buzzes with a message now and then, until the agent's level ends, and holding it up
/// long enough reads one. Looking at it while in the line counts toward the agent's screen time. While it is up the
/// agent looks down at it, so it is not glancing back.
/// </summary>
internal sealed class Phone(PhoneTuning phone, Agent holder)
{
    public Agent Holder { get; } = holder;

    /// <summary>The tick the phone next buzzes.</summary>
    public long NextBuzzAt { get; private set; }

    /// <summary>How long the phone has been up in one go, toward reading the next message.</summary>
    public int ReadingTicks { get; private set; }

    /// <summary>Draws when the phone next buzzes, from <paramref name="tick"/>.</summary>
    public void Schedule(long tick, Rng rng) => NextBuzzAt = tick + phone.BuzzTicks.Draw(rng);

    /// <summary>Counts screen time and reading while the phone is <paramref name="up"/>, then buzzes if one is due.</summary>
    public void Update(long tick, Rng rng, bool up, List<SimEvent> events)
    {
        if (Holder is { ReachedCounterAt: not null } or { KickedOutAt: not null } or { TurnedAwayAt: not null })
        {
            Holder.PhoneUp = false;
            return;
        }

        Holder.PhoneUp = up;
        if (up && Holder.InLine)
        {
            Holder.Tally = Holder.Tally with { PhoneTicks = Holder.Tally.PhoneTicks + 1 };
        }

        ReadingTicks = up && Holder.Unread > 0 ? ReadingTicks + 1 : 0;
        if (ReadingTicks >= phone.ReadTicks)
        {
            ReadingTicks = 0;
            Holder.Unread--;
            events.Add(new MessageRead(tick, Holder.Id, Holder.Unread));
        }

        if (tick >= NextBuzzAt)
        {
            Schedule(tick, rng);
            if (Holder.Unread < phone.MaxUnread)
            {
                Holder.Unread++;
                events.Add(new PhoneBuzzed(tick, Holder.Id, Holder.Unread));
            }
        }
    }
}
