namespace WaitingSimulator.Game;

/// <summary>Picking a <see cref="CameraView"/> from the command line, and where the camera stands for one.</summary>
internal static class CameraViews
{
    private const string Option = "--camera";

    /// <summary>How high over the room the camera stands looking down, in meters: high enough to take in the whole room.</summary>
    public const float AboveHeight = 12f;

    /// <summary>How high the clerk's view looks from, in meters: over the heads at the front, so the line behind shows.</summary>
    public const float ClerkHeight = 2.3f;

    /// <summary>How far the clerk's view tips down, in radians.</summary>
    public const float ClerkPitch = -0.22f;

    /// <summary>The view named after <c>--camera</c> in <paramref name="arguments"/>, or the eyes; a name the game lacks is a problem.</summary>
    public static CameraView From(IReadOnlyList<string> arguments, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(problems);
        var at = arguments.ToList().IndexOf(Option);
        if (at < 0)
        {
            return CameraView.Eyes;
        }

        if (at + 1 < arguments.Count && Enum.TryParse<CameraView>(arguments[at + 1], ignoreCase: true, out var named) && Enum.IsDefined(named))
        {
            return named;
        }

        problems.Add($"{Option}: takes eyes, above or clerk");
        return CameraView.Eyes;
    }

    /// <summary>The middle of the room round a clerk at <paramref name="clerk"/> facing <paramref name="towardCustomers"/>, on the floor.</summary>
    public static System.Numerics.Vector2 RoomMiddle(System.Numerics.Vector2 clerk, System.Numerics.Vector2 towardCustomers) =>
        SetDressing.BackWall(clerk, towardCustomers) + (System.Numerics.Vector2.Normalize(towardCustomers) * (SetDressing.RoomLength / 2f));
}
