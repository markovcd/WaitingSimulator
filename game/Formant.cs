namespace WaitingSimulator.Game;

/// <summary>A vowel as the three resonances of a vocal tract that make it, in hertz.</summary>
internal readonly record struct Formant(float F1, float F2, float F3)
{
    /// <summary>"ah" as in "father".</summary>
    public static Formant A { get; } = new(730f, 1090f, 2440f);

    /// <summary>"eh" as in "bed".</summary>
    public static Formant E { get; } = new(530f, 1840f, 2480f);

    /// <summary>"ee" as in "me".</summary>
    public static Formant I { get; } = new(270f, 2290f, 3010f);

    /// <summary>"aw" as in "on".</summary>
    public static Formant O { get; } = new(570f, 840f, 2410f);

    /// <summary>"oo" as in "you".</summary>
    public static Formant U { get; } = new(300f, 870f, 2240f);

    /// <summary>"uh", the vowel of a mumble.</summary>
    public static Formant Schwa { get; } = new(500f, 1500f, 2500f);

    /// <summary>"mm", said through the nose with the mouth shut.</summary>
    public static Formant M { get; } = new(280f, 1100f, 2300f);

    /// <summary>The vowels a mumble picks from.</summary>
    public static IReadOnlyList<Formant> Vowels { get; } = [A, E, I, O, U, Schwa];

    /// <summary>This vowel in a vocal tract <paramref name="scale"/> times as small.</summary>
    public Formant Times(float scale) => new(F1 * scale, F2 * scale, F3 * scale);
}
