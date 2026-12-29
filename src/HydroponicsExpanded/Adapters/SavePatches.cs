using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;
using HydroponicsExpanded.Core;
using Numerics = System.Numerics;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// Saves each station as the stock grow box it copies and turns it back on load (see <see cref="SaveTwin"/>). The
/// furniture and packed-furniture saves are hooked after they write their ids (a furniture's planter writes its plant row
/// id inside the furniture's own save, so that is there too); the load is hooked where the game
/// gathers a chapter's saves before creating them; moving furniture between chapters clones a save without its name,
/// so the clone gets the marker back. AgentManager.SaveGame keeps the chapter's list from the last load when no agent is
/// alive at all, and that list holds the stations as loaded, so they are turned back into grow boxes there. Every target was checked in GameAssembly.dll: no relative jump or call in its
/// first 14 bytes.
/// </summary>
internal static class SavePatches
{
    private const string IfMissed = "stations may not save as grow boxes";

    /// <summary>AgentSave.SlotPosType for a piece on a building spot.</summary>
    private const int SpotSlot = 2;

    private static PatchKit? _hooks;
    private static Action<string> _log = _ => { };

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _hooks = hooks;
        _log = log;

        hooks.Patch(typeof(SavePatches), typeof(Furniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(BagFurniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadAsStation), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
    }

    private static void SaveAsStock(AgentSave __0)
    {
        try
        {
            if (__0 == null) return;

            var fields = Read(__0);

            if (SaveTwin.ToStock(ref fields, StationRows.Stations)) Write(__0, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a station as its grow box", ex);
        }
    }

    /// <summary>
    /// After a normal save every entry is a fresh one that is already a grow box, so nothing changes. When SaveGame
    /// kept the list from the last load instead, its stations become grow boxes here.
    /// </summary>
    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save) SaveAsStock(save);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a station as its grow box", ex);
        }
    }

    private static void LoadAsStation(Il2CppAgentSaves __0)
    {
        try
        {
            if (__0 == null) return;

            var furnitureIds = new List<int>();

            for (var i = 0; i < __0.Count; i++)
            {
                var save = __0[i];

                if (save == null) continue;

                var fields = Read(save);

                if (SaveTwin.FromStock(ref fields, StationRows.Stations)) Write(save, fields);

                furnitureIds.Add(fields.AgentConfigId);

                if (!fields.IsBagFurniture && IsOurs(fields.AgentConfigId)) TurnToItsSpot(save);

                if (fields.IsBagFurniture) furnitureIds.Add(fields.BagFurnitureConfigId);
            }

            RackUpgrades.WriteRowsFor(furnitureIds);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading a grow box back as a station", ex);
        }
    }

    /// <summary>A station, a Grow Rack, or the Large Station: a rack saves as one, and it can wear our model.</summary>
    private static bool IsOurs(int furniture) =>
        furniture == Rack.Kind.Stock.Furniture || RackUpgrades.IsRack(furniture) || StationRows.Stations.Any(kind => kind.Ids.Furniture == furniture);

    /// <summary>Turns a planter that was saved with no turn the way its spot faces. The game reads the turn after this.</summary>
    private static void TurnToItsSpot(AgentSave save)
    {
        // A failure here must not stop the rest of the save from getting its stations back.
        try
        {
            if (save.SlotPosType != SpotSlot || string.IsNullOrEmpty(save.SlotPosPoint)) return;
            if (GameSingleton.Existing<ConfigManager>()?.TryGetSlotPose(save.SlotPosPoint, out var spot, out var turn) != true) return;

            float[]? position = save.Position, rotation = save.Rotation;

            if (LostTurn.Fix(position, rotation, new Numerics.Vector3(spot.x, spot.y, spot.z), new Numerics.Quaternion(turn.x, turn.y, turn.z, turn.w)) is not { } right) return;

            save.Rotation = right;
            _log($"the planter on {save.SlotPosPoint} was saved without its direction, so it now faces the way its spot does");
        }
        catch (Exception ex)
        {
            _hooks?.Fail("turning a planter the way its spot faces", ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__0?.Name != null && __result != null && __0.Name.StartsWith(SaveTwin.MarkerStart, StringComparison.Ordinal)) __result.Name = __0.Name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping a station through a chapter move", ex);
        }
    }

    private static SaveTwin.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        PlantFurnitureConfigId = save.PlantFurnitureConfigId,
        Name = save.Name,
    };

    private static void Write(AgentSave save, SaveTwin.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.PlantFurnitureConfigId = fields.PlantFurnitureConfigId;
        save.Name = fields.Name;
    }
}
