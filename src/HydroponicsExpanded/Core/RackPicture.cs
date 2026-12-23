using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Upgrades;

namespace HydroponicsExpanded.Core;

/// <summary>
/// The Grow Rack's picture on the upgrade screen: one drawing for each part an upgrade adds, back to front, with a depth
/// drawing beside it. The files are in assets/rack-picture.
/// </summary>
public static class RackPicture
{
    /// <summary>The folder under the mod's web icons the drawings are written to.</summary>
    public const string Folder = "GrowRack";

    private const string CropPrefix = "Crop_";

    private static readonly Spot[] Spots =
    {
        new("Bed_1", 46, 580, 513, 226),
        new("Soil0_1", 67, 604, 471, 144),
        new("Soil1_1", 67, 604, 471, 144),
        new("Soil2_1", 67, 603, 472, 144),
        new("Soil3_1", 66, 602, 472, 145),
        new("Lamp1_1", 156, 475, 333, 100),
        new("Lamp2_1", 121, 461, 403, 123),
        new("Glow_1", 64, 688, 262, 54),
        new("Water_1", 148, 595, 300, 94),
        new("Weeder_1", 46, 598, 290, 182),
        new("Trap_1", 398, 618, 29, 84),
        new("Heat2_1", 76, 466, 480, 273),
        new("Bed_2", 95, 383, 464, 202),
        new("Soil0_2", 117, 407, 421, 121),
        new("Soil1_2", 117, 406, 421, 121),
        new("Soil2_2", 116, 406, 421, 120),
        new("Soil3_2", 117, 405, 420, 121),
        new("Lamp1_2", 194, 271, 310, 89),
        new("Lamp2_2", 168, 261, 362, 104),
        new("Glow_2", 114, 468, 262, 54),
        new("Water_2", 165, 388, 292, 226),
        new("Weeder_2", 97, 395, 289, 165),
        new("Trap_2", 429, 406, 29, 84),
        new("Heat2_2", 126, 269, 430, 373),
        new("Bed_3", 145, 186, 414, 179),
        new("Soil0_3", 167, 209, 371, 98),
        new("Soil1_3", 166, 209, 372, 97),
        new("Soil2_3", 167, 208, 371, 98),
        new("Soil3_3", 167, 207, 371, 98),
        new("Lamp1_3", 194, 48, 310, 115),
        new("Lamp2_3", 168, 45, 362, 123),
        new("Glow_3", 164, 247, 262, 54),
        new("Water_3", 190, 183, 292, 234),
        new("Weeder_3", 147, 173, 289, 166),
        new("Trap_3", 454, 198, 29, 84),
        new("Heat2_3", 176, 72, 380, 373),
        new("Post1", 36, 580, 533, 269),
        new("Arch1", 89, 408, 474, 231),
        new("Post2", 36, 383, 533, 466),
        new("Arch2", 128, 211, 435, 231),
        new("Post3", 36, 186, 533, 663),
        new("Arch3", 167, 14, 396, 231),
        new("Tank", 56, 670, 384, 180),
        new("Heat1", 502, 642, 106, 140),
        new("Feed2", 413, 714, 95, 110),
        new("Feed3", 461, 527, 72, 275),
        new("Pest", 403, 500, 66, 333),
        new("Control", 87, 748, 229, 55),
        new("Crop_1", 146, 546, 315, 165),
        new("Crop_2", 183, 343, 292, 154),
        new("Crop_3", 220, 139, 269, 144),
    };

    public static IEnumerable<string> Files => Spots.SelectMany(spot => new[] { spot.File, spot.DepthFile });

    public static readonly UpgradePicture Picture = new(640, 860, Spots.Select(spot => new UpgradeLayer(spot.Name, Web(spot.File), Web(spot.DepthFile), spot.X, spot.Y, spot.Width, spot.Height)).ToList());

    /// <summary>The drawings a rack with these upgrades is made of. Every layer it has is drawn with a crop on it.</summary>
    public static IReadOnlyList<string> Shown(UpgradeLevels levels) => Spots.Select(spot => spot.Name).Where(name => IsShown(name, levels)).ToList();

    private static bool IsShown(string name, UpgradeLevels levels) =>
        name.StartsWith(CropPrefix, System.StringComparison.Ordinal) ? name[^1] - '0' <= Rack.LayerCount(levels) : Rack.IsShown(name, levels);

    // The upgrade screen runs in the page that holds every other one, so its paths start at the WebUI folder.
    private static string Web(string file) => $"{StationRows.WebIconFolder}/{Folder}/{file}";

    private readonly record struct Spot(string Name, int X, int Y, int Width, int Height)
    {
        public string File => Name + ".png";

        public string DepthFile => Name + "_d.png";
    }
}
