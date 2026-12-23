using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;

namespace HydroponicsExpanded.Core;

/// <summary>One upgrade of the Grow Rack as the mod ships it.</summary>
/// <param name="Setting">Its name in the config file, before "Materials" and "Level".</param>
/// <param name="Materials">What it costs by default, as item id:count pairs.</param>
/// <param name="Level">The Planting level it needs by default.</param>
public sealed record RackStep(string Track, string Setting, Phrase Name, Phrase Text, string Materials, int Level, UpgradeNeed? Need = null);

/// <summary>What the player set for one upgrade.</summary>
public sealed record RackStepSettings(string Materials, int Level);

/// <summary>What each powered upgrade draws. The two lights are per layer.</summary>
public sealed record RackPower(int LightBars = 1, int LedPanels = 2, int FanHeater = 2, int HeatedBeds = 4, int Sprinklers = 1, int PestLamp = 1, int WeedingArm = 2, int NutrientColumn = 1);

/// <summary>Everything the player can set for the Grow Rack's upgrades. A change makes a new one, so readers never see half a change.</summary>
public sealed record RackSettings
{
    /// <summary>One for each of <see cref="Rack.Steps"/>, in the same order.</summary>
    public IReadOnlyList<RackStepSettings> Steps { get; init; } = Rack.Steps.Select(step => new RackStepSettings(step.Materials, step.Level)).ToArray();

    /// <summary>How much faster plants grow with Compost, Rich soil and the Nutrient column. 0.5 is 50% faster.</summary>
    public IReadOnlyList<float> Growth { get; init; } = new[] { 0.2f, 0.4f, 0.75f };

    /// <summary>The light Light bars and LED panels give. The most any crop asks for is 2.</summary>
    public IReadOnlyList<int> Light { get; init; } = new[] { 1, 2 };

    /// <summary>The heat the Fan heater and Heated beds give.</summary>
    public IReadOnlyList<int> Heat { get; init; } = new[] { 1, 2 };

    public RackPower Power { get; init; } = new();

    public static readonly RackSettings Defaults = new();
}

/// <summary>What one upgrade costs: each piece of its materials, and why the player's list could not be used.</summary>
public sealed record RackCost(int[] Materials, MaterialProblem? Problem)
{
    public IReadOnlyList<ItemCount> Items => Materials.GroupBy(id => id).Select(group => new ItemCount(group.Key, group.Count())).ToArray();

    /// <summary>The player's list, or the default when it can't be read or names an item the game doesn't have. "none" makes the upgrade free.</summary>
    public static RackCost Of(string? text, RackStep step, Func<int, bool> isItem)
    {
        if ((text ?? "").Trim().Equals(MaterialList.NoItems, StringComparison.OrdinalIgnoreCase)) return new RackCost(Array.Empty<int>(), null);

        if (!MaterialList.TryParse(text, out var materials, out var problem))
            return new RackCost(MaterialList.Standard(step.Materials), new MaterialProblem($"the materials '{text}' cannot be used: {problem.En}", Texts.Rack.Unreadable.With(problem)));

        if (materials.FirstOrDefault(id => !isItem(id)) is var missing and > 0)
            return new RackCost(MaterialList.Standard(step.Materials), new MaterialProblem($"the materials '{text}' cannot be used: the game has no item {missing}", Texts.Rack.NoSuchItem.With(missing)));

        return new RackCost(materials, null);
    }

    /// <summary>What every upgrade costs, in the order of <see cref="Rack.Steps"/>.</summary>
    public static IReadOnlyList<RackCost> All(RackSettings settings, Func<int, bool> isItem) => Rack.Steps.Select((step, at) => Of(settings.Steps[at].Materials, step, isItem)).ToArray();
}
