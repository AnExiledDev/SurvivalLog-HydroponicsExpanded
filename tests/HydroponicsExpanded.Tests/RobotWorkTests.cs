using System.Linq;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public class RobotWorkTests
{
    private static readonly BedInfo Healthy = new(BedState.Growing), Ripe = new(BedState.Mature), Poor = new(BedState.Poor), Empty = new(BedState.Idle), Dead = new(BedState.Withered);

    private static BedInfo Sick(BedAction cure) => new(BedState.Growing, Enumerable.Range(0, 8).Select(bit => 1 << bit).First(bit => RackBeds.Fits(cure, new BedInfo(BedState.Growing, bit))));

    [Fact]
    public void ARobotPlantsInTheFreeSpacesNextToGrowingCrops()
    {
        var jobs = RobotWork.JobsOn(new[] { Healthy, Healthy, Empty }, harvests: true, sows: true);

        Assert.Equal(new[] { new RobotJob(2, BedAction.OpenPlanting) }, jobs);
    }

    [Fact]
    public void CropsThatNeedHelpComeBeforePlanting()
    {
        var beds = new[] { Empty, Sick(BedAction.Water), Poor, Ripe, Sick(BedAction.CurePests) };

        Assert.Equal(
            new[] { new RobotJob(4, BedAction.CurePests), new RobotJob(3, BedAction.Harvest), new RobotJob(2, BedAction.Till), new RobotJob(1, BedAction.Water), new RobotJob(0, BedAction.OpenPlanting) },
            RobotWork.JobsOn(beds, harvests: true, sows: true));
    }

    [Fact]
    public void ARobotOnlyDoesWhatItIsSetTo() => Assert.Empty(RobotWork.JobsOn(new[] { Ripe, Poor, Empty, Dead, Healthy }, harvests: false, sows: false));

    [Fact]
    public void SpacesThePlayerIsAboutToPlantAreLeftAlone() => Assert.Empty(RobotWork.JobsOn(new[] { Healthy, Empty with { HasPendingSeeds = true } }, harvests: true, sows: true));

    [Fact]
    public void ARackIsOnlyOfferedWhenTheCropFits()
    {
        Assert.Equal(7, RobotWork.SpacesToOffer(7, size: 4, seeds: 20));
        Assert.Equal(0, RobotWork.SpacesToOffer(3, size: 4, seeds: 20));
        Assert.Equal(0, RobotWork.SpacesToOffer(0, size: 1, seeds: 20));
    }

    [Fact]
    public void WhatThePlayerPicksOnOneCropGoesForTheWholeRack()
    {
        var had = new AutoSow(0, 0, 0);
        var picked = new AutoSow(2, 501, 77);

        Assert.Equal(picked, RobotWork.Newest(had, new[] { had, picked, had }));
        Assert.Equal(had, RobotWork.Newest(picked, new[] { picked, had }));
        Assert.Equal(picked, RobotWork.Newest(picked, new[] { picked, picked }));
    }

    [Theory]
    [InlineData(8, 1, 3, 3)] // Three small seeds and eight free spaces.
    [InlineData(12, 4, 2, 8)]
    [InlineData(4, 4, 1, 4)]
    [InlineData(8, 1, 0, 8)] // No seeds: the game says there's a shortage.
    public void ARackIsNeverOfferedWithMoreSpacesThanThereAreSeedsFor(int free, int size, int seeds, int spaces) => Assert.Equal(spaces, RobotWork.SpacesToOffer(free, size, seeds));

    [Fact]
    public void ARobotDoesNotPlantOverTheSeedsThePlayerPicked()
    {
        Assert.Equal(1, RobotWork.BedToSow(new[] { Healthy, Empty }));
        Assert.Equal(-1, RobotWork.BedToSow(new[] { Healthy, Empty with { HasPendingSeeds = true } }));
    }

    [Theory]
    [InlineData(8, 1, 20, 8)] // Enough seeds: every free space.
    [InlineData(8, 1, 3, 3)] // Three seeds left: three spaces, the rack is not skipped.
    [InlineData(10, 4, 1, 4)]
    [InlineData(10, 4, 5, 10)]
    [InlineData(8, 1, 0, 8)] // No seeds: the game says there's a shortage.
    public void ARobotPlantsAsManySeedsAsThereAreAndFit(int free, int size, int seeds, int spaces) => Assert.Equal(spaces, RobotWork.SpacesToSow(free, size, seeds));
}
