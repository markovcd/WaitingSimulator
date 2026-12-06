namespace WaitingSim;

/// <summary>The word stamped on a run whose score is at least <paramref name="From"/>.</summary>
public sealed record Stamp(int From, string Word);
