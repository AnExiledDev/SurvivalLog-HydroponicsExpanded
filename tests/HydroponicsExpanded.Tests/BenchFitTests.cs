using System.Text.Json;
using ExiledToolkit;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

/// <summary>
/// Whether a recipe's materials fit on the workbench, packed the way the game fills it, with the item sizes from
/// game-ref's Data Dump. Every workbench holds its materials in bag 1010, a 6 by 6 grid. The game puts the biggest
/// items in first and gives each one the first free spot, row by row from the top left, and never turns an item
/// (Reducer_Web_ToolTable.PlanBenchFill and BagPacker.FindBestPosition in the decomp).
/// </summary>
public sealed class BenchFitTests
{
    private const int WorkbenchBag = 1010;

    private static readonly Lazy<IReadOnlyDictionary<int, (int Width, int Height)>> ItemSizes =
        new(() => Rows("Config_Item.jsonl").ToDictionary(row => row.GetProperty("ID").GetInt32(), SizeOf));

    private static readonly Lazy<(int Width, int Height)> Bench =
        new(() => SizeOf(Rows("Config_Bag.jsonl").Single(row => row.GetProperty("ID").GetInt32() == WorkbenchBag)));

    public static TheoryData<string> Stations()
    {
        var sections = new TheoryData<string>();

        foreach (var kind in StationRows.All) sections.Add(kind.Section);

        return sections;
    }

    [Theory]
    [MemberData(nameof(Stations))]
    public void EachDefaultRecipeFitsOnTheWorkbench(string section)
    {
        var kind = StationRows.All.Single(station => station.Section == section);

        Assert.True(Fits(ItemList.Standard(kind.Defaults.Materials)), $"{kind.Name}'s default materials {kind.Defaults.Materials} do not fit on the workbench");
    }

    [Fact]
    public void TheOldGrowRackRecipeDidNotFit()
    {
        Assert.False(Fits(ItemList.Standard(OldDefaults.RackMaterials)));
    }

    [Fact]
    public void EveryRecipeTheGameLetsYouCraftFits()
    {
        // If this packer were stricter than the workbench, some of the game's recipes would fail here.
        var tooBig = Recipes().Where(recipe => recipe.GetProperty("IsUseable").GetBoolean())
            .Where(recipe => !Fits(Materials(recipe)))
            .Select(recipe => recipe.GetProperty("ID").GetInt32())
            .ToArray();

        Assert.Empty(tooBig);
    }

    [Fact]
    public void NoGameRecipeUsesTheGrowRacksDefaultMaterials()
    {
        var rack = StationRows.MaterialKey(ItemList.Standard(Rack.Kind.Defaults.Materials));

        Assert.DoesNotContain(Recipes(), recipe => StationRows.MaterialKey(Materials(recipe)) == rack);
    }

    /// <summary>Packs the materials the way the game does, and says whether every piece found a spot.</summary>
    private static bool Fits(IEnumerable<int> materials)
    {
        var (width, height) = Bench.Value;
        var taken = new bool[width, height];

        // OrderByDescending keeps equal sizes in their order, like the game's stable sort.
        foreach (var size in materials.Select(id => ItemSizes.Value[id]).OrderByDescending(size => size.Width * size.Height))
        {
            if (!Place(taken, size)) return false;
        }

        return true;
    }

    /// <summary>Takes the first free spot, row by row from the top left, the way BagPacker.FindBestPosition looks.</summary>
    private static bool Place(bool[,] taken, (int Width, int Height) size)
    {
        for (var y = 0; y + size.Height <= taken.GetLength(1); y++)
        {
            for (var x = 0; x + size.Width <= taken.GetLength(0); x++)
            {
                if (!IsFree(taken, x, y, size)) continue;

                Mark(taken, x, y, size);

                return true;
            }
        }

        return false;
    }

    private static bool IsFree(bool[,] taken, int x, int y, (int Width, int Height) size)
    {
        for (var dx = 0; dx < size.Width; dx++)
        {
            for (var dy = 0; dy < size.Height; dy++)
            {
                if (taken[x + dx, y + dy]) return false;
            }
        }

        return true;
    }

    private static void Mark(bool[,] taken, int x, int y, (int Width, int Height) size)
    {
        for (var dx = 0; dx < size.Width; dx++)
        {
            for (var dy = 0; dy < size.Height; dy++) taken[x + dx, y + dy] = true;
        }
    }

    private static IEnumerable<JsonElement> Recipes() => Rows("Config_ProductionList.jsonl");

    private static int[] Materials(JsonElement recipe) => recipe.GetProperty("MaterialList").EnumerateArray().Select(id => id.GetInt32()).ToArray();

    private static (int Width, int Height) SizeOf(JsonElement row)
    {
        var size = row.GetProperty("Size");

        return (size[0].GetInt32(), size[1].GetInt32());
    }

    private static IEnumerable<JsonElement> Rows(string table) =>
        File.ReadLines(Repo.Above("game-ref", "BepInEx", "data-dump", table))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line));
}
