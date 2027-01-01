using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using HydroponicsExpanded.Core;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace HydroponicsExpanded.Adapters;

/// <summary>One planting on a rack: the game's component for it, and the spaces its plants stand on.</summary>
internal sealed class Planting
{
    public Planting(PlantComponent plant)
    {
        Plant = plant;
        Last = State;
    }

    public PlantComponent Plant { get; }

    public int Size { get; set; } = 1;

    public int Count { get; set; }

    public int Spots { get; set; }

    /// <summary>The state it had when the rack was last looked over.</summary>
    public BedState Last { get; set; }

    public BedState State => (BedState)(int)Plant.State;

    public BedInfo Info => new(State, (int)Plant.AnomalyFlags, WantsFertilizer, Plant.IsPendingPlant, (BedWork)(int)Plant.PendingFertWorkType);

    public BedSpaces Spaces => new(Size, Count, Spots);

    public AutoSow AutoSow => new((int)Plant.AutoSowMode, Plant.AutoSowSeedId, Plant.AutoSowFertId);

    private bool WantsFertilizer => State == BedState.Growing && !Plant.RejectsFertilizer() && (Plant.FertItemConfigId <= 0 || Plant.NeedsDailyFertilizer());
}

/// <summary>A placed rack with everything planted on it. The planting in front is the one the game has as the rack's own.</summary>
internal sealed class PlantedRack
{
    public PlantedRack(long id, Furniture furniture, Planting first)
    {
        Id = id;
        Furniture = furniture;
        Beds = new List<Planting> { first };
        Front = first;
        AutoSow = first.AutoSow;
        LastCrop = first.Plant.LastCropPlantId;
    }

    public long Id { get; }

    public Furniture Furniture { get; }

    public List<Planting> Beds { get; }

    public Planting Front { get; set; }

    /// <summary>What robots plant here. The game keeps it on one planting, and here it goes for the whole rack.</summary>
    public AutoSow AutoSow { get; set; }

    /// <summary>The crop that was planted here last, for robots set to plant the same again.</summary>
    public int LastCrop { get; set; }

    /// <summary>The planting whose fertilizer or tilling window was opened last.</summary>
    public Planting? Asked { get; set; }

    /// <summary>The planting the details window shows.</summary>
    public Planting? Shown { get; set; }

    public bool IsNew { get; set; } = true;

    public bool NeedsLook { get; set; } = true;

    /// <summary>The plants grew since the rack was last looked over, and nothing else happened to it.</summary>
    public bool HasGrown { get; set; }

    /// <summary>The real time a rack that only grew is looked over again.</summary>
    public float NextLook { get; set; }

    public bool NeedsDrawing { get; set; } = true;

    public string Drawn { get; set; } = "";

    /// <summary>The crop icons over the rack, once there are any.</summary>
    public RackIcons? Icons { get; set; }

    public int Second { get; set; } = int.MinValue;

    public int Row => Front.Plant.FurniturePlantConfigId;

    public int Capacity => RackUpgrades.CapacityOf(Row);

    public int Free => RackBeds.Free(Beds.Select(bed => bed.Spaces), Capacity);

    /// <summary>The spaces the game should count for a planting: what it takes, or what is open for the next seeds.</summary>
    public int SpacesFor(Planting bed)
    {
        if (bed.State != BedState.Idle) return Math.Max(1, bed.Spots != 0 ? bed.Spaces.Taken : bed.Spaces.Needed);

        return Math.Max(1, bed.Plant.IsPendingPlant ? bed.Plant.PendingSeedCount * RackPlantings.CropSize(bed.Plant.PendingPlantConfigId) : Free);
    }

    public Planting? For(BedAction action)
    {
        var at = RackBeds.For(action, Beds.Select(bed => bed.Info).ToList(), Beds.IndexOf(Front));

        return at < 0 ? null : Beds[at];
    }
}

/// <summary>
/// Lets a Grow Rack hold several crops. The game keeps one crop for each planter, in a component it looks up on the
/// furniture. A rack has one such component for each planting. While the game does something with a planting,
/// <see cref="Enter"/> puts that one on the furniture and has the rack's row say how many spaces it takes, so the game's
/// code works on it as it would on any planter. The game's state machine only follows one component, so racks don't
/// use it, and <see cref="Tick"/> does its work for every planting.
/// </summary>
internal static class RackPlantings
{
    private const string IfMissed = "a Grow Rack may only hold one crop at a time";

    private const float SecondsBetweenLooks = 0.25f;

    private static readonly Dictionary<long, PlantedRack> Racks = new();

    // Tick goes over a copy, since it takes gone racks out as it goes. The copy is kept so no list is made each frame.
    private static readonly List<PlantedRack> Ticking = new();
    private static PatchKit? _hooks;
    private static bool _isBusy;

    /// <summary>Set while the component on the furniture is one the game should not take for the rack's own.</summary>
    public static bool IsScoped => _open > 0;

    private static int _open;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "OpenPlantFsm", prefix: nameof(TakeOver), consequence: IfMissed);
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "CalcActualGrowthTime", prefix: nameof(CountItsSpaces), finalizer: nameof(CountTheRack), consequence: IfMissed);
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "NotifyHudPlantAddOrUpdate", prefix: nameof(IsInFront), consequence: "the plant list may show a Grow Rack more than once");
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "NotifyHudPlantRemove", prefix: nameof(IsInFront), consequence: "the plant list may show a Grow Rack more than once");
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "CheckEnvironmentAnomalies", postfix: nameof(CheckOthers), consequence: "cold and dark may reach only one crop on a Grow Rack");
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "TryRainCureDrought", postfix: nameof(RainOnOthers), consequence: "rain may water only one crop on a Grow Rack");
        hooks.Patch(typeof(RackPlantings), typeof(PlantComponent), "OnPowerStateChanged", postfix: nameof(PowerOthers), consequence: "a power cut may reach only one crop on a Grow Rack");
    }

    public static PlantedRack? Of(long id)
    {
        if (!Racks.TryGetValue(id, out var rack)) return null;

        Follow(rack);

        return rack;
    }

    public static bool Any => Racks.Count > 0;

    public static IReadOnlyList<PlantedRack> All()
    {
        var racks = Racks.Values.ToList();

        racks.ForEach(Follow);

        return racks;
    }

    public static bool IsKnown(long id) => Racks.ContainsKey(id);

    public static int CropSize(int crop) =>
        GameSingleton.Existing<ConfigManager>()?._Config_Plant_Dict is { } crops && crops.ContainsKey(crop) ? Math.Max(1, crops[crop].Size) : 1;

    /// <summary>Has the rack looked over and drawn again on the next frame.</summary>
    public static void Redraw(long id)
    {
        if (Racks.TryGetValue(id, out var rack)) rack.NeedsLook = rack.NeedsDrawing = true;
    }

    /// <summary>Does something to every planting on a rack, each in turn as the rack's own. False when the rack isn't known.</summary>
    public static bool ForEach(long id, Action<PlantComponent> act)
    {
        if (Of(id) is not { } rack) return false;

        InOrder(rack, rack.Beds.ToList(), act);
        rack.NeedsLook = true;

        return true;
    }

    /// <summary>Looks a rack over now when something on it changed since the last frame.</summary>
    public static void BringUpToDate(long id)
    {
        if (!IsScoped && Of(id) is { } rack && (rack.NeedsLook || rack.HasGrown)) LookOver(rack);
    }

    /// <summary>Gives every planting on a rack what the player last picked for robots to plant there.</summary>
    public static void ShareAutoSow(PlantedRack rack)
    {
        rack.AutoSow = RobotWork.Newest(rack.AutoSow, rack.Beds.Select(bed => bed.AutoSow));
        rack.LastCrop = RobotWork.Newest(rack.LastCrop, rack.Beds.Select(bed => bed.Plant.LastCropPlantId));

        foreach (var bed in rack.Beds) GiveAutoSow(rack, bed.Plant);
    }

    private static void GiveAutoSow(PlantedRack rack, PlantComponent plant)
    {
        plant.SetAutoSow((PotAutoSowMode)rack.AutoSow.Mode, rack.AutoSow.Seed, rack.AutoSow.Fertilizer);
        plant.LastCropPlantId = rack.LastCrop;
    }

    // ---- One planting at a time ----

    /// <summary>What <see cref="Enter"/> changed, for <see cref="Leave"/> to put back.</summary>
    public sealed record Scope(PlantedRack Rack, Planting Bed, PlantComponent Before, Config_FurniturePlant? Row, int Capacity);

    public static Scope? Enter(PlantedRack? rack, Planting? bed, int? spaces = null)
    {
        if (rack == null || bed == null) return null;

        var parts = rack.Furniture.agentComponentDictionary;
        var key = Il2CppType.Of<PlantComponent>();
        var before = parts[key].Cast<PlantComponent>();
        var row = RackUpgrades.RowOf(bed.Plant.FurniturePlantConfigId);
        var scope = new Scope(rack, bed, before, row, row?.Capacity ?? 0);

        parts[key] = bed.Plant;
        if (row != null) row._Capacity_k__BackingField = spaces ?? rack.SpacesFor(bed);
        _open++;

        return scope;
    }

    /// <summary>Puts a planting on the rack only for the game to look at. The row keeps the whole rack's spaces.</summary>
    public static Scope Show(PlantedRack rack, Planting bed)
    {
        var parts = rack.Furniture.agentComponentDictionary;
        var key = Il2CppType.Of<PlantComponent>();
        var scope = new Scope(rack, bed, parts[key].Cast<PlantComponent>(), null, 0);

        parts[key] = bed.Plant;
        _open++;

        return scope;
    }

    public static void Leave(Scope? scope)
    {
        if (scope == null) return;

        _open--;
        scope.Rack.Furniture.agentComponentDictionary[Il2CppType.Of<PlantComponent>()] = scope.Before;
        if (scope.Row != null) scope.Row._Capacity_k__BackingField = scope.Capacity;
        if (scope.Row != null) scope.Rack.NeedsLook = true;
    }

    private static void InOrder(PlantedRack rack, IEnumerable<Planting> beds, Action<PlantComponent> act)
    {
        var wasBusy = _isBusy;

        _isBusy = true;

        try
        {
            foreach (var bed in beds)
            {
                var scope = Enter(rack, bed);

                try
                {
                    act(bed.Plant);
                }
                finally
                {
                    Leave(scope);
                }
            }
        }
        finally
        {
            _isBusy = wasBusy;
        }
    }

    // ---- Growing ----

    /// <summary>Runs on each frame, for changes to show at once. The plants grow once each game second.</summary>
    public static void Tick()
    {
        if (Racks.Count == 0) return;

        var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;

        Ticking.Clear();
        Ticking.AddRange(Racks.Values);

        foreach (var rack in Ticking)
        {
            // The game hands a component to another planter once its furniture is gone.
            if (agents?.GetAgent(rack.Id) is not { } agent || agent.Pointer != rack.Furniture.Pointer)
            {
                Racks.Remove(rack.Id);
                RackIcons.Remove(rack);
                continue;
            }

            try
            {
                Follow(rack);

                var now = rack.Front.Plant.GetCurrentTotalSeconds();

                if (now != rack.Second)
                {
                    var wasDue = rack.NeedsLook;

                    rack.Second = now;
                    InOrder(rack, rack.Beds.Where(bed => bed.State is BedState.Growing or BedState.Mature).ToList(), plant => Grow(plant, now, plant.Pointer == rack.Front.Plant.Pointer));

                    // A game second passes on nearly every frame, and looking a rack over is a lot of work. Growing alone
                    // can wait a moment for it. A crop that changed state, or a rack that isn't drawn yet, can't.
                    rack.HasGrown = true;
                    rack.NeedsLook = wasDue || rack.NeedsDrawing || HasNewState(rack) || Time.unscaledTime >= rack.NextLook;
                }

                if (rack.NeedsLook) LookOver(rack);
            }
            catch (Exception ex)
            {
                _hooks?.Fail("growing the plants on a Grow Rack", ex);
            }
        }
    }

    private static bool HasNewState(PlantedRack rack)
    {
        foreach (var bed in rack.Beds)
        {
            if (bed.State != bed.Last) return true;
        }

        return false;
    }

    /// <summary>What the game's growing and mature states do on each update.</summary>
    private static void Grow(PlantComponent plant, int now, bool isInFront)
    {
        var crops = GameSingleton.Existing<ConfigManager>()?._Config_Plant_Dict;
        var crop = crops != null && crops.ContainsKey(plant.PlantConfigId) ? crops[plant.PlantConfigId] : null;

        if (isInFront) plant.MaybeNotifyHudPlantResync(now);

        if (plant.State == PlantState.Mature)
        {
            if (crop == null) return;

            var window = plant.GetHarvestWindowSeconds(crop);

            if (window > 0 && now - plant.MatureStartTotalSeconds >= window) plant.ApplyHarvestTimeout();

            return;
        }

        plant.TryAnomalyCheckTick(now);
        plant.MaybeRecheckEnvironment(now);
        plant.MaybeTickDailyFertilizer(now);
        plant.ClearCrisisIfImmune();

        if (!plant.IsGrowthStalled())
        {
            plant.UpdateGrowthProgress(now - plant.PlantStartTotalSeconds);

            if (plant.GrowthProgress >= 1f)
            {
                plant.ApplyMature();

                return;
            }
        }

        if (crop is { DecayTime: > 0 } && plant.HasDecayCountdown() && plant.DecayStartTotalSeconds > 0 && now - plant.DecayStartTotalSeconds >= crop.DecayTime) plant.ApplyDecayToWithered();
    }

    // ---- Keeping the list right ----

    private static void LookOver(PlantedRack rack)
    {
        rack.NeedsLook = rack.HasGrown = false;
        rack.NextLook = Time.unscaledTime + SecondsBetweenLooks;
        ShareAutoSow(rack);

        var isRipe = false;

        foreach (var bed in rack.Beds)
        {
            NoteSpaces(rack, bed);
            isRipe |= bed.State == BedState.Mature && bed.Last == BedState.Growing;
        }

        Tidy(rack);

        var spots = RackBeds.Arrange(rack.Beds.Select(bed => bed.Spaces).ToList(), rack.Capacity);

        for (var i = 0; i < spots.Count; i++) rack.Beds[i].Spots = spots[i];

        var front = rack.Beds[RackBeds.Front(rack.Beds.Select(bed => bed.Info).ToList(), Math.Max(0, rack.Beds.IndexOf(rack.Front)))];
        var hasChanged = front != rack.Front || front.State != front.Last || rack.IsNew;

        if (front != rack.Front) PutInFront(rack, front);

        foreach (var bed in rack.Beds) bed.Last = bed.State;

        if (hasChanged) ShowFront(rack);

        // A rack that has just loaded says nothing about crops that were ripe before.
        if (isRipe && !rack.IsNew) GameSingleton.Existing<BattleLogicWorld>()?._CharacterTalkManager?.ShowLeadingRoleTalk(GameKey.Text_PlantMature_0, 0, false, false, false);

        rack.IsNew = false;
        Draw(rack);
    }

    /// <summary>The game forgets a crop when its soil turns poor, so what a planting takes is kept here.</summary>
    private static void NoteSpaces(PlantedRack rack, Planting bed)
    {
        switch (bed.State)
        {
            case BedState.Idle:
                (bed.Size, bed.Count, bed.Spots) = (1, 0, 0);
                break;
            case BedState.Poor when bed.Count == 0:
                // Poor soil from a save made before a rack could hold several crops is the whole rack's.
                (bed.Size, bed.Count) = (1, Math.Max(1, rack.Free));
                break;
            case BedState.Poor:
                (bed.Size, bed.Count) = (1, bed.Size * bed.Count);
                break;
            default:
                var (size, count) = (CropSize(bed.Plant.PlantConfigId), Math.Max(1, bed.Plant.SeedCount));

                if (bed.Size != size || bed.Count != count) (bed.Size, bed.Count, bed.Spots) = (size, count, 0);
                break;
        }
    }

    private static void Tidy(PlantedRack rack)
    {
        var changes = RackBeds.Tidy(rack.Beds.Select(bed => bed.Info).ToList(), rack.Free > 0);
        var dropped = changes.Drop.Select(i => rack.Beds[i]).ToList();

        if (changes.PoorSoil >= 0)
        {
            var soil = rack.Beds[changes.PoorSoil];

            foreach (var other in dropped.Where(bed => bed.State == BedState.Poor))
            {
                soil.Count += other.Count;
                soil.Spots |= other.Spots;
            }
        }

        if (changes.AddFree) rack.Beds.Add(new Planting(Make(rack)));
        if (dropped.Count == 0) return;

        // The one in front is on the furniture, so another has to take its place before it goes.
        if (dropped.Contains(rack.Front))
        {
            var left = rack.Beds.Where(bed => !dropped.Contains(bed)).ToList();

            PutInFront(rack, left[RackBeds.Front(left.Select(bed => bed.Info).ToList(), 0)]);
            rack.Front.Last = BedState.Idle;
            rack.NeedsDrawing = true;
        }

        rack.Beds.RemoveAll(dropped.Contains);
        if (rack.Asked is { } asked && dropped.Contains(asked)) rack.Asked = null;

        // Shown stays on a crop that is gone, so pulling out does nothing rather than reach another crop.
    }

    /// <summary>A planting with nothing in it, made the way the game makes a planter's.</summary>
    private static PlantComponent Make(PlantedRack rack)
    {
        var plant = EntityFactory.CreateFromPool(Il2CppType.Of<PlantComponent>()).Cast<PlantComponent>();

        plant.ownerInstanceId = rack.Front.Plant.ownerInstanceId;
        plant.showInstanceId = Hidden(rack.Front.Plant.showInstanceId);
        plant.OnInit(rack.Row);
        GiveAutoSow(rack, plant);

        return plant;
    }

    // Icons, bars and models listen under the furniture's id, so a planting that isn't in front talks to an id nothing has.
    private static long Hidden(long showId) => showId > 0 ? -showId : showId;

    private static void PutInFront(PlantedRack rack, Planting bed)
    {
        var showId = Math.Abs(rack.Front.Plant.showInstanceId);

        rack.Front.Plant.showInstanceId = Hidden(showId);
        bed.Plant.showInstanceId = showId;
        rack.Front = bed;
        rack.Furniture.agentComponentDictionary[Il2CppType.Of<PlantComponent>()] = bed.Plant;
    }

    /// <summary>Puts the bar, the icons and the plant list on the planting in front.</summary>
    private static void ShowFront(PlantedRack rack)
    {
        InOrder(rack, new[] { rack.Front }, plant =>
        {
            plant.NotifyClearAnomalyIcon();
            plant.ReplayVisualAfterSkinRebuild();

            if (plant.State is PlantState.Growing or PlantState.Mature or PlantState.Withered) plant.NotifyHudPlantAddOrUpdate();
            else plant.NotifyHudPlantRemove();
        });
        rack.NeedsLook = false;
    }

    /// <summary>
    /// The furniture's component is the front one whenever nothing is being done with another. If the game put a new one
    /// there, the rack starts over with that.
    /// </summary>
    private static void Follow(PlantedRack rack)
    {
        if (IsScoped || AgentTools.GetAgentComponent<PlantComponent>(rack.Furniture) is not { } plant || plant.Pointer == rack.Front.Plant.Pointer) return;

        rack.Beds.Clear();
        rack.Beds.Add(new Planting(plant));
        rack.Front = rack.Beds[0];
        rack.AutoSow = rack.Front.AutoSow;
        rack.LastCrop = plant.LastCropPlantId;
        rack.Asked = rack.Shown = null;
        rack.IsNew = rack.NeedsLook = rack.NeedsDrawing = true;
    }

    // ---- Drawing ----

    private static void Draw(PlantedRack rack)
    {
        var plants = rack.Beds.Where(bed => bed.Count > 0 && bed.State is BedState.Growing or BedState.Mature or BedState.Withered)
            .Select(bed => new DrawnPlants(PathOf(bed) ?? "", bed.Count, bed.Spots, bed.State == BedState.Mature))
            .Where(one => one.Path.Length > 0)
            .ToList();
        var picture = string.Join(";", plants);

        RackIcons.Show(rack);

        if (!rack.NeedsDrawing && picture == rack.Drawn) return;

        var model = GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager?.GetAgentModelByLogicInstanceId(rack.Id);

        if (model == null) return;

        rack.NeedsDrawing = false;
        rack.Drawn = picture;
        RackModel.DrawPlants(model, plants);
    }

    private static string? PathOf(Planting bed)
    {
        var crops = GameSingleton.Existing<ConfigManager>()?._Config_Plant_Dict;

        if (crops == null || !crops.ContainsKey(bed.Plant.PlantConfigId)) return null;

        var crop = crops[bed.Plant.PlantConfigId];
        var growing = bed.Plant.GetGrowingModle(PlantComponent.GetStageForProgress(bed.Plant.GrowthProgress), crop);

        return bed.State switch
        {
            BedState.Mature => crop.Modle4,
            BedState.Withered when !string.IsNullOrEmpty(crop.Modle5) => crop.Modle5,
            _ => growing,
        };
    }

    // ---- Hooks ----

    /// <summary>The game starts a planter's state machine once its model is there. A rack starts being followed here instead.</summary>
    private static bool TakeOver(PlantComponent __instance)
    {
        try
        {
            if (!RackUpgrades.IsRack(__instance.FurniturePlantConfigId)) return true;

            var id = __instance.ownerInstanceId;

            if (GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(id)?.TryCast<Furniture>() is not { } furniture) return true;

            // The model was made again, for a new look or an upgrade. What grows on the rack stays.
            if (Racks.TryGetValue(id, out var known) && known.Furniture.Pointer == furniture.Pointer && known.Beds.Any(bed => bed.Plant.Pointer == __instance.Pointer))
            {
                known.IsNew = known.NeedsLook = known.NeedsDrawing = true;

                return false;
            }

            var rack = new PlantedRack(id, furniture, new Planting(__instance));

            Racks[id] = rack;

            if (RackBedSaves.TakeWaiting(id) is { Count: > 0 } saved) Restore(rack, saved);

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("following the crops on a Grow Rack", ex);

            return !Racks.ContainsKey(__instance.ownerInstanceId);
        }
    }

    private static void Restore(PlantedRack rack, IReadOnlyList<RackBedSave.Bed> saved)
    {
        Place(rack.Front, saved[0]);

        foreach (var one in saved.Skip(1))
        {
            var bed = new Planting(Make(rack));

            RackBedSaves.Fill(bed.Plant, one.Numbers, rack.Row);
            GiveAutoSow(rack, bed.Plant);
            bed.Last = bed.State;
            Place(bed, one);
            rack.Beds.Add(bed);
        }

        // Works out how far each plant is, which the game doesn't save.
        InOrder(rack, rack.Beds.Skip(1).Where(bed => bed.State == BedState.Growing).ToList(), plant => plant.RestoreVisual());

        static void Place(Planting bed, RackBedSave.Bed one)
        {
            bed.Size = Math.Max(1, one.Size);
            bed.Spots = one.Spots;
            bed.Count = bed.Spaces.Taken / bed.Size;
        }
    }

    /// <summary>Fertilizer counts by the spaces the plants take, so a planting is worked out with its own.</summary>
    private static void CountItsSpaces(PlantComponent __instance, Config_FurniturePlant __1, out CountedRow? __state)
    {
        __state = null;

        try
        {
            if (__1 == null || !Racks.TryGetValue(__instance.ownerInstanceId, out var rack) || rack.Beds.Find(bed => bed.Plant.Pointer == __instance.Pointer) is not { State: not BedState.Idle } bed) return;

            __state = new CountedRow(__1, __1.Capacity);
            __1._Capacity_k__BackingField = rack.SpacesFor(bed);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("counting the spaces a crop takes on a Grow Rack", ex);
        }
    }

    private static void CountTheRack(CountedRow? __state)
    {
        if (__state != null) __state.Row._Capacity_k__BackingField = __state.Capacity;
    }

    /// <summary>A row whose number of spaces was changed for one planting, and the number to put back.</summary>
    private sealed record CountedRow(Config_FurniturePlant Row, int Capacity);

    private static bool IsInFront(PlantComponent __instance) => __instance.showInstanceId >= 0 || !Racks.ContainsKey(__instance.ownerInstanceId);

    private static void CheckOthers(PlantComponent __instance) => Pass(__instance, plant => plant.CheckEnvironmentAnomalies());

    private static void RainOnOthers(PlantComponent __instance) => Pass(__instance, plant => plant.TryRainCureDrought());

    private static void PowerOthers(PlantComponent __instance) => Pass(__instance, plant => plant.OnPowerStateChanged());

    /// <summary>The game tells a planter about the cold, the rain and the power once. The other plantings on a rack hear it from here.</summary>
    private static void Pass(PlantComponent told, Action<PlantComponent> act)
    {
        if (_isBusy || Racks.Count == 0) return;

        try
        {
            if (Racks.TryGetValue(told.ownerInstanceId, out var rack)) InOrder(rack, rack.Beds.Where(bed => bed.Plant.Pointer != told.Pointer && bed.State == BedState.Growing).ToList(), act);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("telling every crop on a Grow Rack about the weather or the power", ex);
        }
    }
}

/// <summary>Plants of one crop to draw on a rack, on the spaces they take.</summary>
internal readonly record struct DrawnPlants(string Path, int Count, int Spots, bool IsRipe);
