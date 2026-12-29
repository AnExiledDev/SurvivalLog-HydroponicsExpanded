using System;

namespace HydroponicsExpanded.Core;

/// <summary>How many plants of the picked crop the player sows on a Grow Rack, and the most they could.</summary>
public readonly record struct PlantCount(int Count, int Most)
{
    /// <summary>
    /// As many as fit the free spaces and the player has seeds for, until the player asks for fewer. With no seeds at
    /// all it stays at one, so the window says how many are missing. Nothing when not even one fits.
    /// </summary>
    public static PlantCount Of(int? asked, int seeds, int size, int free)
    {
        var fits = size > 0 ? free / size : 0;

        if (fits <= 0) return default;

        var most = Math.Clamp(seeds, 1, fits);

        return new PlantCount(Math.Clamp(asked ?? most, 1, most), most);
    }
}
