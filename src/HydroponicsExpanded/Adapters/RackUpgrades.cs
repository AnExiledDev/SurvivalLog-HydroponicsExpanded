using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HydroponicsExpanded.Core;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// Joins the Grow Rack to the upgrade screen in Exiled's Toolkit, and brings the plant growing in a rack up to date when
/// the rack gets an upgrade, since the game reads a planter's numbers only when something is planted or the power changes.
/// </summary>
internal static class RackUpgrades
{
    private const string IfMissed = "a Grow Rack with electric upgrades loses its soil's growth boost while the power is out";

    private static readonly Dictionary<int, Config_FurniturePlant> Unpowered = new();
    private static readonly HashSet<int> SavedByOwnId = new();
    private static UpgradeSet? _set;
    private static PatchKit? _hooks;

    /// <summary>Writes the furniture and plant rows of a mix of upgrades.</summary>
    public static Func<UpgradeLevels, bool> WriteRows { get; set; } = _ => false;

    public static Action<string> Log { get; set; } = _ => { };

    /// <summary>The mixes a loaded save named by their own ids. Their rows are written again with the others.</summary>
    public static IEnumerable<UpgradeLevels> LoadedByOwnId =>
        _set is { } set ? SavedByOwnId.Select(set.LevelsOf).OfType<UpgradeLevels>() : Enumerable.Empty<UpgradeLevels>();

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(RackUpgrades), typeof(PlantComponent), "CalcActualGrowthTime", prefix: nameof(UseSoilWithoutPower), consequence: IfMissed);
    }

    /// <summary>The Grow Rack as Exiled's Toolkit needs it, with today's costs.</summary>
    public static UpgradeSet Set(RackSettings settings, UpgradeCosts costs) => _set = new UpgradeSet
    {
        Guid = Plugin.Guid,
        Id = Rack.SetId,
        Title = Texts.Rack.Name,
        FirstFurnitureId = Rack.FirstRow,
        FirstPlantId = Rack.FirstRow,
        StockFurnitureId = Rack.Kind.Stock.Furniture,
        StockPlantId = Rack.Kind.Stock.Plant,
        Tracks = Rack.Tracks(costs),
        Level = () => GameSingleton.Existing<BattleLogicWorld>()?._ProficiencyManager?.GetLevel(ProficiencyType.Plant) ?? 0,
        LevelText = Texts.Rack.Level,
        Yours = Texts.Rack.Yours,
        Stats = levels => Rack.Stats(levels, settings),
        WriteRows = levels => WriteRows(levels),
        Picture = RackPicture.Picture,
        Shown = RackPicture.Shown,
        Changed = Changed,
        SavesAsStock = () => UninstallPrep.IsOn,
    };

    public static UpgradeSet? Upgrades => _set;

    public static UpgradeLevels? NoUpgrades => _set?.Base;

    /// <summary>How many spaces a rack with this plant row has. The row itself can hold another number while the game works on one planting.</summary>
    public static int CapacityOf(int plantRow) => _set?.LevelsOf(plantRow) is { } levels ? Rack.Capacity(levels) : 1;

    public static Config_FurniturePlant? RowOf(int plantRow) =>
        GameSingleton.Existing<ConfigManager>()?._Config_FurniturePlant_Dict is { } rows && rows.ContainsKey(plantRow) ? rows[plantRow] : null;

    public static bool IsRack(int plantRow) => _set?.LevelsOf(plantRow) != null;

    /// <summary>
    /// Writes the rows of the upgraded racks a save names by their own ids, before the game makes them. Exiled's
    /// Toolkit saves a rack as the game furniture it stands for, so this should not happen. If it does, the game finds
    /// no row for the rack, skips it, and the next save no longer has it.
    /// </summary>
    public static void WriteRowsFor(IEnumerable<int> savedFurnitureIds)
    {
        var furniture = GameSingleton.Existing<ConfigManager>()?._Config_Furniture_Dict;

        if (_set is not { } set || furniture == null) return;

        foreach (var levels in Rack.UpgradedAmong(savedFurnitureIds, set))
        {
            if (furniture.ContainsKey(levels.FurnitureId)) continue;

            SavedByOwnId.Add(levels.FurnitureId);

            var isWritten = WriteRows(levels);

            Log($"The save has a Grow Rack with {levels} as furniture {levels.FurnitureId}, without the note Exiled's Toolkit saves it with. " +
                (isWritten ? "Its rows were written, so it loads." : "Its rows could not be written, so the game skips it."));
        }
    }

    /// <summary>The rows for a rack without power are made again from the new numbers.</summary>
    public static void ForgetUnpowered() => Unpowered.Clear();

    /// <summary>Gives every placed rack all its upgrades for nothing.</summary>
    public static string FinishAll() => FurnitureUpgrades.GiveAll(Rack.SetId) switch
    {
        null => "load a save first",
        { Placed: 0 } => "there is no Grow Rack here",
        var (upgraded, placed) => $"{upgraded} of {placed} Grow Racks upgraded",
    };

    /// <summary>Brings everything planted on a rack up to the rack's rows as they are now.</summary>
    public static void Refresh(PlantComponent plant)
    {
        if (!RackPlantings.ForEach(plant.ownerInstanceId, RefreshOne)) RefreshOne(plant);
    }

    private static void RefreshOne(PlantComponent plant)
    {
        Regrow(plant);
        plant.CheckEnvironmentAnomalies();
    }

    private static void Changed(long instanceId, UpgradeLevels before, UpgradeLevels after)
    {
        RackModel.Placed.Refresh(instanceId, after);

        var agent = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(instanceId);

        if (agent == null || AgentTools.GetAgentComponent<PlantComponent>(agent) is not { } plant) return;

        if (!RackPlantings.ForEach(instanceId, Upgrade)) Upgrade(plant);

        RackPlantings.Redraw(instanceId);

        void Upgrade(PlantComponent plant)
        {
            plant._FurniturePlantConfigId_k__BackingField = after.PlantId;

            // What the new part keeps away also goes from the plant there now.
            if (IsNew(Rack.Water)) plant.ClearAnomaly(PlantAnomaly.Drought);
            if (IsNew(Rack.Pests)) plant.ClearAnomaly(PlantAnomaly.Pest);
            if (IsNew(Rack.Weeding)) plant.ClearAnomaly(PlantAnomaly.Weed);

            RefreshOne(plant);
        }

        bool IsNew(string track) => before[track] == 0 && after[track] > 0;
    }

    /// <summary>
    /// Works out the growth time again and moves the planting time, so the plant keeps the share of growth it has. The
    /// game does the same when the power changes, but it skips a planter that needs no power.
    /// </summary>
    private static void Regrow(PlantComponent plant)
    {
        var before = plant._cachedActualGrowthTime;

        if (plant.State != PlantState.Growing || before <= 0) return;

        var config = GameSingleton.Existing<ConfigManager>();

        if (config?._Config_Plant_Dict is not { } crops || config._Config_FurniturePlant_Dict is not { } rows) return;

        var crop = plant.PlantConfigId;
        var row = plant.FurniturePlantConfigId;

        if (!crops.ContainsKey(crop) || !rows.ContainsKey(row)) return;

        var after = plant.CalcActualGrowthTime(crops[crop], rows[row]);

        if (after <= 0 || Math.Abs(after - before) < 0.01f) return;

        var now = plant.GetCurrentTotalSeconds();
        var stalled = plant._AnomalyStallStartSeconds_k__BackingField;

        if (plant.HasPlantAnomaly() && stalled > 0) now = stalled;

        plant._PlantStartTotalSeconds_k__BackingField = Rack.PlantedAt(plant._PlantStartTotalSeconds_k__BackingField, now, before, after);
        plant._cachedActualGrowthTime = after;
        plant.NotifyHudPlantAddOrUpdate();
    }

    /// <summary>
    /// The game gives a planter that needs power no growth boost while it has none. Good soil works without power, so
    /// a rack in the dark is counted with a row that holds only its soil.
    /// </summary>
    private static void UseSoilWithoutPower(PlantComponent __instance, ref Config_FurniturePlant __1)
    {
        try
        {
            if (__1 == null || !__1.NeedPower || _set?.LevelsOf(__1.ID) is not { } levels || levels[Rack.Soil] == 0 || __instance.IsOwnerPowered()) return;

            if (!Unpowered.TryGetValue(__1.ID, out var soil))
            {
                soil = new Config_FurniturePlant();
                RowFields.CopyAll(__1, soil);

                foreach (var field in Rack.PlantRow(levels, CurrentSettings.Rack, isPowered: false).Fields)
                    if (RowFields.Set(soil, field.Name, field.Value) is { } problem) throw new InvalidOperationException(problem);

                Unpowered[__1.ID] = soil;
            }

            // The row holds the spaces of the planting being worked on.
            soil._Capacity_k__BackingField = __1.Capacity;
            __1 = soil;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("counting a Grow Rack's soil without power", ex);
        }
    }
}
