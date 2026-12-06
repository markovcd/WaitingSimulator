using System.Numerics;
using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class CameraViewsTests
{
    [Theory]
    [InlineData(new string[0], "Eyes")]
    [InlineData(new[] { "--camera", "above" }, "Above")]
    [InlineData(new[] { "--camera", "clerk" }, "Clerk")]
    [InlineData(new[] { "--level", "pharmacy", "--camera", "Eyes" }, "Eyes")]
    public void The_camera_view_comes_from_the_command_line_and_is_the_eyes_without_one(string[] arguments, string view)
    {
        var problems = new List<string>();

        Assert.Equal(view, CameraViews.From(arguments, problems).ToString());
        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("--camera")]
    [InlineData("--camera", "drone")]
    public void A_view_the_game_does_not_have_is_reported_and_shows_the_eyes(params string[] arguments)
    {
        var problems = new List<string>();

        Assert.Equal(CameraView.Eyes, CameraViews.From(arguments, problems));
        Assert.Equal(["--camera: takes eyes, above or clerk"], problems);
    }

    [Fact]
    public void Above_looks_down_on_the_middle_of_the_room() =>
        Assert.Equal(new Vector2(0f, -2.4f + (SetDressing.RoomLength / 2f)), CameraViews.RoomMiddle(new Vector2(0f, -1f), new Vector2(0f, 1f)));
}
