namespace WaitingSimulator.Game;

/// <summary>What a figure may have on besides its clothes; a part worn only by some figures names one.</summary>
[Flags]
internal enum Wear
{
    None = 0,

    /// <summary>A hood hanging down the back of the neck.</summary>
    Hood = 1,

    /// <summary>A cap over the hair, with a brim.</summary>
    Cap = 2,

    /// <summary>A pack on the back.</summary>
    Backpack = 4,

    /// <summary>Glasses: a dark frame along the brows, its arms to the ears.</summary>
    Glasses = 8,

    /// <summary>A beard round the jaw, below the mouth.</summary>
    Beard = 16,

    /// <summary>Hair hanging down the back of the neck to the shoulders.</summary>
    LongHair = 32,

    /// <summary>A bag carried in the right hand.</summary>
    Bag = 64,
}
