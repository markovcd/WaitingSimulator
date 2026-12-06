namespace WaitingSim;

/// <summary>The agent's phone buzzed with a message; it now has <paramref name="Unread"/> unread.</summary>
public sealed record PhoneBuzzed(long Tick, AgentId Agent, int Unread) : SimEvent(Tick, Agent);
