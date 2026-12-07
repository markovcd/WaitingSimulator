using Godot;

namespace WaitingSimulator.Game;

/// <summary>
/// The set dressing's meshes, where <see cref="SetDressing"/> places them: the room's walls and posters, counters, posts
/// along a lane and the belts between them, chairs, plants, a post office window, a deli's display, shelves and lamps, a
/// pharmacy's cross and an airport's X-ray machine, arch and trays.
/// </summary>
internal static class Furniture
{
    /// <summary>How high a counter stands, in meters.</summary>
    private const float CounterHeight = 1.0f;

    /// <summary>How deep a counter is, back from its edge toward the clerk, in meters.</summary>
    private const float CounterDepth = 0.6f;

    private const float PlinthHeight = 0.1f;
    private const float PlinthInset = 0.04f;
    private const float TopThickness = 0.05f;
    private const float TopOverhang = 0.03f;

    private const float WallHeight = 3f;
    private const float WallDepth = 0.2f;

    /// <summary>How high the darker lower part of each wall reaches, in meters.</summary>
    private const float WainscotHeight = 1f;

    /// <summary>How wide the ceiling's tiles are, in meters.</summary>
    private const float CeilingTile = 0.6f;
    private const float SignHeight = 2.3f;
    private const float PostHeight = 0.95f;
    private const float GlassHeight = 0.4f;

    /// <summary>The trays in a deli's display, as wide and as far apart.</summary>
    private const float TrayPitch = 0.45f;

    private static readonly Color CounterColor = new(0.42f, 0.33f, 0.26f);
    private static readonly Color PosterColor = new(0.96f, 0.95f, 0.9f);
    private static readonly Color BeltColor = new(0.62f, 0.14f, 0.16f);
    private static readonly Color[] BoxColors = [new(0.95f, 0.95f, 0.92f), new(0.4f, 0.6f, 0.8f), new(0.9f, 0.5f, 0.45f), new(0.6f, 0.78f, 0.5f), new(0.95f, 0.85f, 0.5f)];
    private static readonly Color PostColor = new(0.3f, 0.31f, 0.33f);
    private static readonly Color WindowColor = new(0.5f, 0.62f, 0.7f);
    private static readonly Color CeilingColor = new(0.86f, 0.85f, 0.82f);
    private static readonly Color PanelColor = new(1f, 0.99f, 0.95f);
    private static readonly Color ChairColor = new(0.26f, 0.31f, 0.4f);
    private static readonly Color PotColor = new(0.66f, 0.4f, 0.28f);
    private static readonly Color LeafColor = new(0.3f, 0.5f, 0.27f);
    /// <summary>The balls of leaves that make a plant's clump: where each sits over the pot and how big it is, in meters.</summary>
    private static readonly (float X, float Y, float Z, float Radius)[] Clumps =
        [(0f, 0.72f, 0f, 0.28f), (0.16f, 0.95f, 0.06f, 0.2f), (-0.14f, 1.02f, -0.08f, 0.19f), (0.02f, 1.22f, 0.02f, 0.17f), (-0.12f, 0.8f, 0.14f, 0.16f)];

    private static readonly Color ScreenColor = new(0.12f, 0.13f, 0.15f);
    private static readonly Color ShadeColor = new(0.22f, 0.36f, 0.3f);
    private static readonly Color BulbColor = new(1f, 0.92f, 0.7f);
    private static readonly Color[] FoodColors = [new(0.86f, 0.55f, 0.55f), new(0.93f, 0.8f, 0.4f), new(0.7f, 0.26f, 0.22f), new(0.5f, 0.62f, 0.32f), new(0.92f, 0.9f, 0.82f)];

    /// <summary>A pale pane, drawn see-through and unlit; the one surface the toon shader leaves alone.</summary>
    private static readonly StandardMaterial3D Glass = new()
    {
        AlbedoColor = new Color(0.8f, 0.92f, 0.95f, 0.25f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };

    /// <summary>A counter: a block behind the edge from <paramref name="counter"/>, on the clerk's side.</summary>
    public static void Counter(Node parent, WaitingSim.Counter counter, Palette palette)
    {
        var middle = ((counter.From + counter.To) / 2f) - (counter.TowardCrowd * (CounterDepth / 2f));
        var block = new Node3D { Name = "Counter", Position = Floor.ToWorld(middle), Rotation = new Vector3(0f, Floor.YawFacing(counter.TowardCrowd), 0f) };
        parent.AddChild(block);
        var color = Scenery.ToColor(palette.Counter);

        // A recessed plinth, the body, and a paler top that overhangs it; the top's upper face is the counter's height.
        block.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(counter.Length - (PlinthInset * 2f), PlinthHeight, CounterDepth - (PlinthInset * 2f)) },
            MaterialOverride = Toon.Of(color.Darkened(0.45f), Edging.Square),
            Position = new Vector3(0f, PlinthHeight / 2f, 0f),
        });
        block.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(counter.Length, CounterHeight - PlinthHeight - TopThickness, CounterDepth) },
            MaterialOverride = Toon.Of(color, Edging.Square),
            Position = new Vector3(0f, (CounterHeight + PlinthHeight - TopThickness) / 2f, 0f),
        });
        block.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(counter.Length + (TopOverhang * 2f), TopThickness, CounterDepth + (TopOverhang * 2f)) },
            MaterialOverride = Toon.Of(color.Lightened(0.45f), Edging.Square),
            Position = new Vector3(0f, CounterHeight - (TopThickness / 2f), 0f),
        });
    }

    /// <summary>A deli's display on <paramref name="counter"/>: a row of trays of food behind a glass guard along the crowd's edge.</summary>
    public static void Display(Node parent, WaitingSim.Counter counter)
    {
        var display = OnTop(parent, counter, "Display");
        var trays = (int)(counter.Length / TrayPitch);
        for (var i = 0; i < trays; i++)
        {
            display.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(TrayPitch * 0.8f, 0.06f, CounterDepth * 0.5f) },
                MaterialOverride = Toon.Of(FoodColors[i % FoodColors.Length], Edging.Square),
                Position = new Vector3((i - ((trays - 1) / 2f)) * TrayPitch, 0.03f, CounterDepth * 0.4f),
            });
        }

        display.AddChild(Pane(counter.Length, GlassHeight));
    }

    /// <summary>A node on top of <paramref name="counter"/> at the middle of its edge, its -z toward the crowd and +z toward the clerk.</summary>
    private static Node3D OnTop(Node parent, WaitingSim.Counter counter, string name)
    {
        var node = new Node3D
        {
            Name = name,
            Position = Floor.ToWorld((counter.From + counter.To) / 2f, CounterHeight),
            Rotation = new Vector3(0f, Floor.YawFacing(counter.TowardCrowd), 0f),
        };
        parent.AddChild(node);
        return node;
    }

    /// <summary>A glass pane <paramref name="height"/> tall standing along a counter's edge, <paramref name="length"/> long.</summary>
    private static MeshInstance3D Pane(float length, float height) => new()
    {
        Name = "Glass",
        Mesh = new BoxMesh { Size = new Vector3(length, height, 0.01f) },
        MaterialOverride = Glass,
        Position = new Vector3(0f, height / 2f, 0.05f),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    /// <summary>
    /// The room round a clerk at <paramref name="clerk"/> facing <paramref name="towardCustomers"/>: a back wall behind
    /// the clerk with <paramref name="sign"/> on it, windowed side walls running forward from it with
    /// <paramref name="posters"/> between the windows, painted in <paramref name="palette"/>. Seen from
    /// <paramref name="above"/>, it has no ceiling.
    /// </summary>
    public static void Room(Node parent, System.Numerics.Vector2 clerk, System.Numerics.Vector2 towardCustomers, string sign, Palette palette, IReadOnlyList<string> posters, bool above)
    {
        // The room's +z runs from the back wall toward the customers and its +x to the clerk's left.
        var room = new Node3D
        {
            Name = "Room",
            Position = Floor.ToWorld(SetDressing.BackWall(clerk, towardCustomers)),
            Rotation = new Vector3(0f, Floor.YawFacing(-towardCustomers), 0f),
        };
        parent.AddChild(room);
        var wall = Toon.Wainscoted(Scenery.ToColor(palette.Wall), WainscotHeight);
        var glass = Toon.Glowing(WindowColor, 0.5f);
        var width = (SetDressing.RoomHalfWidth * 2f) + WallDepth;
        room.AddChild(new MeshInstance3D
        {
            Name = "BackWall",
            Mesh = new BoxMesh { Size = new Vector3(width, WallHeight, WallDepth) },
            MaterialOverride = wall,
            Position = new Vector3(0f, WallHeight / 2f, 0f),
        });
        foreach (var side in new[] { -1f, 1f })
        {
            var x = side * SetDressing.RoomHalfWidth;
            room.AddChild(new MeshInstance3D
            {
                Name = side < 0f ? "RightWall" : "LeftWall",
                Mesh = new BoxMesh { Size = new Vector3(WallDepth, WallHeight, SetDressing.RoomLength) },
                MaterialOverride = wall,
                Position = new Vector3(x, WallHeight / 2f, SetDressing.RoomLength / 2f),
            });
            for (var z = 3f; z < SetDressing.RoomLength - 1f; z += 4f)
            {
                room.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.04f, 1.2f, 1.8f) },
                    MaterialOverride = glass,
                    Position = new Vector3(x - (side * ((WallDepth / 2f) + 0.02f)), 1.7f, z),
                });
            }
        }

        for (var i = 0; i < posters.Count; i++)
        {
            // Posters alternate walls, between the windows, from the back of the room.
            var side = i % 2 == 0 ? 1f : -1f;
            var x = side * (SetDressing.RoomHalfWidth - (WallDepth / 2f) - 0.01f);
            var z = 5f + (4f * (i / 2));
            var poster = new Node3D { Position = new Vector3(x, 1.6f, z), Rotation = new Vector3(0f, side * -MathF.PI / 2f, 0f) };
            room.AddChild(poster);
            poster.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.3f, 0.9f, 0.01f) }, MaterialOverride = Toon.Of(PosterColor, Edging.Square) });
            poster.AddChild(new Label3D
            {
                Text = posters[i],
                FontSize = 40,
                OutlineSize = 0,
                Modulate = Dark(palette.Sign) ? Scenery.ToColor(palette.Sign) : new Color(0.1f, 0.1f, 0.1f),
                Width = 520f,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                PixelSize = 0.002f,
                DoubleSided = false,
                Position = new Vector3(0f, 0f, 0.01f),
            });
        }

        if (above)
        {
            Sign(room, sign, palette);
            return;
        }

        // The ceiling casts no shadow, or the sun through it would leave the room in the dark.
        room.AddChild(new MeshInstance3D
        {
            Name = "Ceiling",
            Mesh = new BoxMesh { Size = new Vector3(width, WallDepth, SetDressing.RoomLength) },
            MaterialOverride = Toon.TiledGlowing(CeilingColor, CeilingTile, 0.3f),
            Position = new Vector3(0f, WallHeight + (WallDepth / 2f), SetDressing.RoomLength / 2f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        var panel = new BoxMesh { Size = new Vector3(1.2f, 0.03f, 0.6f) };
        var lit = Toon.Glowing(PanelColor, 1f);
        for (var z = 2f; z < SetDressing.RoomLength; z += 4f)
        {
            foreach (var x in new[] { -3f, 3f })
            {
                room.AddChild(new MeshInstance3D
                {
                    Mesh = panel,
                    MaterialOverride = lit,
                    Position = new Vector3(x, WallHeight - 0.015f, z),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
            }
        }

        Sign(room, sign, palette);
    }

    /// <summary>The sign on the back wall of <paramref name="room"/>: white letters on a dark sign, or dark on a light one.</summary>
    private static void Sign(Node3D room, string sign, Palette palette)
    {
        // A label reads from its own +z, the room's way in.
        room.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3((0.2f * sign.Length) + 0.6f, 0.6f, 0.05f) },
            MaterialOverride = Toon.Of(Scenery.ToColor(palette.Sign), Edging.Square),
            Position = new Vector3(0f, SignHeight, (WallDepth / 2f) + 0.025f),
        });
        room.AddChild(new Label3D
        {
            Text = sign,
            FontSize = 64,
            OutlineSize = 0,
            Modulate = Dark(palette.Sign) ? Colors.White : new Color(0.1f, 0.1f, 0.1f),
            DoubleSided = false,
            Position = new Vector3(0f, SignHeight, (WallDepth / 2f) + 0.06f),
        });
    }

    /// <summary>Whether <paramref name="paint"/> is dark enough for white letters on it, and to be letters on white.</summary>
    private static bool Dark(Paint paint) => (0.3f * paint.R) + (0.59f * paint.G) + (0.11f * paint.B) < 0.5f;

    /// <summary>A freestanding shelf unit of boxes at each of <paramref name="aisles"/>, long side along its way.</summary>
    public static void Aisles(Node parent, IReadOnlyList<(System.Numerics.Vector2 At, System.Numerics.Vector2 Along)> aisles)
    {
        var frame = Toon.Of(new Color(0.85f, 0.86f, 0.86f), Edging.Square);
        var box = new BoxMesh { Size = new Vector3(0.18f, 0.2f, 0.14f) };
        foreach (var (at, along) in aisles)
        {
            var unit = new Node3D { Name = "Aisle", Position = Floor.ToWorld(at), Rotation = new Vector3(0f, Floor.YawFacing(along), 0f) };
            parent.AddChild(unit);

            // The unit's -z runs along it.
            unit.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 1.5f, SetDressing.AisleLength) }, MaterialOverride = frame, Position = new Vector3(0f, 0.75f, 0f) });
            var slot = 0;
            foreach (var height in new[] { 0.35f, 0.75f, 1.15f })
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    for (var z = -(SetDressing.AisleLength / 2f) + 0.2f; z < SetDressing.AisleLength / 2f; z += 0.22f)
                    {
                        unit.AddChild(new MeshInstance3D
                        {
                            Mesh = box,
                            MaterialOverride = Toon.Of(BoxColors[slot++ % BoxColors.Length], Edging.Square),
                            Position = new Vector3(side * 0.3f, height, z),
                        });
                    }
                }
            }
        }
    }

    /// <summary>A pharmacy's green cross, glowing on the back wall beside the sign, behind a clerk at <paramref name="clerk"/>.</summary>
    public static void Cross(Node parent, System.Numerics.Vector2 clerk, System.Numerics.Vector2 towardCustomers, Palette palette)
    {
        var cross = BackOf(parent, clerk, towardCustomers, "Cross");
        var glow = Toon.Glowing(Scenery.ToColor(palette.Accent), 0.8f);
        foreach (var size in new[] { new Vector3(0.6f, 0.2f, 0.06f), new Vector3(0.2f, 0.6f, 0.06f) })
        {
            cross.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = glow, Position = new Vector3(-3.2f, SignHeight, (WallDepth / 2f) + 0.03f) });
        }
    }

    /// <summary>
    /// An airport's security kit round a clerk at <paramref name="clerk"/> facing <paramref name="towardCustomers"/>: an
    /// X-ray machine with its belt to the clerk's right, a walk-through arch to the left and a stack of grey trays.
    /// </summary>
    public static void Security(Node parent, System.Numerics.Vector2 clerk, System.Numerics.Vector2 towardCustomers, Palette palette)
    {
        var kit = new Node3D
        {
            Name = "Security",
            Position = Floor.ToWorld(clerk),
            Rotation = new Vector3(0f, Floor.YawFacing(-towardCustomers), 0f),
        };
        parent.AddChild(kit);

        // The kit's +z runs toward the customers and its +x to the clerk's left.
        var body = Toon.Of(new Color(0.82f, 0.82f, 0.8f), Edging.Square);
        var dark = Toon.Of(new Color(0.16f, 0.17f, 0.19f), Edging.Square);
        var accent = Toon.Of(Scenery.ToColor(palette.Accent), Edging.Square);
        kit.AddChild(new MeshInstance3D { Name = "XRay", Mesh = new BoxMesh { Size = new Vector3(0.9f, 1.3f, 1.4f) }, MaterialOverride = body, Position = new Vector3(-2.2f, 0.65f, 0.9f) });
        kit.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.5f, 1.42f) }, MaterialOverride = dark, Position = new Vector3(-2.2f, 0.95f, 0.9f) });
        kit.AddChild(new MeshInstance3D { Name = "Belt", Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.08f, 4f) }, MaterialOverride = dark, Position = new Vector3(-2.2f, 0.72f, 0.9f) });
        kit.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.94f, 0.12f, 1.44f) }, MaterialOverride = accent, Position = new Vector3(-2.2f, 1.36f, 0.9f) });
        foreach (var x in new[] { 1.6f, 2.6f })
        {
            kit.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f, 2.1f, 0.5f) }, MaterialOverride = body, Position = new Vector3(x, 1.05f, 0.6f) });
        }

        kit.AddChild(new MeshInstance3D { Name = "Arch", Mesh = new BoxMesh { Size = new Vector3(1.18f, 0.22f, 0.5f) }, MaterialOverride = body, Position = new Vector3(2.1f, 2.2f, 0.6f) });
        kit.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.1f, 0.02f) }, MaterialOverride = Toon.Glowing(new Color(0.3f, 0.9f, 0.3f), 1f), Position = new Vector3(2.1f, 2.2f, 0.86f) });
        var tray = Toon.Of(new Color(0.5f, 0.52f, 0.55f), Edging.Square);
        for (var i = 0; i < 6; i++)
        {
            kit.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.07f, 0.35f), }, MaterialOverride = tray, Position = new Vector3(-1.3f, 0.035f + (i * 0.075f), 2.2f) });
        }
    }

    /// <summary>A node standing at the back wall behind <paramref name="clerk"/>, its +z toward the customers.</summary>
    private static Node3D BackOf(Node parent, System.Numerics.Vector2 clerk, System.Numerics.Vector2 towardCustomers, string name)
    {
        var node = new Node3D
        {
            Name = name,
            Position = Floor.ToWorld(SetDressing.BackWall(clerk, towardCustomers)),
            Rotation = new Vector3(0f, Floor.YawFacing(-towardCustomers), 0f),
        };
        parent.AddChild(node);
        return node;
    }

    /// <summary>A retractable belt between each pair of <paramref name="belts"/>, at the top of the posts.</summary>
    public static void Belts(Node parent, IReadOnlyList<(System.Numerics.Vector2 From, System.Numerics.Vector2 To)> belts)
    {
        var material = Toon.Of(BeltColor);
        var all = new Node3D { Name = "Belts" };
        parent.AddChild(all);
        foreach (var (from, to) in belts)
        {
            var length = System.Numerics.Vector2.Distance(from, to);
            all.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.05f, length) },
                MaterialOverride = material,
                Position = Floor.ToWorld((from + to) / 2f, PostHeight - 0.06f),
                Rotation = new Vector3(0f, Floor.YawFacing(to - from), 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    /// <summary>A plastic chair at each of <paramref name="chairs"/>, facing its way.</summary>
    public static void Chairs(Node parent, IReadOnlyList<(System.Numerics.Vector2 At, System.Numerics.Vector2 Facing)> chairs)
    {
        var seat = Toon.Of(ChairColor, Edging.Square);
        var metal = Toon.Of(PostColor, Edging.Square);
        var leg = new BoxMesh { Size = new Vector3(0.035f, 0.43f, 0.035f) };
        foreach (var (at, facing) in chairs)
        {
            var chair = new Node3D { Name = "Chair", Position = Floor.ToWorld(at), Rotation = new Vector3(0f, Floor.YawFacing(facing), 0f) };
            parent.AddChild(chair);
            chair.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.05f, 0.44f) }, MaterialOverride = seat, Position = new Vector3(0f, 0.45f, 0f) });
            chair.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.42f, 0.05f) },
                MaterialOverride = seat,
                Position = new Vector3(0f, 0.72f, 0.22f),
                Rotation = new Vector3(-0.12f, 0f, 0f),
            });
            foreach (var (x, z) in new[] { (-0.2f, -0.19f), (0.2f, -0.19f), (-0.2f, 0.19f), (0.2f, 0.19f) })
            {
                chair.AddChild(new MeshInstance3D { Mesh = leg, MaterialOverride = metal, Position = new Vector3(x, 0.215f, z) });
            }
        }
    }

    /// <summary>A potted plant at each of <paramref name="plants"/>: a rimmed clay pot with a clump of leaves.</summary>
    public static void Plants(Node parent, IReadOnlyList<System.Numerics.Vector2> plants)
    {
        var leaves = Toon.Of(LeafColor, Edging.Round, rounded: true);
        var pot = Toon.Of(PotColor, Edging.Round, rounded: true);
        foreach (var at in plants)
        {
            var plant = new Node3D { Name = "Plant", Position = Floor.ToWorld(at) };
            parent.AddChild(plant);
            plant.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.14f, Height = 0.36f, RadialSegments = 12, Rings = 1 },
                MaterialOverride = pot,
                Position = new Vector3(0f, 0.18f, 0f),
            });
            plant.AddChild(new MeshInstance3D
            {
                Name = "Rim",
                Mesh = new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.22f, Height = 0.06f, RadialSegments = 12, Rings = 1 },
                MaterialOverride = pot,
                Position = new Vector3(0f, 0.39f, 0f),
            });
            foreach (var (x, y, z, radius) in Clumps)
            {
                plant.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = radius, Height = radius * 2.1f, RadialSegments = 10, Rings = 5 },
                    MaterialOverride = leaves,
                    Position = new Vector3(x, y, z),
                });
            }
        }
    }

    /// <summary>A post office window on <paramref name="counter"/>: a tall glass screen along its edge and the clerk's monitor behind it.</summary>
    public static void Window(Node parent, WaitingSim.Counter counter)
    {
        var window = OnTop(parent, counter, "Window");
        window.AddChild(Pane(counter.Length, 0.75f));
        window.AddChild(new MeshInstance3D
        {
            Name = "Monitor",
            Mesh = new BoxMesh { Size = new Vector3(0.42f, 0.28f, 0.03f) },
            MaterialOverride = Toon.Of(ScreenColor, Edging.Square),
            Position = new Vector3(0.3f, 0.3f, CounterDepth * 0.55f),
            Rotation = new Vector3(0.1f, 0.3f, 0f),
        });
        window.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.04f, 0.16f, 0.04f) },
            MaterialOverride = Toon.Of(ScreenColor, Edging.Square),
            Position = new Vector3(0.3f, 0.08f, CounterDepth * 0.58f),
        });
    }

    /// <summary>
    /// Shelves on the wall behind a clerk at <paramref name="clerk"/> facing <paramref name="towardCustomers"/>: of tins at
    /// a deli, of boxes of pills at a pharmacy.
    /// </summary>
    public static void Shelves(Node parent, System.Numerics.Vector2 clerk, System.Numerics.Vector2 towardCustomers, Theme theme)
    {
        var shelves = BackOf(parent, clerk, towardCustomers, "Shelves");
        var board = Toon.Of(CounterColor, Edging.Square);
        var boxes = theme == Theme.Pharmacy;
        Mesh tin = boxes ? new BoxMesh { Size = new Vector3(0.16f, 0.12f, 0.1f) } : new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.14f, RadialSegments = 6, Rings = 1 };
        var colors = boxes ? BoxColors : FoodColors;
        const float Length = 3f;
        foreach (var (height, row) in new[] { (1.3f, 0), (1.75f, 1) })
        {
            shelves.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(Length, 0.04f, 0.28f) },
                MaterialOverride = board,
                Position = new Vector3(0f, height, (WallDepth / 2f) + 0.14f),
            });
            for (var i = 0; i < 11; i++)
            {
                shelves.AddChild(new MeshInstance3D
                {
                    Mesh = tin,
                    MaterialOverride = Toon.Of(colors[(i + (row * 2)) % colors.Length], boxes ? Edging.Square : Edging.Round),
                    Position = new Vector3((i - 5) * 0.26f, height + 0.09f, (WallDepth / 2f) + 0.14f),
                });
            }
        }
    }

    /// <summary>Lamps hanging over <paramref name="counter"/>, one per meter and a half.</summary>
    public static void Lamps(Node parent, WaitingSim.Counter counter)
    {
        var lamps = OnTop(parent, counter, "Lamps");
        var count = Math.Max(1, (int)(counter.Length / 1.5f));
        for (var i = 0; i < count; i++)
        {
            var x = (i - ((count - 1) / 2f)) * (counter.Length / count);
            lamps.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.008f, BottomRadius = 0.008f, Height = 0.7f, RadialSegments = 4, Rings = 1 },
                MaterialOverride = Toon.Of(ScreenColor),
                Position = new Vector3(x, WallHeight - CounterHeight - 0.35f, CounterDepth / 2f),
            });
            lamps.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.22f, Height = 0.18f, RadialSegments = 8, Rings = 1 },
                MaterialOverride = Toon.Of(ShadeColor, Edging.Round),
                Position = new Vector3(x, WallHeight - CounterHeight - 0.79f, CounterDepth / 2f),
            });
            lamps.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 6, Rings = 3 },
                MaterialOverride = Toon.Glowing(BulbColor, 1f),
                Position = new Vector3(x, WallHeight - CounterHeight - 0.88f, CounterDepth / 2f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    /// <summary>A post at each of <paramref name="posts"/>: a pole on a round foot with the belt's housing at its top, as along a bank's line.</summary>
    public static void Posts(Node parent, IReadOnlyList<System.Numerics.Vector2> posts)
    {
        var pole = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = PostHeight, RadialSegments = 10, Rings = 1 };
        var foot = new CylinderMesh { TopRadius = 0.1f, BottomRadius = 0.16f, Height = 0.05f, RadialSegments = 12, Rings = 1 };
        var housing = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.04f, Height = 0.12f, RadialSegments = 10, Rings = 1 };
        var top = new SphereMesh { Radius = 0.04f, Height = 0.08f, RadialSegments = 10, Rings = 4 };
        var material = Toon.Of(PostColor, Edging.Round, rounded: true);
        var all = new Node3D { Name = "Posts" };
        parent.AddChild(all);
        foreach (var point in posts)
        {
            var post = new Node3D { Position = Floor.ToWorld(point) };
            all.AddChild(post);
            post.AddChild(new MeshInstance3D { Mesh = foot, MaterialOverride = material, Position = new Vector3(0f, 0.025f, 0f) });
            post.AddChild(new MeshInstance3D { Mesh = housing, MaterialOverride = material, Position = new Vector3(0f, PostHeight - 0.06f, 0f) });
            post.AddChild(new MeshInstance3D { Mesh = pole, MaterialOverride = material, Position = new Vector3(0f, PostHeight / 2f, 0f) });
            post.AddChild(new MeshInstance3D { Mesh = top, MaterialOverride = material, Position = new Vector3(0f, PostHeight, 0f) });
        }
    }
}
