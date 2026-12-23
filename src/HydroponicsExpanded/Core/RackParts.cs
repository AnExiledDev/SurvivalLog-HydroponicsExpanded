using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExiledToolkit.Upgrades;

namespace HydroponicsExpanded.Core;

/// <summary>The parts of the Grow Rack's model by name, and what can be read off the model about them.</summary>
public static class RackParts
{
    public const string Fan = "HeatFan";
    public const string Pump = "PumpWheel";
    public const string Mixer = "Mixer";
    public const string Cart = "Cart_";
    public const string Arm = "Arm_";
    public const string Weed = "Weed_";
    public const string JawA = "JawA_";
    public const string JawB = "JawB_";

    public const string WarmLight = "LampWarm";
    public const string GrowLight = "GrowLED";
    public const string Heat = "HeatGlow";
    public const string PestLight = "PestUV";
    public const string Screen = "Screen";
    public const string Nutrient = "Nutrient";

    /// <summary>The materials that go dark when the rack has no power.</summary>
    public static readonly IReadOnlyList<string> Glowing = new[] { WarmLight, GrowLight, Heat, PestLight, Screen, Nutrient };

    /// <summary>The most room a crop has over the soil before it reaches the lamp or the layer above.</summary>
    public const float CropRoom = 0.58f;

    private const float Middle = 0.13f;
    private const float Back = -0.95f;
    private const float Width = 1.5f;

    private static readonly string[] OnEachLayer = { "Bed", "Soil0", "Soil1", "Soil2", "Soil3", "Lamp1", "Lamp2", "Glow", "Water", "Weeder", "Trap", "Heat2" };

    /// <summary>The parts the upgrades add or take away.</summary>
    public static readonly IReadOnlyList<string> Switched = Layers.SelectMany(layer => OnEachLayer.Select(part => $"{part}_{layer}"))
        .Concat(Layers.SelectMany(layers => new[] { $"Post{layers}", $"Arch{layers}" }))
        .Concat(new[] { "Tank", "Heat1", "Feed2", "Feed3", "Pest", "Control" })
        .ToList();

    /// <summary>The parts that move, or show for a moment, on their own.</summary>
    public static readonly IReadOnlyList<string> Moving = Layers.SelectMany(layer => new[] { Cart, Arm, Weed, JawA, JawB }.Select(part => part + layer).Concat(Enumerable.Range(0, RackMotion.SprayFrames).Select(frame => Spray(frame, layer))))
        .Concat(new[] { Fan, Pump, Mixer })
        .ToList();

    /// <summary>Every part the model file is split into.</summary>
    public static readonly IReadOnlyDictionary<string, Vector3> Split = Switched.Concat(Moving).ToDictionary(name => name, _ => Vector3.UnitY);

    public static IEnumerable<int> Layers => Enumerable.Range(1, 3);

    public static string Spray(int frame, int layer) => $"Spray{(char)('A' + frame)}_{layer}";

    /// <summary>
    /// Where each plant space is, layer by layer from the bottom. A crop that takes several spaces stands in the middle
    /// of the ones it takes.
    /// </summary>
    public static IReadOnlyList<Vector3> Spots { get; } = Layers.SelectMany(layer =>
    {
        var depth = 1.78f - (layer - 1) * 0.42f;
        var soil = 0.45f + (layer - 1) * 0.92f;

        return new[] { 0.27f, 0.73f }.SelectMany(z => new[] { -1, 1 }.Select(x => new Vector3(Middle - x * Width / 4f, soil, Back + depth * z)));
    }).ToList();

    /// <summary>How many spaces the plants on show take up.</summary>
    public static int SpotsUsed(int plants, int cropSize, int capacity) => Math.Clamp(plants * Math.Max(1, cropSize), 1, Math.Max(1, capacity));

    /// <summary>How much smaller a crop this tall is drawn so it fits under the layer above.</summary>
    public static float CropScale(float height) => height > CropRoom ? CropRoom / height : 1f;

    /// <summary>The top of the highest part a rack with these upgrades shows.</summary>
    public static float Height(Model model, UpgradeLevels levels)
    {
        var parts = model.Parts.ToDictionary(part => part.Name);

        return model.Parts.Where(IsUp).SelectMany(part => part.Meshes.SelectMany(mesh => mesh.Positions.Select(position => position.Y + part.Pivot.Y))).Max();

        bool IsUp(ModelPart part) => Rack.IsShown(part.Name, levels) && (part.Parent == null || IsUp(parts[part.Parent]));
    }

    /// <summary>The box around a part's glowing pieces, where its light goes; null when nothing in it glows.</summary>
    public static (Vector3 Min, Vector3 Max)? Lamp(Model model, string part)
    {
        var points = model.Parts.Where(one => one.Name == part)
            .SelectMany(one => one.Meshes.Where(mesh => model.Materials[mesh.Material].Name is WarmLight or GrowLight).SelectMany(mesh => mesh.Positions.Select(position => position + one.Pivot)))
            .ToList();

        return points.Count == 0 ? null : (points.Aggregate(Vector3.Min), points.Aggregate(Vector3.Max));
    }
}
