using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class BestsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("bests-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private string File => Path.Combine(folder, "bests.json");

    [Fact]
    public void Saved_bests_load_back_as_the_same_bests()
    {
        var bests = Bests.None.With("post-office", Difficulty.Hard, 950, "ADEQUATE").Bests.With("pharmacy", Difficulty.Easy, 1100, "EXEMPLARY").Bests;

        Assert.Empty(Bests.Save(File, bests));

        var (loaded, problem) = Bests.Load(File);
        Assert.Null(problem);
        Assert.Equal(bests.All, loaded.All);
    }

    [Fact]
    public void A_first_finish_is_a_best()
    {
        var (bests, beaten) = Bests.None.With("post-office", Difficulty.Normal, 400, "IRREGULAR");

        Assert.True(beaten);
        Assert.Equal(new Best("post-office", Difficulty.Normal, 400, "IRREGULAR"), bests.Of("post-office", Difficulty.Normal));
    }

    [Theory]
    [InlineData(1001, true, 1001)]
    [InlineData(1000, false, 1000)]
    [InlineData(10, false, 1000)]
    public void Only_a_higher_score_beats_the_best(int points, bool beats, int kept)
    {
        var start = Bests.None.With("post-office", Difficulty.Normal, 1000, "CORRECT").Bests;

        var (bests, beaten) = start.With("post-office", Difficulty.Normal, points, "X");

        Assert.Equal((beats, kept), (beaten, bests.Of("post-office", Difficulty.Normal)!.Points));
    }

    [Fact]
    public void Each_difficulty_keeps_a_best_of_its_own()
    {
        var bests = Bests.None.With("post-office", Difficulty.Easy, 1100, "EXEMPLARY").Bests.With("post-office", Difficulty.Hard, 300, "IRREGULAR").Bests;

        Assert.Equal((1100, 300), (bests.Of("post-office", Difficulty.Easy)!.Points, bests.Of("post-office", Difficulty.Hard)!.Points));
        Assert.Null(bests.Of("post-office", Difficulty.Normal));
    }

    [Fact]
    public void No_bests_file_is_no_bests_without_a_problem() =>
        Assert.Equal((Bests.None.All, (string?)null), (Bests.Load(File).Bests.All, Bests.Load(File).Problem));

    [Theory]
    [InlineData("")]
    [InlineData("[1]")]
    [InlineData("{ \"bests\": [] }")]
    [InlineData("{ \"version\": 1 }")]
    [InlineData("{ \"version\": 1, \"bests\": [ { \"played\": \"post-office\", \"difficulty\": \"brutal\", \"points\": 1, \"stamp\": \"X\" } ] }")]
    [InlineData("{ \"version\": 1, \"bests\": [ { \"played\": \"post-office\", \"difficulty\": \"hard\", \"points\": -1, \"stamp\": \"X\" } ] }")]
    public void A_damaged_bests_file_loads_as_no_bests_and_says_why(string text)
    {
        System.IO.File.WriteAllText(File, text);

        var (bests, problem) = Bests.Load(File);

        Assert.Empty(bests.All);
        Assert.StartsWith($"{File}: ", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void A_bests_file_from_a_newer_game_is_refused_and_never_saved_over()
    {
        const string Newer = "{ \"version\": 2, \"bests\": [] }";
        System.IO.File.WriteAllText(File, Newer);

        Assert.Contains("newer game", Bests.Load(File).Problem, StringComparison.Ordinal);
        Assert.Single(Bests.Save(File, Bests.None));
        Assert.Equal(Newer, System.IO.File.ReadAllText(File));
    }

    [Fact]
    public void A_version_1_bests_file_loads()
    {
        System.IO.File.WriteAllText(File, """
            {
              "version": 1,
              "bests": [ { "played": "post-office", "difficulty": "normal", "points": 1150, "stamp": "EXEMPLARY" } ]
            }
            """);

        Assert.Equal(new Best("post-office", Difficulty.Normal, 1150, "EXEMPLARY"), Bests.Load(File).Bests.Of("post-office", Difficulty.Normal));
    }
}
