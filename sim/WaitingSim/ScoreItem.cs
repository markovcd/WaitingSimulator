namespace WaitingSim;

/// <summary>What a line of the score counts: being served, each time an agent made a kind of mistake or paid a courtesy, or its time on the phone.</summary>
public enum ScoreItem
{
    /// <summary>Reached the counter and was served.</summary>
    Served,

    /// <summary>Walked into the person ahead.</summary>
    Bumps,

    /// <summary>Let a gap stay open past its grace window.</summary>
    GapsLeftOpen,

    /// <summary>Stepped out of the lane and lost its place.</summary>
    PlacesLost,

    /// <summary>Left a gap open so long a cutter slid into it.</summary>
    CuttersLetIn,

    /// <summary>Tried to cut in without room to stand.</summary>
    MissedCutIns,

    /// <summary>Cut in ahead of someone.</summary>
    CutIns,

    /// <summary>Was served in a crowd ahead of someone who was there first.</summary>
    ServedAhead,

    /// <summary>Told the clerk "I was here first" in a crowd, and was not.</summary>
    FalseClaims,

    /// <summary>Listened to the person behind's small talk.</summary>
    TalksListened,

    /// <summary>Ignored the person behind's small talk.</summary>
    TalksIgnored,

    /// <summary>Waved the person behind past.</summary>
    PeopleLetPast,

    /// <summary>Read a message on the phone.</summary>
    MessagesRead,

    /// <summary>A second spent looking at the phone while in the line.</summary>
    PhoneSeconds,
}
