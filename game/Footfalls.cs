using System.Numerics;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// When each agent's feet land: one footstep every <see cref="StepLength"/> walked. The line's shuffle forward is heard
/// as well as seen, so a player looking at their phone hears the line move on.
/// </summary>
internal sealed class Footfalls
{
    /// <summary>How far an agent walks between footsteps, in meters.</summary>
    public const float StepLength = 0.6f;

    /// <summary>Moves shorter than this in a frame are a sway, not a step, in meters.</summary>
    private const float Shuffle = 0.0005f;

    private readonly Dictionary<AgentId, (Vector2 At, float Walked)> feet = [];

    /// <summary>Whether <paramref name="agent"/>, now at <paramref name="at"/> on the floor, put a foot down since it was last seen.</summary>
    public bool Stepped(AgentId agent, Vector2 at)
    {
        if (!feet.TryGetValue(agent, out var was))
        {
            feet[agent] = (at, StepLength / 2f);
            return false;
        }

        var meters = Vector2.Distance(was.At, at);
        if (meters < Shuffle)
        {
            return false;
        }

        var walked = was.Walked + meters;
        feet[agent] = (at, walked % StepLength);
        return walked >= StepLength;
    }
}
