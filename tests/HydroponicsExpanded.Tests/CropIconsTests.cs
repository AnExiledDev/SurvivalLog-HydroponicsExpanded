using System.Linq;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public class CropIconsTests
{
    private const int Tomato = 11, Melon = 22, Mint = 33;

    [Fact]
    public void EveryCropOnTheRackHasOneIconInTheOrderTheyStand()
    {
        var icons = CropIcons.Of(new[] { (Mint, 2, 0b1100), (Melon, 1, 0b1111_0000), (Tomato, 2, 0b11) });

        Assert.Equal(new[] { new CropIcon(Tomato, 2), new CropIcon(Mint, 2), new CropIcon(Melon, 1) }, icons);
    }

    [Fact]
    public void ACropPlantedTwiceIsCountedTogether()
    {
        var icons = CropIcons.Of(new[] { (Mint, 2, 0b11), (Melon, 1, 0b1111_0000), (Mint, 3, 0b1_1100) });

        Assert.Equal(new[] { new CropIcon(Mint, 5), new CropIcon(Melon, 1) }, icons);
    }

    [Fact]
    public void AnEmptyRackHasNoIcons() => Assert.Empty(CropIcons.Of(new[] { (0, 0, 0), (Mint, 0, 0) }));

    // Twelve different small plants is the most a rack can have.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(12)]
    public void IconsAreCenteredAndNeverOverlap(int count)
    {
        const float size = 26, gap = 6;
        var places = CropIcons.SetOut(count, size, gap);

        Assert.Equal(count, places.Count);
        Assert.All(places, place => Assert.True(place.Y <= -size / 2));

        foreach (var line in places.GroupBy(place => place.Y))
        {
            Assert.InRange(line.Count(), 1, CropIcons.PerLine);
            Assert.Equal(0, line.Sum(place => place.X), 3);
        }

        for (var i = 0; i < count; i++)
        for (var j = 0; j < i; j++)
            Assert.True(System.Math.Abs(places[i].X - places[j].X) >= size + gap || System.Math.Abs(places[i].Y - places[j].Y) >= size + gap);
    }
}
