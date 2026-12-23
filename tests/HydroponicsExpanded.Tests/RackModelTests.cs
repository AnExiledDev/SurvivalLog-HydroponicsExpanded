using System.Numerics;
using ExiledToolkit.Upgrades;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public class RackModelTests
{
    private static readonly Model Model = Glb.Read(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", Rack.Kind.ModelFile)), RackParts.Split);

    private static ModelPart Part(string name) => Model.Parts.Single(part => part.Name == name);

    private static UpgradeLevels With(params (string Track, int Steps)[] tracks) => RackTests.With(tracks);

    // A part the mod can't find by name would never show, or never move, and nothing would say so.
    [Fact]
    public void TheModelHasEveryPartTheModShowsOrMovesAndNoOthers()
    {
        var named = Model.Parts.Select(part => part.Name).ToHashSet();

        Assert.Equal(RackParts.Split.Keys.OrderBy(name => name), named.Where(name => name != Glb.BodyName).OrderBy(name => name));
    }

    // Hiding the weeder has to hide its cart and arm, so they must ride on it.
    [Fact]
    public void ThePartsOfTheWeedingArmRideOnEachOther()
    {
        foreach (var layer in RackParts.Layers)
        {
            Assert.Equal($"Weeder_{layer}", Part(RackParts.Cart + layer).Parent);
            Assert.Equal(RackParts.Cart + layer, Part(RackParts.Arm + layer).Parent);

            foreach (var held in new[] { RackParts.Weed, RackParts.JawA, RackParts.JawB }) Assert.Equal(RackParts.Arm + layer, Part(held + layer).Parent);
        }
    }

    [Fact]
    public void TheTexturedMaterialsBringTheirMetalAndNormalPictures()
    {
        var steel = Model.Materials.Single(material => material.Name == "Steel");

        Assert.NotNull(steel.Image);
        Assert.NotNull(steel.Surface);
        Assert.NotNull(steel.Normals);
        Assert.NotNull(Model.Materials.Single(material => material.Name == RackParts.Nutrient).Glow);
        Assert.All(RackParts.Glowing, name => Assert.NotEqual(Vector3.Zero, Model.Materials.Single(material => material.Name == name).Emissive));
    }

    // The spots are worked out from the rack's measurements. They have to be on the soil of their own layer.
    [Fact]
    public void EveryPlantSpotIsOnTheSoilOfItsLayer()
    {
        for (var i = 0; i < RackParts.Spots.Count; i++)
        {
            var spot = RackParts.Spots[i];
            var soil = Part($"Soil0_{i / Rack.SpacesPerLayer + 1}");
            var points = soil.Meshes.SelectMany(mesh => mesh.Positions).Select(position => position + soil.Pivot).ToList();

            Assert.InRange(spot.X, points.Min(point => point.X), points.Max(point => point.X));
            Assert.InRange(spot.Z, points.Min(point => point.Z), points.Max(point => point.Z));
            Assert.InRange(spot.Y, points.Min(point => point.Y) - 0.05f, points.Max(point => point.Y) + 0.05f);
        }
    }

    [Fact]
    public void TheRackGrowsTallerWithItsLayers()
    {
        var heights = Enumerable.Range(0, 3).Select(steps => RackParts.Height(Model, With((Rack.Layers, steps)))).ToArray();

        Assert.True(heights[0] < heights[1] && heights[1] < heights[2], string.Join(", ", heights));
        Assert.True(RackParts.Height(Model, With((Rack.Layers, 2), (Rack.Lights, 1))) > heights[2]);
    }

    [Fact]
    public void EveryLampHasRoomForACropUnderIt()
    {
        foreach (var layer in RackParts.Layers)
            foreach (var kind in new[] { 1, 2 })
            {
                var lamp = RackParts.Lamp(Model, $"Lamp{kind}_{layer}");

                Assert.NotNull(lamp);
                Assert.True(lamp!.Value.Min.Y - RackParts.Spots[(layer - 1) * Rack.SpacesPerLayer].Y >= RackParts.CropRoom, $"layer {layer}, lamp {kind}: {lamp.Value.Min.Y}");
            }
    }

    [Theory]
    [InlineData(4, 1, 4, 4)]
    [InlineData(1, 4, 12, 4)]
    [InlineData(3, 4, 12, 12)]
    [InlineData(5, 4, 12, 12)]
    [InlineData(2, 0, 12, 2)]
    public void PlantsFillTheSpotsTheyNeed(int plants, int cropSize, int capacity, int spots) => Assert.Equal(spots, RackParts.SpotsUsed(plants, cropSize, capacity));

    [Fact]
    public void OnlyCropsTooTallForTheirLayerShrink()
    {
        Assert.Equal(1f, RackParts.CropScale(0.4f));
        Assert.Equal(RackParts.CropRoom, 1.7f * RackParts.CropScale(1.7f), 3);
    }

    // The jaws may only hold a weed while they are shut, and the arm must be up before it swings aside.
    [Fact]
    public void TheWeedingArmPicksTheWeedUpBeforeItSwingsAside()
    {
        foreach (var layer in RackParts.Layers)
        {
            var held = 0;

            for (var clock = 0f; clock < 42f; clock += 0.05f)
            {
                var pose = RackMotion.Weeder(layer, clock);

                Assert.InRange(pose.Across, -0.46f, 0.57f);
                if (pose.HoldsWeed) held++;
                if (pose.HoldsWeed) Assert.True(pose.Shut > 0.5f);
                if (pose.Swing > 0.01f) Assert.True(pose.Height > RackMotion.ArmRest - 0.02f, $"layer {layer} at {clock}: {pose}");
            }

            Assert.True(held > 0);
        }
    }

    [Fact]
    public void TheSprinklersRunThenRest()
    {
        Assert.Equal(0, RackMotion.SprayFrame(0f));
        Assert.Equal(RackMotion.SprayFrames, Enumerable.Range(0, 60).Select(i => RackMotion.SprayFrame(i * 0.02f)).Distinct().Count());
        Assert.Equal(-1, RackMotion.SprayFrame(10f));
        Assert.Equal(0, RackMotion.SprayFrame(12f));
    }

    [Fact]
    public void OnlyTheFeedStillGlowsWithoutPower() =>
        Assert.Equal(new[] { RackParts.Nutrient }, RackParts.Glowing.Where(name => RackMotion.Glow(name, hasPower: false, 5f) > 0f));

    [Fact]
    public void EveryDrawingOfThePictureIsInTheMod() =>
        Assert.All(RackPicture.Files, file => Assert.True(File.Exists(Path.Combine(Repo.Above("assets", "rack-picture"), file)), file));

    [Fact]
    public void ThePictureShowsWhatTheRackHas()
    {
        var bought = RackPicture.Shown(With());
        var bigger = RackPicture.Shown(With((Rack.Layers, 1), (Rack.Lights, 2)));

        Assert.Contains("Crop_1", bought);
        Assert.DoesNotContain("Crop_2", bought);
        Assert.DoesNotContain("Lamp2_1", bought);
        Assert.Contains("Crop_2", bigger);
        Assert.Contains("Lamp2_2", bigger);
        Assert.DoesNotContain("Lamp2_3", bigger);
    }
}
