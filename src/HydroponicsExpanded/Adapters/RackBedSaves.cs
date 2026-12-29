using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HarmonyLib;
using HydroponicsExpanded.Core;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// Saves the plantings of a Grow Rack the game has no place for (see <see cref="RackBedSave"/>). They are added after
/// Exiled's Toolkit has marked the rack's save and taken out before it reads the marker again.
/// </summary>
internal static class RackBedSaves
{
    private const string IfMissed = "a Grow Rack may keep only one of its crops in a save";
    private const string ToolkitMarker = "ExiledToolkit.Upgrades|" + Rack.SetId + "|";

    private static readonly Dictionary<IntPtr, (AgentSave Save, IReadOnlyList<RackBedSave.Bed> Beds)> Read = new();
    private static readonly Dictionary<long, IReadOnlyList<RackBedSave.Bed>> Waiting = new();
    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(RackBedSaves), typeof(Furniture), "SaveGame", prefix: nameof(BringUpToDate), postfix: nameof(AddBeds), consequence: IfMissed);
        hooks.Patch(typeof(RackBedSaves), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(AddBedsToKept), consequence: IfMissed);
        hooks.Patch(typeof(RackBedSaves), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(TakeBeds), consequence: IfMissed);
        hooks.Patch(typeof(RackBedSaves), typeof(PlantComponent), "LoadGame", postfix: nameof(HoldBeds), consequence: IfMissed);
    }

    /// <summary>The plantings a loaded rack was saved with, once.</summary>
    public static IReadOnlyList<RackBedSave.Bed>? TakeWaiting(long id) => Waiting.Remove(id, out var beds) ? beds : null;

    /// <summary>Gives a new planting the numbers it was saved with.</summary>
    public static void Fill(PlantComponent plant, IReadOnlyList<double> numbers, int row)
    {
        var save = new AgentSave { PlantFurnitureConfigId = row };

        for (var i = 0; i < Numbers.Length; i++) Numbers[i].Set(save, numbers[i]);

        plant.LoadGame(save, new Il2CppSystem.Collections.Generic.Dictionary<long, long>());
        plant._FurniturePlantConfigId_k__BackingField = row;
    }

    /// <summary>A crop harvested a moment ago may still be the rack's own. The game saves that one, so the next takes its place first.</summary>
    [HarmonyPriority(Priority.First)]
    private static void BringUpToDate(Furniture __instance)
    {
        try
        {
            if (!Waiting.ContainsKey(__instance.InstanceId)) RackPlantings.BringUpToDate(__instance.InstanceId);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("getting a Grow Rack ready to save", ex);
        }
    }

    [HarmonyPriority(Priority.Last)]
    private static void AddBeds(Furniture __instance, AgentSave __0)
    {
        try
        {
            if (__0?.Name is not { } name || !name.StartsWith(ToolkitMarker, StringComparison.Ordinal)) return;

            var id = __instance.InstanceId;
            var beds = Waiting.TryGetValue(id, out var waiting) ? waiting : RackPlantings.Of(id) is { } rack ? BedsOf(rack) : null;

            if (beds is { Count: > 0 }) __0.Name = RackBedSave.Add(name, beds);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving every crop on a Grow Rack", ex);
        }
    }

    private static IReadOnlyList<RackBedSave.Bed> BedsOf(PlantedRack rack)
    {
        if (rack.Front.State == BedState.Idle) return Array.Empty<RackBedSave.Bed>();

        return new[] { new RackBedSave.Bed(rack.Front.Size, rack.Front.Spots, Array.Empty<double>()) }
            .Concat(rack.Beds.Where(bed => bed != rack.Front && bed.State != BedState.Idle).Select(bed => new RackBedSave.Bed(bed.Size, bed.Spots, NumbersOf(bed.Plant))))
            .ToList();
    }

    private static double[] NumbersOf(PlantComponent plant)
    {
        var save = new AgentSave();

        plant.SaveGame(save);

        return Numbers.Select(number => number.Get(save)).ToArray();
    }

    /// <summary>
    /// The game writes the list from the last load again when nothing is alive. The plantings were taken out of those
    /// saves on load, so they go back in.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    private static void AddBedsToKept(SaveChildData __0, int __1)
    {
        if (Read.Count == 0) return;

        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save && Read.TryGetValue(save.Pointer, out var kept) && save.Name is { } name && name.StartsWith(ToolkitMarker, StringComparison.Ordinal) && RackBedSave.Take(name, Numbers.Length).Beds.Count == 0)
                    save.Name = RackBedSave.Add(name, kept.Beds);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving every crop on a Grow Rack", ex);
        }
    }

    [HarmonyPriority(Priority.First)]
    private static void TakeBeds(Il2CppAgentSaves __0)
    {
        try
        {
            Read.Clear();
            Waiting.Clear();

            for (var i = 0; i < (__0?.Count ?? 0); i++)
            {
                if (__0![i] is not { Name: { } name } save || !name.StartsWith(ToolkitMarker, StringComparison.Ordinal)) continue;

                var (marker, beds) = RackBedSave.Take(name, Numbers.Length);

                save.Name = marker;
                if (beds.Count > 0) Read[save.Pointer] = (save, beds);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading every crop on a Grow Rack", ex);
        }
    }

    private static void HoldBeds(PlantComponent __instance, AgentSave __0)
    {
        if (Read.Count > 0 && __0 != null && Read.TryGetValue(__0.Pointer, out var kept)) Waiting[__instance.ownerInstanceId] = kept.Beds;
    }

    // Saves keep these in this order, so new ones only ever go at the end.
    private static readonly (Func<AgentSave, double> Get, Action<AgentSave, double> Set)[] Numbers =
    {
        (save => save.PlantState, (save, number) => save.PlantState = (int)number),
        (save => save.PlantConfigId, (save, number) => save.PlantConfigId = (int)number),
        (save => save.PlantSeedCount, (save, number) => save.PlantSeedCount = (int)number),
        (save => save.PlantFertItemConfigId, (save, number) => save.PlantFertItemConfigId = (int)number),
        (save => save.PlantStartTotalSeconds, (save, number) => save.PlantStartTotalSeconds = (int)number),
        (save => save.PlantAnomalyFlags, (save, number) => save.PlantAnomalyFlags = (int)number),
        (save => save.PlantDecayStartTotalSeconds, (save, number) => save.PlantDecayStartTotalSeconds = (int)number),
        (save => save.PlantAnomalyStallStartSeconds, (save, number) => save.PlantAnomalyStallStartSeconds = (int)number),
        (save => save.PlantMatureStartTotalSeconds, (save, number) => save.PlantMatureStartTotalSeconds = (int)number),
        (save => save.PlantNextAnomalyCheckTotalSeconds, (save, number) => save.PlantNextAnomalyCheckTotalSeconds = (int)number),
        (save => save.PlantGrowthTotalSeconds, (save, number) => save.PlantGrowthTotalSeconds = (float)number),
        (save => save.PlantYieldBonus, (save, number) => save.PlantYieldBonus = (float)number),
        (save => save.PlantGrowthTimeExtend, (save, number) => save.PlantGrowthTimeExtend = (float)number),
        (save => save.PlantExpBonus, (save, number) => save.PlantExpBonus = (float)number),
        (save => save.PlantDailyFertPower, (save, number) => save.PlantDailyFertPower = (float)number),
        (save => save.PlantLastFertDay, (save, number) => save.PlantLastFertDay = (int)number),
        (save => save.PlantRegrowCount, (save, number) => save.PlantRegrowCount = (int)number),
        (save => save.PlantFertMissing, (save, number) => save.PlantFertMissing = (int)number),
    };
}
