using WaitingSimulator.Game;

namespace WaitingSim.Tests;

public sealed class MenuItemsTests
{
    private static readonly (string, string)[] Levels = [("post-office", "Post office"), ("pharmacy", "Pharmacy")];

    [Fact]
    public void The_menu_offers_the_day_then_every_level_then_the_difficulty_and_quit()
    {
        var items = MenuItems.For(Levels, "A Day of Errands", Bests.None, Difficulty.Normal);

        Assert.Equal(["day", "level:post-office", "level:pharmacy", "difficulty", "quit"], items.Select(item => item.Id));
        Assert.Equal("CAMPAIGN: A DAY OF ERRANDS", items[0].Text);
        Assert.Equal("DIFFICULTY: NORMAL", items[3].Text);
    }

    [Fact]
    public void A_level_shows_its_best_on_the_difficulty_being_played_only()
    {
        var bests = Bests.None.With("pharmacy", Difficulty.Hard, 1100, "EXEMPLARY").Bests;

        Assert.EndsWith("BEST  1100 EXEMPLARY", MenuItems.For(Levels, null, bests, Difficulty.Hard)[1].Text, StringComparison.Ordinal);
        Assert.Equal("ARCADE: PHARMACY", MenuItems.For(Levels, null, bests, Difficulty.Easy)[1].Text);
    }

    [Fact]
    public void Without_a_day_to_play_the_menu_has_no_campaign() =>
        Assert.DoesNotContain(MenuItems.For(Levels, null, Bests.None, Difficulty.Normal), item => item.Id == MenuItems.Day);
}
