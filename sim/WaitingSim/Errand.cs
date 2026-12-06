namespace WaitingSim;

/// <summary>One stop of a campaign day: the level queued at, and the <paramref name="Twist"/> its clerk says the first time the player is served there, if it has one.</summary>
/// <param name="Level">The level's file name.</param>
/// <param name="Twist">What the clerk says instead of serving the player, who has to queue there again: "Wrong queue."</param>
public sealed record Errand(string Level, string? Twist);
