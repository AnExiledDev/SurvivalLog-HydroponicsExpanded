using ExiledToolkit.Kit;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using HarmonyLib;
using HydroponicsExpanded.Adapters;
using HydroponicsExpanded.Core;

namespace HydroponicsExpanded;

[BepInPlugin(Guid, "Hydroponics Expanded", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.hydroponicsexpanded";
    private const string Version = "0.2.0";

    /// <summary>Exiled's Toolkit: applies each setting as soon as it changes, and reads the game's singletons safely.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.48.0";

    public override void Load()
    {
        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Hydroponics Expanded, then load your save. Every Small or Medium Hydroponic Station Package becomes the Plant Grow Box Package of the same size, in your bags, in storage, on the floor and anywhere else in the save, and the shops stop selling the stations. Every Grow Rack Package becomes a Hydroponic Station (Large) Package, and Grow Racks you placed or packed are saved as Hydroponic Stations (Large) with their upgrades gone. Placed and packed Small and Medium stations are always saved as grow boxes, so they are already safe. The recipes of the Small and Medium stations and the Grow Rack are locked again. Then save the game, quit, and remove HydroponicsExpanded.dll. LogOutput.log lists what was changed. Turning this off again does not change the packages back.\n" +
            "移除水培扩展模组之前请先打开此项，然后读取存档。背包、储物、地上以及存档里其他地方的每个小型或中型水培站包裹，都会变成同尺寸的植物灯培育箱包裹，商店也不再出售水培站。每个立体种植架包裹会变成全光谱水培站（大）包裹，已安装和已打包的立体种植架会保存为全光谱水培站（大），升级也会消失。已安装和已打包的小型、中型水培站本来就按植物灯培育箱保存，不受影响。小型、中型水培站和立体种植架的配方会重新上锁。然后存档、退出游戏，再删除 HydroponicsExpanded.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，包裹也不会变回来。");

        var newLook = Config.Bind("LargeStation", "NewLook", true,
            "Gives the game's Hydroponic Station (Large) the same look as the Small and Medium ones. Turn it off to keep its old look. A change shows on stations you place or load after it, so load the save again to see it on stations already placed.\n" +
            "让游戏里的全光谱水培站（大）换上和小型、中型水培站一样的模型。关掉则保留原来的样子。改动只对之后放置或读取的水培站生效，重新读取存档就能看到已摆放的水培站的变化。");

        var largeUnlock = Config.Bind("LargeStation", "UnlockLevel", StationRows.LargeUnlockLevel, new ConfigDescription(
            "The Planting level that unlocks the Hydroponic Station (Large)'s recipe, which also unlocks the Small and Medium ones. At 0, the default, only the game's Hydroponic Cultivation talent unlocks it. A save already at this level gets the recipe when it loads.\n" +
            "种植等级达到多少时解锁全光谱水培站（大）的配方，同时也会解锁小型和中型水培站的配方。0（默认）表示只有游戏的「无土栽培」天赋能解锁它。已经达到这个等级的存档在读取时就会获得配方。",
            new AcceptableValueRange<int>(0, Unlocks.TopPlantingLevel)));
        LiveSettings.Watch(largeUnlock, level =>
        {
            CurrentSettings.LargeUnlockLevel = level;
            RecipeTriggers.MarkDue();
        });

        _returnPercent = Config.Bind("Dismantle", "ReturnPercent", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of its materials a station gives back when you take it down, as a percent of its recipe. 50 is about half, like other furniture in the game. 0 gives nothing back and 100 gives back everything. The total is rounded down, but it is always at least one item unless this is 0. A station whose Returns list is filled in gives back that list instead.\n" +
            "拆除水培站时返还多少材料，按配方的百分比计。50 约为一半，和普通家具一样。0 什么都不返还，100 全部返还。总数向下取整，但只要不是 0，至少返还一件。填了 Returns 清单的水培站按清单返还。",
            new AcceptableValueRange<int>(0, 100)));
        BindSettings(StationRows.Small, "Plant Grow Box (Small)", "植物灯培育箱（小）", 25, 1);
        BindSettings(StationRows.Medium, "Plant Grow Box (Medium)", "植物灯培育箱（中）", 50, 3);
        BindRack();
        // The Mod Manager asks right after it writes a value, before the live watch has copied it over, so read the
        // config itself.
        ModManagerAnswers.Settings = () => StationRows.All.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(newLook, isOn =>
        {
            CurrentSettings.NewLook = isOn;
            TableWakes.Wake();
        });
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            RecipeTriggers.MarkDue();
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the station and Grow Rack packages into the normal game's");
        });

        var tables = new StationTables(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);
        var iconPlaced = false;

        SavePatches.Apply(hooks);
        RecipeTriggers.Apply(hooks);
        TableWakes.Apply(hooks);
        ShopStock.Apply(hooks);
        RackUpgrades.Apply(hooks);
        StationModel.Apply(hooks, message => Log.LogInfo(message));
        RackModel.Apply(hooks, message => Log.LogError(message));

        StationTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);
        StationTicker.Check = now =>
        {
            if (!iconPlaced)
            {
                iconPlaced = true;
                StationIcon.Place();
            }

            StationIcon.Report(message => Log.LogInfo(message));

            tables.Tick(now);
            UninstallPrep.Tick(now);
            RackModel.Animate();
        };
        AddComponent<StationTicker>();
        Log.LogInfo($"Hydroponics Expanded {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>One section of settings per station. Every one applies live: the station's rows are rewritten when one changes.</summary>
    private void BindSettings(StationKind kind, string growBox, string growBoxChinese, int growBoxPrice, int growBoxPower)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.Title.Zh;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var power = Config.Bind(section, "PowerCost", defaults.PowerCost, new ConfigDescription(
            $"Power the {name} draws while it runs. The Hydroponic Station (Large) draws 6 and the {growBox} {growBoxPower}.\n" +
            $"{chinese}运行时的耗电量。全光谱水培站（大）耗电 6，{growBoxChinese}耗电 {growBoxPower}。",
            new AcceptableValueRange<int>(0, 50)));
        var growth = Config.Bind(section, "GrowthBoost", defaults.GrowthBoost, new ConfigDescription(
            $"How much faster plants grow in the {name} while it has power: 0.5 is 50% faster, the same as the Hydroponic Station (Large). The {growBox} gives 0.3.\n" +
            $"{chinese}通电时植物生长加快多少：0.5 表示快一半，和全光谱水培站（大）一样。{growBoxChinese}是 0.3。",
            new AcceptableValueRange<float>(0f, 5f)));
        var materials = Config.Bind(section, StationChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What crafting a {name} Package takes, written as item id:count pairs split by commas. 20102 is Container, 20104 Wire, 20210 Electronic Components, 20361 Iron Rod and 20362 Iron Parts. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作{chinese}包裹所需的材料，写成「物品id:数量」，用逗号隔开。20102 是容器，20104 是铁丝，20210 是电器元件，20361 是铁棍，20362 是铁制零件。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(section, StationChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What a {name} gives back when you take it down, written like Materials. Left blank, it gives back the share of its materials set by ReturnPercent (under Dismantle). {MaterialList.NoItems} gives nothing back. A list gives back exactly what it names, and it can name any items. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list cannot be read or names an item that does not exist, the station gives back the ReturnPercent share instead, and LogOutput.log says why.\n" +
            $"拆除{chinese}时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料。写 {MaterialList.NoItems} 什么都不返还。写清单就照清单返还，可以是任何物品。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单无法读取或里面有不存在的物品时，会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={StationChoices.MaterialsKey}" }).ToArray<object>()));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the flowerpot shops ask for a {name} before the disaster. The {growBox} costs {growBoxPrice} there and the Hydroponic Station (Large) 150.\n" +
            $"灾难前花盆商店卖{chinese}的价格。{growBoxChinese}在那里卖 {growBoxPrice}，全光谱水培站（大）卖 150。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many {name}s each flowerpot shop has for sale before the disaster. These are the shops that sell the {growBox}. 0 takes them off the shelves. If a shop already has more than this, its stock drops to this number. Stations you already bought stay yours.\n" +
            $"灾难前每家花盆商店有几台{chinese}出售，也就是出售{growBoxChinese}的那些商店。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));
        var unlock = Config.Bind(section, "UnlockLevel", kind.UnlockLevel, new ConfigDescription(
            $"The Planting level that unlocks the {name}'s recipe. Getting the Hydroponic Station (Large)'s recipe, by its level or by the Hydroponic Cultivation talent, also unlocks this one, whatever your Planting level. At 0, only the Hydroponic Station (Large)'s recipe unlocks it. A save already at this level gets the recipe when it loads.\n" +
            $"种植等级达到多少时解锁{chinese}的配方。获得全光谱水培站（大）的配方后（无论是靠等级还是「无土栽培」天赋），不管种植等级多少都会一起解锁它。0 表示只随全光谱水培站（大）的配方解锁。已经达到这个等级的存档在读取时就会获得配方。",
            new AcceptableValueRange<int>(0, Unlocks.TopPlantingLevel)));

        LiveSettings.Watch(unlock, level =>
        {
            CurrentSettings.SetUnlockLevel(kind, level);
            RecipeTriggers.MarkDue();
        });

        // Uninstall prep holds the stock at 0, so the shops stop listing the station.
        StationSettings Read() => new(power.Value, growth.Value, materials.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, _returnPercent!.Value, returns.Value);

        _reads[kind] = Read;
        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, power, growth, materials, returns, price, stock, _uninstallPrep!, _returnPercent!);
    }

    /// <summary>The Grow Rack's settings: the package like a station's, then what each upgrade costs, needs, does and draws.</summary>
    private void BindRack()
    {
        var kind = Rack.Kind;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var materials = Config.Bind(kind.Section, StationChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What crafting a Grow Rack Package takes, written as item id:count pairs split by commas. 20106 is Wooden Plank, 20361 Iron Rod and 20104 Wire. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作立体种植架包裹所需的材料，写成「物品id:数量」，用逗号隔开。20106 是木板，20361 是铁棍，20104 是铁丝。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(kind.Section, StationChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What a Grow Rack gives back when you take it down, written like Materials. Left blank, it gives back the share of its materials set by ReturnPercent (under Dismantle). {MaterialList.NoItems} gives nothing back for the rack itself. Its upgrades always give back the ReturnPercent share of what they cost, on top of this. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list cannot be read or names an item that does not exist, the ReturnPercent share is used, and LogOutput.log says why.\n" +
            $"拆除立体种植架时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料。写 {MaterialList.NoItems} 则种植架本身什么都不返还。已装的升级另外按 ReturnPercent 返还材料。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单无法读取或里面有不存在的物品时，会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={StationChoices.MaterialsKey}" }).ToArray<object>()));
        var price = Config.Bind(kind.Section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            "What the flowerpot shops ask for a Grow Rack before the disaster. The Hydroponic Station (Large) costs 150 there.\n灾难前花盆商店卖立体种植架的价格。全光谱水培站（大）在那里卖 150。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(kind.Section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            "How many Grow Racks each flowerpot shop has for sale before the disaster. 0 takes them off the shelves. If a shop already has more than this, its stock drops to this number. Racks you already bought stay yours.\n灾难前每家花盆商店有几个立体种植架出售。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));
        var unlock = Config.Bind(kind.Section, "UnlockLevel", kind.UnlockLevel, new ConfigDescription(
            "The Planting level that unlocks the Grow Rack's recipe. At 0 the recipe never unlocks, so racks only come from the shops. A save already at this level gets the recipe when it loads.\n种植等级达到多少时解锁立体种植架的配方。0 表示永不解锁，只能从商店购买。已经达到这个等级的存档在读取时就会获得配方。",
            new AcceptableValueRange<int>(0, Unlocks.TopPlantingLevel)));

        LiveSettings.Watch(unlock, level =>
        {
            CurrentSettings.SetUnlockLevel(kind, level);
            RecipeTriggers.MarkDue();
        });

        StationSettings Read() => new(0, 0f, materials.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, _returnPercent!.Value, returns.Value);

        _reads[kind] = Read;
        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, materials, returns, price, stock, _uninstallPrep!, _returnPercent!);

        var costs = Rack.Steps.Select(step => (
            Materials: Config.Bind(Rack.UpgradeSection, step.Setting + StationChoices.MaterialsKey, step.Materials, new ConfigDescription(
                $"What the {step.Name.En} upgrade costs, written as item id:count pairs split by commas. {MaterialList.NoItems} makes it free. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use falls back to the default, and LogOutput.log says why.\n" +
                $"升级「{step.Name.Zh}」所需的材料，写成「物品id:数量」，用逗号隔开。写 {MaterialList.NoItems} 表示免费。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单会改用默认值，原因写在 LogOutput.log 里。",
                null, listTags.ToArray<object>())),
            Level: Config.Bind(Rack.UpgradeSection, step.Setting + "Level", step.Level, new ConfigDescription(
                $"The Planting level the {step.Name.En} upgrade needs. 0 needs none.\n升级「{step.Name.Zh}」需要的种植等级。0 表示没有要求。",
                new AcceptableValueRange<int>(0, Unlocks.TopPlantingLevel))))).ToArray();

        ConfigEntry<float> Growth(string key, Phrase name, float value, string note, string noteZh) => Config.Bind(Rack.StatsSection, key, value, new ConfigDescription(
            $"How much faster plants grow in a Grow Rack with {name.En}: 0.5 is 50% faster.{note}\n装有「{name.Zh}」的立体种植架里，植物生长加快多少：0.5 表示快一半。{noteZh}", new AcceptableValueRange<float>(0f, 5f)));
        ConfigEntry<int> Strength(string key, Phrase name, int value, string what, string whatZh) => Config.Bind(Rack.StatsSection, key, value, new ConfigDescription(
            $"How much {what} the {name.En} give while the rack has power. No plant needs more than 2.\n种植架通电时，「{name.Zh}」提供多少{whatZh}。没有植物需要超过 2。", new AcceptableValueRange<int>(0, 3)));
        ConfigEntry<int> Power(string key, Phrase name, int value, bool isPerLayer = false) => Config.Bind(Rack.StatsSection, key, value, new ConfigDescription(
            $"Power the {name.En} upgrade draws{(isPerLayer ? " for each layer" : "")}. The Hydroponic Station (Large) draws 6 in all.\n升级「{name.Zh}」{(isPerLayer ? "每层" : "")}的耗电量。全光谱水培站（大）总共耗电 6。", new AcceptableValueRange<int>(0, 50)));

        const string offline = " It keeps working without power.";
        const string offlineZh = "停电时依然有效。";
        var d = RackSettings.Defaults;
        var compost = Growth("CompostGrowth", Texts.Rack.Compost, d.Growth[0], offline, offlineZh);
        var rich = Growth("RichSoilGrowth", Texts.Rack.RichSoil, d.Growth[1], offline, offlineZh);
        var column = Growth("NutrientColumnGrowth", Texts.Rack.NutrientColumn, d.Growth[2], " Without power it drops to what Rich soil gives.", "停电时降为肥沃土壤的加成。");
        var barLight = Strength("LightBarsLight", Texts.Rack.LightBars, d.Light[0], "light", "光照");
        var panelLight = Strength("LedPanelsLight", Texts.Rack.LedPanels, d.Light[1], "light", "光照");
        var fanHeat = Config.Bind(Rack.StatsSection, "FanHeaterHeat", d.Heat[0], new ConfigDescription("How much heat the Fan heater gives while the rack has power. No plant needs more than 3.\n种植架通电时，「暖风机」提供多少供暖。没有植物需要超过 3。", new AcceptableValueRange<int>(0, 3)));
        var bedHeat = Config.Bind(Rack.StatsSection, "HeatedBedsHeat", d.Heat[1], new ConfigDescription("How much heat the Heated beds give while the rack has power. No plant needs more than 3.\n种植架通电时，「加热种植床」提供多少供暖。没有植物需要超过 3。", new AcceptableValueRange<int>(0, 3)));
        var barPower = Power("LightBarsPower", Texts.Rack.LightBars, d.Power.LightBars, true);
        var panelPower = Power("LedPanelsPower", Texts.Rack.LedPanels, d.Power.LedPanels, true);
        var fanPower = Power("FanHeaterPower", Texts.Rack.FanHeater, d.Power.FanHeater);
        var bedPower = Power("HeatedBedsPower", Texts.Rack.HeatedBeds, d.Power.HeatedBeds);
        var waterPower = Power("SprinklersPower", Texts.Rack.Sprinklers, d.Power.Sprinklers);
        var pestPower = Power("PestLampPower", Texts.Rack.PestLamp, d.Power.PestLamp);
        var armPower = Power("WeedingArmPower", Texts.Rack.WeedingArm, d.Power.WeedingArm);
        var columnPower = Power("NutrientColumnPower", Texts.Rack.NutrientColumn, d.Power.NutrientColumn);

        RackSettings ReadRack() => new()
        {
            Steps = costs.Select(cost => new RackStepSettings(cost.Materials.Value, cost.Level.Value)).ToArray(),
            Growth = new[] { compost.Value, rich.Value, column.Value },
            Light = new[] { barLight.Value, panelLight.Value },
            Heat = new[] { fanHeat.Value, bedHeat.Value },
            Power = new RackPower(barPower.Value, panelPower.Value, fanPower.Value, bedPower.Value, waterPower.Value, pestPower.Value, armPower.Value, columnPower.Value),
        };

        ModManagerAnswers.RackSettings = ReadRack;
        LiveSettings.Watch(() =>
        {
            CurrentSettings.Rack = ReadRack();
            TableWakes.Wake();
        }, costs.SelectMany(cost => new ConfigEntryBase[] { cost.Materials, cost.Level })
            .Concat(new ConfigEntryBase[] { compost, rich, column, barLight, panelLight, fanHeat, bedHeat, barPower, panelPower, fanPower, bedPower, waterPower, pestPower, armPower, columnPower }).ToArray());
    }

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<int>? _returnPercent;
    private readonly System.Collections.Generic.Dictionary<StationKind, System.Func<StationSettings>> _reads = new();
}
