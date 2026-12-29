using System.Collections.Generic;
using System.Linq;

namespace HydroponicsExpanded.Core;

/// <summary>One crop in the icons over a Grow Rack, and how many of it are on the rack.</summary>
public readonly record struct CropIcon(int Crop, int Count);

/// <summary>Where an icon's middle goes, from the top middle of the icons.</summary>
public readonly record struct IconPlace(float X, float Y);

/// <summary>The icons over a Grow Rack, one for each different crop on it.</summary>
public static class CropIcons
{
    public const int PerLine = 6;

    /// <summary>One icon per crop, in the order the crops stand on the rack. The same crop planted twice is counted together.</summary>
    public static IReadOnlyList<CropIcon> Of(IEnumerable<(int Crop, int Count, int Spots)> plantings) => plantings
        .Where(one => one.Crop > 0 && one.Count > 0)
        .OrderBy(one => one.Spots & -one.Spots)
        .GroupBy(one => one.Crop)
        .Select(same => new CropIcon(same.Key, same.Sum(one => one.Count)))
        .ToList();

    /// <summary>Sets the icons out in centered lines, from the top down.</summary>
    public static IReadOnlyList<IconPlace> SetOut(int count, float size, float gap)
    {
        var places = new List<IconPlace>();
        var step = size + gap;

        for (var i = 0; i < count; i++)
        {
            var line = i / PerLine;
            var inLine = System.Math.Min(PerLine, count - line * PerLine);

            places.Add(new IconPlace((i % PerLine - (inLine - 1) / 2f) * step, -size / 2f - line * step));
        }

        return places;
    }
}
