namespace WaitingSim;

/// <summary>The agent read a message on its phone; <paramref name="Unread"/> are left.</summary>
public sealed record MessageRead(long Tick, AgentId Agent, int Unread) : SimEvent(Tick, Agent);
