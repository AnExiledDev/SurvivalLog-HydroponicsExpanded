using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HydroponicsExpanded.Core;

/// <summary>What a planting is doing. The numbers are the game's plant states.</summary>
public enum BedState
{
    Idle = 0,
    Growing = 1,
    Mature = 2,
    Withered = 3,
    Poor = 4,
}

/// <summary>Something the player or a robot can do to a planter. The numbers are the game's action ids.</summary>
public enum BedAction
{
    OpenPlanting = 1610,
    Sow = 1611,
    Fertilize = 1612,
    CurePests = 1613,
    PullWeeds = 1614,
    Water = 1615,
    CleanUp = 1616,
    Harvest = 1617,
    Till = 1618,
    Details = 1619,
}

/// <summary>Work the player has picked an item for in a window but the character hasn't done yet. The game's numbers.</summary>
public enum BedWork
{
    None = 0,
    Fertilizer = 1,
    Tilling = 2,
}

/// <summary>One planting on the rack, as far as choosing between plantings goes.</summary>
public readonly record struct BedInfo(BedState State, int Problems = 0, bool WantsFertilizer = false, bool HasPendingSeeds = false, BedWork Work = BedWork.None);

/// <summary>What to change so the list of plantings is in order: the ones to drop, the poor soil that takes over the spaces of the others (-1 for none), and whether a free one has to be added.</summary>
public sealed record BedChanges(IReadOnlyList<int> Drop, int PoorSoil, bool AddFree);

/// <summary>The spaces one planting takes: how big its crop is, how many plants, and which spaces (a bit for each).</summary>
public readonly record struct BedSpaces(int Size, int Count, int Spots)
{
    public int Needed => Math.Max(1, Size) * Math.Max(0, Count);

    public int Taken => BitOperations.PopCount((uint)Spots);
}

/// <summary>
/// The plantings on one Grow Rack. Each time the player plants, those plants are a planting of their own with their own
/// crop, growth and problems, and they stay on the spaces they were put on until they are gone.
/// </summary>
public static class RackBeds
{
    private const int Pests = 1;
    private const int Weeds = 2;
    private const int Drought = 4;

    public static int Free(IEnumerable<BedSpaces> beds, int capacity) => Math.Max(0, capacity - beds.Sum(bed => bed.Taken));

    /// <summary>
    /// Gives every planting its spaces. Plants that have spaces keep them. When the free spaces are too scattered for a
    /// new crop, everything is set out again, biggest crop first, so a crop always fits when enough spaces are free.
    /// </summary>
    public static IReadOnlyList<int> Arrange(IReadOnlyList<BedSpaces> beds, int capacity)
    {
        var spots = new int[beds.Count];
        var taken = 0;
        var isKept = true;

        for (var i = 0; i < beds.Count; i++)
        {
            var bed = beds[i];

            if (bed.Spots == 0) continue;

            if (bed.Taken != bed.Needed || (bed.Spots & taken) != 0 || (bed.Spots & ~All(capacity)) != 0)
            {
                isKept = false;
                break;
            }

            spots[i] = bed.Spots;
            taken |= bed.Spots;
        }

        for (var i = 0; i < beds.Count && isKept; i++)
        {
            if (spots[i] != 0 || beds[i].Needed == 0) continue;

            if (Place(taken, beds[i], capacity) is { } placed)
            {
                spots[i] = placed;
                taken |= placed;
            }
            else
            {
                isKept = false;
            }
        }

        return isKept ? spots : SetOutAgain(beds, capacity);
    }

    /// <summary>Whether a planting is one this action works on, by the same rules the game has for a planter.</summary>
    public static bool Fits(BedAction action, BedInfo bed) => action switch
    {
        BedAction.OpenPlanting => bed.State == BedState.Idle,
        // The game uses one action for sowing and for the fertilizer and tilling windows.
        BedAction.Sow => IsWaiting(bed),
        BedAction.Fertilize => bed.State == BedState.Growing && bed.WantsFertilizer,
        BedAction.CurePests => Has(bed, Pests),
        BedAction.PullWeeds => Has(bed, Weeds),
        BedAction.Water => Has(bed, Drought),
        BedAction.CleanUp => bed.State == BedState.Withered,
        BedAction.Harvest => bed.State == BedState.Mature,
        BedAction.Till => bed.State == BedState.Poor,
        BedAction.Details => bed.State is BedState.Growing or BedState.Mature,
        _ => false,
    };

    /// <summary>The planting an action goes to: the one in front when it fits, else the first that does. -1 for none.</summary>
    public static int For(BedAction action, IReadOnlyList<BedInfo> beds, int front)
    {
        if (front >= 0 && front < beds.Count && Fits(action, beds[front])) return front;

        for (var i = 0; i < beds.Count; i++)
            if (Fits(action, beds[i])) return i;

        return -1;
    }

    /// <summary>
    /// The planting the game sees when it looks at the rack, which is the one that needs the player most. It only
    /// changes when another needs them more, so the icon over the rack doesn't jump between equals.
    /// </summary>
    public static int Front(IReadOnlyList<BedInfo> beds, int current)
    {
        var best = current >= 0 && current < beds.Count ? current : 0;

        for (var i = 0; i < beds.Count; i++)
            if (Urgency(beds[i]) > Urgency(beds[best])) best = i;

        return best;
    }

    /// <summary>
    /// Keeps the list of plantings in order. There is one free planting while the rack has free spaces, which is the one
    /// the next seeds go to. Poor soil is all one planting, so the player tills it once.
    /// </summary>
    public static BedChanges Tidy(IReadOnlyList<BedInfo> beds, bool hasRoom)
    {
        var all = Enumerable.Range(0, beds.Count).ToList();
        var drop = new List<int>();
        var free = all.Where(i => beds[i].State == BedState.Idle).ToList();
        var poor = all.Where(i => beds[i].State == BedState.Poor).ToList();
        var isWaiting = free.Any(i => beds[i].HasPendingSeeds);
        var kept = !hasRoom && !isWaiting ? -1 : free.Count == 0 ? -1 : free.OrderByDescending(i => beds[i].HasPendingSeeds).First();

        drop.AddRange(free.Where(i => i != kept));

        // While the character is on the way to till, the soil waits as it is.
        var soil = poor.Count > 1 && poor.All(i => beds[i].Work == BedWork.None) ? poor[0] : -1;

        if (soil >= 0) drop.AddRange(poor.Skip(1));

        return new BedChanges(drop, soil, hasRoom && kept < 0);
    }

    private static bool IsWaiting(BedInfo bed) => bed.State switch
    {
        BedState.Idle => bed.HasPendingSeeds,
        BedState.Growing => bed.Work == BedWork.Fertilizer,
        BedState.Poor => bed.Work == BedWork.Tilling,
        _ => false,
    };

    private static int Urgency(BedInfo bed) => bed.State switch
    {
        BedState.Mature => 6,
        BedState.Growing when bed.Problems != 0 => 5,
        BedState.Withered => 4,
        BedState.Poor => 3,
        BedState.Growing when bed.WantsFertilizer => 2,
        BedState.Growing => 1,
        _ => 0,
    };

    private static bool Has(BedInfo bed, int problem) => bed.State == BedState.Growing && (bed.Problems & problem) != 0;

    private static int All(int capacity) => (1 << Math.Clamp(capacity, 0, 30)) - 1;

    /// <summary>The lowest free spaces for a planting, each plant's side by side on one layer. Null when they don't fit.</summary>
    private static int? Place(int taken, BedSpaces bed, int capacity)
    {
        var size = Math.Max(1, bed.Size);
        var step = (int)BitOperations.RoundUpToPowerOf2((uint)size);
        var spots = 0;
        var left = bed.Count;

        for (var start = 0; start + size <= capacity && left > 0; start += step)
        {
            var plant = All(size) << start;

            if ((taken & plant) != 0) continue;

            spots |= plant;
            left--;
        }

        return left == 0 ? spots : null;
    }

    private static IReadOnlyList<int> SetOutAgain(IReadOnlyList<BedSpaces> beds, int capacity)
    {
        var spots = new int[beds.Count];
        var taken = 0;

        foreach (var i in Enumerable.Range(0, beds.Count).OrderByDescending(i => beds[i].Size))
        {
            spots[i] = Place(taken, beds[i], capacity) ?? AnyFree(taken, beds[i].Needed, capacity);
            taken |= spots[i];
        }

        return spots;
    }

    /// <summary>Any free spaces at all, for a crop from another mod with a size that doesn't divide a layer.</summary>
    private static int AnyFree(int taken, int count, int capacity)
    {
        var spots = 0;

        for (var i = 0; i < capacity && count > 0; i++)
        {
            if ((taken & (1 << i)) != 0) continue;

            spots |= 1 << i;
            count--;
        }

        return spots;
    }
}
