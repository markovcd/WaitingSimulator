using System.Numerics;
using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class SetDressingTests
{
    private static readonly string Data = Path.Combine(AppContext.BaseDirectory, "data");

    private static readonly Tuning Shipped = Tuning.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "tuning.json"))).Value!;

    public static TheoryData<string> Lanes() => ["straight", "bent"];

    [Theory]
    [MemberData(nameof(Lanes))]
    public void Every_post_stands_just_outside_the_lane_and_beside_it(string name)
    {
        var lane = Lane(name);
        var posts = SetDressing.Posts(lane);

        Assert.NotEmpty(posts);
        Assert.All(posts, post =>
        {
            var at = lane.Measure(post);
            Assert.InRange(at.Off, lane.HalfWidth + 0.05f, lane.HalfWidth + 0.5f);
            Assert.InRange(at.Along, 0f, lane.Length);
        });
    }

    [Fact]
    public void A_line_s_counter_stands_between_the_clerk_and_the_front_clear_of_the_front_agent()
    {
        var lane = Lane("straight");
        var clerk = new Vector2(0f, -1f);

        var counter = SetDressing.LineCounter(lane, clerk)!;
        var edge = (counter.From + counter.To) / 2f;

        Assert.Equal(new Vector2(0f, 1f), counter.TowardCrowd);
        Assert.InRange(Vector2.Distance(edge, lane.Points[0]), Shipped.Bodies!.Radius, Vector2.Distance(clerk, lane.Points[0]));
        Assert.Equal(SetDressing.LineCounterLength, counter.Length, 0.001f);
    }

    [Fact]
    public void A_clerk_standing_at_the_front_has_no_counter()
    {
        Assert.Null(SetDressing.LineCounter(Lane("straight"), new Vector2(0f, -0.1f)));
    }

    [Fact]
    public void The_back_wall_stands_behind_the_clerk()
    {
        var wall = SetDressing.BackWall(new Vector2(0f, -1f), new Vector2(0f, 3f));

        Assert.True(wall.Y < -1f && wall.X == 0f, $"The wall is at {wall}.");
    }

    public static TheoryData<string> ShippedLevels() =>
        [.. Directory.GetFiles(Path.Combine(Data, "levels"), "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>()];

    [Theory]
    [MemberData(nameof(ShippedLevels))]
    public void Every_shipped_level_s_entrance_exit_and_agents_are_inside_its_room(string name)
    {
        var room = Room(name);

        Assert.All(room.Inside, point =>
        {
            var at = SetDressing.InRoom(room.Clerk, room.Toward, point);
            Assert.InRange(at.X, -SetDressing.WallBehindClerk + 0.5f, SetDressing.RoomLength - SetDressing.WallBehindClerk - 0.5f);
            Assert.InRange(MathF.Abs(at.Y), 0f, SetDressing.RoomHalfWidth - 0.5f);
        });
    }

    [Theory]
    [MemberData(nameof(ShippedLevels))]
    public void Chairs_and_plants_stand_clear_of_where_people_go(string name)
    {
        var room = Room(name);
        var chairs = SetDressing.HasChairs(Levels.Dressing(Data, name).Dressing.Theme) ? SetDressing.Chairs(room.Clerk, room.Toward) : [];
        var furniture = chairs.Select(chair => chair.At).Concat(SetDressing.Plants(room.Clerk, room.Toward)).ToList();

        Assert.All(furniture, piece =>
        {
            Assert.All(room.Inside, point => Assert.True(Vector2.Distance(piece, point) > 1.5f, $"{piece} is in the way at {point}."));
            Assert.True(room.Lane is null || room.Lane.Measure(piece).Off > room.Lane.HalfWidth + 1f, $"{piece} is beside the lane.");
        });
    }

    /// <summary>Where shipped level <paramref name="name"/>'s clerk stands and faces, its lane if it has one, and the points people go.</summary>
    private static (Vector2 Clerk, Vector2 Toward, Lane? Lane, List<Vector2> Inside) Room(string name)
    {
        if (Levels.IsCrowd(Data, name))
        {
            var crowd = CrowdData.Load(Data, name).Value!.Level;
            return (crowd.Clerk, crowd.Counter.TowardCrowd, null, [crowd.Exit, .. crowd.Entrance is { } way ? [way] : Array.Empty<Vector2>(), .. crowd.Agents.Select(agent => agent.Position)]);
        }

        var line = GameData.Load(Data, name).Value!.Level;
        return (line.Clerk, -line.Lane.TowardFront(line.Clerk), line.Lane, [.. new[] { line.Entrance, line.Exit }.OfType<Vector2>(), .. line.Agents.Select(agent => agent.Position)]);
    }

    [Theory]
    [MemberData(nameof(Lanes))]
    public void Every_belt_joins_two_posts_and_stays_out_of_the_lane(string name)
    {
        var lane = Lane(name);
        var posts = SetDressing.Posts(lane);
        var belts = SetDressing.Belts(lane);

        Assert.NotEmpty(belts);
        Assert.All(belts, belt =>
        {
            Assert.Contains(belt.From, posts);
            Assert.Contains(belt.To, posts);
            Assert.All(Enumerable.Range(0, 11), i => Assert.True(lane.Measure(Vector2.Lerp(belt.From, belt.To, i / 10f)).Off > lane.HalfWidth));
        });
    }

    [Fact]
    public void A_switchback_s_belts_never_cross_from_one_row_to_the_next()
    {
        var lane = new Lane([new(0, 0), new(0, 8), new(3, 8), new(3, 1.5f)], halfWidth: 0.5f);

        Assert.All(SetDressing.Belts(lane), belt => Assert.True(Vector2.Distance(belt.From, belt.To) <= SetDressing.PostSpacing * 1.01f));
    }

    [Fact]
    public void Shelf_units_keep_clear_of_the_lane_and_the_ways_in_and_out()
    {
        var lane = new Lane([new(0, 0), new(0, 3.6f), new(3.6f, 3.6f), new(3.6f, 10)], halfWidth: 0.5f);
        var entrance = new Vector2(5.5f, 11.5f);

        var aisles = SetDressing.Aisles(lane, new Vector2(0, -1), new Vector2(0, 1), entrance, new Vector2(-3.5f, -0.5f));

        Assert.NotEmpty(aisles);
        Assert.All(aisles, aisle =>
        {
            Assert.True(lane.Measure(aisle.At).Off > lane.HalfWidth + 1f);
            Assert.True(Vector2.Distance(aisle.At, entrance) > 1f);
            Assert.InRange(MathF.Abs(aisle.At.X), 0f, SetDressing.RoomHalfWidth);
        });
    }

    private static Lane Lane(string name) => name == "straight"
        ? new Lane([new(0, 0), new(0, 14)], halfWidth: 0.5f)
        : new Lane([new(0, 0), new(0, 4), new(3, 7)], halfWidth: 0.6f);
}
