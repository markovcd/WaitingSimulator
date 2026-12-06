namespace WaitingSimulator.Game;

/// <summary>
/// Every sound the game makes, synthesized from nothing: speech from a buzzing voice through three vowel resonances,
/// and thuds, paper, buzzing and the room from shaped noise and sines. Each takes a seed, so it is the same every time.
/// Samples are mono floats at <see cref="MixRate"/>, starting and ending silent.
/// </summary>
internal static class Synth
{
    /// <summary>Samples per second of every sound.</summary>
    public const int MixRate = 22050;

    /// <summary>How long a sound fades in and out at its ends, so it never clicks.</summary>
    private const float EdgeSeconds = 0.005f;

    /// <summary>How long each segment of speech fades in and out, so syllables run together rather than click.</summary>
    private const float RampSeconds = 0.015f;

    /// <summary>
    /// <paramref name="segments"/> said by a voice <paramref name="pitch"/> times as high as a deep one, with a vocal tract
    /// to match, peaking at <paramref name="loud"/>.
    /// </summary>
    public static float[] Speak(IReadOnlyList<Segment> segments, float pitch, uint seed, float loud = 0.6f)
    {
        ArgumentNullException.ThrowIfNull(segments);
        var noise = new Noise(seed);
        var tract = 1f + ((pitch - 1f) * 0.15f);
        var (first, second, third, hiss) = (new Resonator(), new Resonator(), new Resonator(), new Resonator());
        var samples = new float[segments.Sum(segment => Count(segment.Seconds))];
        var at = 0;
        var phase = 0f;
        var last = 0f;
        foreach (var segment in segments)
        {
            var vowel = segment.Vowel.Times(tract);
            first.Tune(vowel.F1, 80f);
            second.Tune(vowel.F2, 110f);
            third.Tune(vowel.F3, 170f);
            hiss.Tune(segment.HissHertz, segment.HissHertz * 0.5f);
            var count = Count(segment.Seconds);
            var ramp = Math.Max(1, Math.Min(Count(RampSeconds), count / 2));
            for (var i = 0; i < count; i++)
            {
                var through = (float)i / count;
                var hertz = (segment.PitchFrom + ((segment.PitchTo - segment.PitchFrom) * through)) * pitch * (1f + (0.012f * noise.Next()));
                phase = (phase + (hertz / MixRate)) % 1f;

                // A glottal pulse, open for 60% of each cycle, then differentiated: the radiation of the lips.
                var pulse = phase < 0.6f ? 0.5f - (0.5f * MathF.Cos(MathF.Tau * phase / 0.6f)) : 0f;
                var source = ((pulse - last) * 8f * segment.Voiced) + (noise.Next() * segment.Breath * 0.5f);
                last = pulse;
                var voice = first.Pass(source) + (second.Pass(source) * 0.6f) + (third.Pass(source) * 0.3f);
                var envelope = MathF.Min(1f, MathF.Min(i, count - 1 - i) / (float)ramp);
                samples[at++] = (voice + (hiss.Pass(noise.Next()) * segment.Hiss)) * envelope;
            }
        }

        return Finished(samples, loud);
    }

    /// <summary>A body walking into another: a low thump that drops in pitch, with the slap of cloth.</summary>
    public static float[] Thud(uint seed)
    {
        var noise = new Noise(seed);
        var cloth = new Resonator();
        cloth.Tune(900f, 900f);
        var samples = new float[Count(0.22f)];
        var phase = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            var time = (float)i / MixRate;
            phase += (45f + (65f * MathF.Exp(-time / 0.04f))) / MixRate;
            samples[i] = (MathF.Sin(MathF.Tau * phase) * MathF.Exp(-time / 0.06f)) + (cloth.Pass(noise.Next()) * 2f * MathF.Exp(-time / 0.015f));
        }

        return Finished(samples, 0.7f);
    }

    /// <summary>A slip of paper fluttering down: crackles of high noise in two flaps.</summary>
    public static float[] Paper(uint seed)
    {
        var noise = new Noise(seed);
        var crackle = new Resonator();
        crackle.Tune(3800f, 3000f);
        var samples = new float[Count(0.45f)];
        var flutter = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            var through = (float)i / samples.Length;
            if (i % Count(0.012f) == 0)
            {
                flutter = MathF.Abs(noise.Next());
            }

            var flaps = MathF.Max(0f, MathF.Sin(MathF.PI * through * 2f)) + (0.4f * MathF.Max(0f, MathF.Sin(MathF.PI * ((through * 2f) - 1f))));
            samples[i] = crackle.Pass(noise.Next()) * flutter * flaps;
        }

        return Finished(samples, 0.45f);
    }

    /// <summary>A phone on vibrate: two short buzzes, rattling against what it lies in.</summary>
    public static float[] Buzz()
    {
        var samples = new float[Count(0.62f)];
        for (var i = 0; i < samples.Length; i++)
        {
            var time = (float)i / MixRate;
            var on = time is < 0.2f or (> 0.32f and < 0.52f) ? 1f : 0f;
            var motor = MathF.Sin(MathF.Tau * 150f * time) + (0.35f * MathF.Sign(MathF.Sin(MathF.Tau * 150f * time)));
            var rattle = 0.75f + (0.25f * MathF.Sin(MathF.Tau * 31f * time));
            samples[i] = motor * rattle * on;
        }

        return Finished(Smoothed(samples, 0.004f), 0.5f);
    }

    /// <summary>One footstep: the heel's tap and the thump of the body behind it.</summary>
    public static float[] Step(uint seed)
    {
        var noise = new Noise(seed);
        var heel = new Resonator();
        heel.Tune(1400f + (300f * noise.Next()), 1200f);
        var samples = new float[Count(0.12f)];
        for (var i = 0; i < samples.Length; i++)
        {
            var time = (float)i / MixRate;
            samples[i] = (heel.Pass(noise.Next()) * 2f * MathF.Exp(-time / 0.01f)) + (MathF.Sin(MathF.Tau * 85f * time) * 0.5f * MathF.Exp(-time / 0.03f));
        }

        return Finished(samples, 0.35f);
    }

    /// <summary>
    /// <paramref name="seconds"/> of a room that loops without a seam: ventilation rumble, the 100 Hz hum of the lights,
    /// and people murmuring somewhere out of sight.
    /// </summary>
    public static float[] Room(float seconds, uint seed)
    {
        var noise = new Noise(seed);
        var overlap = Count(0.5f);
        var samples = new float[Count(seconds) + overlap];
        var rumble = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            var time = (float)i / MixRate;
            rumble = (rumble * 0.995f) + (noise.Next() * 0.02f);
            samples[i] = rumble + (0.04f * MathF.Sin(MathF.Tau * 100f * time)) + (0.015f * MathF.Sin(MathF.Tau * 200f * time));
        }

        for (var voice = 0; voice < 3; voice++)
        {
            var murmur = Smoothed(Speak(Mumble(seed + (uint)voice, syllables: (int)(seconds * 3f)), 0.9f + (0.3f * voice), seed + 7u + (uint)voice, loud: 0.12f), 0.0015f);
            var start = Count(seconds * voice / 3f);
            for (var i = 0; i < murmur.Length; i++)
            {
                samples[(start + i) % (samples.Length - overlap)] += murmur[i];
            }
        }

        // The tail fades out over the start as it fades in, so the end runs into the beginning.
        var looped = new float[samples.Length - overlap];
        Array.Copy(samples, looped, looped.Length);
        for (var i = 0; i < overlap; i++)
        {
            var into = (float)i / overlap;
            looped[i] = (samples[i] * into) + (samples[looped.Length + i] * (1f - into));
        }

        var peak = looped.Max(MathF.Abs);
        return [.. looped.Select(sample => sample * 0.25f / peak)];
    }

    /// <summary><paramref name="syllables"/> made-up syllables at a chatty pitch: talk with no words in it.</summary>
    public static IReadOnlyList<Segment> Mumble(uint seed, int syllables)
    {
        var noise = new Noise(seed);
        var segments = new List<Segment>();
        for (var i = 0; i < syllables; i++)
        {
            var pitch = 125f + (15f * MathF.Sin(i * 0.9f)) + (8f * noise.Next());
            if (noise.Next() > 0f)
            {
                segments.Add(Segment.Consonant(0.035f, noise.Next() > 0f ? 5500f : 2500f, 0.25f));
            }

            var vowel = Formant.Vowels[(int)((noise.Next() + 1f) * 0.5f * (Formant.Vowels.Count - 0.01f))];
            segments.Add(new(0.09f + (0.05f * MathF.Abs(noise.Next())), vowel, pitch, pitch * (i == syllables - 1 ? 0.85f : 1.02f), 0.8f, 0.05f));
            if (i % 4 == 3)
            {
                segments.Add(Segment.Pause(0.12f));
            }
        }

        return segments;
    }

    /// <summary>Two sounds played together, the second starting <paramref name="after"/> seconds in.</summary>
    public static float[] Mixed(float[] first, float[] second, float after)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var start = Count(after);
        var samples = new float[Math.Max(first.Length, start + second.Length)];
        first.CopyTo(samples, 0);
        for (var i = 0; i < second.Length; i++)
        {
            samples[start + i] += second[i];
        }

        return Finished(samples, samples.Max(MathF.Abs));
    }

    /// <summary><paramref name="samples"/> as mono 16-bit little-endian PCM.</summary>
    public static byte[] Pcm16(float[] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var sample = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
            bytes[2 * i] = (byte)sample;
            bytes[(2 * i) + 1] = (byte)(sample >> 8);
        }

        return bytes;
    }

    private static int Count(float seconds) => (int)(seconds * MixRate);

    /// <summary>Scaled to peak at <paramref name="loud"/>, and faded in and out at the ends.</summary>
    private static float[] Finished(float[] samples, float loud)
    {
        var peak = samples.Max(MathF.Abs);
        var edge = Count(EdgeSeconds);
        for (var i = 0; i < samples.Length; i++)
        {
            var fade = MathF.Min(1f, MathF.Min(i, samples.Length - 1 - i) / (float)edge);
            samples[i] = peak == 0f ? 0f : samples[i] * loud / peak * fade;
        }

        return samples;
    }

    /// <summary>A one-pole low-pass with a time constant of <paramref name="seconds"/>, taking the edge off a sound.</summary>
    private static float[] Smoothed(float[] samples, float seconds)
    {
        var keep = MathF.Exp(-1f / (seconds * MixRate));
        var held = 0f;
        return [.. samples.Select(sample => held = (held * keep) + (sample * (1f - keep)))];
    }

    /// <summary>White noise from -1 to 1, from a seed: the same seed is the same noise.</summary>
    private sealed class Noise(uint seed)
    {
        private uint state = seed == 0 ? 0x9E3779B9u : seed;

        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state / (float)uint.MaxValue * 2f) - 1f;
        }
    }

    /// <summary>A band-pass filter that peaks at 1 at its center: one resonance of a vocal tract or a surface.</summary>
    private sealed class Resonator
    {
        private float b0;
        private float a1;
        private float a2;
        private float x1;
        private float x2;
        private float y1;
        private float y2;

        /// <summary>Centers the filter on <paramref name="hertz"/>, <paramref name="width"/> hertz wide, keeping what it holds.</summary>
        public void Tune(float hertz, float width)
        {
            var w0 = MathF.Tau * MathF.Min(hertz, MixRate * 0.45f) / MixRate;
            var alpha = MathF.Sin(w0) * width / (2f * hertz);
            var a0 = 1f + alpha;
            b0 = alpha / a0;
            a1 = -2f * MathF.Cos(w0) / a0;
            a2 = (1f - alpha) / a0;
        }

        public float Pass(float x)
        {
            var y = (b0 * x) - (b0 * x2) - (a1 * y1) - (a2 * y2);
            (x2, x1, y2, y1) = (x1, x, y1, y);
            return y;
        }
    }
}
