using ExiledToolkit;
using ExiledToolkit.Kit;

namespace HydroponicsExpanded.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static partial class Texts
{
    /// <summary>A station's package. {0} is the station's name.</summary>
    public static readonly Phrase Package = new("{0} Package", "{0}包裹");

    /// <summary>A coloured package. {0} is the dye's colour, {1} the station's name.</summary>
    public static readonly Phrase DyedPackage = new("{0} {1} Package", "{0}{1}包裹");

    // The unpack lines of every package, plain or coloured. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    public static class Small
    {
        public static readonly Phrase Name = new("Hydroponic Station (Small)", "全光谱水培站（小）");

        public static readonly Phrase Description = new(
            "A small hydroponic growing station with full-spectrum lighting that can grow one small plant. Crops require no manual care throughout their growth cycle.",
            "使用全光谱灯的小型水培种植站，可种一株小型植物，作物生长全程无需人工照料。");
    }

    public static class Medium
    {
        public static readonly Phrase Name = new("Hydroponic Station (Medium)", "全光谱水培站（中）");

        public static readonly Phrase Description = new(
            "A medium hydroponic growing station with full-spectrum lighting that can grow two small plants or one medium plant. Crops require no manual care throughout their growth cycle. If growing small plants, the entire station must be filled at once.",
            "使用全光谱灯的中型水培种植站，可种两株小型植物或一株中型植物，作物生长全程无需人工照料。若选小型植物，需一次种满整个水培站。");
    }

    /// <summary>The game's eight dye colours, as its coloured packages name them.</summary>
    public static class DyeColours
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so the station keeps its default materials.", "材料清单是空的，水培站会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ItemList"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so the station keeps its default materials.", "这份清单无法读取（{0}），水培站会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so the station keeps its default materials.", "游戏里没有物品 {0}，水培站会改用默认材料。");

        public static readonly Phrase Dye = new(
            "A dye cannot be one of the materials: picking a colour adds one when crafting, so the station keeps its default materials.",
            "染料不能作为材料：制作时选颜色会自动加上一份。水培站会改用默认材料。");

        /// <summary>{0} is what the other recipe makes.</summary>
        public static readonly Phrase RecipeUses = new(
            "The game's {0} recipe takes exactly these materials. Two recipes cannot take the same materials, so this station keeps its default materials.",
            "游戏里{0}的配方用的正是这些材料。两个配方不能用完全相同的材料，这台水培站会改用默认材料。");

        public static readonly Phrase SomeRecipeUses = new(
            "A recipe the game already has takes exactly these materials. Two recipes cannot take the same materials, so this station keeps its default materials.",
            "游戏里已有配方用的正是这些材料。两个配方不能用完全相同的材料，这台水培站会改用默认材料。");

        /// <summary>{0} is the other station.</summary>
        public static readonly Phrase OtherDefault = new(
            "These are the {0}'s default materials, which it keeps in case its own list cannot be used. Two recipes cannot take the same materials, so this station keeps its default materials.",
            "这是{0}的默认材料，要留给它备用。两个配方不能用完全相同的材料，这台水培站会改用默认材料。");

        /// <summary>{0} is the other station.</summary>
        public static readonly Phrase OtherUses = new(
            "The {0} already takes exactly these materials. Two recipes cannot take the same materials, so this station keeps its default materials.",
            "{0}已经用了完全相同的材料。两个配方不能用完全相同的材料，这台水培站会改用默认材料。");
    }

    /// <summary>Mod Manager's notes on a station's Returns setting.</summary>
    public static class ReturnsNotes
    {
        /// <summary>{0} is why, from <see cref="ItemList"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so taking the station down gives back its Return percent share.", "这份清单无法读取（{0}），拆除时改按「Return percent」返还。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so taking the station down gives back its Return percent share.", "游戏里没有物品 {0}，拆除时改按「Return percent」返还。");

        /// <summary>Under a blank Returns. {0} is the Return percent.</summary>
        public static readonly Phrase Blank = new("Follows Return percent: {0}% of the materials.", "按「Return percent」返还材料的 {0}%。");
    }
}
