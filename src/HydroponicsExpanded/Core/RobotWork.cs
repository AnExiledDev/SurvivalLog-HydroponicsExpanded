using System;
using System.Collections.Generic;
using System.Linq;

namespace HydroponicsExpanded.Core;

/// <summary>Something a planting robot could do on a Grow Rack: the planting, and what the player's action for it is.</summary>
public readonly record struct RobotJob(int Bed, BedAction Action);

/// <summary>What the player picked for robots to plant on one planter. The mode is a number from the game: 0 the robot's preset, 1 the last crop, 2 a picked seed, 3 nothing.</summary>
public readonly record struct AutoSow(int Mode, int Seed, int Fertilizer);

/// <summary>What a planting robot does on a Grow Rack with several crops.</summary>
public static class RobotWork
{
    /// <summary>
    /// What there is to do on a rack, one job for each planting that needs something, most urgent first. Harvesting,
    /// tilling and planting are only there when the robot does those. Planting comes last.
    /// </summary>
    public static IReadOnlyList<RobotJob> JobsOn(IReadOnlyList<BedInfo> beds, bool harvests, bool sows)
    {
        var order = new List<BedAction> { BedAction.CurePests };

        if (harvests) order.Add(BedAction.Harvest);
        if (sows) order.Add(BedAction.Till);
        order.Add(BedAction.PullWeeds);
        order.Add(BedAction.Water);
        if (sows) order.Add(BedAction.OpenPlanting);

        return order
            .SelectMany(action => Enumerable.Range(0, beds.Count).Where(i => RackBeds.Fits(action, beds[i]) && !IsTaken(action, beds[i])).Select(i => new RobotJob(i, action)))
            .GroupBy(job => job.Bed)
            .Select(same => same.First())
            .ToList();
    }

    /// <summary>
    /// How many free spaces to give a robot that looks for a planter to sow. Never more than there are seeds for,
    /// because the game skips a planter it can't fill. 0 when the crop doesn't fit.
    /// </summary>
    public static int SpacesToOffer(int free, int size, int seeds) => free >= Math.Max(1, size) ? SpacesToSow(free, size, seeds) : 0;

    /// <summary>
    /// The setting a rack has now. The game changes it on one planting only, so the one that differs from what the rack
    /// had is the new one.
    /// </summary>
    public static T Newest<T>(T had, IEnumerable<T> beds) where T : struct, IEquatable<T>
    {
        foreach (var bed in beds)
            if (!bed.Equals(had)) return bed;

        return had;
    }

    /// <summary>How many of the free spaces a robot plants. With too few seeds for all of them it plants the seeds there are.</summary>
    public static int SpacesToSow(int free, int size, int seeds) => seeds < 1 ? free : Math.Min(free, Math.Min(seeds, free) * Math.Max(1, size));

    /// <summary>
    /// The planting a robot's seeds go to, or -1 when there is none. While the player's own seeds are on the way to the
    /// free spaces, a robot that was already coming plants nothing.
    /// </summary>
    public static int BedToSow(IReadOnlyList<BedInfo> beds)
    {
        for (var i = 0; i < beds.Count; i++)
            if (RackBeds.Fits(BedAction.OpenPlanting, beds[i]) && !IsTaken(BedAction.OpenPlanting, beds[i])) return i;

        return -1;
    }

    // The player has picked seeds for these spaces and is on the way.
    private static bool IsTaken(BedAction action, BedInfo bed) => action == BedAction.OpenPlanting && bed.HasPendingSeeds;
}
