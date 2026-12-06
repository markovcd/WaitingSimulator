namespace WaitingSimulator.Game;

/// <summary>The colors a <see cref="Theme"/> paints its room: walls, floor tiles, the sign, the counter and one accent.</summary>
internal sealed record Palette(Paint Wall, Paint Floor, Paint Sign, Paint Counter, Paint Accent)
{
    /// <summary>The palette of <paramref name="theme"/>.</summary>
    public static Palette Of(Theme theme) => theme switch
    {
        Theme.Pharmacy => new(new(0.6f, 0.68f, 0.66f), new(0.56f, 0.58f, 0.56f), new(0.16f, 0.5f, 0.3f), new(0.86f, 0.86f, 0.84f), new(0.2f, 0.62f, 0.36f)),
        Theme.Airport => new(new(0.6f, 0.64f, 0.68f), new(0.42f, 0.44f, 0.47f), new(0.95f, 0.75f, 0.15f), new(0.34f, 0.37f, 0.42f), new(0.7f, 0.16f, 0.14f)),
        Theme.Deli => new(new(0.72f, 0.66f, 0.56f), new(0.6f, 0.52f, 0.44f), new(0.5f, 0.18f, 0.14f), new(0.42f, 0.33f, 0.26f), new(0.22f, 0.36f, 0.3f)),
        _ => new(new(0.66f, 0.64f, 0.6f), new(0.55f, 0.53f, 0.5f), new(0.16f, 0.22f, 0.36f), new(0.42f, 0.33f, 0.26f), new(0.85f, 0.65f, 0.1f)),
    };
}
