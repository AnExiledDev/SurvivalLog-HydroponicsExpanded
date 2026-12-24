using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Upgrades;

namespace HydroponicsExpanded.Core;

/// <summary>What each powered upgrade draws. The two lights are per layer.</summary>
public sealed record RackPower(int LightBars = 1, int LedPanels = 2, int FanHeater = 2, int HeatedBeds = 4, int Sprinklers = 1, int PestLamp = 1, int WeedingArm = 2, int NutrientColumn = 1);

/// <summary>Everything the player can set for the Grow Rack's upgrades. A change makes a new one, so readers never see half a change.</summary>
public sealed record RackSettings
{
    /// <summary>One for each of <see cref="Rack.Steps"/>, in the same order.</summary>
    public IReadOnlyList<UpgradeChoice> Steps { get; init; } = Rack.Steps.Select(step => new UpgradeChoice(step.Materials, step.Level)).ToArray();

    /// <summary>How much faster plants grow with Compost, Rich soil and the Nutrient column. 0.5 is 50% faster.</summary>
    public IReadOnlyList<float> Growth { get; init; } = new[] { 0.2f, 0.4f, 0.75f };

    /// <summary>The light Light bars and LED panels give. The most any crop asks for is 2.</summary>
    public IReadOnlyList<int> Light { get; init; } = new[] { 1, 2 };

    /// <summary>The heat the Fan heater and Heated beds give.</summary>
    public IReadOnlyList<int> Heat { get; init; } = new[] { 1, 2 };

    public RackPower Power { get; init; } = new();

    public static readonly RackSettings Defaults = new();
}
