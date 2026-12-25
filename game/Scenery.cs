using Godot;

namespace WaitingSimulator.Game;

/// <summary>
/// The world, built in code and cel shaded (<see cref="Toon"/>): light, a floor with the lane marked on it, a low-poly
/// <see cref="Figure"/> for each agent and the clerk, the voices cues play through and the debug overlay.
/// </summary>
internal static class Scenery
{
    private const float FloorSize = 30f;
    private const float FloorTile = 0.6f;

    /// <summary>How high the lane's fill and tape sit off the floor, so neither flickers into it.</summary>
    private const float FillHeight = 0.004f;
    private const float TapeHeight = 0.006f;
    private const float TapeWidth = 0.05f;
    private const float MarkerHeight = 0.008f;
    private const float MarkerDepth = 0.12f;

    private static readonly Color Background = new(0.62f, 0.64f, 0.66f);
    /// <summary>The warm fill that lights what the sun does not, so the shaded band reads as shade rather than dark.</summary>
    private static readonly Color Ambient = new(1f, 0.97f, 0.92f);


    /// <summary>Washes out the scene behind the result screen, so its text never sits on a face.</summary>
    private static readonly Color ResultBackdrop = new(1f, 1f, 1f, 0.7f);

    /// <summary>For text laid out in padded columns, which only line up when every character is as wide.</summary>
    private static readonly SystemFont Monospace = new() { FontNames = ["monospace"] };

    /// <summary>Adds the light, the sky and a floor of <paramref name="floor"/> tiles centered on <paramref name="center"/> to <paramref name="parent"/>.</summary>
    public static void AddRoom(Node parent, Vector3 center, Paint floor)
    {
        parent.AddChild(new WorldEnvironment
        {
            Name = "Environment",
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = Background,
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Ambient,
                AmbientLightEnergy = 0.55f,
            },
        });
        parent.AddChild(new DirectionalLight3D
        {
            Name = "Light",
            RotationDegrees = new Vector3(-55f, 30f, 0f),
            LightEnergy = 0.75f,
            ShadowEnabled = true,
        });
        parent.AddChild(new MeshInstance3D
        {
            Name = "Floor",
            Mesh = new PlaneMesh { Size = new Vector2(FloorSize, FloorSize) },
            MaterialOverride = Toon.Tiled(ToColor(floor), FloorTile),
            Position = center with { Y = 0f },
        });
    }

    /// <summary>
    /// Paints <paramref name="marking"/> on the floor: a fill over every strip and cap, and tape along the strips' edges.
    /// Returns the fill's material, which the caller tints to show where the player stands.
    /// </summary>
    public static ShaderMaterial Lane(Node parent, LaneMarking marking)
    {
        var fill = Toon.Tintable(ToColor(LaneMarking.Fill(LaneState.InLine)));
        var tape = Toon.Of(ToColor(LaneMarking.Tape));
        var lane = new Node3D { Name = "Lane" };
        parent.AddChild(lane);
        foreach (var strip in marking.Strips)
        {
            var yaw = Floor.YawFacing(strip.To - strip.From);
            var across = System.Numerics.Vector2.Normalize(new(strip.From.Y - strip.To.Y, strip.To.X - strip.From.X));
            lane.AddChild(new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(marking.HalfWidth * 2f, strip.Length) },
                MaterialOverride = fill,
                Position = Floor.ToWorld(strip.Center, FillHeight),
                Rotation = new Vector3(0f, yaw, 0f),
            });
            foreach (var side in new[] { -1f, 1f })
            {
                lane.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(TapeWidth, 0.002f, strip.Length) },
                    MaterialOverride = tape,
                    Position = Floor.ToWorld(strip.Center + (across * side * (marking.HalfWidth - (TapeWidth / 2f))), TapeHeight),
                    Rotation = new Vector3(0f, yaw, 0f),
                });
            }
        }

        // The caps' tops sit just under the strips', so the two never fight where they overlap.
        foreach (var cap in marking.Caps)
        {
            lane.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = marking.HalfWidth, BottomRadius = marking.HalfWidth, Height = FillHeight * 0.75f },
                MaterialOverride = fill,
                Position = Floor.ToWorld(cap, FillHeight * 0.375f),
            });
        }

        return fill;
    }

    /// <summary>The bar painted across the lane at a held place, hidden until there is one.</summary>
    public static MeshInstance3D HeldMarker(Node parent, LaneMarking marking)
    {
        var marker = new MeshInstance3D
        {
            Name = "HeldPlace",
            Mesh = new BoxMesh { Size = new Vector3(marking.HalfWidth * 2f, 0.002f, MarkerDepth) },
            MaterialOverride = Toon.Of(ToColor(LaneMarking.HeldPaint)),
            Visible = false,
        };
        parent.AddChild(marker);
        return marker;
    }

    /// <summary>Shows <paramref name="held"/> on <paramref name="marker"/>, its width shrinking with the hold left, or hides it.</summary>
    public static void Show(MeshInstance3D marker, HeldMarker? held)
    {
        marker.Visible = held is not null;
        if (held is { } place)
        {
            marker.Position = Floor.ToWorld(place.Point, MarkerHeight);
            marker.Rotation = new Vector3(0f, Floor.YawFacing(place.TowardFront), 0f);
            marker.Scale = new Vector3(MathF.Max(place.Left, 0.05f), 1f, 1f);
        }
    }

    /// <summary>How high a dropped ticket's center sits off the floor, in meters.</summary>
    public const float TicketHeight = 0.006f;

    /// <summary>The player's ticket lying on the floor, hidden until it drops: a small white slip.</summary>
    public static MeshInstance3D Ticket(Node parent)
    {
        var ticket = new MeshInstance3D
        {
            Name = "Ticket",
            Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.004f, 0.07f) },
            MaterialOverride = Toon.Of(new Color(0.95f, 0.94f, 0.88f)),
            Rotation = new Vector3(0f, 0.4f, 0f),
            Visible = false,
        };
        parent.AddChild(ticket);
        return ticket;
    }

    /// <summary>How high above the floor a speech bubble floats, in meters: over the head of someone talking, and over their stage mark.</summary>
    public const float SpeechHeight = 2.2f;

    /// <summary>A "..." over the head of the person making small talk, hidden until they start; it always faces the eyes.</summary>
    public static Label3D SpeechBubble(Node parent)
    {
        var bubble = new Label3D
        {
            Name = "SpeechBubble",
            Text = "...",
            FontSize = 96,
            Modulate = Colors.Black,
            OutlineModulate = Colors.White,
            OutlineSize = 24,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Visible = false,
        };
        parent.AddChild(bubble);
        return bubble;
    }

    /// <summary>The stage mark over <paramref name="figure"/>'s head, hidden until it has one; it always faces the eyes.</summary>
    public static Label3D StageMark(Node3D figure)
    {
        var mark = new Label3D
        {
            Name = "StageMark",
            FontSize = 64,
            PixelSize = 0.004f,
            OutlineModulate = new Color(0.1f, 0.09f, 0.09f),
            OutlineSize = 20,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0f, Game.StageMark.Height, 0f),
            Visible = false,
        };
        figure.AddChild(mark);
        return mark;
    }

    /// <summary>Shows <paramref name="shown"/> on <paramref name="mark"/>, or hides it.</summary>
    public static void Show(Label3D mark, StageMark? shown)
    {
        mark.Visible = shown is not null;
        if (shown is { } stage)
        {
            mark.Text = stage.Text;
            mark.Modulate = ToColor(stage.Paint);
        }
    }

    /// <summary><paramref name="paint"/> as a Godot color.</summary>
    public static Color ToColor(Paint paint) => new(paint.R, paint.G, paint.B);

    /// <summary>A figure standing on the floor, sized and colored by <paramref name="look"/>.</summary>
    public static FigureNode Figure(string name, Look look)
    {
        var root = new Node3D { Name = name, Scale = new Vector3(look.HeightScale * look.Build, look.HeightScale, look.HeightScale) };
        var limbs = new Dictionary<Limb, Node3D> { [Limb.Body] = root };
        foreach (var limb in Enum.GetValues<Limb>().Where(limb => limb != Limb.Body).OrderBy(limb => Game.Figure.Parent(limb) != Limb.Body))
        {
            var parent = Game.Figure.Parent(limb);
            var pivot = new Node3D { Name = limb.ToString(), Position = ToGodot(Game.Figure.Pivot(limb) - Game.Figure.Pivot(parent)) };
            limbs[parent].AddChild(pivot);
            limbs[limb] = pivot;
        }

        // A broad figure's head is no broader for it.
        limbs[Limb.Head].Scale = new Vector3(1f / look.Build, 1f, 1f);

        var parts = new Dictionary<string, Node3D>();
        foreach (var part in Game.Figure.Parts.Where(part => look.Wears.HasFlag(part.Wear)))
        {
            var mesh = new MeshInstance3D
            {
                Name = part.Name,
                Mesh = Mesh(part),
                MaterialOverride = Toon.Of(ToColor(look.Of(part.Swatch)), Edging(part), rounded: true),
                Position = ToGodot(part.Center),
            };
            limbs[part.Limb].AddChild(mesh);
            parts[part.Name] = mesh;
        }

        var figure = new FigureNode(root, limbs, parts);
        figure.Pose(0f, Gesture.None);
        return figure;
    }

    /// <summary>How loud footsteps are next to voices, in decibels: heard, not noticed.</summary>
    private const float FeetDb = -9f;

    /// <summary>How loud the room is, in decibels: under everything.</summary>
    private const float RoomDb = -14f;

    /// <summary>A voice at <paramref name="parent"/>'s spot, for its cues.</summary>
    public static AudioStreamPlayer3D Voice(Node3D parent)
    {
        var voice = new AudioStreamPlayer3D { Name = "Voice", Position = new Vector3(0f, Game.Figure.EyeHeight, 0f) };
        parent.AddChild(voice);
        return voice;
    }

    /// <summary>Where <paramref name="parent"/>'s footsteps sound from: its feet.</summary>
    public static AudioStreamPlayer3D Feet(Node3D parent)
    {
        var feet = new AudioStreamPlayer3D { Name = "Feet", VolumeDb = FeetDb };
        parent.AddChild(feet);
        return feet;
    }

    /// <summary>The room's sound, looping under everything from the start.</summary>
    public static void RoomTone(Node parent)
    {
        var loop = SoundLoop.Of(Sounds.Make(new Sound(SoundName.Room, 0)));
        var stream = Sound(loop.Samples);
        stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        stream.LoopEnd = loop.End;
        var player = new AudioStreamPlayer { Name = "Room", Stream = stream, VolumeDb = RoomDb, Autoplay = true };
        parent.AddChild(player);
    }

    /// <summary><paramref name="sound"/> as a stream a voice can play.</summary>
    public static AudioStreamWav Sound(Sound sound) => Sound(Sounds.Make(sound));

    private static AudioStreamWav Sound(float[] samples) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = Synth.MixRate,
        Stereo = false,
        Data = Synth.Pcm16(samples),
    };

    /// <summary>The debug overlay, hidden until toggled: a label in the top left corner, over the 3D view.</summary>
    public static Label Overlay(Node parent)
    {
        var layer = new CanvasLayer { Name = "Overlay" };
        var label = new Label { Name = "Text", Position = new Vector2(12f, 12f), Visible = false };
        label.AddThemeColorOverride("font_color", Colors.Black);
        label.AddThemeFontOverride("font", Monospace);
        layer.AddChild(label);
        parent.AddChild(layer);
        return label;
    }

    /// <summary>The HUD: a label at the top of the view, empty when the difficulty shows nothing.</summary>
    public static Label Hud(Node parent) => TopLabel(parent, "Hud", 12f);

    /// <summary>How tall the phone stands on screen, as a share of the view's height.</summary>
    private const float PhoneShare = 0.62f;

    /// <summary>
    /// The player's phone, held up from the bottom of the view: a dark body with a pale screen whose text is the label
    /// returned. Its layer is hidden until the phone comes up; <see cref="RaisePhone"/> slides it.
    /// </summary>
    public static (CanvasLayer Layer, Label Screen) Phone(Node parent)
    {
        var layer = new CanvasLayer { Name = "Phone", Visible = false };
        var body = new Panel { Name = "Body" };
        body.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        body.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.12f, 0.12f, 0.14f),
            CornerRadiusTopLeft = 28,
            CornerRadiusTopRight = 28,
            CornerRadiusBottomLeft = 28,
            CornerRadiusBottomRight = 28,
            BorderColor = Colors.Black,
            BorderWidthLeft = 4,
            BorderWidthRight = 4,
            BorderWidthTop = 4,
            BorderWidthBottom = 4,
        });
        var screen = new Label
        {
            Name = "Screen",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        screen.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        screen.OffsetLeft = 16f;
        screen.OffsetRight = -16f;
        screen.OffsetTop = 40f;
        screen.OffsetBottom = -48f;
        screen.AddThemeColorOverride("font_color", new Color(0.1f, 0.12f, 0.14f));
        screen.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new Color(0.86f, 0.9f, 0.92f), ContentMarginTop = 18f, ContentMarginLeft = 10f, ContentMarginRight = 10f });
        body.AddChild(screen);
        layer.AddChild(body);
        parent.AddChild(layer);
        return (layer, screen);
    }

    /// <summary>Sizes the phone to a view of <paramref name="view"/> and slides it up <paramref name="raised"/> of the way, from 0 down to 1 up.</summary>
    public static void RaisePhone(CanvasLayer layer, Vector2 view, float raised)
    {
        layer.Visible = raised > 0f;
        var body = layer.GetNode<Panel>("Body");
        var height = view.Y * PhoneShare;
        var width = height * 0.5f;
        body.Size = new Vector2(width, height);
        body.Position = new Vector2((view.X - width) / 2f, view.Y - (height * (0.85f * raised)));
    }

    /// <summary>A short notice, such as the difficulty just picked: a label under the HUD, hidden until shown.</summary>
    public static Label Notice(Node parent)
    {
        var label = TopLabel(parent, "Notice", 64f);
        label.Visible = false;
        return label;
    }

    /// <summary>The result screen, hidden until the player reaches the counter: a label in the middle of the view, over a wash.</summary>
    public static Label Result(Node parent)
    {
        var layer = new CanvasLayer { Name = "Result" };
        var label = new Label
        {
            Name = "Text",
            Visible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        label.AddThemeColorOverride("font_color", Colors.Black);
        label.AddThemeFontOverride("font", Monospace);
        label.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = ResultBackdrop });
        layer.AddChild(label);
        parent.AddChild(layer);
        return label;
    }

    /// <summary>How to play, shown at the start of a level: a panel of text along the bottom of the view.</summary>
    public static Label HowToPlay(Node parent)
    {
        var label = Boxed(parent, "HowToPlay", Control.LayoutPreset.BottomWide, -24f);
        label.Text = Game.HowToPlay.Text;
        return label;
    }

    private static Label TopLabel(Node parent, string name, float top) => Boxed(parent, name, Control.LayoutPreset.TopWide, top);

    /// <summary>How big the player's on-screen text is, in pixels.</summary>
    private const int TextSize = 20;

    /// <summary>The pale panel behind the player's on-screen text, so it reads over whatever the scene puts behind it.</summary>
    private static readonly StyleBoxFlat TextPanel = new()
    {
        BgColor = new Color(1f, 0.99f, 0.96f, 0.88f),
        CornerRadiusTopLeft = 10,
        CornerRadiusTopRight = 10,
        CornerRadiusBottomLeft = 10,
        CornerRadiusBottomRight = 10,
        ContentMarginLeft = 16f,
        ContentMarginRight = 16f,
        ContentMarginTop = 8f,
        ContentMarginBottom = 8f,
    };

    /// <summary>
    /// A centered label on a panel as wide as its text, <paramref name="offset"/> pixels from the edge of the view
    /// <paramref name="edge"/> names: down from the top, or (negative) up from the bottom.
    /// </summary>
    private static Label Boxed(Node parent, string name, Control.LayoutPreset edge, float offset)
    {
        var layer = new CanvasLayer { Name = name };
        var row = new HBoxContainer { Name = "Row", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.SetAnchorsPreset(edge);
        if (edge == Control.LayoutPreset.BottomWide)
        {
            row.GrowVertical = Control.GrowDirection.Begin;
            row.OffsetBottom = offset;
        }
        else
        {
            row.OffsetTop = offset;
        }

        var label = new Label { Name = "Text", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", new Color(0.1f, 0.09f, 0.09f));
        label.AddThemeFontSizeOverride("font_size", TextSize);
        label.AddThemeStyleboxOverride("normal", TextPanel);
        row.AddChild(label);
        layer.AddChild(row);
        parent.AddChild(layer);
        return label;
    }

    /// <summary>Writes <paramref name="text"/> on <paramref name="label"/>, and hides its panel while there is nothing to say.</summary>
    public static void Write(Label label, string text)
    {
        label.Text = text;
        label.Visible = text.Length > 0;
    }

    /// <summary>A part's mesh, with as few sides as still read as its shape, which the toon shader shows as facets.</summary>
    private static Mesh Mesh(FigurePart part) => part.Shape switch
    {
        PartShape.Box when part.Taper == 1f => new BoxMesh { Size = ToGodot(part.Size) },
        PartShape.Box => TaperedBox(ToGodot(part.Size), part.Taper),
        PartShape.Capsule => new CapsuleMesh { Radius = part.Size.X / 2f, Height = part.Size.Y, RadialSegments = 8, Rings = 1 },
        PartShape.Sphere => new SphereMesh { Radius = part.Size.X / 2f, Height = part.Size.X, RadialSegments = 8, Rings = 4 },
        _ => Loft(part.Rings ?? []),
    };

    /// <summary>How many sides a loft's cross-sections have: enough that a limb reads as round, few enough to stay low-poly.</summary>
    private const int LoftSides = 12;

    /// <summary>
    /// Cross-sections through <paramref name="rings"/>, bottom to top, joined side to side and capped at both ends. Its
    /// normals are smooth, so it shades as one rounded shape and the ink line round it stays whole.
    /// </summary>
    private static ArrayMesh Loft(IReadOnlyList<Ring> rings)
    {
        // Corners half a side off the axes put flat faces to the front, back and sides, at each ring's half sizes.
        var step = MathF.Tau / LoftSides;
        var stretch = 1f / MathF.Cos(step / 2f);
        Vector3[] Outline(Ring ring) =>
        [
            .. Enumerable.Range(0, LoftSides).Select(k => (step / 2f) + (k * step)).Select(angle =>
                new Vector3(ring.HalfWidth * stretch * MathF.Cos(angle), ring.Height, ring.Back + (ring.HalfDepth * stretch * MathF.Sin(angle)))),
        ];

        var tool = new SurfaceTool();
        tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
        var outlines = rings.Select(Outline).ToArray();
        for (var r = 1; r < outlines.Length; r++)
        {
            var axis = new Vector3(0f, (rings[r - 1].Height + rings[r].Height) / 2f, (rings[r - 1].Back + rings[r].Back) / 2f);
            for (var k = 0; k < LoftSides; k++)
            {
                var (a, b, c, d) = (outlines[r - 1][k], outlines[r - 1][(k + 1) % LoftSides], outlines[r][(k + 1) % LoftSides], outlines[r][k]);
                var outward = ((a + b + c + d) / 4f) - axis;
                Face(tool, a, b, c, outward);
                Face(tool, a, c, d, outward);
            }
        }

        foreach (var (outline, ring, up) in new[] { (outlines[0], rings[0], -1f), (outlines[^1], rings[^1], 1f) })
        {
            var middle = new Vector3(0f, ring.Height, ring.Back);
            for (var k = 0; k < LoftSides; k++)
            {
                Face(tool, middle, outline[k], outline[(k + 1) % LoftSides], Vector3.Up * up);
            }
        }

        tool.Index();
        tool.GenerateNormals();
        return tool.Commit();
    }

    /// <summary>Adds the triangle <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/> facing <paramref name="outward"/>.</summary>
    private static void Face(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        // Godot draws a triangle's front where its corners run clockwise, which is where their cross product points away.
        Vector3[] corners = (b - a).Cross(c - a).Dot(outward) > 0f ? [a, c, b] : [a, b, c];
        foreach (var corner in corners)
        {
            tool.AddVertex(corner);
        }
    }

    /// <summary>A box <paramref name="size"/> big at its top whose bottom is <paramref name="taper"/> as wide and deep.</summary>
    private static ArrayMesh TaperedBox(Vector3 size, float taper)
    {
        Vector3 Corner(int x, int y, int z)
        {
            var scale = y > 0 ? 0.5f : 0.5f * taper;
            return new Vector3(x * size.X * scale, y * size.Y * 0.5f, z * size.Z * scale);
        }

        var tool = new SurfaceTool();
        tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
        foreach (var axis in new[] { 0, 1, 2 })
        {
            foreach (var side in new[] { -1, 1 })
            {
                int[][] square = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
                var quad = square.Select(uv => axis switch
                {
                    0 => Corner(side, uv[0], uv[1]),
                    1 => Corner(uv[0], side, uv[1]),
                    _ => Corner(uv[0], uv[1], side),
                }).ToArray();
                var outward = (quad[0] + quad[1] + quad[2] + quad[3]) / 4f;
                foreach (var (a, b, c) in new[] { (quad[0], quad[1], quad[2]), (quad[0], quad[2], quad[3]) })
                {
                    // Godot draws a triangle's front where its corners run clockwise, which is where their cross product points away.
                    var flipped = (b - a).Cross(c - a).Dot(outward) > 0f;
                    var normal = (b - a).Cross(c - a).Normalized() * (flipped ? 1f : -1f);
                    Vector3[] corners = flipped ? [a, c, b] : [a, b, c];
                    foreach (var corner in corners)
                    {
                        tool.SetNormal(normal);
                        tool.AddVertex(corner);
                    }
                }
            }
        }

        return tool.Commit();
    }

    /// <summary>Narrower than this, in meters, a part is too small to carry an ink line.</summary>
    private const float InkedWidth = 0.035f;

    /// <summary>The face's marks, the nose and the ears are too small to carry an ink line; every other part has one that follows its shape.</summary>
    private static Edging Edging(FigurePart part) => part switch
    {
        { Swatch: Swatch.Features } => Game.Edging.None,
        _ when part.Size.X < InkedWidth => Game.Edging.None,
        { Shape: PartShape.Box } => Game.Edging.Square,
        _ => Game.Edging.Round,
    };

    private static Vector3 ToGodot(System.Numerics.Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
