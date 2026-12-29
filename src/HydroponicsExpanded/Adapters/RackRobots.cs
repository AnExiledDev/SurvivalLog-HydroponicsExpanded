using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HydroponicsExpanded.Core;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// Lets planting robots work on a Grow Rack that already has crops on it. A robot looks at one crop on each planter, so
/// while it looks for work each rack shows it the planting that needs a robot most. The free spaces count as one, and
/// the robot plants only those.
/// </summary>
internal static class RackRobots
{
    private const string IfMissed = "robots may only plant on an empty Grow Rack";

    // The spaces to answer with for each kind of rack while a robot looks for work.
    private static readonly Dictionary<int, int> Offered = new();
    private static PatchKit? _hooks;
    private static int _sowingOn;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(RackRobots), typeof(PlantChoreManager), "TryPick", prefix: nameof(BeforeLooking), finalizer: nameof(AfterLooking), consequence: IfMissed);
        hooks.Patch(typeof(RackRobots), typeof(RobotSowRules), "TryGetPotTier", postfix: nameof(CountFree), consequence: IfMissed);
        hooks.Patch(typeof(RackRobots), typeof(AE_RobotSowPlant), "Run", prefix: nameof(BeforeSowing), finalizer: nameof(AfterSowing), consequence: IfMissed);
    }

    // ---- Looking for work ----

    private static void BeforeLooking(ref RobotContext __0, out List<RackPlantings.Scope>? __state)
    {
        __state = null;

        if (!RackPlantings.Any) return;

        var shown = __state = new List<RackPlantings.Scope>();

        try
        {
            var spaces = new List<(int Kind, int Spaces, int Seed)>();

            foreach (var rack in RackPlantings.All())
            {
                var tier = RobotSowRules.TierOfCapacity(rack.Capacity);
                var seed = RobotSowRules.GetPreset(ref __0, tier);
                var beds = rack.Beds.Select(bed => bed.Info).ToList();

                if (JobFor(rack, RobotWork.JobsOn(beds, __0.HarvestOn, __0.SowUnlocked), SizeOf(seed)) is not { } job) continue;

                var bed = rack.Beds[job.Bed];

                // A robot that harvests or tills can plant right after, in the spaces it just cleared too.
                if (job.Action is BedAction.OpenPlanting or BedAction.Harvest or BedAction.Till) spaces.Add((rack.Furniture.AgentConfigId, rack.Free + bed.Spaces.Taken, seed));
                if (bed != rack.Front) shown.Add(RackPlantings.Show(rack, bed));
            }

            foreach (var kind in spaces.GroupBy(one => one.Kind))
            {
                var seed = kind.First().Seed;

                Offered[kind.Key] = RobotWork.SpacesToOffer(kind.Select(one => one.Spaces), SizeOf(seed), InStock(seed));
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("showing a robot the crops on a Grow Rack", ex);
        }
    }

    private static void AfterLooking(List<RackPlantings.Scope>? __state)
    {
        Offered.Clear();

        if (__state == null) return;

        foreach (var scope in __state) Leave(scope);
    }

    /// <summary>The first job the game lets a robot do now, so a rack isn't stuck on one it can't, like weeds with no way to pull them.</summary>
    private static RobotJob? JobFor(PlantedRack rack, IReadOnlyList<RobotJob> jobs, int size)
    {
        for (var i = 0; i < jobs.Count; i++)
        {
            var job = jobs[i];
            var canDo = job.Action == BedAction.OpenPlanting ? rack.Free >= size : i == jobs.Count - 1 || rack.Furniture.HasRobotAvailablePlantAction((int)job.Action);

            if (canDo) return job;
        }

        return null;
    }

    // ---- Planting ----

    private static void BeforeSowing(EffectBtArgs __0, out RackPlantings.Scope? __state)
    {
        __state = null;

        try
        {
            if (RackPlantings.Of(RackActions.TargetOf(__0)) is not { } rack || RobotWork.BedToSow(rack.Beds.Select(one => one.Info).ToList()) is not (>= 0 and var at)) return;

            var capacity = rack.Capacity;
            var seed = SeedOf(__0.OwnerId, RobotSowRules.TierOfCapacity(capacity));

            __state = RackPlantings.Enter(rack, rack.Beds[at], RobotWork.SpacesToSow(rack.Free, SizeOf(seed), InStock(seed)));
            _sowingOn = capacity;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("letting a robot plant on a Grow Rack", ex);
        }
    }

    private static void AfterSowing(RackPlantings.Scope? __state)
    {
        _sowingOn = 0;
        Leave(__state);
    }

    /// <summary>The robot's seed settings go by the size of the whole rack. What it plants goes by the free spaces.</summary>
    private static void CountFree(int __0, ref int __1, ref int __2)
    {
        if (_sowingOn > 0) __1 = RobotSowRules.TierOfCapacity(_sowingOn);
        else if (Offered.Count > 0 && Offered.TryGetValue(__0, out var spaces)) __2 = spaces;
    }

    // ---- Shared ----

    private static int SeedOf(long robot, int tier) =>
        GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(robot) is { } agent && AgentTools.GetAgentComponent<RobotComponent>(agent) is { } settings ? settings.GetSowPreset(tier) : 0;

    /// <summary>How many of a seed the robots can take, counted the way the game does.</summary>
    private static int InStock(int seed) =>
        seed > 0 ? GameSingleton.Existing<BattleLogicWorld>()?._ItemManager?.GetCostableItemCount(RobotSowRules.GetSowPoolOwnerId(), seed) ?? 0 : 0;

    private static int SizeOf(int seed) =>
        GameSingleton.Existing<ConfigManager>()?._Config_Item_Dict is { } items && items.ContainsKey(seed) ? RackPlantings.CropSize(items[seed].Plant) : 1;

    private static void Leave(RackPlantings.Scope? scope)
    {
        try
        {
            RackPlantings.Leave(scope);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("putting a Grow Rack's crops back in order", ex);
        }
    }
}
