using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class DressingTests
{
    private static readonly string Data = Path.Combine(AppContext.BaseDirectory, "data");

    public static TheoryData<string> ShippedLevels() => [.. Levels.All(Data)];

    [Theory]
    [MemberData(nameof(ShippedLevels))]
    public void Every_shipped_level_is_titled_and_dressed_without_problems(string level)
    {
        var (dressing, problems) = Levels.Dressing(Data, level);

        Assert.Empty(problems);
        Assert.False(string.IsNullOrWhiteSpace(dressing.Title));
        Assert.NotEmpty(dressing.Posters);
    }

    [Fact]
    public void A_level_that_says_nothing_is_a_post_office_named_for_its_file() =>
        Assert.Equal((new Dressing("Airport security", Theme.PostOffice, "PLEASE WAIT", []), 0), Parsed("{}", "airport-security"));

    [Fact]
    public void A_dressed_level_reads_into_its_title_theme_sign_and_posters()
    {
        var (dressing, problems) = Dressing.Parse("""{ "title": "Chemist", "dressing": { "theme": "pharmacy", "sign": "PILLS", "posters": ["ONE AT A TIME"] } }""", "x");

        Assert.Empty(problems);
        Assert.Equal(("Chemist", Theme.Pharmacy, "PILLS", "ONE AT A TIME"), (dressing.Title, dressing.Theme, dressing.Sign, dressing.Posters.Single()));
    }

    [Theory]
    [InlineData("""{ "title": 3 }""", "title: not a non-empty string")]
    [InlineData("""{ "dressing": [] }""", "dressing: not an object")]
    [InlineData("""{ "dressing": { "theme": "castle" } }""", "dressing.theme: \"castle\" is not one of postOffice, pharmacy, airport, deli")]
    [InlineData("""{ "dressing": { "sign": "THIS SIGN IS FAR TOO LONG TO FIT" } }""", "dressing.sign: longer than 24 characters")]
    [InlineData("""{ "dressing": { "posters": "HI" } }""", "dressing.posters: not an array")]
    [InlineData("""{ "dressing": { "posters": [""] } }""", "dressing.posters[0]: not a string of 1 to 60 characters")]
    [InlineData("""{ "dressing": { "posters": ["A", "B", "C", "D", "E"] } }""", "dressing.posters[4]: a room holds at most 4")]
    public void A_bad_dressing_field_is_reported_by_name_and_the_rest_still_dresses_the_level(string json, string problem)
    {
        var (_, problems) = Dressing.Parse(json, "x");

        Assert.Equal([problem], problems);
    }

    [Fact]
    public void Text_that_is_not_JSON_dresses_the_level_as_the_default_and_says_so() =>
        Assert.StartsWith("not valid JSON", Dressing.Parse("{", "x").Problems.Single(), StringComparison.Ordinal);

    [Fact]
    public void Every_theme_has_a_palette() =>
        Assert.All(Enum.GetValues<Theme>(), theme => Assert.NotNull(Palette.Of(theme)));

    private static (Dressing, int) Parsed(string json, string name)
    {
        var (dressing, problems) = Dressing.Parse(json, name);
        return (dressing with { Posters = [] }, problems.Count);
    }
}
