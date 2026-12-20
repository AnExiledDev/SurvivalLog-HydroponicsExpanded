using ExiledToolkit.Kit;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public sealed class TextsTests
{
    // A line with its Chinese missing, or a {0} only one language has, shows the player a broken sentence.
    [Fact]
    public void EveryLineHasBothLanguagesWithTheSameSlots()
    {
        Assert.NotEmpty(TextsCheck.Collect(typeof(Texts)));
        Assert.Empty(TextsCheck.Problems(typeof(Texts)));
    }

    // The package and unpack lines are built from the station's name, so each language has to get its own name.
    [Fact]
    public void APackageAndItsUnpackLinesNameTheStationInEachLanguage()
    {
        var lines = StationRows.Small.Lines.ToDictionary(line => line.Key);

        Assert.Equal("Hydroponic Station (Small) Package", lines["HydroponicsExpanded_Small_Package"].En);
        Assert.Equal("全光谱水培站（小）包裹", lines["HydroponicsExpanded_Small_Package"].Zh);
        Assert.Equal("Unpack Hydroponic Station (Small) Package", lines["HydroponicsExpanded_Small_Unpack"].En);
        Assert.Equal("拆封 全光谱水培站（小）包裹", lines["HydroponicsExpanded_Small_Unpack"].Zh);
        Assert.Equal("Unpacking Hydroponic Station (Small) Package...", lines["HydroponicsExpanded_Small_Unpacking"].En);
        Assert.Equal("拆封 全光谱水培站（小）包裹中…", lines["HydroponicsExpanded_Small_Unpacking"].Zh);
    }

    // The Chinese note on a list that can't be read says what is wrong with it, like the English one.
    [Fact]
    public void AnUnreadableListSaysWhyInEachLanguage()
    {
        var (_, problem) = MaterialList.Choose("20102", StationRows.Small, _ => true, _ => null, Array.Empty<(StationKind, IReadOnlyList<int>, bool)>());

        Assert.Equal("The list cannot be read ('20102' is not written as item id:count), so the station keeps its default materials.", problem!.Reason.En);
        Assert.Equal("这份清单无法读取（「20102」没有写成「物品编号:数量」），水培站会改用默认材料。", problem.Reason.Zh);
    }
}
