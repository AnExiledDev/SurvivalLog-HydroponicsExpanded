using ExiledToolkit;

namespace HydroponicsExpanded.Core;

/// <summary>
/// Defaults an earlier version shipped. BepInEx keeps a saved value when a default changes, so a config that still
/// holds an old default is moved to the new one here. A list the player changed stays as it is.
/// </summary>
public static class OldDefaults
{
    /// <summary>The Grow Rack's materials up to 0.2.4. They take 44 spaces, more than the 36 on the workbench, so the rack could not be crafted.</summary>
    public const string RackMaterials = "20106:8, 20361:4, 20104:2";

    /// <summary><paramref name="current"/> when <paramref name="saved"/> names the same materials as <paramref name="old"/>, in any order or spacing, else <paramref name="saved"/>.</summary>
    public static string Replace(string? saved, string old, string current) =>
        ItemList.TryParse(saved, out var pieces, out _) && StationRows.MaterialKey(pieces) == StationRows.MaterialKey(ItemList.Standard(old)) ? current : saved ?? "";
}
