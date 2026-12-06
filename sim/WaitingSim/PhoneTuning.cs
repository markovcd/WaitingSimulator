namespace WaitingSim;

/// <summary>How the player's phone tempts them: how often it buzzes with a message, and how long a message takes to read.</summary>
/// <param name="BuzzTicks">How long after the last buzz the phone buzzes again.</param>
/// <param name="ReadTicks">How long the phone has to be held up, in one go, to read one unread message.</param>
/// <param name="MaxUnread">The most unread messages the phone keeps; a buzz past it adds none.</param>
public sealed record PhoneTuning(TickRange BuzzTicks, int ReadTicks, int MaxUnread);
