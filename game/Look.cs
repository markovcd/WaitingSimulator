namespace WaitingSimulator.Game;

/// <summary>How one figure differs from the rest: its height and how broad it is next to the usual, the colors of its skin, clothes, hair and gear, and what it wears.</summary>
internal readonly record struct Look(float HeightScale, float Build, Paint Skin, Paint Shirt, Paint Trousers, Paint Hair, Paint Gear, Wear Wears)
{
    /// <summary>The color this figure's <paramref name="swatch"/> is painted.</summary>
    public Paint Of(Swatch swatch) => swatch switch
    {
        Swatch.Skin => Skin,
        Swatch.Shirt => Shirt,
        Swatch.Trousers => Trousers,
        Swatch.Shoes => Figure.Shoes,
        Swatch.Sole => Figure.Sole,
        Swatch.Hair => Hair,
        Swatch.Gear => Gear,
        _ => Figure.Features,
    };
}
