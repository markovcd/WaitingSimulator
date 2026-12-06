namespace WaitingSimulator.Game;

/// <summary>One entry of the title menu: what it does, by <paramref name="Id"/>, and what it says.</summary>
/// <param name="Id">"day", "level:" and a level's name, "difficulty" or "quit".</param>
/// <param name="Text">The line shown.</param>
internal sealed record MenuItem(string Id, string Text);
