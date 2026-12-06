namespace WaitingSim;

/// <summary>What a run is worth in arcade: points for being served, a price per mistake, a reward per courtesy, and the stamps.</summary>
/// <param name="Served">The points for reaching the counter and being served; a kick-out or being turned away scores nothing.</param>
/// <param name="Points">The points one of each item is worth: negative for a mistake. An item left out is worth nothing.</param>
/// <param name="Stamps">The stamp each score earns, highest <see cref="Stamp.From"/> first.</param>
/// <param name="Void">The stamp on a run that was not served.</param>
public sealed record ScoreTuning(int Served, IReadOnlyDictionary<ScoreItem, int> Points, IReadOnlyList<Stamp> Stamps, string Void);
