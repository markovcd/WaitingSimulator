namespace WaitingSimulator.Game;

/// <summary>
/// One stretch of speech: <paramref name="Seconds"/> long, shaped as <paramref name="Vowel"/>, its pitch gliding from
/// <paramref name="PitchFrom"/> to <paramref name="PitchTo"/> hertz. <paramref name="Voiced"/> is how loud the voice
/// buzzes, <paramref name="Breath"/> how loud air rushes through the vowel, and <paramref name="Hiss"/> how loud a
/// consonant's noise is at <paramref name="HissHertz"/> ("s" high, "k" lower). All silent is a pause.
/// </summary>
internal readonly record struct Segment(
    float Seconds,
    Formant Vowel,
    float PitchFrom,
    float PitchTo,
    float Voiced,
    float Breath = 0f,
    float Hiss = 0f,
    float HissHertz = 6000f)
{
    /// <summary>Silence for <paramref name="seconds"/>.</summary>
    public static Segment Pause(float seconds) => new(seconds, Formant.Schwa, 100f, 100f, 0f);

    /// <summary>A consonant's burst of noise at <paramref name="hertz"/>, <paramref name="seconds"/> long.</summary>
    public static Segment Consonant(float seconds, float hertz, float loud = 0.6f) => new(seconds, Formant.Schwa, 100f, 100f, 0f, Hiss: loud, HissHertz: hertz);
}
