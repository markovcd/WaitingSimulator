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

    /// <summary>Glasses: a dark frame round each eye, its arms to the ears.</summary>
    Glasses = 8,

    /// <summary>A beard round the jaw, below the mouth.</summary>
    Beard = 16,

    /// <summary>Hair hanging down the back of the neck to the shoulders.</summary>
    LongHair = 32,

    /// <summary>A belt bag worn at the front of the waist.</summary>
    Bag = 64,

    /// <summary>Hair gathered in a bun at the back of the crown.</summary>
    Bun = 128,

    /// <summary>Hair hanging round the sides and back to the jaw.</summary>
    Bob = 512,

    /// <summary>Sleeves down to the wrists, over arms otherwise bare below the elbow.</summary>
    LongSleeves = 256,
}
