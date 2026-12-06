namespace WaitingSimulator.Game;

/// <summary>One synthesized sound: <paramref name="Name"/> said in voice <paramref name="Voice"/>, from deep to high.</summary>
internal readonly record struct Sound(SoundName Name, int Voice);
