using System;
using System.Collections.Generic;
using System.Linq;

namespace HydroponicsExpanded.Core;

/// <summary>Something a planting robot could do on a Grow Rack: the planting, and what the player's action for it is.</summary>
public readonly record struct RobotJob(int Bed, BedAction Action);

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
    /// How many free spaces to give a robot that looks for a planter to sow. The game asks by the kind of planter, so
    /// racks of one kind share the answer. It is the fewest that still fit the crop, so the game doesn't skip a rack
    /// for having too few seeds when they are enough for what is free. 0 when the crop fits on none.
    /// </summary>
    public static int SpacesToOffer(IEnumerable<int> free, int size) => free.Where(spaces => spaces >= Math.Max(1, size)).DefaultIfEmpty(0).Min();

    /// <summary>How many of the free spaces a robot plants. With too few seeds for all of them it plants the seeds there are.</summary>
    public static int SpacesToSow(int free, int size, int seeds) => seeds < 1 ? free : Math.Min(free, Math.Min(seeds, free) * Math.Max(1, size));

    // The player has picked seeds for these spaces and is on the way.
    private static bool IsTaken(BedAction action, BedInfo bed) => action == BedAction.OpenPlanting && bed.HasPendingSeeds;
}
