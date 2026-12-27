using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public sealed class OldDefaultsTests
{
    private static readonly string NewRack = Rack.Kind.Defaults.Materials;

    [Theory]
    [InlineData("20106:8, 20361:4, 20104:2")]
    [InlineData("20104:2,20106:8,20361:4")]
    [InlineData("20106:5, 20361:4, 20104:2, 20106:3")]
    public void ASavedOldDefaultBecomesTheNewOne(string saved)
    {
        Assert.Equal(NewRack, OldDefaults.Replace(saved, OldDefaults.RackMaterials, NewRack));
    }

    [Theory]
    [InlineData("20106:8, 20361:4, 20104:3")]
    [InlineData("20106:8, 20361:4")]
    [InlineData("20106:6, 20361:3, 20104:2")]
    [InlineData("20102:1")]
    [InlineData("")]
    [InlineData("scrap")]
    public void AListThePlayerChangedStaysAsItIs(string saved)
    {
        Assert.Equal(saved, OldDefaults.Replace(saved, OldDefaults.RackMaterials, NewRack));
    }
}
