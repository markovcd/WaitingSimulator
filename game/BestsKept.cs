using Godot;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>The player's bests as the game keeps them: read from the user's folder the first time they are asked for, and written back each time one is beaten.</summary>
internal static class BestsKept
{
    /// <summary>Where the player's bests are kept.</summary>
    private const string BestsPath = "user://bests.json";

    private static Bests? bests;

    /// <summary>The bests, read once.</summary>
    public static Bests Current
    {
        get
        {
            if (bests is null)
            {
                var (loaded, problem) = Bests.Load(ProjectSettings.GlobalizePath(BestsPath));
                if (problem is not null)
                {
                    GD.PrintErr(problem);
                }

                bests = loaded;
            }

            return bests;
        }
    }

    /// <summary>Keeps <paramref name="score"/> as <paramref name="played"/>'s best on <paramref name="difficulty"/> if it beats it; returns the best before it. A void run keeps nothing.</summary>
    public static int? Keep(string played, Difficulty difficulty, Score score)
    {
        ArgumentNullException.ThrowIfNull(score);
        return score.Lines.Count == 0 ? Current.Of(played, difficulty)?.Points : Keep(played, difficulty, score.Points, score.Stamp);
    }

    /// <summary>Keeps <paramref name="points"/> stamped <paramref name="stamp"/> as <paramref name="played"/>'s best on <paramref name="difficulty"/> if it beats it; returns the best before it.</summary>
    public static int? Keep(string played, Difficulty difficulty, int points, string stamp)
    {
        var before = Current.Of(played, difficulty)?.Points;
        var (kept, beaten) = Current.With(played, difficulty, points, stamp);
        if (beaten)
        {
            bests = kept;
            foreach (var problem in Bests.Save(ProjectSettings.GlobalizePath(BestsPath), kept))
            {
                GD.PrintErr(problem);
            }
        }

        return before;
    }
}
