namespace WaitingSim;

/// <summary>
/// What a run scored in arcade: the points for being served, less a price per mistake and plus a reward per courtesy and
/// for time on the phone, never below 0, and the stamp that earns. A run that was not served scores 0 and is void:
/// the line's rules are the whole game, and breaking them badly enough ends it with nothing.
/// </summary>
/// <param name="Points">The score.</param>
/// <param name="Lines">What added up to it: each item counted at least once, in <see cref="ScoreItem"/> order.</param>
/// <param name="Stamp">The word stamped on the run.</param>
public sealed record Score(int Points, IReadOnlyList<ScoreLine> Lines, string Stamp)
{
    /// <summary>The score of <paramref name="player"/>'s run once it has ended; null while it has not.</summary>
    public static Score? Of(AgentSnapshot player, ScoreTuning tuning)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(tuning);
        var served = player.ReachedCounterAt is { } reached && !(player.KickedOutAt <= reached);
        if (!served)
        {
            return player.KickedOutAt is not null || player.TurnedAwayAt is not null ? new(0, [], tuning.Void) : null;
        }

        var tally = player.Tally;
        var counts = new (ScoreItem Item, int Count)[]
        {
            (ScoreItem.Bumps, tally.Bumps),
            (ScoreItem.GapsLeftOpen, tally.GapsLeftOpen),
            (ScoreItem.PlacesLost, tally.PlacesLost),
            (ScoreItem.CuttersLetIn, tally.CuttersLetIn),
            (ScoreItem.MissedCutIns, tally.MissedCutIns),
            (ScoreItem.CutIns, tally.CutIns),
            (ScoreItem.ServedAhead, tally.ServedAhead),
            (ScoreItem.FalseClaims, tally.FalseClaims),
            (ScoreItem.TalksListened, tally.TalksListened),
            (ScoreItem.TalksIgnored, tally.TalksIgnored),
            (ScoreItem.PeopleLetPast, tally.PeopleLetPast),
            (ScoreItem.MessagesRead, tally.MessagesRead),
            (ScoreItem.PhoneSeconds, (int)(tally.PhoneTicks / TickRate.PerSecond)),
        };
        var lines = new List<ScoreLine> { new(ScoreItem.Served, 1, tuning.Served) };
        lines.AddRange(counts.Where(count => count.Count > 0)
            .Select(count => new ScoreLine(count.Item, count.Count, count.Count * tuning.Points.GetValueOrDefault(count.Item))));
        var points = Math.Max(0, lines.Sum(line => line.Points));
        return new(points, lines, tuning.Stamps.FirstOrDefault(stamp => points >= stamp.From)?.Word ?? tuning.Void);
    }
}
