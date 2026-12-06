namespace WaitingSimulator.Game;

/// <summary>The best score the player has had at <paramref name="Played"/>, a level's or a campaign day's name, on <paramref name="Difficulty"/>: <paramref name="Points"/>, stamped <paramref name="Stamp"/>.</summary>
internal sealed record Best(string Played, Difficulty Difficulty, int Points, string Stamp);
