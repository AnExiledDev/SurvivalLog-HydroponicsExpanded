using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace HydroponicsExpanded.Core;

/// <summary>One of the game's eight dyes: its colour slot (1 to 8), the dye item, and its name as the packages carry it.</summary>
public sealed record Dye(int Slot, int Item, Phrase Name)
{
    /// <summary>The colour the dye shader draws, from <see cref="Paint.GameDyes"/>.</summary>
    public DyeColour Colour => Paint.GameDyes[Slot - 1];
}

/// <summary>
/// The coloured station packages, made the way the game makes its coloured grow boxes (game 1.1.20719): for each dye a
/// recipe of the plain recipe's materials plus that dye, crafting a package of its own that unpacks into the same
/// station, dyed. The game pairs a coloured recipe with its plain one by those materials, shows the dyes on the plain
/// recipe's card and unlocks a coloured recipe along with its plain one (<c>ConfigManager::EnsureDyedFurnitureMaps</c>,
/// <c>ToolTableManager::GetProductionCraftLockReason</c>). The package, action and effect are copies of the grow box's
/// coloured rows of the same slot; the recipe is a copy of the Large Station's coloured one, as the plain recipe is.
/// </summary>
public static class Dyes
{
    public static readonly IReadOnlyList<Dye> All = new Dye[]
    {
        new(1, 20363, Texts.DyeColours.SageGreen),
        new(2, 20364, Texts.DyeColours.Terracotta),
        new(3, 20365, Texts.DyeColours.CreamYellow),
        new(4, 20366, Texts.DyeColours.DuskBlue),
        new(5, 20368, Texts.DyeColours.CherryBlossom),
        new(6, 20367, Texts.DyeColours.OatWhite),
        new(7, 20369, Texts.DyeColours.MistPurple),
        new(8, 20370, Texts.DyeColours.OchreRed),
    };

    public static bool IsDye(int item) => All.Any(dye => dye.Item == item);

    /// <summary>
    /// The ids of a station's coloured rows for one dye: the package item 100 per slot above the plain one, the recipe
    /// the plain one's times ten plus the slot, and the action and effect 100000000 above the item, as the game numbers
    /// its own. The furniture and plant row are the plain station's.
    /// </summary>
    public static RowIds Ids(RowIds plain, Dye dye)
    {
        var item = plain.Item + 100 * dye.Slot;

        return new RowIds(item, plain.Furniture, plain.Plant, plain.Recipe * 10 + dye.Slot, 100000000 + item, 100000000 + item);
    }

    /// <summary>The stock coloured rows for this dye, which the station's are copied from: the grow box's package, the Large Station's recipe.</summary>
    public static RowIds StockIds(StationKind kind, Dye dye)
    {
        var item = kind.StockDyedItem + dye.Slot - 1;

        return new RowIds(item, kind.Stock.Furniture, kind.Stock.Plant, StationRows.LargeDyedRecipe + dye.Slot - 1, 100000000 + item, 100000000 + item);
    }

    /// <summary>The dye a coloured package of any station is in, with that station, or null for any other item.</summary>
    public static (StationKind Kind, Dye Dye)? OfPackage(int item, IReadOnlyList<StationKind> kinds)
    {
        foreach (var kind in kinds.Where(kind => kind.StockDyedItem > 0))
        foreach (var dye in All)
            if (Ids(kind.Ids, dye).Item == item) return (kind, dye);

        return null;
    }

    public static string IconFile(StationKind kind, Dye dye) => kind.IconFile.Replace(".png", $"_D{dye.Slot}.png");

    public static string WebIcon(StationKind kind, Dye dye) => "../../" + StationRows.WebIconFolder + "/" + IconFile(kind, dye);

    public static string Key(StationKind kind, Dye dye, string part) => kind.Key($"{part}_D{dye.Slot}");

    /// <summary>The names the coloured rows point at: "Sage Green Hydroponic Station (Small) Package" and its unpack lines.</summary>
    public static IReadOnlyList<Text> Lines(StationKind kind, Dye dye)
    {
        var package = Texts.DyedPackage.With(dye.Name, kind.Title);

        return new[]
        {
            new Text(Key(kind, dye, "Package"), package),
            new Text(Key(kind, dye, "Unpack"), Texts.Unpack.With(package)),
            new Text(Key(kind, dye, "Unpacking"), Texts.Unpacking.With(package)),
        };
    }

    /// <summary>The four rows of one coloured package: its recipe, the package, and its unpack action and effect.</summary>
    public static IReadOnlyList<RowPlan> Rows(StationKind kind, Dye dye, IReadOnlyList<int> materials)
    {
        var ids = Ids(kind.Ids, dye);
        var stock = StockIds(kind, dye);
        var lines = Lines(kind, dye);
        var recipe = materials.Append(dye.Item).ToArray();

        return new[]
        {
            new RowPlan(Table.Recipe, ids.Recipe, stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", lines[0].Key),
                new RowField("ShopName_Local", lines[0].Zh),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", recipe),
                new RowField("perfect_item_id", recipe),
            }),
            new RowPlan(Table.Item, ids.Item, stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", lines[0].Key),
                new RowField("ItemName_Local", lines[0].Zh),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", WebIcon(kind, dye)),
            }),
            new RowPlan(Table.Action, ids.Action, stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", lines[1].Key),
                new RowField("Name_Local", lines[1].Zh),
                new RowField("NameDoing", lines[2].Key),
                new RowField("NameDoing_Local", lines[2].Zh),
                new RowField("WebIcon", WebIcon(kind, dye)),
                new RowField("EffectConfigID", ids.Effect),
            }),
            new RowPlan(Table.Effect, ids.Effect, stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
        };
    }
}
