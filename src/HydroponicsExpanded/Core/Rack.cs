using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ExiledToolkit;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;

namespace HydroponicsExpanded.Core;

/// <summary>
/// The Grow Rack: its upgrades, what they change, and the rows for every mix of them. Each mix is a furniture row and a
/// plant row of its own, so the game reads the right plant count, light, heat and power everywhere by itself. Exiled's
/// Toolkit shows the upgrade screen, takes the materials and saves each rack's upgrades.
/// </summary>
public static class Rack
{
    /// <summary>The rack with no upgrades. The rows up to 925863 are its other mixes of upgrades, in both tables.</summary>
    public const int FirstRow = 925000;

    /// <summary>Written into saves, so it never changes.</summary>
    public const string SetId = "HydroponicsExpanded.GrowRack";

    /// <summary>The settings for what each upgrade costs.</summary>
    public const string UpgradeSection = "GrowRackUpgrades";

    /// <summary>The settings for what each upgrade does and draws.</summary>
    public const string StatsSection = "GrowRackStats";

    public const string Layers = "layers";
    public const string Soil = "soil";
    public const string Lights = "lights";
    public const string Water = "water";
    public const string Heat = "heat";
    public const string Pests = "pests";
    public const string Weeding = "weeding";

    public const int SpacesPerLayer = 4;

    /// <summary>The most spaces one plant takes, a watermelon's.</summary>
    public const int LargePlantSpaces = 4;

    public static readonly StationKind Kind = new()
    {
        Title = Texts.Rack.Name,
        Description = Texts.Rack.Description,
        Size = "GrowRack",
        Section = "GrowRack",
        Ids = new RowIds(Item: FirstRow, Furniture: FirstRow, Plant: FirstRow, Recipe: 9250, Action: 100925000, Effect: 100925000),
        // The Large Station: the same 2 by 2 spot, and what a save names in the rack's place.
        Stock = new RowIds(Item: 14019, Furniture: 60009, Plant: 20, Recipe: 319, Action: 100014019, Effect: 100014019),
        ResName = "Mod_GrowRack",
        StockPrefab = "P_WaterTank_02",
        ModelFile = "GrowRack.glb",
        IconFile = "UI_Item_Icon_GrowRack.png",
        UnlockLevel = 1,
        // 3 Planter Market, 6 Large Planters, 7 Electric Planters.
        Shops = new[] { 3, 6, 7 },
        Capacity = SpacesPerLayer,
        // Power and growth come from the upgrades, so the two here stay 0.
        Defaults = new StationSettings(PowerCost: 0, GrowthBoost: 0f, Materials: "20106:8, 20361:4, 20104:2", ShopPrice: 90, ShopStock: 2),
    };

    /// <summary>Every upgrade, track by track, each track in the order it is built.</summary>
    public static readonly IReadOnlyList<RackStep> Steps = new RackStep[]
    {
        new(Layers, "SecondLayer", Texts.Rack.SecondLayer, Texts.Rack.SecondLayerText, "20106:6, 20361:4, 20360:3", 2),
        new(Layers, "ThirdLayer", Texts.Rack.ThirdLayer, Texts.Rack.ThirdLayerText, "20106:8, 20361:6, 20373:4", 4),
        new(Soil, "Compost", Texts.Rack.Compost, Texts.Rack.CompostText, "15501:10, 20005:6", 1),
        new(Soil, "RichSoil", Texts.Rack.RichSoil, Texts.Rack.RichSoilText, "15502:10, 20102:2, 20302:2", 3),
        new(Soil, "NutrientColumn", Texts.Rack.NutrientColumn, Texts.Rack.NutrientColumnText, "15503:15, 20374:4, 20102:2, 20210:3", 5, new UpgradeNeed(Water, 1)),
        new(Lights, "LightBars", Texts.Rack.LightBars, Texts.Rack.LightBarsText, "20210:2, 20372:2, 20312:2", 2),
        new(Lights, "LedPanels", Texts.Rack.LedPanels, Texts.Rack.LedPanelsText, "20384:1, 20371:2, 20372:4", 4),
        new(Water, "Sprinklers", Texts.Rack.Sprinklers, Texts.Rack.SprinklersText, "20102:2, 20360:4, 20302:3, 20372:2", 2),
        new(Heat, "FanHeater", Texts.Rack.FanHeater, Texts.Rack.FanHeaterText, "20360:4, 20210:2, 20372:2", 3),
        new(Heat, "HeatedBeds", Texts.Rack.HeatedBeds, Texts.Rack.HeatedBedsText, "20373:4, 20361:4, 20380:1", 5),
        new(Pests, "PestLamp", Texts.Rack.PestLamp, Texts.Rack.PestLampText, "20210:1, 20374:1, 20372:1", 2),
        new(Weeding, "WeedingArm", Texts.Rack.WeedingArm, Texts.Rack.WeedingArmText, "20381:1, 20371:1, 20362:4, 20372:2", 4),
    };

    /// <summary>The tracks in the order the screen lists them. The order also numbers the rows, so it never changes.</summary>
    public static readonly IReadOnlyList<(string Id, Phrase Name, string Icon)> TrackList = new[]
    {
        (Layers, Texts.Rack.Layers, Icon("<path d=\"M3 8h18M3 14h18M3 20h18M5 8v12M19 8v12M9 8V5M15 8V4M12 14v-2.5\"/>")),
        (Soil, Texts.Rack.Soil, Icon("<path d=\"M3 14h18v3a3 3 0 01-3 3H6a3 3 0 01-3-3zM12 14V8M12 9c0-3 2-4.5 5-4.5 0 3-2 4.5-5 4.5zM12 11c0-2.5-1.7-3.7-4.5-3.7 0 2.5 1.7 3.7 4.5 3.7z\"/>")),
        (Lights, Texts.Rack.Lights, Icon("<path d=\"M4 5h16l-2 5H6zM8 14l-1 4M12 14v5M16 14l1 4M12 2v3\"/>")),
        (Water, Texts.Rack.Water, Icon("<path d=\"M12 3c4 5 6 7.6 6 11a6 6 0 01-12 0c0-3.4 2-6 6-11zM9 14a3 3 0 003 3\"/>")),
        (Heat, Texts.Rack.Heat, Icon("<path d=\"M7 20c-2-3 2-4 0-8s2-4 0-8M12 20c-2-3 2-4 0-8s2-4 0-8M17 20c-2-3 2-4 0-8s2-4 0-8\"/>")),
        (Pests, Texts.Rack.Pests, Icon("<ellipse cx=\"12\" cy=\"14\" rx=\"4.5\" ry=\"6\"/><path d=\"M12 8v12M9 8a3 3 0 016 0M3.5 10l4 2M20.5 10l-4 2M3 16h4.5M21 16h-4.5M9 4l1.5 2M15 4l-1.5 2\"/>")),
        (Weeding, Texts.Rack.Weeding, Icon("<path d=\"M4 20V9l8-4 3 4M15 9v5M12 14h6M12 14l-1.5 4M15 14v4M18 14l1.5 4M2 20h6\"/>")),
    };

    /// <summary>The upgrades with what each costs and needs now. The caller adds what only the game can answer.</summary>
    public static IReadOnlyList<UpgradeTrack> Tracks(RackSettings settings, IReadOnlyList<RackCost> costs) =>
        TrackList.Select(track => new UpgradeTrack(track.Id, track.Name, track.Icon, Steps
            .Select((step, at) => (Step: step, At: at))
            .Where(pair => pair.Step.Track == track.Id)
            .Select(pair => new UpgradeStep(pair.Step.Name, pair.Step.Text)
            {
                Materials = costs[pair.At].Items,
                Level = settings.Steps[pair.At].Level,
                Needs = pair.Step.Need is { } need ? new[] { need } : Array.Empty<UpgradeNeed>(),
            })
            .ToArray())).ToArray();

    /// <summary>Layers of beds, 1 to 3.</summary>
    public static int LayerCount(UpgradeLevels levels) => levels[Layers] + 1;

    public static int Capacity(UpgradeLevels levels) => LayerCount(levels) * SpacesPerLayer;

    private static float Pick(IReadOnlyList<float> values, int level) => level == 0 ? 0f : values[level - 1];

    private static int Pick(IReadOnlyList<int> values, int level) => level == 0 ? 0 : values[level - 1];

    public static float Growth(UpgradeLevels levels, RackSettings settings) => Pick(settings.Growth, levels[Soil]);

    /// <summary>The growth boost left when the power is out. Compost and rich soil need none; the nutrient column has a pump.</summary>
    public static float GrowthWithoutPower(UpgradeLevels levels, RackSettings settings) => Pick(settings.Growth, Math.Min(levels[Soil], 2));

    /// <summary>Whether anything on the rack runs on power.</summary>
    public static bool IsPowered(UpgradeLevels levels) => levels[Lights] + levels[Water] + levels[Heat] + levels[Pests] + levels[Weeding] > 0 || levels[Soil] == 3;

    public static int PowerCost(UpgradeLevels levels, RackSettings settings)
    {
        var power = settings.Power;

        return LayerCount(levels) * Pick(new[] { power.LightBars, power.LedPanels }, levels[Lights])
            + Pick(new[] { power.FanHeater, power.HeatedBeds }, levels[Heat])
            + levels[Water] * power.Sprinklers
            + levels[Pests] * power.PestLamp
            + levels[Weeding] * power.WeedingArm
            + (levels[Soil] == 3 ? power.NutrientColumn : 0);
    }

    /// <summary>The numbers on the upgrade screen.</summary>
    public static IReadOnlyList<UpgradeStat> Stats(UpgradeLevels levels, RackSettings settings)
    {
        var growth = (int)Math.Round(Growth(levels, settings) * 100);
        var light = Pick(settings.Light, levels[Lights]);
        var heat = Pick(settings.Heat, levels[Heat]);
        var power = PowerCost(levels, settings);

        return new[]
        {
            new UpgradeStat("room", Texts.Rack.Room, Number(Capacity(levels)), Capacity(levels)),
            new UpgradeStat("large", Texts.Rack.Large, Number(Capacity(levels) / LargePlantSpaces), Capacity(levels) / LargePlantSpaces),
            new UpgradeStat("grow", Texts.Rack.Growth, Texts.Rack.Percent.With(growth), growth),
            new UpgradeStat("light", Texts.Rack.Light, Pick3(light, Texts.Rack.None, Texts.Rack.Medium, Texts.Rack.Strong), light),
            new UpgradeStat("warm", Texts.Rack.Warmth, Pick3(heat, Texts.Rack.None, Texts.Rack.Warm, Texts.Rack.Hot), heat),
            new UpgradeStat("watt", Texts.Rack.Power, Number(power), -power),
            Risk("dry", Texts.Rack.Dry, levels[Water]),
            Risk("pest", Texts.Rack.PestRisk, levels[Pests]),
            Risk("weed", Texts.Rack.WeedRisk, levels[Weeding]),
        };
    }

    private static FilledPhrase Number(int value) => Texts.Rack.Number.With(value.ToString(CultureInfo.InvariantCulture));

    private static FilledPhrase Pick3(int value, Phrase none, Phrase some, Phrase most) => (value <= 0 ? none : value == 1 ? some : most).With();

    private static UpgradeStat Risk(string id, Phrase name, int level) => new(id, name, (level > 0 ? Texts.Rack.Never : Texts.Rack.CanHappen).With(), level);

    /// <summary>
    /// The furniture row and the plant row of one mix of upgrades. They copy the Large Station's, so the rack takes the
    /// same spot and has the same actions.
    /// </summary>
    /// <param name="price">What the shops ask for a rack.</param>
    /// <param name="givenBack">What taking down a rack with no upgrades gives back.</param>
    /// <param name="percent">The share of each upgrade's materials that comes back too.</param>
    /// <param name="upgradeButton">The Upgrade button, or null while the game has no row for it. A furniture row that names a button the game lacks breaks its menu.</param>
    /// <param name="buttons">The Large Station's own buttons.</param>
    public static IReadOnlyList<RowPlan> Rows(UpgradeLevels levels, RackSettings settings, IReadOnlyList<RackCost> costs, int price, IReadOnlyList<int> givenBack, int percent, IReadOnlyList<int> buttons, int? upgradeButton)
    {
        var name = Kind.Lines.First(line => line.Key == Kind.Key("Name"));
        var des = Kind.Lines.First(line => line.Key == Kind.Key("Des"));

        return new[]
        {
            new RowPlan(Table.Furniture, levels.FurnitureId, Kind.Stock.Furniture, new[]
            {
                new RowField("ID", levels.FurnitureId),
                new RowField("Name", name.Key),
                new RowField("Name_Local", name.Zh),
                new RowField("Des", des.Key),
                new RowField("Des_Local", des.Zh),
                new RowField("PlantFurnitureID", levels.PlantId),
                new RowField("PowerCost", PowerCost(levels, settings)),
                new RowField("ResName", Kind.ResName),
                new RowField("ICON", Kind.WebIcon),
                new RowField("FurniturePrice", price),
                new RowField("RemoveGet", givenBack.Concat(UpgradesGiveBack(levels, costs, percent)).ToArray()),
                new RowField("FurnitureFunc", (upgradeButton is { } button ? buttons.Where(id => id != button).Append(button) : buttons).ToArray()),
                // One entry in the encyclopedia is enough, for the rack with no upgrades.
                new RowField("InCodex", levels.FurnitureId == FirstRow),
            }),
            PlantRow(levels, settings, isPowered: true),
        };
    }

    /// <summary>
    /// The plant row of one mix. The game counts the lights and the heat only while the owner has power, and nothing at
    /// all from a row that needs power and has none, so a rack with nothing electric on it says it needs none.
    /// </summary>
    /// <param name="isPowered">False for what is left of it while the power is out: the soil.</param>
    public static RowPlan PlantRow(UpgradeLevels levels, RackSettings settings, bool isPowered) => new(Table.Plant, levels.PlantId, Kind.Stock.Plant, new[]
    {
        new RowField("ID", levels.PlantId),
        new RowField("Capacity", Capacity(levels)),
        new RowField("AddLight", 0),
        new RowField("AddHeat", 0),
        new RowField("NeedPower", isPowered && IsPowered(levels)),
        new RowField("ElectricLight", isPowered ? Pick(settings.Light, levels[Lights]) : 0),
        new RowField("ElectricHeat", isPowered ? Pick(settings.Heat, levels[Heat]) : 0),
        new RowField("GrowthFaster", isPowered ? Growth(levels, settings) : GrowthWithoutPower(levels, settings)),
        // -1 takes the whole chance away.
        new RowField("PestControl", isPowered && levels[Pests] > 0 ? -1f : 0f),
        new RowField("WeedControl", isPowered && levels[Weeding] > 0 ? -1f : 0f),
        new RowField("DryControl", isPowered && levels[Water] > 0 ? -1f : 0f),
    });

    /// <summary>The share of every upgrade on it that a rack gives back when it is taken down.</summary>
    public static IReadOnlyList<int> UpgradesGiveBack(UpgradeLevels levels, IReadOnlyList<RackCost> costs, int percent)
    {
        var spent = Steps.Select((step, at) => (step.Track, At: at))
            .GroupBy(pair => pair.Track)
            .SelectMany(track => track.Take(levels[track.Key]))
            .SelectMany(pair => costs[pair.At].Materials)
            .ToArray();

        return spent.Length == 0 ? spent : MaterialList.GivenBack(spent, percent);
    }

    /// <summary>
    /// A growing plant's planting time after its growth time changed from <paramref name="before"/> to
    /// <paramref name="after"/> seconds, so it keeps the share of its growth it already has.
    /// </summary>
    /// <param name="now">Now, or when it stopped growing if something is wrong with it.</param>
    public static int PlantedAt(int plantedAt, int now, float before, float after)
    {
        var grown = Math.Max(0, now - plantedAt);

        return before <= 0 || after <= 0 ? plantedAt : now - (int)(grown * (double)after / before);
    }

    private static readonly Regex PartName = new(@"^([A-Za-z]+?)(\d?)(?:_(\d))?$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Whether a part of the model or the picture shows on a rack with these upgrades. Parts are named
    /// &lt;Part&gt;&lt;level&gt;_&lt;layer&gt;: Soil2_3 is the rich soil on the third layer. A part inside another one, such as
    /// the arm on its cart, follows the one it sits in and is not asked about here.
    /// </summary>
    public static bool IsShown(string part, UpgradeLevels levels)
    {
        var name = PartName.Match(part);

        if (!name.Success) return true;

        var level = name.Groups[2].Length > 0 ? name.Groups[2].Value[0] - '0' : 0;
        var layer = name.Groups[3].Length > 0 ? name.Groups[3].Value[0] - '0' : 1;
        var layers = LayerCount(levels);

        // The posts and lamp arches come in one height for each number of layers.
        if (name.Groups[1].Value == "Post") return layers == level;
        if (name.Groups[1].Value == "Arch") return levels[Lights] > 0 && layers == level;

        if (layer > layers) return false;

        return name.Groups[1].Value switch
        {
            "Soil" => levels[Soil] == level,
            "Lamp" => levels[Lights] == level,
            "Glow" => levels[Lights] == 2,
            "Water" or "Tank" => levels[Water] > 0,
            "Weeder" => levels[Weeding] > 0,
            "Pest" or "Trap" => levels[Pests] > 0,
            "Heat" => levels[Heat] >= level,
            "Feed" => levels[Soil] >= level,
            "Control" => levels[Lights] + levels[Water] + levels[Heat] + levels[Pests] + levels[Weeding] > 0,
            _ => true,
        };
    }

    private static string Icon(string paths) => $"<svg viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.7\" stroke-linecap=\"round\" stroke-linejoin=\"round\">{paths}</svg>";
}
