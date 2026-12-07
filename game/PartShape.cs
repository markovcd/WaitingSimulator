namespace WaitingSimulator.Game;

/// <summary>The primitive a figure part is made of.</summary>
internal enum PartShape
{
    /// <summary>A box of the part's size.</summary>
    Box,

    /// <summary>An upright capsule as wide as the part's x size and as tall as its y size.</summary>
    Capsule,

    /// <summary>A ball as wide as the part's x size.</summary>
    Sphere,

    /// <summary>Many-sided cross-sections joined bottom to top, shaded as one rounded shape: the part's rings.</summary>
    Loft,
}
