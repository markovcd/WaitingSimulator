namespace WaitingSimulator.Game;

/// <summary>
/// What a figure does with its head and arms this frame, on top of walking: <paramref name="HeadYaw"/> turns the head to
/// its left and <paramref name="HeadPitch"/> tips it up, in radians; each arm is held as its <see cref="Bend"/>.
/// </summary>
internal readonly record struct Gesture(float HeadYaw, float HeadPitch, Bend Left, Bend Right)
{
    /// <summary>Arms hanging, looking ahead.</summary>
    public static Gesture None { get; }
}
