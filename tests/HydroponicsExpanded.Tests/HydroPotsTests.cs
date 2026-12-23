using System.Linq;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

/// <summary>
/// The game names a pot's tilling "Change Water" only for plant rows on its Plant_HydroPots list. The stations work like
/// the Large one, so they join the list next to it, once, however often the tables load.
/// </summary>
public class HydroPotsTests
{
    private static readonly int[] Stations = StationRows.Stations.Select(kind => kind.Ids.Plant).ToArray();

    [Fact]
    public void The_stations_join_the_list_from_the_game()
    {
        Assert.Equal("13;20;921;922", HydroPots.With("13;20", StationRows.LargePlant, Stations));
    }

    [Fact]
    public void Every_station_plant_row_is_on_the_list_afterwards()
    {
        var list = HydroPots.With("13;20", StationRows.LargePlant, Stations);

        Assert.Equal(Stations.Append(13).Append(StationRows.LargePlant).OrderBy(id => id), HydroPots.Parse(list).OrderBy(id => id));
    }

    [Fact]
    public void A_list_that_has_them_already_is_left_alone()
    {
        var once = HydroPots.With("13;20", StationRows.LargePlant, Stations);

        Assert.Null(HydroPots.With(once, StationRows.LargePlant, Stations));
    }

    [Fact]
    public void Only_the_missing_ones_are_added()
    {
        Assert.Equal("13; 20; 921;922", HydroPots.With("13; 20; 921;", StationRows.LargePlant, Stations));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("13")]
    public void Without_the_Large_on_the_list_nothing_changes(string? list)
    {
        Assert.Null(HydroPots.With(list, StationRows.LargePlant, Stations));
    }

    [Fact]
    public void The_list_is_read_the_way_the_game_reads_it()
    {
        Assert.Equal(new[] { 13, 20 }, HydroPots.Parse(" 13 ;x;-4;0;20;").OrderBy(id => id));
        Assert.Empty(HydroPots.Parse(null));
    }

    [Fact]
    public void Every_station_has_a_plant_row_of_its_own()
    {
        Assert.All(Stations, plant => Assert.True(plant > 0 && plant != StationRows.LargePlant));
        Assert.Equal(Stations.Length, Stations.Distinct().Count());
    }
}
