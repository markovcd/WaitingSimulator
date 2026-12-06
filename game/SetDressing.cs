using System.Numerics;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// Where the furniture around a level stands: the counter in front of a line's clerk, the wall behind a clerk and the
/// posts along a lane. It is placed from the level's data and only looked at; the sim never sees it.
/// </summary>
internal static class SetDressing
{
    /// <summary>How long the counter in front of a line's clerk is, in meters.</summary>
    public const float LineCounterLength = 1.6f;

    /// <summary>How far apart the posts along a lane stand, in meters.</summary>
    public const float PostSpacing = 2.5f;

    /// <summary>How far in front of the lane's front its counter's edge stands, clear of the front agent's body.</summary>
    private const float CounterClearance = 0.32f;

    /// <summary>How far outside the lane's edge a post stands, so nobody in the lane stands in one.</summary>
    private const float PostClearance = 0.15f;

    /// <summary>How far behind the clerk the back wall stands, in meters.</summary>
    public const float WallBehindClerk = 1.4f;

    /// <summary>How far either side of the clerk the side walls stand, in meters.</summary>
    public const float RoomHalfWidth = 7f;

    /// <summary>How far the side walls run from the back wall, in meters.</summary>
    public const float RoomLength = 26f;

    /// <summary>How far from a side wall the chairs along it stand, and how far apart.</summary>
    private const float ChairFromWall = 0.5f;
    private const float ChairPitch = 0.6f;

    /// <summary>How far the first chair stands in front of the clerk, and how many there are.</summary>
    private const float ChairsFromClerk = 3f;
    private const int ChairCount = 5;

    /// <summary>How far the plants in the back corners stand from either wall.</summary>
    private const float PlantFromWalls = 0.5f;

    /// <summary>The counter between <paramref name="clerk"/> and the front of <paramref name="lane"/>, with the line on its far side; null if the clerk stands at the front.</summary>
    public static Counter? LineCounter(Lane lane, Vector2 clerk)
    {
        ArgumentNullException.ThrowIfNull(lane);
        var front = lane.Points[0];
        var toward = front - clerk;
        if (!(toward.Length() > CounterClearance))
        {
            return null;
        }

        toward = Vector2.Normalize(toward);
        var middle = front - (toward * CounterClearance);
        var along = new Vector2(-toward.Y, toward.X) * (LineCounterLength / 2f);
        return Counter.Between(middle - along, middle + along, clerk);
    }

    /// <summary>The middle of the wall behind <paramref name="clerk"/>, who faces <paramref name="towardCustomers"/>.</summary>
    public static Vector2 BackWall(Vector2 clerk, Vector2 towardCustomers) => clerk - (Vector2.Normalize(towardCustomers) * WallBehindClerk);

    /// <summary>The posts along both edges of <paramref name="lane"/>, every <see cref="PostSpacing"/> from its front, leaving out any a bend puts in the lane.</summary>
    public static IReadOnlyList<Vector2> Posts(Lane lane)
    {
        ArgumentNullException.ThrowIfNull(lane);
        var posts = new List<Vector2>();
        for (var along = PostSpacing / 2f; along <= lane.Length; along += PostSpacing)
        {
            var point = lane.PointAt(along);
            var front = lane.TowardFront(point);
            var across = new Vector2(-front.Y, front.X) * (lane.HalfWidth + PostClearance);
            posts.AddRange(new[] { point + across, point - across }.Where(post => lane.Measure(post).Off >= lane.HalfWidth + (PostClearance / 2f)));
        }

        return posts;
    }

    /// <summary>How long a freestanding shelf unit is, in meters.</summary>
    public const float AisleLength = 2.4f;

    /// <summary>How far apart the spots for shelf units are, across and along the room.</summary>
    private const float AislePitch = 2.6f;

    /// <summary>How much room a shelf unit leaves round itself: to the lane, the way in and the way out.</summary>
    private const float AisleClearance = 1.6f;

    /// <summary>
    /// Freestanding shelf units across the open floor of the room round a clerk at <paramref name="clerk"/> facing
    /// <paramref name="towardCustomers"/>, running the way the room does, each clear of <paramref name="lane"/> and of the
    /// paths from <paramref name="entrance"/> to the back of the lane and from its front to <paramref name="exit"/>.
    /// </summary>
    public static IReadOnlyList<(Vector2 At, Vector2 Along)> Aisles(Lane lane, Vector2 clerk, Vector2 towardCustomers, Vector2? entrance, Vector2? exit)
    {
        ArgumentNullException.ThrowIfNull(lane);
        var forward = Vector2.Normalize(towardCustomers);
        var right = Right(forward);
        var paths = new List<(Vector2, Vector2)>();
        if (entrance is { } way)
        {
            paths.Add((way, lane.Points[^1]));
        }

        if (exit is { } door)
        {
            paths.Add((lane.Points[0], door));
        }

        var aisles = new List<(Vector2, Vector2)>();
        for (var across = -RoomHalfWidth + AislePitch; across <= RoomHalfWidth - AislePitch; across += AislePitch)
        {
            for (var ahead = AislePitch * 1.5f; ahead <= RoomLength - WallBehindClerk - AislePitch; ahead += AislePitch + AisleLength)
            {
                var at = clerk + (forward * ahead) + (right * across);
                var ends = new[] { at - (forward * (AisleLength / 2f)), at, at + (forward * (AisleLength / 2f)) };
                if (ends.All(end => lane.Measure(end).Off > lane.HalfWidth + AisleClearance && paths.All(path => Distance(end, path) > AisleClearance)))
                {
                    aisles.Add((at, forward));
                }
            }
        }

        return aisles;
    }

    /// <summary>How far <paramref name="point"/> is from the segment <paramref name="path"/>.</summary>
    private static float Distance(Vector2 point, (Vector2 From, Vector2 To) path)
    {
        var along = path.To - path.From;
        var t = along == Vector2.Zero ? 0f : Math.Clamp(Vector2.Dot(point - path.From, along) / along.LengthSquared(), 0f, 1f);
        return Vector2.Distance(point, path.From + (along * t));
    }

    /// <summary>The belts between neighboring posts on the same edge of <paramref name="lane"/>; none jumps a bend that left a post out.</summary>
    public static IReadOnlyList<(Vector2 From, Vector2 To)> Belts(Lane lane)
    {
        ArgumentNullException.ThrowIfNull(lane);
        var belts = new List<(Vector2, Vector2)>();
        Vector2?[] last = [null, null];
        for (var along = PostSpacing / 2f; along <= lane.Length; along += PostSpacing)
        {
            var point = lane.PointAt(along);
            var front = lane.TowardFront(point);
            var across = new Vector2(-front.Y, front.X) * (lane.HalfWidth + PostClearance);
            Vector2[] sides = [point + across, point - across];
            for (var side = 0; side < 2; side++)
            {
                var post = sides[side];
                if (lane.Measure(post).Off < lane.HalfWidth + (PostClearance / 2f))
                {
                    last[side] = null;
                    continue;
                }

                if (last[side] is { } previous && Vector2.Distance(previous, post) <= PostSpacing * 1.01f && BeltClear(lane, previous, post))
                {
                    belts.Add((previous, post));
                }

                last[side] = post;
            }
        }

        return belts;
    }

    /// <summary>Whether a belt from <paramref name="from"/> to <paramref name="to"/> stays out of the lane along its length.</summary>
    private static bool BeltClear(Lane lane, Vector2 from, Vector2 to) =>
        Enumerable.Range(1, 9).All(i => lane.Measure(Vector2.Lerp(from, to, i / 10f)).Off > lane.HalfWidth);

    /// <summary>
    /// Where <paramref name="point"/> is in the room of a clerk at <paramref name="clerk"/> facing <paramref name="towardCustomers"/>:
    /// how far in front of the clerk, and how far to the clerk's right.
    /// </summary>
    public static Vector2 InRoom(Vector2 clerk, Vector2 towardCustomers, Vector2 point)
    {
        var forward = Vector2.Normalize(towardCustomers);
        var offset = point - clerk;
        return new(Vector2.Dot(offset, forward), Vector2.Dot(offset, Right(forward)));
    }

    /// <summary>Whether a room of <paramref name="theme"/> has chairs along a wall; a pharmacy has aisles and an airport its security kit there.</summary>
    public static bool HasChairs(Theme theme) => theme is Theme.PostOffice;

    /// <summary>The chairs along the side wall to the clerk's left, each facing into the room.</summary>
    public static IReadOnlyList<(Vector2 At, Vector2 Facing)> Chairs(Vector2 clerk, Vector2 towardCustomers)
    {
        var forward = Vector2.Normalize(towardCustomers);
        var left = -Right(forward);
        return [.. Enumerable.Range(0, ChairCount).Select(i => (clerk + (left * (RoomHalfWidth - ChairFromWall)) + (forward * (ChairsFromClerk + (i * ChairPitch))), -left))];
    }

    /// <summary>The plants in the room's two back corners.</summary>
    public static IReadOnlyList<Vector2> Plants(Vector2 clerk, Vector2 towardCustomers)
    {
        var forward = Vector2.Normalize(towardCustomers);
        var back = clerk - (forward * (WallBehindClerk - PlantFromWalls));
        var side = Right(forward) * (RoomHalfWidth - PlantFromWalls);
        return [back - side, back + side];
    }

    /// <summary>The direction to the right of someone facing <paramref name="forward"/>, on the sim's floor.</summary>
    private static Vector2 Right(Vector2 forward) => new(-forward.Y, forward.X);
}
