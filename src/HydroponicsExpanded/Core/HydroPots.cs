using System.Collections.Generic;
using System.Linq;

namespace HydroponicsExpanded.Core;

/// <summary>
/// The game calls a pot's tilling "Change Water" when the pot's plant row is on the Plant_HydroPots global setting
/// (HydroPotNaming.IsHydroPot reads its Params3, plant rows split by ';'). The stations work like the Large one, so
/// their plant rows go on the list while the Large's is on it.
/// </summary>
public static class HydroPots
{
    public const string Key = "Plant_HydroPots";

    /// <summary>
    /// The list with <paramref name="plants"/> added at the end, or null when nothing needs to change: they are all on
    /// it already, or the Large's plant row is not on it.
    /// </summary>
    public static string? With(string? list, int large, IEnumerable<int> plants)
    {
        if (string.IsNullOrEmpty(list)) return null;

        var listed = Parse(list);

        if (!listed.Contains(large)) return null;

        var missing = plants.Where(plant => plant > 0 && !listed.Contains(plant)).Distinct().ToList();

        if (missing.Count == 0) return null;

        return list.TrimEnd().TrimEnd(';') + ";" + string.Join(";", missing);
    }

    /// <summary>The plant rows on the list, read the way IsHydroPot reads them.</summary>
    public static HashSet<int> Parse(string? list)
    {
        var plants = new HashSet<int>();

        if (string.IsNullOrEmpty(list)) return plants;

        foreach (var part in list.Split(';'))
            if (int.TryParse(part.Trim(), out var plant) && plant > 0) plants.Add(plant);

        return plants;
    }
}
