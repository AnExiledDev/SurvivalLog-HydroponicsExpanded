using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using HydroponicsExpanded.Core;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// Sends each thing the player does to a Grow Rack to the planting it is meant for. The game asks whether an action can
/// be done, does it and opens its windows for one crop on each planter, so the right planting is put on the rack for
/// each of those. Harvesting, curing and cleaning up go on to every other planting that needs the same, for the stamina
/// of one.
/// </summary>
internal static class RackActions
{
    private const string IfMissed = "some actions on a Grow Rack may reach only one of its crops";

    // The game's action for a robot that plants.
    private const int RobotSows = 9130;

    private static PatchKit? _hooks;
    private static Planting? _next;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(RackActions), typeof(ActionManager), "IsActionExecutable", prefix: nameof(BeforeCheck), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(Furniture), "IsFurnitureFuncVisible", prefix: nameof(BeforeMenu), finalizer: nameof(Leave), consequence: IfMissed);

        hooks.Patch(typeof(RackActions), typeof(AE_OpenPlantPanel), "Run", prefix: nameof(OpenPlanting), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_ConfirmPlantSeed), "Run", prefix: nameof(Sow), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_OpenAddFertilizer), "Run", prefix: nameof(OpenFertilizer), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_AddFertilizer), "Run", prefix: nameof(Fertilize), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_OpenTillSoilFertSelect), "Run", prefix: nameof(OpenTilling), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_StartTillSoil), "Run", prefix: nameof(OpenTilling), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_TillSoil), "Run", prefix: nameof(Till), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_EradicatePlant), "Run", prefix: nameof(PullOut), finalizer: nameof(Leave), consequence: IfMissed);

        hooks.Patch(typeof(RackActions), typeof(AE_HarvestPlant), "Run", prefix: nameof(Harvest), postfix: nameof(HarvestRest), finalizer: nameof(LeaveAll), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_CurePlantAnomaly), "Run", prefix: nameof(Cure), postfix: nameof(CureRest), finalizer: nameof(LeaveAll), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(AE_CleanupPlant), "Run", prefix: nameof(CleanUp), postfix: nameof(CleanUpRest), finalizer: nameof(LeaveAll), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(GameKey), "get_GlobalSetting_PlantActionCost", postfix: nameof(PayOnce), consequence: "tending a Grow Rack costs stamina for each of its crops");

        hooks.Patch(typeof(RackActions), typeof(LeadingRole), "OnPlantPanelStartPlant", prefix: nameof(BeforeStartPlanting), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(LeadingRole), "OnAddFertilizerConfirm", prefix: nameof(BeforeFertilizerPicked), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(LeadingRole), "OnDailyFertilizerConfirm", prefix: nameof(BeforeFertilizerPicked), finalizer: nameof(Leave), consequence: IfMissed);
        hooks.Patch(typeof(RackActions), typeof(LeadingRole), "OnTillSoilFertConfirm", prefix: nameof(BeforeTillingPicked), finalizer: nameof(Leave), consequence: IfMissed);

        hooks.Patch(typeof(RackActions), typeof(Reducer_Web_AddFertilizer), "RA_Open", prefix: nameof(BeforeFertilizerWindow), finalizer: nameof(Leave), consequence: "the fertilizer window may count the whole Grow Rack");
        hooks.Patch(typeof(RackActions), typeof(AgentManager), "OnRequestPlantingDetails", prefix: nameof(BeforeDetails), finalizer: nameof(Leave), consequence: "the plant details show only one crop on a Grow Rack");
        hooks.Patch(typeof(RackActions), typeof(AgentManager), "OnEradicatePlant", prefix: nameof(BeforePullOut), finalizer: nameof(Leave), consequence: "a Grow Rack may pull out the wrong crop");
    }

    /// <summary>The crops the details window can show, and which one it shows now, counted from 0. Null when the rack isn't known.</summary>
    public static (int Shown, int Count)? DetailsOf(long id)
    {
        if (RackPlantings.Of(id) is not { } rack) return null;

        var all = WithDetails(rack);

        return (rack.Shown is { } shown ? Math.Max(0, all.IndexOf(shown)) : 0, all.Count);
    }

    /// <summary>Goes to the next or the last crop on a rack. Pulling out then goes to that one.</summary>
    public static void TurnDetails(long id, int by)
    {
        if (RackPlantings.Of(id) is not { } rack) return;

        var all = WithDetails(rack);

        if (all.Count == 0) return;

        var at = rack.Shown is { } shown ? Math.Max(0, all.IndexOf(shown)) : 0;

        rack.Shown = all[((at + by) % all.Count + all.Count) % all.Count];
    }

    /// <summary>What the game's details window says about the crop it is on.</summary>
    public static PlantingDetailsOpenData? ReadDetails(long id)
    {
        if (RackPlantings.Of(id) is not { Shown: { } shown } rack || GameSingleton.Existing<BattleLogicWorld>()?._AgentManager is not { } agents) return null;

        var scope = RackPlantings.Enter(rack, shown);

        try
        {
            return agents.BuildPlantingDetailsOpenData(id, rack.Furniture.AgentConfigId);
        }
        finally
        {
            RackPlantings.Leave(scope);
        }
    }

    private static List<Planting> WithDetails(PlantedRack rack) => rack.Beds.Where(bed => RackBeds.Fits(BedAction.Details, bed.Info)).OrderBy(bed => bed.Spots & -bed.Spots).ToList();

    // ---- Can it be done ----

    private static void BeforeCheck(AgentAction __0, out RackPlantings.Scope? __state) =>
        __state = __0 == null ? null : Enter(__0.TargetId, rack => ForAction(rack, __0.ActionId));

    // The menu's entries have the same numbers as the actions they start.
    private static void BeforeMenu(Furniture __instance, int __0, out RackPlantings.Scope? __state) =>
        __state = IsPlantAction(__0) ? Enter(__instance.InstanceId, rack => ForAction(rack, __0)) : null;

    private static Planting? ForAction(PlantedRack rack, int action) => action == RobotSows ? rack.For(BedAction.OpenPlanting) : IsPlantAction(action) ? rack.For((BedAction)action) : null;

    private static bool IsPlantAction(int action) => action is >= (int)BedAction.OpenPlanting and <= (int)BedAction.Details;

    // ---- Doing it ----

    private static void OpenPlanting(EffectBtArgs __0, out RackPlantings.Scope? __state) => __state = Enter(TargetOf(__0), rack => rack.For(BedAction.OpenPlanting));

    private static void Sow(EffectBtArgs __0, out RackPlantings.Scope? __state) => __state = Enter(TargetOf(__0), rack => rack.Beds.Find(bed => bed.Info is { State: BedState.Idle, HasPendingSeeds: true }));

    private static void OpenFertilizer(EffectBtArgs __0, out RackPlantings.Scope? __state) => __state = Enter(TargetOf(__0), rack => rack.Asked = rack.For(BedAction.Fertilize));

    private static void Fertilize(EffectBtArgs __0, out RackPlantings.Scope? __state) => __state = Enter(TargetOf(__0), rack => rack.Beds.Find(bed => bed.Info is { State: BedState.Growing, Work: BedWork.Fertilizer }));

    private static void OpenTilling(EffectBtArgs __0, out RackPlantings.Scope? __state) => __state = Enter(TargetOf(__0), rack => rack.Asked = rack.For(BedAction.Till));

    private static void Till(EffectBtArgs __0, out RackPlantings.Scope? __state) =>
        __state = Enter(TargetOf(__0), rack => rack.Beds.Find(bed => bed.Info is { State: BedState.Poor, Work: BedWork.Tilling }) ?? rack.For(BedAction.Till));

    private static void PullOut(EffectBtArgs __0, out RackPlantings.Scope? __state) => __state = Enter(TargetOf(__0), ShownOrFront);

    private static void Harvest(EffectBtArgs __0, out Round? __state) => __state = Begin(__0, BedAction.Harvest);

    private static void CleanUp(EffectBtArgs __0, out Round? __state) => __state = Begin(__0, BedAction.CleanUp);

    private static void Cure(AE_CurePlantAnomaly __instance, EffectBtArgs __0, out Round? __state) => __state = (PlantAnomaly)(int)__instance.AnomalyType switch
    {
        PlantAnomaly.Pest => Begin(__0, BedAction.CurePests),
        PlantAnomaly.Weed => Begin(__0, BedAction.PullWeeds),
        PlantAnomaly.Drought => Begin(__0, BedAction.Water),
        _ => null,
    };

    private static void HarvestRest(AE_HarvestPlant __instance, EffectBtArgs __0, Round? __state) => GoOn(__state, () => __instance.Run(__0));

    private static void CureRest(AE_CurePlantAnomaly __instance, EffectBtArgs __0, Round? __state) => GoOn(__state, () => __instance.Run(__0));

    private static void CleanUpRest(AE_CleanupPlant __instance, EffectBtArgs __0, Round? __state) => GoOn(__state, () => __instance.Run(__0));

    /// <summary>The planting being worked on now, and the others that need the same after it.</summary>
    private sealed record Round(RackPlantings.Scope? Scope, IReadOnlyList<Planting> Rest);

    private static Round? Begin(EffectBtArgs args, BedAction action)
    {
        if (_next is { } next) return new Round(Enter(TargetOf(args), _ => next), Array.Empty<Planting>());

        var scope = Enter(TargetOf(args), rack => rack.For(action));

        return scope == null ? null : new Round(scope, scope.Rack.Beds.Where(bed => bed != scope.Bed && RackBeds.Fits(action, bed.Info)).ToList());
    }

    private static void GoOn(Round? round, Action run)
    {
        if (round == null || round.Rest.Count == 0) return;

        try
        {
            foreach (var bed in round.Rest)
            {
                _next = bed;
                run();
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("tending every crop on a Grow Rack", ex);
        }
        finally
        {
            _next = null;
        }
    }

    private static void PayOnce(ref int __result)
    {
        if (_next != null) __result = 0;
    }

    // ---- Windows ----

    private static bool BeforeStartPlanting(long __0, int __1, ref int __2, out RackPlantings.Scope? __state)
    {
        __state = Enter(__0, rack => rack.For(BedAction.OpenPlanting));

        if (__state is not { } scope) return true;

        // Another mod or a robot may have planted since the window counted, or count the whole rack itself.
        __2 = Math.Min(__2, scope.Rack.Free / RackPlantings.CropSize(__1));

        // With no room left for this crop there is nothing to walk over for.
        return __2 > 0;
    }

    private static void BeforeFertilizerPicked(long __0, out RackPlantings.Scope? __state) => __state = Enter(__0, rack => AskedOr(rack, BedAction.Fertilize));

    private static void BeforeTillingPicked(long __0, out RackPlantings.Scope? __state) => __state = Enter(__0, rack => AskedOr(rack, BedAction.Till));

    private static void BeforeFertilizerWindow(Ac_AddFertilizer_Open __0, out RackPlantings.Scope? __state) =>
        __state = __0?.Data is { } data ? Enter(data.FurnitureInstanceId, rack => rack.Asked) : null;

    private static void BeforeDetails(long __0, out RackPlantings.Scope? __state)
    {
        __state = Enter(__0, rack => rack.Shown = rack.For(BedAction.Details));

        try
        {
            RackPlantPages.DetailsOpened(__0);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("showing the other crops on a Grow Rack", ex);
        }
    }

    private static void BeforePullOut(long __0, out RackPlantings.Scope? __state) => __state = Enter(__0, ShownOrFront);

    private static Planting? AskedOr(PlantedRack rack, BedAction action) => rack.Asked is { } asked && RackBeds.Fits(action, asked.Info) ? asked : rack.For(action);

    private static Planting ShownOrFront(PlantedRack rack) => rack.Shown ?? rack.Front;

    // ---- Shared ----

    public static long TargetOf(EffectBtArgs args) => args == null ? 0 : EffectBtArgsExtension.GetAttackerAndTarget(args).Item2?.TryCast<Furniture>()?.InstanceId ?? 0;

    /// <summary>Puts a planting on the rack for as long as the game works on it. Null leaves the rack as it is, so the game gives its own reason when nothing fits.</summary>
    private static RackPlantings.Scope? Enter(long id, Func<PlantedRack, Planting?> pick)
    {
        try
        {
            return RackPlantings.Of(id) is { } rack ? RackPlantings.Enter(rack, pick(rack)) : null;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("choosing a crop on a Grow Rack", ex);

            return null;
        }
    }

    private static void Leave(RackPlantings.Scope? __state)
    {
        try
        {
            RackPlantings.Leave(__state);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("putting a Grow Rack's crops back in order", ex);
        }
    }

    private static void LeaveAll(Round? __state) => Leave(__state?.Scope);
}
