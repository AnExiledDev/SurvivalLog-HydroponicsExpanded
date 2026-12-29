using System.Linq;
using System.Numerics;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public class RackBedsTests
{
    private const int Full = 12;

    private static BedSpaces New(int size, int count) => new(size, count, 0);

    private static void EveryPlantingHasItsOwnSpaces(IReadOnlyList<BedSpaces> beds, IReadOnlyList<int> spots, int capacity)
    {
        var taken = 0;

        for (var i = 0; i < beds.Count; i++)
        {
            Assert.Equal(beds[i].Needed, BitOperations.PopCount((uint)spots[i]));
            Assert.Equal(0, taken & spots[i]);
            taken |= spots[i];
        }

        Assert.Equal(0, taken >> capacity);
    }

    [Fact]
    public void OneLargeAndEightDifferentSmallPlantsFillARack()
    {
        var beds = new[] { New(4, 1) }.Concat(Enumerable.Repeat(New(1, 1), 8)).ToList();
        var spots = RackBeds.Arrange(beds, Full);

        EveryPlantingHasItsOwnSpaces(beds, spots, Full);
        Assert.Equal(0, RackBeds.Free(beds.Select((bed, i) => bed with { Spots = spots[i] }), Full));
    }

    [Fact]
    public void PlantsStayWhereTheyAreWhenMoreArePlanted()
    {
        var beds = new[] { new BedSpaces(1, 2, 0b11), New(2, 1), new BedSpaces(4, 1, 0b1111_0000), New(1, 3) };
        var spots = RackBeds.Arrange(beds, Full);

        Assert.Equal(0b11, spots[0]);
        Assert.Equal(0b1111_0000, spots[2]);
        EveryPlantingHasItsOwnSpaces(beds, spots, Full);
    }

    // A melon stands in the middle of a layer, so it needs all four spaces of one.
    [Fact]
    public void ALargePlantTakesAWholeLayer()
    {
        var spots = RackBeds.Arrange(new[] { new BedSpaces(1, 1, 0b1), New(4, 2) }, Full);

        Assert.Equal(0b1111_1111_0000, spots[1]);
    }

    // One small plant left on each layer leaves 9 spaces free, but no whole layer for the melon.
    [Fact]
    public void ScatteredSmallPlantsMoveTogetherWhenALargeOneNeedsTheRoom()
    {
        var beds = new[] { new BedSpaces(1, 1, 1 << 1), new BedSpaces(1, 1, 1 << 6), new BedSpaces(1, 1, 1 << 11), New(4, 2) };
        var spots = RackBeds.Arrange(beds, Full);

        EveryPlantingHasItsOwnSpaces(beds, spots, Full);
        Assert.Contains(spots[3], new[] { 0b1111_1111, 0b1111_1111_0000 });
    }

    [Fact]
    public void AnyMixThatIsSmallEnoughFits()
    {
        for (var large = 0; large <= 3; large++)
        for (var medium = 0; medium * 2 + large * 4 <= Full; medium++)
        {
            var small = Full - large * 4 - medium * 2;
            var beds = Enumerable.Repeat(New(1, 1), small).Concat(Enumerable.Repeat(New(2, 1), medium)).Concat(Enumerable.Repeat(New(4, 1), large)).ToList();

            EveryPlantingHasItsOwnSpaces(beds, RackBeds.Arrange(beds, Full), Full);
        }
    }

    // A save edited by hand or written by a broken version must not stack two crops on one space.
    [Theory]
    [InlineData(0b1, 0b1)]
    [InlineData(0b11, 0b100)]
    [InlineData(1 << 12, 0b1)]
    public void SpacesThatMakeNoSenseAreGivenOutAgain(int first, int second)
    {
        var beds = new[] { new BedSpaces(1, 1, first), new BedSpaces(1, 1, second) };

        EveryPlantingHasItsOwnSpaces(beds, RackBeds.Arrange(beds, Full), Full);
    }

    [Fact]
    public void ACropSizeFromAnotherModStillGetsSpaces()
    {
        var beds = new[] { New(3, 4) };

        EveryPlantingHasItsOwnSpaces(beds, RackBeds.Arrange(beds, Full), Full);
    }

    [Fact]
    public void AnActionGoesToThePlantingItFits()
    {
        var beds = new[] { new BedInfo(BedState.Growing), new BedInfo(BedState.Growing, Problems: 4), new BedInfo(BedState.Mature), new BedInfo(BedState.Idle) };

        Assert.Equal(1, RackBeds.For(BedAction.Water, beds, 0));
        Assert.Equal(2, RackBeds.For(BedAction.Harvest, beds, 0));
        Assert.Equal(3, RackBeds.For(BedAction.OpenPlanting, beds, 0));
        Assert.Equal(-1, RackBeds.For(BedAction.Sow, beds, 0));
        Assert.Equal(-1, RackBeds.For(BedAction.CurePests, beds, 0));
        Assert.Equal(-1, RackBeds.For(BedAction.CleanUp, beds, 0));
    }

    [Fact]
    public void ThePlantingInFrontAnswersBeforeTheOthers()
    {
        var beds = new[] { new BedInfo(BedState.Growing), new BedInfo(BedState.Mature), new BedInfo(BedState.Mature) };

        Assert.Equal(2, RackBeds.For(BedAction.Harvest, beds, 2));
        Assert.Equal(2, RackBeds.For(BedAction.Details, beds, 2));
    }

    [Fact]
    public void ARipeCropComesToTheFront()
    {
        var beds = new[] { new BedInfo(BedState.Idle), new BedInfo(BedState.Growing, Problems: 1), new BedInfo(BedState.Mature) };

        Assert.Equal(2, RackBeds.Front(beds, 0));
        Assert.Equal(1, RackBeds.Front(beds.Take(2).ToList(), 0));
    }

    [Fact]
    public void TheFrontStaysPutBetweenEquals()
    {
        var beds = new[] { new BedInfo(BedState.Growing), new BedInfo(BedState.Growing), new BedInfo(BedState.Idle) };

        Assert.Equal(1, RackBeds.Front(beds, 1));
        Assert.Equal(0, RackBeds.Front(beds, 7));
    }

    private const string Marker = "ExiledToolkit.Upgrades|HydroponicsExpanded.GrowRack|layers:2,water:1|ac";

    [Theory]
    [InlineData(Marker)]
    [InlineData("ExiledToolkit.Upgrades|HydroponicsExpanded.GrowRack||ac")]
    public void ThePlantingsComeBackFromASaveAndLeaveTheMarkerAsItWas(string marker)
    {
        var growing = new double[] { 1, 41003, 2, -1, 0.1f, 1.5e-7f, 86400 };
        var saved = RackBedSave.Add(marker, new[] { new RackBedSave.Bed(4, 0b1111, Array.Empty<double>()), new RackBedSave.Bed(1, 0b110000, growing) });
        var (left, beds) = RackBedSave.Take(saved, growing.Length);

        Assert.Equal(marker, left);
        Assert.Equal(2, beds.Count);
        Assert.Equal((4, 0b1111), (beds[0].Size, beds[0].Spots));
        Assert.Equal((1, 0b110000), (beds[1].Size, beds[1].Spots));
        Assert.Equal(growing.Select(number => (float)number), beds[1].Numbers.Select(number => (float)number));
    }

    // The Toolkit reads the marker as steps "name:count" split by commas, in exactly three parts after its start.
    [Fact]
    public void TheToolkitStillReadsAMarkerWithPlantingsInIt()
    {
        var saved = RackBedSave.Add(Marker, new[] { new RackBedSave.Bed(4, 15, Array.Empty<double>()), new RackBedSave.Bed(1, 16, new[] { 0.25, -3 }) });

        Assert.Equal(Marker.Count(one => one == '|'), saved.Count(one => one == '|'));
        Assert.Equal(new[] { "layers:2", "water:1" }, saved.Split('|')[2].Split(',').Where(step => step.Contains(':')));
    }

    [Fact]
    public void AMarkerWithoutPlantingsIsLeftAlone()
    {
        var (left, beds) = RackBedSave.Take(Marker, 3);

        Assert.Equal(Marker, left);
        Assert.Empty(beds);
    }

    [Fact]
    public void APlantingThatCantBeReadIsLeftOutAndTheRestStay()
    {
        var (_, beds) = RackBedSave.Take("ExiledToolkit.Upgrades|HydroponicsExpanded.GrowRack|plants=4/15;1/x/3/4;1/32/7/8|a", 2);

        Assert.Equal(2, beds.Count);
        Assert.Equal(32, beds[1].Spots);
    }

    [Fact]
    public void The_same_order_sows_fertilizes_and_tills_whichever_planting_has_that_work_waiting()
    {
        var beds = new[] { new BedInfo(BedState.Mature), new BedInfo(BedState.Growing, Work: BedWork.Fertilizer), new BedInfo(BedState.Poor, Work: BedWork.Tilling), new BedInfo(BedState.Idle, HasPendingSeeds: true) };

        Assert.False(RackBeds.Fits(BedAction.Sow, beds[0]));
        Assert.All(beds.Skip(1), bed => Assert.True(RackBeds.Fits(BedAction.Sow, bed)));
        Assert.False(RackBeds.Fits(BedAction.Sow, new BedInfo(BedState.Growing, Work: BedWork.Tilling)));
    }

    [Fact]
    public void A_rack_with_room_gets_one_free_planting()
    {
        var changes = RackBeds.Tidy(new[] { new BedInfo(BedState.Growing) }, hasRoom: true);

        Assert.True(changes.AddFree);
        Assert.Empty(changes.Drop);
    }

    [Fact]
    public void Harvested_plantings_become_one_free_planting_and_seeds_on_the_way_are_not_lost()
    {
        var changes = RackBeds.Tidy(new[] { new BedInfo(BedState.Idle), new BedInfo(BedState.Mature), new BedInfo(BedState.Idle, HasPendingSeeds: true) }, hasRoom: true);

        Assert.Equal(new[] { 0 }, changes.Drop);
        Assert.False(changes.AddFree);
    }

    [Fact]
    public void A_full_rack_has_no_free_planting()
    {
        var changes = RackBeds.Tidy(new[] { new BedInfo(BedState.Growing), new BedInfo(BedState.Idle) }, hasRoom: false);

        Assert.Equal(new[] { 1 }, changes.Drop);
        Assert.False(changes.AddFree);
    }

    [Fact]
    public void Poor_soil_is_tilled_in_one_go()
    {
        var changes = RackBeds.Tidy(new[] { new BedInfo(BedState.Poor), new BedInfo(BedState.Growing), new BedInfo(BedState.Poor) }, hasRoom: false);

        Assert.Equal(0, changes.PoorSoil);
        Assert.Equal(new[] { 2 }, changes.Drop);
    }

    [Fact]
    public void Poor_soil_stays_apart_while_the_character_is_on_the_way_to_till_it()
    {
        var changes = RackBeds.Tidy(new[] { new BedInfo(BedState.Poor), new BedInfo(BedState.Poor, Work: BedWork.Tilling) }, hasRoom: false);

        Assert.Equal(-1, changes.PoorSoil);
        Assert.Empty(changes.Drop);
    }
}
