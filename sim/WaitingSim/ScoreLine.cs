namespace WaitingSim;

/// <summary>One line of a score: <paramref name="Count"/> of <paramref name="Item"/>, worth <paramref name="Points"/> in all.</summary>
public readonly record struct ScoreLine(ScoreItem Item, int Count, int Points);
