using Godot;

namespace WaitingSimulator.Game;

/// <summary>
/// The title menu, the game's first scene: the campaign day, every level for arcade with its best on this difficulty,
/// the difficulty and quit, as buttons the keyboard, a gamepad, the mouse and a finger can all pick. Started with a
/// level named or for the gate's smoke run, it goes straight to the level;
/// with <c>--day</c>, straight to the campaign's first stop.
/// </summary>
public sealed partial class Menu : Control
{
    internal const string Scene = "res://Menu.tscn";

    private static readonly SystemFont Monospace = new() { FontNames = ["monospace"] };

    private VBoxContainer? buttons;

    /// <inheritdoc/>
    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--smoke") || args.Contains("--level") || args.Contains("--camera"))
        {
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, Client.LineScene);
            return;
        }

        if (args.Contains("--day") && Campaign.Plan(Client.DataFolder()).Value is { } day)
        {
            Client.Play(GetTree(), Campaign.Start(day));
            return;
        }

        Controls.Register();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var paper = new ColorRect { Color = new Color(0.86f, 0.84f, 0.78f) };
        AddChild(paper);
        paper.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var middle = new CenterContainer();
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(680f, 0f) };
        column.AddThemeConstantOverride("separation", 10);
        middle.AddChild(column);
        var title = new Label { Text = "WAITING SIMULATOR 2026", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 44);
        title.AddThemeColorOverride("font_color", new Color(0.12f, 0.12f, 0.14f));
        column.AddChild(title);
        var subtitle = new Label { Text = "PLEASE TAKE A NUMBER. THERE ARE NO NUMBERS.", HorizontalAlignment = HorizontalAlignment.Center };
        subtitle.AddThemeColorOverride("font_color", new Color(0.3f, 0.3f, 0.32f));
        column.AddChild(subtitle);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 24f) });
        buttons = new VBoxContainer();
        buttons.AddThemeConstantOverride("separation", 6);
        column.AddChild(buttons);
        var hint = new Label { Text = "ARROWS OR STICK TO PICK, ENTER OR A TO GO", HorizontalAlignment = HorizontalAlignment.Center };
        hint.AddThemeColorOverride("font_color", new Color(0.3f, 0.3f, 0.32f));
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 16f) });
        column.AddChild(hint);
        if (OS.GetName() == "Android")
        {
            var report = LastExit.Read();
            GD.Print("LASTEXIT\n" + report);
            var copy = new Button { Text = "COPY CRASH REPORT" };
            copy.AddThemeFontSizeOverride("font_size", 28);
            copy.Pressed += () =>
            {
                DisplayServer.ClipboardSet(report);
                copy.Text = "COPIED. PASTE IT TO CLAUDE";
            };
            column.AddChild(copy);
            column.MoveChild(copy, 0);
        }

        Fill(focus: null);
    }

    /// <inheritdoc/>
    public override void _Notification(int what)
    {
        if (what == NotificationWMGoBackRequest)
        {
            GetTree().Quit();
        }
    }

    /// <summary>Builds the buttons from the menu's entries, focusing <paramref name="focus"/> or the first.</summary>
    private void Fill(string? focus)
    {
        foreach (var child in buttons!.GetChildren())
        {
            buttons.RemoveChild(child);
            child.QueueFree();
        }

        var folder = Client.DataFolder();
        var levels = Levels.All(folder).Select(name => (name, Levels.Dressing(folder, name).Dressing.Title)).ToList();
        var plan = Campaign.Plan(folder);
        foreach (var problem in plan.Problems)
        {
            GD.PrintErr(problem);
        }

        Button? focused = null;
        foreach (var item in MenuItems.For(levels, plan.Value?.Title, BestsKept.Current, Client.Difficulty))
        {
            var button = new Button { Text = item.Text, Alignment = HorizontalAlignment.Left, Name = item.Id.Replace(':', '_') };
            button.AddThemeFontOverride("font", Monospace);
            button.AddThemeFontSizeOverride("font_size", 20);
            button.Pressed += () => Pick(item.Id);
            buttons.AddChild(button);
            if (item.Id == focus || focused is null)
            {
                focused = button;
            }
        }

        focused?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Pick(string id)
    {
        if (id == MenuItems.Day && Campaign.Plan(Client.DataFolder()).Value is { } plan)
        {
            Client.Play(GetTree(), Campaign.Start(plan));
        }
        else if (id.StartsWith(MenuItems.LevelPrefix, StringComparison.Ordinal))
        {
            Campaign.Stop();
            Client.Play(GetTree(), id[MenuItems.LevelPrefix.Length..]);
        }
        else if (id == MenuItems.Difficulty)
        {
            Client.CycleDifficulty();
            Fill(MenuItems.Difficulty);
        }
        else if (id == MenuItems.Quit)
        {
            GetTree().Quit();
        }
    }
}
