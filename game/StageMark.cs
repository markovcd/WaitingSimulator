using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// The mark floating over a figure's head on easy, which writes the stage its face and arms show: nothing while calm,
/// then more exclamation marks in a hotter color with each stage. Normal and hard leave the stage to the cues.
/// </summary>
internal readonly record struct StageMark(string Text, Paint Paint)
{
    /// <summary>How high above a figure's feet its mark floats, in meters: clear of its hair or cap.</summary>
    public const float Height = 1.93f;

    /// <summary>The mark for an agent showing <paramref name="stage"/> on <paramref name="difficulty"/>, or none.</summary>
    public static StageMark? Of(Stage? stage, Difficulty difficulty) => difficulty != Difficulty.Easy ? null : stage switch
    {
        Stage.Restless => new("?", new(0.95f, 0.85f, 0.3f)),
        Stage.Annoyed => new("!", new(0.98f, 0.68f, 0.2f)),
        Stage.Confronting => new("!!", new(0.96f, 0.45f, 0.18f)),
        Stage.FedUp => new("!!!", new(0.9f, 0.2f, 0.16f)),
        _ => null,
    };
}
