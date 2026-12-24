using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Kit;

namespace HydroponicsExpanded.Core;

/// <summary>What a station's recipe takes and what taking the station down gives back, from the lists in the settings.</summary>
public static class MaterialList
{
    /// <summary>The share of its materials a station gives back when taken down by default, about what the game's furniture gives.</summary>
    public const int DefaultReturnPercent = 50;

    /// <summary>
    /// The materials to use: the player's, or the default when theirs cannot be used, with why. Theirs cannot be used
    /// when the text cannot be read, names an item the game does not have, holds a dye (each coloured recipe is these
    /// materials plus its dye), or matches another recipe's materials (a stock recipe's, or one <paramref name="taken"/>
    /// by another station), since the game files recipes by their materials and only one of two alike could be crafted.
    /// </summary>
    /// <param name="taken">Each other station's materials, and whether they are its default, kept for it in case it falls back.</param>
    /// <param name="recipeName">The name of what a stock recipe makes, in both languages, when it can be found.</param>
    public static (int[] Materials, ItemListProblem? Problem) Choose(string? text, StationKind kind, Func<int, bool> isItem, Func<IReadOnlyList<int>, int?> recipeUsing, IEnumerable<(StationKind Kind, IReadOnlyList<int> Materials, bool IsDefault)> taken, Func<int, Phrase?>? recipeName = null)
    {
        var standard = ItemList.Standard(kind.Defaults.Materials);

        ItemListProblem Problem(string log, FilledPhrase reason) => new($"the materials '{text}' cannot be used: {log}", reason);

        if (string.IsNullOrWhiteSpace(text)) return (standard, Problem("it lists no materials", Texts.MaterialsNotes.Empty.With()));

        if (!ItemList.TryParse(text, out var materials, out var problem)) return (standard, Problem(problem.En, Texts.MaterialsNotes.Unreadable.With(problem)));

        if (materials.Distinct().FirstOrDefault(id => !isItem(id)) is var missing and > 0) return (standard, Problem($"the game has no item {missing}", Texts.MaterialsNotes.NoSuchItem.With(missing)));

        if (materials.FirstOrDefault(Dyes.IsDye) is var dye and > 0) return (standard, Problem($"item {dye} is a dye, and picking a colour adds one when crafting", Texts.MaterialsNotes.Dye.With()));

        if (recipeUsing(materials) is int other)
        {
            var reason = recipeName?.Invoke(other) is { } made ? Texts.MaterialsNotes.RecipeUses.With(made) : Texts.MaterialsNotes.SomeRecipeUses.With();

            return (standard, Problem($"recipe {other} already uses them", reason));
        }

        var key = StationRows.MaterialKey(materials);

        foreach (var (station, list, isDefault) in taken)
        {
            if (StationRows.MaterialKey(list) != key) continue;

            return isDefault
                ? (standard, Problem($"they are the {station.Name}'s default materials", Texts.MaterialsNotes.OtherDefault.With(station.Title)))
                : (standard, Problem($"the {station.Name} already uses them", Texts.MaterialsNotes.OtherUses.With(station.Title)));
        }

        return (materials, null);
    }

    /// <summary>
    /// What taking a station made of <paramref name="materials"/> down gives back: <paramref name="percent"/> of them
    /// when <paramref name="text"/> is blank, nothing for "none", else the list as written. A list that cannot be used
    /// gives back the percent share, with why.
    /// </summary>
    public static (int[] Back, ItemListProblem? Problem) Returns(string? text, IReadOnlyList<int> materials, int percent, Func<int, bool> isItem)
    {
        var share = ItemList.GivenBack(materials, percent);

        if (string.IsNullOrWhiteSpace(text)) return (share, null);

        if (ItemList.IsNone(text)) return (Array.Empty<int>(), null);

        if (!ItemList.TryParse(text, out var back, out var problem)) return (share, new ItemListProblem($"the returns '{text}' cannot be used: {problem.En}", Texts.ReturnsNotes.Unreadable.With(problem)));

        if (back.Distinct().FirstOrDefault(id => !isItem(id)) is var missing and > 0) return (share, new ItemListProblem($"the returns '{text}' cannot be used: the game has no item {missing}", Texts.ReturnsNotes.NoSuchItem.With(missing)));

        return (back, null);
    }
}
