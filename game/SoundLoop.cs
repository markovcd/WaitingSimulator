namespace WaitingSimulator.Game;

/// <summary>
/// Samples the engine plays round and round. It plays the sample at <paramref name="End"/> too before going back to the
/// start, so that sample has to be there: reading past the data crashes on Android.
/// </summary>
internal sealed record SoundLoop(float[] Samples, int End)
{
    /// <summary><paramref name="samples"/> as a loop: the first one again at the end, where the engine starts over from the second.</summary>
    public static SoundLoop Of(float[] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        return new([.. samples, samples[0]], samples.Length);
    }
}
