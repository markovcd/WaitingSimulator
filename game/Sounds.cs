using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// The sound each cue plays, in the voice of the agent that shows it, and how each sound is said. The worse the stage,
/// the lower and longer the complaint. Every agent speaks in one of a few voices, picked from its id.
/// </summary>
internal static class Sounds
{
    /// <summary>How many voices people speak in.</summary>
    public const int Voices = 4;

    /// <summary>How long the room's loop lasts, in seconds.</summary>
    public const float RoomSeconds = 8f;

    /// <summary>How high each voice is next to the deepest.</summary>
    private static readonly float[] Pitches = [0.85f, 1f, 1.3f, 1.6f];

    /// <summary>The sound <paramref name="cue"/> plays.</summary>
    public static Sound For(Cue cue) => new(cue switch
    {
        { Kind: CueKind.Bumped } => SoundName.Thud,
        { Kind: CueKind.RanOut } => SoundName.ComeOn,
        { Kind: CueKind.TicketDropped } => SoundName.Paper,
        { Kind: CueKind.SmallTalk } => SoundName.Babble,
        { Kind: CueKind.StaredAt } => SoundName.Hm,
        { Kind: CueKind.WavedPast } => SoundName.Thanks,
        { Kind: CueKind.PhoneBuzzed } => SoundName.Buzz,
        { Stage: Stage.Restless } => SoundName.Sigh,
        { Stage: Stage.Annoyed } => SoundName.Tut,
        { Stage: Stage.Confronting } => SoundName.ExcuseMe,
        _ => SoundName.Ugh,
    }, VoiceOf(cue.Agent));

    /// <summary>The voice <paramref name="agent"/> speaks in.</summary>
    public static int VoiceOf(AgentId agent) => (int)((uint)(agent.Value * 3) % Voices);

    /// <summary>Every sound a cue can play in every voice, and each voice's footstep, so each can be built once.</summary>
    public static IEnumerable<Sound> All() =>
        Enum.GetValues<SoundName>().Where(name => name != SoundName.Room).SelectMany(name => Enumerable.Range(0, Voices).Select(voice => new Sound(name, voice)));

    /// <summary>The samples of <paramref name="sound"/>.</summary>
    public static float[] Make(Sound sound)
    {
        var pitch = Pitches[sound.Voice];
        var seed = (uint)(((int)sound.Name * 7919) + (sound.Voice * 104729) + 1);
        return sound.Name switch
        {
            SoundName.Thud => Synth.Mixed(Synth.Thud(seed), Synth.Speak(Words(SoundName.Thud), pitch, seed, loud: 0.35f), after: 0.03f),
            SoundName.Paper => Synth.Paper(seed),
            SoundName.Buzz => Synth.Buzz(),
            SoundName.Step => Synth.Step(seed),
            SoundName.Room => Synth.Room(RoomSeconds, seed),
            SoundName.Babble => Synth.Speak(Synth.Mumble(seed, syllables: 9), pitch, seed, loud: 0.5f),
            _ => Synth.Speak(Words(sound.Name), pitch, seed),
        };
    }

    /// <summary>How <paramref name="name"/> is said by the deepest voice; a sound that is not speech says nothing.</summary>
    public static IReadOnlyList<Segment> Words(SoundName name) => name switch
    {
        // "Oof."
        SoundName.Thud => [new(0.14f, Formant.U, 150f, 110f, 0.6f, 0.4f)],

        // "Haaaah": mostly breath, the voice only catching at the start.
        SoundName.Sigh => [new(0.15f, Formant.A, 150f, 145f, 0.15f, 0.7f), new(0.45f, Formant.A, 145f, 125f, 0.08f, 0.6f), new(0.25f, Formant.Schwa, 125f, 120f, 0f, 0.35f)],

        // "Tsk, tsk. Hmm."
        SoundName.Tut =>
        [
            Segment.Consonant(0.03f, 6500f, 0.9f), Segment.Pause(0.09f), Segment.Consonant(0.03f, 6500f, 0.9f), Segment.Pause(0.16f),
            new(0.55f, Formant.M, 125f, 115f, 0.7f),
        ],

        // "Excuse me?" rising at the end.
        SoundName.ExcuseMe =>
        [
            new(0.1f, Formant.E, 118f, 115f, 0.8f), Segment.Consonant(0.035f, 2600f), Segment.Consonant(0.07f, 6000f, 0.4f),
            new(0.06f, Formant.I, 112f, 110f, 0.7f), new(0.16f, Formant.U, 110f, 105f, 0.8f), new(0.07f, Formant.Schwa, 105f, 100f, 0.3f, Hiss: 0.3f, HissHertz: 5000f),
            new(0.09f, Formant.M, 100f, 100f, 0.7f), new(0.32f, Formant.I, 98f, 125f, 0.8f),
        ],

        // "Ugh. Honestly."
        SoundName.Ugh =>
        [
            new(0.3f, Formant.Schwa, 108f, 92f, 0.8f, 0.3f), Segment.Pause(0.15f),
            new(0.06f, Formant.O, 105f, 105f, 0f, 0.6f), new(0.15f, Formant.O, 105f, 102f, 0.8f), new(0.06f, Formant.M, 100f, 100f, 0.6f),
            new(0.08f, Formant.E, 100f, 98f, 0.8f), Segment.Consonant(0.08f, 6000f, 0.5f), Segment.Consonant(0.02f, 3500f, 0.5f),
            new(0.05f, Formant.U, 96f, 95f, 0.7f), new(0.27f, Formant.I, 95f, 82f, 0.7f, 0.2f),
        ],

        // "Oh, come ON."
        SoundName.ComeOn =>
        [
            new(0.22f, Formant.O, 120f, 105f, 0.8f), Segment.Pause(0.1f), Segment.Consonant(0.04f, 2400f, 0.8f),
            new(0.1f, Formant.Schwa, 110f, 110f, 0.8f), new(0.07f, Formant.M, 110f, 112f, 0.7f),
            new(0.45f, Formant.O, 135f, 85f, 1f, 0.2f), new(0.08f, Formant.M, 85f, 80f, 0.5f),
        ],

        // "Hm?"
        SoundName.Hm => [new(0.32f, Formant.M, 110f, 165f, 0.8f)],

        // "Thanks."
        SoundName.Thanks =>
        [
            Segment.Consonant(0.05f, 4000f, 0.3f), new(0.18f, Formant.A.Times(0.9f), 135f, 140f, 0.8f), new(0.06f, Formant.M, 138f, 130f, 0.6f),
            Segment.Consonant(0.03f, 2500f, 0.5f), Segment.Consonant(0.12f, 6000f, 0.5f),
        ],
        _ => [],
    };

    /// <summary>The pitch <paramref name="name"/> is said at on average, in hertz, by the deepest voice; 0 for a sound without a voice.</summary>
    public static float Pitch(SoundName name)
    {
        var voiced = Words(name).Where(segment => segment.Voiced > 0f).ToList();
        var weight = voiced.Sum(segment => segment.Seconds * segment.Voiced);
        return weight == 0f ? 0f : voiced.Sum(segment => (segment.PitchFrom + segment.PitchTo) / 2f * segment.Seconds * segment.Voiced) / weight;
    }

    /// <summary>How long <paramref name="name"/> takes to say, in seconds.</summary>
    public static float Seconds(SoundName name) => Words(name).Sum(segment => segment.Seconds);
}
