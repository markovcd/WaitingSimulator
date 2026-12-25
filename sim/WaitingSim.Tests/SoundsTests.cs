using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class SoundsTests
{
    private static readonly SoundName[] Complaints = [SoundName.Sigh, SoundName.Tut, SoundName.ExcuseMe, SoundName.Ugh];

    [Fact]
    public void Each_worse_stage_complains_lower_and_longer()
    {
        var said = new[] { Stage.Restless, Stage.Annoyed, Stage.Confronting, Stage.FedUp }
            .Select(stage => Sounds.For(new Cue(default, CueKind.Escalated, stage)).Name)
            .ToList();

        Assert.Equal(Complaints, said);
        Assert.Equal([.. said.OrderByDescending(Sounds.Pitch)], said);
        Assert.Equal([.. said.OrderBy(Sounds.Seconds)], said);
    }

    [Fact]
    public void Every_sound_a_cue_plays_is_among_those_built_up_front()
    {
        var built = Sounds.All().ToHashSet();
        var cues = Enum.GetValues<CueKind>()
            .SelectMany(kind => Enum.GetValues<Stage>().Select(stage => new Cue(default, kind, stage)).Append(new Cue(default, kind, null)))
            .SelectMany(cue => Enumerable.Range(0, 12).Select(agent => cue with { Agent = new AgentId(agent) }));

        Assert.All(cues, cue => Assert.Contains(Sounds.For(cue), built));
    }

    [Fact]
    public void Neighbors_in_line_speak_in_different_voices() =>
        Assert.All(Enumerable.Range(1, 20), id => Assert.NotEqual(Sounds.VoiceOf(new AgentId(id - 1)), Sounds.VoiceOf(new AgentId(id))));

    [Fact]
    public void Every_sound_starts_and_ends_silent_never_clips_and_is_heard()
    {
        var problems = new List<string>();
        foreach (var sound in Sounds.All().Append(new Sound(SoundName.Room, 0)))
        {
            var samples = Sounds.Make(sound);
            var peak = samples.Max(MathF.Abs);
            // The room loops, so its ends meet each other rather than silence.
            if (sound.Name != SoundName.Room && (samples[0] != 0f || samples[^1] != 0f))
            {
                problems.Add($"{sound} does not start and end silent.");
            }

            if (peak is < 0.1f or > 1f || samples.Any(float.IsNaN))
            {
                problems.Add($"{sound} peaks at {peak}.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(5)));
    }

    [Fact]
    public void A_sound_is_the_same_every_time_it_is_made() =>
        Assert.All(Sounds.All(), sound => Assert.Equal(Sounds.Make(sound), Sounds.Make(sound)));

    [Fact]
    public void The_same_words_sound_higher_in_a_higher_voice()
    {
        var deep = Crossings(Sounds.Make(new Sound(SoundName.Hm, 0)));
        var high = Crossings(Sounds.Make(new Sound(SoundName.Hm, Sounds.Voices - 1)));

        Assert.True(high > deep * 1.3f, $"{high} crossings against {deep}.");
    }

    [Fact]
    public void The_room_loops_without_a_seam()
    {
        var room = Sounds.Make(new Sound(SoundName.Room, 0));

        Assert.Equal(Sounds.RoomSeconds * Synth.MixRate, room.Length, 1f);
        Assert.InRange(MathF.Abs(room[^1] - room[0]), 0f, 0.02f);
    }

    [Fact]
    public void A_loop_holds_the_sample_the_engine_plays_at_its_end_and_it_is_the_first_again()
    {
        var room = Sounds.Make(new Sound(SoundName.Room, 0));

        var loop = SoundLoop.Of(room);

        Assert.Equal(room.Length, loop.End);
        Assert.InRange(loop.End, 0, loop.Samples.Length - 1);
        Assert.Equal(room[0], loop.Samples[loop.End]);
    }

    [Fact]
    public void Speech_is_as_long_as_its_words()
    {
        var samples = Synth.Speak(Sounds.Words(SoundName.ExcuseMe), 1f, seed: 1);

        Assert.Equal(Sounds.Seconds(SoundName.ExcuseMe), samples.Length / (float)Synth.MixRate, 0.01f);
    }

    [Fact]
    public void Samples_become_16_bit_little_endian_pcm()
    {
        var pcm = Synth.Pcm16([0f, 1f, -1f]);

        Assert.Equal([0, 0, 0xFF, 0x7F, 0x01, 0x80], pcm);
    }

    /// <summary>How often a sound crosses zero going up: a rough measure of its pitch.</summary>
    private static int Crossings(float[] samples) => samples.Zip(samples.Skip(1)).Count(pair => pair.First < 0f && pair.Second >= 0f);
}
