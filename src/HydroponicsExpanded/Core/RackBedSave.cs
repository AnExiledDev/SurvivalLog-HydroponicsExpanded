using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HydroponicsExpanded.Core;

/// <summary>
/// How a rack's plantings are kept in a save. The game saves one planting for each planter, and that is the one in
/// front. The rest go into the marker the Toolkit saves the rack's upgrades in, as one more entry in its list of steps.
/// The Toolkit skips an entry it can't read as a step, so the rack still loads if this entry is ever left in.
/// </summary>
public static class RackBedSave
{
    private const string Entry = "plants=";
    private const char BetweenBeds = ';';
    private const char BetweenNumbers = '/';
    private const int StepsPart = 2;

    /// <summary>One planting: its crop's size, its spaces, and the game's numbers for it in a fixed order.</summary>
    public sealed record Bed(int Size, int Spots, IReadOnlyList<double> Numbers);

    /// <summary>The marker with the plantings added. The first one is the one the game saves, so it carries no numbers.</summary>
    public static string Add(string marker, IReadOnlyList<Bed> beds)
    {
        var parts = marker.Split('|');

        if (parts.Length <= StepsPart || beds.Count == 0) return marker;

        var text = Entry + string.Join(BetweenBeds, beds.Select(bed => string.Join(BetweenNumbers, new double[] { bed.Size, bed.Spots }.Concat(bed.Numbers).Select(Write))));

        parts[StepsPart] = parts[StepsPart].Length == 0 ? text : parts[StepsPart] + "," + text;

        return string.Join('|', parts);
    }

    /// <summary>Reads the plantings and takes them out of the marker. Empty when there are none.</summary>
    public static (string Marker, IReadOnlyList<Bed> Beds) Take(string marker, int numbers)
    {
        var parts = marker.Split('|');

        if (parts.Length <= StepsPart) return (marker, Array.Empty<Bed>());

        var steps = parts[StepsPart].Split(',').ToList();
        var entry = steps.Find(step => step.StartsWith(Entry, StringComparison.Ordinal));

        if (entry == null) return (marker, Array.Empty<Bed>());

        steps.Remove(entry);
        parts[StepsPart] = string.Join(',', steps);

        var beds = new List<Bed>();

        foreach (var text in entry.Substring(Entry.Length).Split(BetweenBeds))
        {
            var bed = Read(text);

            // The one in front has to stay first even when it can't be read.
            if (beds.Count == 0) beds.Add(bed is { } front ? front with { Numbers = Array.Empty<double>() } : new Bed(1, 0, Array.Empty<double>()));
            else if (bed != null && bed.Numbers.Count >= numbers) beds.Add(bed);
        }

        return (string.Join('|', parts), beds);
    }

    private static Bed? Read(string text)
    {
        var numbers = new List<double>();

        foreach (var piece in text.Split(BetweenNumbers))
        {
            if (!double.TryParse(piece, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number)) return null;

            numbers.Add(number);
        }

        if (numbers.Count < 2) return null;

        return new Bed((int)numbers[0], (int)numbers[1], numbers.Skip(2).ToList());
    }

    /// <summary>The game's numbers are whole numbers or floats, and the shortest text for a float reads back the same.</summary>
    private static string Write(double number) => number == Math.Floor(number) && Math.Abs(number) < 1e15
        ? number.ToString("0", CultureInfo.InvariantCulture)
        : ((float)number).ToString("R", CultureInfo.InvariantCulture);
}
