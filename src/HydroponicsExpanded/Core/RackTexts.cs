using ExiledToolkit.Kit;

namespace HydroponicsExpanded.Core;

public static partial class Texts
{
    /// <summary>The Grow Rack and its upgrade screen.</summary>
    public static class Rack
    {
        public static readonly Phrase Name = new("Grow Rack", "立体种植架");

        public static readonly Phrase Description = new(
            "A wooden grow rack that starts with one bed. Use Upgrade on it to add more layers, lights, watering, heating and more. Every upgrade shows on the rack. The whole rack grows one crop at a time and has to be filled when you plant it.",
            "木制种植架，一开始只有一层。对它使用「升级」，可以加装更多种植层、生长灯、灌溉、供暖等。每项升级都会显示在种植架上。整个种植架一次只能种一种作物，种植时需一次种满。");

        public static readonly Phrase Yours = new("Your rack", "你的种植架");
        public static readonly Phrase Level = new("Planting level {0}", "种植等级 {0}");

        public static readonly Phrase Layers = new("Rack layers", "层数");
        public static readonly Phrase Soil = new("Soil", "土壤");
        public static readonly Phrase Lights = new("Grow lights", "生长灯");
        public static readonly Phrase Water = new("Watering", "灌溉");
        public static readonly Phrase Heat = new("Heating", "供暖");
        public static readonly Phrase Pests = new("Pest control", "防虫");
        public static readonly Phrase Weeding = new("Weeding", "除草");

        public static readonly Phrase SecondLayer = new("Second layer", "第二层");
        public static readonly Phrase SecondLayerText = new("Adds a second bed above the first, with room for 4 more plants or one more large one.", "在上方加一层种植床，可多种 4 株植物，或多种一株大型植物。");
        public static readonly Phrase ThirdLayer = new("Third layer", "第三层");
        public static readonly Phrase ThirdLayerText = new("Adds a third bed at the top. A full rack holds 12 plants, or 3 large ones.", "在顶部再加一层。满层可种 12 株植物，或 3 株大型植物。");
        public static readonly Phrase Compost = new("Compost", "堆肥土");
        public static readonly Phrase CompostText = new("Mixes compost and wood chips into the soil, so plants grow faster.", "在土里拌入堆肥和木片，植物长得更快。");
        public static readonly Phrase RichSoil = new("Rich soil", "肥沃土壤");
        public static readonly Phrase RichSoilText = new("Darker soil and two cans of plant food that feed the beds.", "换上更深色的土壤，并用两罐植物营养液供给种植床。");
        public static readonly Phrase NutrientColumn = new("Nutrient column", "营养液柱");
        public static readonly Phrase NutrientColumnText = new("A tall tank of plant food that bubbles away and feeds every layer.", "一根冒着气泡的高大营养液罐，为每一层供给养分。");
        public static readonly Phrase LightBars = new("Light bars", "灯管");
        public static readonly Phrase LightBarsText = new("Hangs light bars over every layer, so plants grow indoors and at night.", "在每一层上方挂上灯管，室内和夜间也能生长。");
        public static readonly Phrase LedPanels = new("LED panels", "LED 植物灯板");
        public static readonly Phrase LedPanelsText = new("Full LED panels for plants that want the strongest light.", "整块 LED 灯板，适合最需要强光的植物。");
        public static readonly Phrase Sprinklers = new("Pump and sprinklers", "水泵与喷头");
        public static readonly Phrase SprinklersText = new("A tank and pump feed small sprinklers on every layer, so the soil never dries out.", "水箱和水泵为每层的小喷头供水，土壤不再干涸。");
        public static readonly Phrase FanHeater = new("Fan heater", "暖风机");
        public static readonly Phrase FanHeaterText = new("Keeps the plants warm in cold weather.", "天冷时为植物保暖。");
        public static readonly Phrase HeatedBeds = new("Heated beds", "加热种植床");
        public static readonly Phrase HeatedBedsText = new("Warm copper pipes in every bed and steel panels that keep the heat in.", "每层种植床铺设铜制暖管，背后的铁皮板留住热量。");
        public static readonly Phrase PestLamp = new("Pest lamp", "灭虫灯");
        public static readonly Phrase PestLampText = new("A violet lamp and sticky traps keep pests off the plants.", "紫光灯和粘虫板让害虫远离植物。");
        public static readonly Phrase WeedingArm = new("Weeding arm", "除草机械臂");
        public static readonly Phrase WeedingArmText = new("An arm runs along every bed and pulls the weeds before they grow.", "机械臂沿着每层种植床移动，在杂草长大前清除。");

        public static readonly Phrase Room = new("Plant spaces", "种植格");
        public static readonly Phrase Large = new("Large plants", "大型植物");
        public static readonly Phrase Growth = new("Growth speed", "生长速度");
        public static readonly Phrase Light = new("Light level", "光照");
        public static readonly Phrase Warmth = new("Heat", "供暖");
        public static readonly Phrase Power = new("Power", "用电");
        public static readonly Phrase Dry = new("Dry soil", "缺水");
        public static readonly Phrase PestRisk = new("Pests", "虫害");
        public static readonly Phrase WeedRisk = new("Weeds", "杂草");

        /// <summary>A plain number, the same in every language.</summary>
        public static readonly Phrase Number = new("{0}", "{0}");
        public static readonly Phrase Percent = new("+{0}%", "+{0}%");

        public static readonly Phrase None = new("None", "无");
        public static readonly Phrase Medium = new("Medium", "中");
        public static readonly Phrase Strong = new("Strong", "强");
        public static readonly Phrase Warm = new("Warm", "温暖");
        public static readonly Phrase Hot = new("Hot", "炎热");
        public static readonly Phrase CanHappen = new("Can happen", "可能出现");
        public static readonly Phrase Never = new("Never", "不会");

        /// <summary>Under an upgrade's materials setting when the list can't be used. {0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so this upgrade keeps its default materials.", "这份清单无法读取（{0}），这项升级会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so this upgrade keeps its default materials.", "游戏里没有物品 {0}，这项升级会改用默认材料。");
    }
}
