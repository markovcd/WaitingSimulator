using Godot;
using WaitingSim;

namespace WaitingSimulator.Game;

/// <summary>
/// The client's root node: loads the level, builds placeholder scenery and a figure per agent for it, and each frame
/// turns input into the player's command, steps the sim, shows where it put everyone and how they stand, and plays the
/// cues its events call for. How to play shows at the start until the player walks off. Once the player reaches the
/// counter or is kicked out, input stops and the result screen shows until they line up again. The HUD shows what the
/// difficulty allows; F2 cycles the difficulty and remembers it for the next launch, and <c>-- --difficulty easy</c>
/// starts on one. F5 re-reads the data
/// files and restarts the level on them. F3 toggles the debug overlay. Esc frees the mouse and a click in the window
/// takes it back. <c>-- --level &lt;name&gt;</c> starts on another level and F6 moves to the next; a crowd level plays in
/// its own scene (<see cref="CrowdClient"/>). Started with <c>-- --smoke</c>, it plays a few frames, logs the overlay
/// and quits, which is how the gate checks the game starts under Godot; a data problem quits with exit code 1.
/// </summary>
public sealed partial class Client : Node3D
{
    internal const string LevelName = Levels.Default;
    private const int SmokeFrames = 10;

    /// <summary>Ticks between neighbors' strides, so a line stepping up does not walk in step.</summary>
    private const float StrideOffsetTicks = 13f;

    /// <summary>How long a notice stays up, in seconds.</summary>
    private const double NoticeSeconds = 2.0;

    /// <summary>How long the problems that kept a reload stay up, in seconds: long enough to read a field name.</summary>
    private const double ProblemSeconds = 8.0;

    // The difficulty outlives the scene, so lining up again keeps the one the player picked.
    private static Difficulty? difficulty;

    /// <summary>How long the errand's heading stays up as a stop starts.</summary>
    private const double DaySeconds = 6;

    internal const string LineScene = "res://Client.tscn";
    private const string CrowdScene = "res://Crowd.tscn";

    /// <summary>Where the settings that outlive a launch are kept, in the user's folder Godot gives the game.</summary>
    private const string SettingsPath = "user://settings.json";

    // Data a reload read, and its notice, handed to the scene it restarts.
    private static (GameData Data, string Notice)? reloaded;

    private readonly Dictionary<Sound, AudioStreamWav> sounds = [];
    private readonly List<AudioStreamPlayer3D> feet = [];
    private readonly Footfalls footfalls = new();
    private bool smoke;
    private CameraView view;
    private int frames;
    private Tuning? tuning;
    private Level? level;
    private Driver? driver;
    private Head? head;
    private Motion? motion;
    private Camera3D? camera;
    private TouchControls? touch;
    private Label? overlay;
    private Label? result;
    private Label? howToPlay;
    private Label? hud;
    private Label? notice;
    private readonly BackPresses backs = new();
    private double noticeLeft;
    private readonly List<FigureNode?> bodies = [];
    private readonly List<Label3D?> marks = [];
    private FigureNode? clerk;
    private ShaderMaterial? laneFill;
    private MeshInstance3D? heldMarker;
    private MeshInstance3D? ticket;
    private Label3D? speech;
    private CanvasLayer? phone;
    private Label? phoneScreen;
    private readonly List<AudioStreamPlayer3D> voices = [];

    /// <inheritdoc/>
    public override void _Ready()
    {
        smoke = OS.GetCmdlineUserArgs().Contains("--smoke");
        var problems = new List<string>();
        view = CameraViews.From(OS.GetCmdlineUserArgs(), problems);
        Levels.Playing ??= Levels.From(OS.GetCmdlineUserArgs(), problems);
        if (difficulty is null)
        {
            var (settings, problem) = Settings.Load(ProjectSettings.GlobalizePath(SettingsPath));
            if (problem is not null)
            {
                problems.Add(problem);
            }

            difficulty = Difficulties.From(OS.GetCmdlineUserArgs(), settings.Difficulty, problems);
        }

        foreach (var problem in problems)
        {
            GD.PrintErr(problem);
        }

        if (Levels.IsCrowd(DataFolder(), Levels.Playing))
        {
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, CrowdScene);
            return;
        }

        var data = reloaded is { Data: var fresh } ? new Parsed<GameData>(fresh, []) : GameData.Load(DataFolder(), Levels.Playing);
        if (data.Value is not { } loaded)
        {
            foreach (var problem in data.Problems)
            {
                GD.PrintErr(problem);
            }

            GetTree().Quit(1);
            return;
        }

        Controls.Register();
        tuning = loaded.Tuning;
        level = loaded.Level;
        driver = new Driver(level.Start(tuning), level.Player);
        motion = new Motion();
        var player = driver.Current.Agents[level.Player.Value].Position;
        head = new Head(Floor.YawFacing(level.Lane.TowardFront(player)));
        Build();
        if (reloaded is { Notice: var said })
        {
            Notify(said);
            reloaded = null;
        }
        else if (Campaign.Running is { } day && !smoke)
        {
            Notify(DayScreen.Heading(day, name => Levels.Dressing(DataFolder(), name).Dressing.Title), DaySeconds);
        }

        Place();
        if (!smoke)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        if (driver is null || head is null || level is null || motion is null || tuning is null)
        {
            return;
        }

        var look = Input.GetVector(Controls.LookLeft, Controls.LookRight, Controls.LookUp, Controls.LookDown);
        var turn = Controls.StickRadiansPerSecond * (float)delta;
        head.Turn(-look.X * turn, -look.Y * turn);
        var swipe = (touch?.TakeLook() ?? Vector2.Zero) * Controls.TouchRadiansPerPixel;
        head.Turn(-swipe.X, -swipe.Y);
        var phoneHeld = Input.IsActionPressed(Controls.Phone);
        head.GlancingBack = Input.IsActionPressed(Controls.GlanceBack) && !phoneHeld;
        var stick = Input.GetVector(Controls.MoveLeft, Controls.MoveRight, Controls.MoveForward, Controls.MoveBack);
        var ended = Ended();
        var events = driver.Advance(delta, ended ? Command.Idle : Floor.Walk(new(stick.X, stick.Y), head.Yaw) with { GlancingBack = head.GlancingBack, LetPast = Input.IsActionJustPressed(Controls.LetPast), Phone = phoneHeld });
        head.RaisePhone(phoneHeld && !ended, (float)delta);
        AddNewcomers();
        if (!ended && Ended())
        {
            result!.Text = Finished(driver.Current.Agents[level.Player.Value]);
            result.Visible = true;
        }

        foreach (var cue in Cues.From(events, driver.Current))
        {
            motion.Show(cue, driver.Current.Tick);
            var voice = voices[cue.Agent.Value];
            voice.Stream = sounds[Sounds.For(cue)];
            voice.Play();
        }

        Place();
        Walk();
        howToPlay!.Visible = !Ended() && HowToPlay.Shown(driver.Current, level);
        Scenery.Write(hud!, Ended() ? "" : Hud.Text(driver.Current, level.Player, tuning, Difficulty));
        noticeLeft -= delta;
        notice!.Visible = noticeLeft > 0;
        if (overlay!.Visible)
        {
            overlay.Text = Overlay.Text(driver.Current, level, tuning);
        }

        if (smoke && ++frames == SmokeFrames)
        {
            GD.Print($"Client ready; sim {typeof(Sim).Assembly.GetName().Version}; level {Levels.Playing}, {frames} frames.\n"
                + Overlay.Text(driver.Current, level, tuning)
                + $"\nHUD ({Difficulties.Name(Difficulty)}): {hud!.Text}");
            GetTree().Quit();
        }
    }

    /// <inheritdoc/>
    public override void _Notification(int what)
    {
        // A level that failed to load has no notice to show, so back leaves it at once.
        if (what != NotificationWMGoBackRequest)
        {
            return;
        }

        if (backs.Leaves(Time.GetTicksMsec() / 1000.0, Ended() || notice is null))
        {
            ToMenu(GetTree());
        }
        else
        {
            Notify(BackPresses.Again, BackPresses.AgainSeconds);
        }
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            head?.Turn(-motion.ScreenRelative.X * Controls.MouseRadiansPerPixel, -motion.ScreenRelative.Y * Controls.MouseRadiansPerPixel);
        }
        else if (@event.IsActionPressed(Controls.LineUpAgain) && Ended())
        {
            GoOn(GetTree());
        }
        else if (@event.IsActionPressed("ui_cancel") && Ended())
        {
            ToMenu(GetTree());
        }
        else if (@event.IsActionPressed(Controls.ReloadTuning))
        {
            Reload();
        }
        else if (@event.IsActionPressed(Controls.NextLevel) && Campaign.Running is null)
        {
            PlayNext(GetTree());
        }
        else if (@event.IsActionPressed(Controls.CycleDifficulty))
        {
            Notify(CycleDifficulty());
        }
        else if (@event.IsActionPressed(Controls.DebugOverlay))
        {
            overlay!.Visible = !overlay.Visible;
        }
        else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && !smoke)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
        else if (@event.IsActionPressed("ui_cancel"))
        {
            Input.MouseMode = Input.MouseMode == Input.MouseModeEnum.Captured ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        }
    }

    internal static Difficulty Difficulty => difficulty ?? Difficulty.Normal;

    /// <summary>Moves to the next difficulty and remembers it for the next launch; returns the notice saying which.</summary>
    internal static string CycleDifficulty()
    {
        difficulty = Difficulties.Next(Difficulty);
        foreach (var problem in Settings.Save(ProjectSettings.GlobalizePath(SettingsPath), new Settings(Difficulty)))
        {
            GD.PrintErr(problem);
        }

        return $"DIFFICULTY: {Difficulties.Name(Difficulty).ToUpperInvariant()}";
    }

    /// <summary>
    /// The result screen for <paramref name="you"/> once the level has ended: in arcade, with the score and the best kept;
    /// in the campaign, with what the day does next.
    /// </summary>
    private string Finished(AgentSnapshot you)
    {
        var score = tuning!.Score is { } scoring ? Score.Of(you, scoring) : null;
        var played = Levels.Playing ?? Levels.Default;
        if (Campaign.Running is null)
        {
            return ResultScreen.Text(you, score, score is null ? null : BestsKept.Keep(played, Difficulty, score)) + ResultScreen.Again;
        }

        var ended = you.ReachedCounterAt ?? you.KickedOutAt ?? you.TurnedAwayAt ?? driver!.Current.Tick;
        var errand = Campaign.Running.Current;
        var day = Campaign.Finish(Day.Outcome(you), ended, score?.Points ?? 0);
        var twisted = day.Next == DayNext.Twisted;
        var best = day.Next == DayNext.Done ? BestsKept.Keep(Campaign.DayName, Difficulty, day.Points, "DAY DONE") : null;
        return ResultScreen.Text(you, twisted ? null : score, null, twisted ? errand.Twist : null)
            + DayScreen.Text(day, level => Levels.Dressing(DataFolder(), level).Dressing.Title, best);
    }

    /// <summary>After a result: the same level again in arcade; in the campaign, the day's next stop, or the menu once the day is over.</summary>
    internal static void GoOn(SceneTree tree)
    {
        if (Campaign.Running is not { } day)
        {
            tree.ReloadCurrentScene();
            return;
        }

        if (day.Over)
        {
            ToMenu(tree);
            return;
        }

        Levels.Playing = day.Current.Level;
        reloaded = null;
        tree.CallDeferred(SceneTree.MethodName.ChangeSceneToFile, Levels.IsCrowd(DataFolder(), Levels.Playing) ? CrowdScene : LineScene);
    }

    /// <summary>Back to the title menu, giving up any day in progress.</summary>
    internal static void ToMenu(SceneTree tree)
    {
        Campaign.Stop();
        reloaded = null;
        tree.CallDeferred(SceneTree.MethodName.ChangeSceneToFile, Menu.Scene);
    }

    /// <summary>Plays <paramref name="name"/> in arcade, in the scene its kind plays in.</summary>
    internal static void Play(SceneTree tree, string name)
    {
        Levels.Playing = name;
        reloaded = null;
        tree.CallDeferred(SceneTree.MethodName.ChangeSceneToFile, Levels.IsCrowd(DataFolder(), name) ? CrowdScene : LineScene);
    }

    /// <summary>Starts the next level in <c>data/levels/</c>, in the scene its kind plays in.</summary>
    internal static void PlayNext(SceneTree tree)
    {
        Levels.Playing = Levels.Next(DataFolder(), Levels.Playing ?? Levels.Default);
        reloaded = null;
        tree.CallDeferred(SceneTree.MethodName.ChangeSceneToFile, Levels.IsCrowd(DataFolder(), Levels.Playing) ? CrowdScene : LineScene);
    }

    /// <summary>Shows <paramref name="text"/> under the HUD for <paramref name="seconds"/>.</summary>
    private void Notify(string text, double seconds = NoticeSeconds)
    {
        notice!.Text = text;
        noticeLeft = seconds;
    }

    /// <summary>Re-reads the data files and restarts the level on them; a file with problems keeps the level as it is.</summary>
    private void Reload()
    {
        var (data, text) = TuningReload.Try(DataFolder(), Levels.Playing ?? LevelName);
        if (data is null)
        {
            GD.PrintErr(text);
            Notify(text, ProblemSeconds);
            return;
        }

        GD.Print(text);
        reloaded = (data, text);
        GetTree().ReloadCurrentScene();
    }

    /// <summary>Whether the level has ended: the player reached the counter or was kicked out of the line.</summary>
    private bool Ended() => driver is not null && level is not null
        && driver.Current.Agents[level.Player.Value] is { ReachedCounterAt: not null } or { KickedOutAt: not null } or { TurnedAwayAt: not null };

    /// <summary>The folder the data files are read from (<see cref="ShippedData"/>).</summary>
    internal static string DataFolder() => ShippedData.Folder();

    private void Build()
    {
        var front = level!.Lane.Points[0];
        var back = level.Lane.Points[^1];
        var (dressing, problems) = Levels.Dressing(DataFolder(), Levels.Playing ?? LevelName);
        foreach (var problem in problems)
        {
            GD.PrintErr(problem);
        }

        var palette = Palette.Of(dressing.Theme);
        Scenery.AddRoom(this, Floor.ToWorld((front + back) / 2f), palette.Floor);
        var marking = LaneMarking.Of(level.Lane);
        laneFill = Scenery.Lane(this, marking);
        Furniture.Posts(this, SetDressing.Posts(level.Lane));
        Furniture.Belts(this, SetDressing.Belts(level.Lane));
        var towardLine = -level.Lane.TowardFront(level.Clerk);
        if (SetDressing.LineCounter(level.Lane, level.Clerk) is { } counter)
        {
            Furniture.Counter(this, counter, palette);
            if (dressing.Theme == Theme.PostOffice)
            {
                Furniture.Window(this, counter);
            }
        }

        Furniture.Room(this, level.Clerk, towardLine, dressing.Sign, palette, dressing.Posters, view == CameraView.Above);
        switch (dressing.Theme)
        {
            case Theme.Pharmacy:
                Furniture.Shelves(this, level.Clerk, towardLine, dressing.Theme);
                Furniture.Cross(this, level.Clerk, towardLine, palette);
                Furniture.Aisles(this, SetDressing.Aisles(level.Lane, level.Clerk, towardLine, level.Entrance, level.Exit));
                break;
            case Theme.Airport:
                Furniture.Security(this, level.Clerk, towardLine, palette);
                break;
        }

        if (SetDressing.HasChairs(dressing.Theme))
        {
            Furniture.Chairs(this, SetDressing.Chairs(level.Clerk, towardLine));
        }

        Furniture.Plants(this, SetDressing.Plants(level.Clerk, towardLine));
        heldMarker = Scenery.HeldMarker(this, marking);
        ticket = Scenery.Ticket(this);
        speech = Scenery.SpeechBubble(this);
        (phone, phoneScreen) = Scenery.Phone(this);

        foreach (var sound in Sounds.All())
        {
            sounds[sound] = Scenery.Sound(sound);
        }

        Scenery.RoomTone(this);

        camera = new Camera3D { Name = "Eyes", Current = true };
        AddChild(camera);
        AddNewcomers();

        clerk = Scenery.Figure("Clerk", Figure.Clerk);
        clerk.Root.Position = Floor.ToWorld(level.Clerk);
        clerk.Root.Rotation = new Vector3(0f, Floor.YawFacing(towardLine), 0f);
        AddChild(clerk.Root);
        overlay = Scenery.Overlay(this);
        result = Scenery.Result(this);
        howToPlay = Scenery.HowToPlay(this);
        hud = Scenery.Hud(this);
        notice = Scenery.Notice(this);
        touch = TouchControls.AddTo(this, TouchButton.Line);
    }

    /// <summary>Builds a figure and a voice for every agent the sim has that the scene does not yet; the player gets the eyes' voice.</summary>
    private void AddNewcomers()
    {
        foreach (var agent in driver!.Current.Agents.Skip(bodies.Count))
        {
            if (agent.Id == level!.Player)
            {
                bodies.Add(null);
                marks.Add(null);
                voices.Add(Scenery.Voice(camera!));
                feet.Add(Scenery.Feet(camera!));
                continue;
            }

            var body = Scenery.Figure($"Agent{agent.Id.Value}", Figure.For(agent.Id));
            AddChild(body.Root);
            bodies.Add(body);
            marks.Add(Scenery.StageMark(body.Root));
            voices.Add(Scenery.Voice(body.Root));
            feet.Add(Scenery.Feet(body.Root));
        }
    }

    /// <summary>Puts every body and the eyes where the sim has them this frame, each body facing the front and posed.</summary>
    /// <summary>Plays a footstep for each agent whose foot came down this frame.</summary>
    private void Walk()
    {
        foreach (var agent in driver!.Current.Agents)
        {
            if (agent.Step != LineStep.Gone && footfalls.Stepped(agent.Id, driver.Position(agent.Id)))
            {
                feet[agent.Id.Value].Stream = sounds[new Sound(SoundName.Step, Sounds.VoiceOf(agent.Id))];
                feet[agent.Id.Value].Play();
            }
        }
    }

    private void Place()
    {
        var now = driver!.ShownTick;
        foreach (var agent in driver.Current.Agents)
        {
            if (bodies[agent.Id.Value] is { } body)
            {
                body.Root.Visible = agent.Step != LineStep.Gone;
                var position = driver.Position(agent.Id);
                var pose = motion!.PoseOf(agent, now);
                body.Root.Position = Floor.ToWorld(position, pose.Bob);
                body.Root.Rotation = new Vector3(-pose.Lean, Floor.YawFacing(level!.Lane.TowardFront(position)), pose.Sway);
                var speed = agent.Velocity.Length();
                body.Pose(Figure.Swing(speed, tuning!.WalkSpeed, now + (agent.Id.Value * StrideOffsetTicks)), Gestures.Of(agent.Stage, agent.Id.Value, now, speed));
                body.Show(Face.For(agent.Stage), Face.Blinking(agent.Id.Value, now));
                Scenery.Show(marks[agent.Id.Value]!, StageMark.Of(agent.Stage, Difficulty));
            }
        }

        clerk!.Show(Face.Bored, Face.Blinking(-1, now));
        var you = driver.Current.Agents[level!.Player.Value];
        Toon.Tint(laneFill!, Scenery.ToColor(LaneMarking.Fill(LaneMarking.StateOf(you))));
        ticket!.Visible = you.TicketAt is not null;
        if (you.TicketAt is { } lying)
        {
            ticket.Position = Floor.ToWorld(lying, Scenery.TicketHeight);
        }

        var talker = you.SmallTalkEndsAt is null ? null : driver.Current.Agents.FirstOrDefault(agent => agent.Ahead == you.Id);
        speech!.Visible = talker is not null;
        if (talker is not null)
        {
            speech.Position = Floor.ToWorld(driver.Position(talker.Id), Scenery.SpeechHeight);
        }

        Scenery.Show(heldMarker!, LaneMarking.Held(you, level.Lane, driver.Current.Tick, tuning!.StepOut?.SpotHoldTicks ?? 0));

        // The player's eyes only stumble; a swaying camera would read as the game, not the person.
        var player = driver.Current.Agents[level!.Player.Value];
        if (view == CameraView.Above)
        {
            var towardLine = -level.Lane.TowardFront(level.Clerk);
            camera!.Position = Floor.ToWorld(CameraViews.RoomMiddle(level.Clerk, towardLine), CameraViews.AboveHeight);
            camera.Rotation = new Vector3(-MathF.PI / 2f, Floor.YawFacing(new(-towardLine.Y, towardLine.X)), 0f);
        }
        else if (view == CameraView.Clerk)
        {
            clerk!.Root.Visible = false;
            camera!.Position = Floor.ToWorld(level.Clerk, CameraViews.ClerkHeight);
            camera.Rotation = new Vector3(CameraViews.ClerkPitch, Floor.YawFacing(-level.Lane.TowardFront(level.Clerk)), 0f);
        }
        else
        {
            camera!.Position = Floor.ToWorld(driver.Position(player.Id), Figure.EyeHeight);
            camera.Rotation = new Vector3(head!.ViewPitch - motion!.PoseOf(player, now).Lean, head.ViewYaw, 0f);
        }

        Scenery.RaisePhone(phone!, GetViewport().GetVisibleRect().Size, head!.PhoneRaised);
        if (phone!.Visible)
        {
            phoneScreen!.Text = PhoneScreen.Text(player, driver.Current.Tick);
        }
    }
}
