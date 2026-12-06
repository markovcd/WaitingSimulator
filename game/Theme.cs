namespace WaitingSimulator.Game;

/// <summary>What kind of place a level stands in, which picks its colors and the furniture round its counter.</summary>
internal enum Theme
{
    /// <summary>A post office: a glass window on the counter and chairs along a wall.</summary>
    PostOffice,

    /// <summary>A pharmacy: shelves of boxes behind the counter and a green cross.</summary>
    Pharmacy,

    /// <summary>Airport security: an X-ray machine beside the counter, a walk-through arch and trays.</summary>
    Airport,

    /// <summary>A deli: a display of food under glass, lamps and shelves of tins.</summary>
    Deli,
}
