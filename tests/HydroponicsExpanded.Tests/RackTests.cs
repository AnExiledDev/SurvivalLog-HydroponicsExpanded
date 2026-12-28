using ExiledToolkit;
using ExiledToolkit.Upgrades;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public sealed class RackTests
{
    private static readonly RackSettings Settings = RackSettings.Defaults;
    private static readonly UpgradeCosts Costs = new(Rack.Steps, Settings.Steps, _ => true);

    private static readonly UpgradeSet Set = new()
    {
        Guid = "test",
        Id = Rack.SetId,
        Title = Texts.Rack.Name,
        FirstFurnitureId = Rack.FirstRow,
        FirstPlantId = Rack.FirstRow,
        StockFurnitureId = Rack.Kind.Stock.Furniture,
        StockPlantId = Rack.Kind.Stock.Plant,
        Tracks = Rack.Tracks(Costs),
        Yours = Texts.Rack.Yours,
        Stats = levels => Rack.Stats(levels, Settings),
        WriteRows = _ => true,
    };

    internal static UpgradeLevels With(params (string Track, int Steps)[] tracks) =>
        Set.With(tracks.Select(track => new KeyValuePair<string, int>(track.Track, track.Steps)));

    private static UpgradeLevels Full => Set.With(Set.Tracks.Select(track => new KeyValuePair<string, int>(track.Id, track.Steps.Count)));

    private static object? Field(RowPlan row, string name) => row.Fields.Single(field => field.Name == name).Value;

    private static IReadOnlyList<RowPlan> Rows(UpgradeLevels levels, int? button = 990001, int percent = 50) =>
        Rack.Rows(levels, Settings, Costs, price: 90, givenBack: new[] { 20106 }, percent, buttons: new[] { 1610, 1611 }, button);

    // A save that names an upgraded rack by its own id needs that mix's rows at load, or the game skips the rack.
    [Fact]
    public void A_save_naming_upgraded_racks_by_their_own_ids_asks_for_each_mix_once()
    {
        var lights = With((Rack.Lights, 1));
        var layers = With((Rack.Layers, 2));
        var saved = new[]
        {
            Rack.FirstRow, lights.FurnitureId, Rack.Kind.Stock.Furniture, layers.FurnitureId, lights.FurnitureId,
            Rack.FirstRow + Set.Combinations, Rack.FirstRow - 1,
        };

        Assert.Equal(new[] { lights, layers }, Rack.UpgradedAmong(saved, Set));
    }

    [Fact]
    public void A_save_with_only_plain_racks_needs_no_rows()
    {
        Assert.Empty(Rack.UpgradedAmong(new[] { Rack.FirstRow, Rack.Kind.Stock.Furniture, 0 }, Set));
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 8)]
    [InlineData(2, 12)]
    public void Every_layer_adds_four_spaces(int layers, int spaces)
    {
        Assert.Equal(spaces, Field(Rack.PlantRow(With((Rack.Layers, layers)), Settings, isPowered: true), "Capacity"));
    }

    // A rack with only soil on it works with no wires near it. The game gives a planter that needs power nothing without it.
    [Fact]
    public void A_rack_needs_power_only_once_something_electric_is_on_it()
    {
        Assert.Equal(false, Field(Rack.PlantRow(With((Rack.Layers, 2), (Rack.Soil, 2)), Settings, isPowered: true), "NeedPower"));

        foreach (var track in new[] { Rack.Lights, Rack.Water, Rack.Heat, Rack.Pests, Rack.Weeding })
            Assert.Equal(true, Field(Rack.PlantRow(With((track, 1)), Settings, isPowered: true), "NeedPower"));
    }

    [Fact]
    public void Every_electric_upgrade_draws_power_and_no_other_does()
    {
        Assert.Equal(0, Rack.PowerCost(With((Rack.Layers, 2), (Rack.Soil, 2)), Settings));
        Assert.Equal(3, Rack.PowerCost(With((Rack.Layers, 2), (Rack.Lights, 1)), Settings));
        Assert.Equal(15, Rack.PowerCost(Full, Settings));
    }

    [Fact]
    public void Without_power_only_the_soil_still_works()
    {
        var row = Rack.PlantRow(Full, Settings, isPowered: false);

        Assert.Equal(12, Field(row, "Capacity"));
        Assert.Equal(Settings.Growth[1], Field(row, "GrowthFaster"));
        Assert.Equal(0, Field(row, "ElectricLight"));
        Assert.Equal(0, Field(row, "ElectricHeat"));
        Assert.Equal(0f, Field(row, "PestControl"));
        Assert.Equal(0f, Field(row, "WeedControl"));
        Assert.Equal(0f, Field(row, "DryControl"));
    }

    [Fact]
    public void Each_keeper_upgrade_stops_only_its_own_trouble()
    {
        var pests = Rack.PlantRow(With((Rack.Pests, 1)), Settings, isPowered: true);

        Assert.Equal(-1f, Field(pests, "PestControl"));
        Assert.Equal(0f, Field(pests, "WeedControl"));
        Assert.Equal(0f, Field(pests, "DryControl"));
        Assert.Equal(-1f, Field(Rack.PlantRow(With((Rack.Weeding, 1)), Settings, isPowered: true), "WeedControl"));
        Assert.Equal(-1f, Field(Rack.PlantRow(With((Rack.Water, 1)), Settings, isPowered: true), "DryControl"));
    }

    // Taking an upgraded rack down gives back a share of the upgrades too, on top of the rack's own materials.
    [Fact]
    public void Taking_a_rack_down_gives_back_a_share_of_the_upgrades_on_it()
    {
        Assert.Equal(new[] { 20106 }, Field(Rows(Set.Base)[0], "RemoveGet"));

        // Compost costs 10 fertilizer and 6 wood chips.
        var back = Assert.IsType<int[]>(Field(Rows(With((Rack.Soil, 1)))[0], "RemoveGet"));

        Assert.Equal(5, back.Count(id => id == 15501));
        Assert.Equal(3, back.Count(id => id == 20005));
        Assert.DoesNotContain(15502, back);
        Assert.Equal(new[] { 20106 }, Field(Rows(With((Rack.Soil, 1)), percent: 0)[0], "RemoveGet"));
    }

    [Fact]
    public void The_rack_gets_the_upgrade_button_once_and_only_when_the_game_has_it()
    {
        Assert.Equal(new[] { 1610, 1611, 990001 }, Field(Rows(Set.Base)[0], "FurnitureFunc"));
        Assert.Equal(new[] { 1610, 1611 }, Field(Rows(Set.Base, button: null)[0], "FurnitureFunc"));
    }

    [Fact]
    public void Only_the_plain_rack_is_in_the_encyclopedia()
    {
        Assert.Equal(true, Field(Rows(Set.Base)[0], "InCodex"));
        Assert.Equal(false, Field(Rows(Full)[0], "InCodex"));
    }

    // Half grown stays half grown, whether the plant now needs less time or more.
    [Theory]
    [InlineData(1000, 500)]
    [InlineData(500, 1000)]
    public void A_plant_keeps_the_share_it_has_grown(float before, float after)
    {
        var now = 10000;
        var planted = now - (int)(before / 2);

        Assert.Equal(after / 2, now - Rack.PlantedAt(planted, now, before, after));
    }

    [Fact]
    public void Every_upgrade_can_be_paid_for_with_its_default_list()
    {
        Assert.Empty(Costs.Problems);
        Assert.All(Costs.Costs, cost => Assert.NotEmpty(cost.Materials));
    }

    [Fact]
    public void The_nutrient_column_waits_for_the_sprinklers()
    {
        var soil = Set.Tracks.Single(track => track.Id == Rack.Soil);

        Assert.Equal(Rack.Water, Assert.Single(soil.Steps[2].Needs).Track);
        Assert.Empty(soil.Steps[1].Needs);
    }

    // Each upgrade has to change something you can see.
    [Fact]
    public void Every_upgrade_changes_which_parts_show()
    {
        var parts = new[] { "Bed_1", "Bed_2", "Bed_3", "Soil0_1", "Soil1_1", "Soil2_1", "Soil3_1", "Feed3", "Lamp1_1", "Lamp2_1", "Water_1", "Heat1", "Heat2_1", "Pest", "Weeder_1" };

        foreach (var track in Set.Tracks)
            for (var steps = 0; steps < track.Steps.Count; steps++)
            {
                var before = With((track.Id, steps));
                var after = With((track.Id, steps + 1));

                Assert.NotEqual(parts.Where(part => Rack.IsShown(part, before)), parts.Where(part => Rack.IsShown(part, after)));
            }
    }

    [Fact]
    public void Nothing_shows_on_a_layer_that_is_not_there()
    {
        var two = Set.With(Set.Tracks.Select(track => new KeyValuePair<string, int>(track.Id, track.Id == Rack.Layers ? 1 : track.Steps.Count)));

        foreach (var part in new[] { "Bed", "Soil3", "Lamp2", "Water", "Weeder", "Trap", "Heat2" })
        {
            Assert.True(Rack.IsShown(part + "_2", two), part);
            Assert.False(Rack.IsShown(part + "_3", two), part);
        }
    }

    [Fact]
    public void The_rack_takes_no_row_a_station_has()
    {
        var stations = StationRows.Stations.SelectMany(kind => new[] { kind.Ids.Item, kind.Ids.Furniture, kind.Ids.Plant, kind.Ids.Recipe, kind.Ids.Action, kind.Ids.Effect });
        var rack = Rack.Kind.Ids;

        Assert.Empty(stations.Intersect(new[] { rack.Item, rack.Furniture, rack.Plant, rack.Recipe, rack.Action, rack.Effect }));
    }
}
