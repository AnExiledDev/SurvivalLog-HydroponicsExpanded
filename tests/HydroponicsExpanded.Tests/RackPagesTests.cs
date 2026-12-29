using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public sealed class RackPagesTests
{
    // A full rack of 12 spaces, and one with some of them planted already.
    [Theory]
    [InlineData(null, 50, 1, 12, 12, 12)]
    [InlineData(null, 50, 4, 12, 3, 3)]
    [InlineData(null, 50, 4, 7, 1, 1)]
    [InlineData(5, 50, 1, 12, 5, 12)]
    public void The_window_offers_what_fits_and_takes_fewer_when_asked(int? asked, int seeds, int size, int free, int count, int most) =>
        Assert.Equal(new PlantCount(count, most), PlantCount.Of(asked, seeds, size, free));

    // Filling the rack used to be a must, so a player with two seeds could not plant them.
    [Fact]
    public void A_player_with_a_few_seeds_can_plant_just_those() => Assert.Equal(new PlantCount(2, 2), PlantCount.Of(null, 2, 1, 12));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(99, 3)]
    public void An_ask_out_of_range_goes_to_the_nearest_number_that_fits(int asked, int count) =>
        Assert.Equal(count, PlantCount.Of(asked, 50, 4, 12).Count);

    [Fact]
    public void With_no_seeds_it_stays_at_one_so_the_window_shows_what_is_missing() => Assert.Equal(new PlantCount(1, 1), PlantCount.Of(null, 0, 1, 12));

    [Theory]
    [InlineData(4, 3)]
    [InlineData(1, 0)]
    [InlineData(0, 12)]
    public void A_crop_with_no_room_gets_no_count(int size, int free) => Assert.Equal(default, PlantCount.Of(null, 50, size, free));

    [Fact]
    public void The_page_buttons_are_understood()
    {
        Assert.Equal(new RackPageCommand.Sow(3), RackPageCommand.Parse("slmod|growrack|count|3"));
        Assert.Equal(new RackPageCommand.Turn(-1), RackPageCommand.Parse("slmod|growrack|details|-1"));
        Assert.IsType<RackPageCommand.NoScript>(RackPageCommand.Parse("slmod|growrack|noscript"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("slmod|growrack|")]
    [InlineData("slmod|growrack|count")]
    [InlineData("slmod|growrack|count|x")]
    [InlineData("slmod|growrack|count|3|4")]
    [InlineData("slmod|growrack|details|0")]
    [InlineData("slmod|farm|count|3")]
    public void Anything_else_is_ignored(string? message) => Assert.Null(RackPageCommand.Parse(message));
}
