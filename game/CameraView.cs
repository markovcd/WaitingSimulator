namespace WaitingSimulator.Game;

/// <summary>Where the client's camera looks from.</summary>
internal enum CameraView
{
    /// <summary>The player's eyes: the game.</summary>
    Eyes,

    /// <summary>Straight down on the whole room with its ceiling off, for checking a level's layout and taking screenshots.</summary>
    Above,

    /// <summary>From the clerk's place down the line, for checking the faces and gestures of the people in it.</summary>
    Clerk,
}
