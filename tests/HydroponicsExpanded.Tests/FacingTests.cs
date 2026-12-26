using System.Numerics;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

// The game's furniture has its front at -Z and the wall behind it at +Z. The model files face +Z, so every model is
// turned half way round, and what hangs on it has to turn the same way or it ends up on the wrong side of the model.
public class FacingTests
{
    private static byte[] Asset(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name));

    private static readonly IReadOnlyDictionary<string, Vector3> StationParts = new[] { "Lights", "Seats_1", "Seats_2", "Seats_4" }.ToDictionary(name => name, _ => Vector3.UnitY);

    private static readonly Model RackFile = Glb.Read(Asset(Rack.Kind.ModelFile), RackParts.Split);

    private static Model Station(string size) => Glb.Read(Asset(size == "Large" ? StationRows.LargeModelFile : StationRows.Stations.Single(kind => kind.Size == size).ModelFile), StationParts);

    private static void Near(Vector3 expected, Vector3 actual) => Assert.True(Vector3.Distance(expected, actual) < 1e-4f, $"expected {expected}, got {actual}");

    [Fact]
    public void AModelTurnsHalfWayRoundItsUprightAxis()
    {
        Near(new Vector3(-0.3f, 1.2f, 0.95f), Facing.Turned(new Vector3(0.3f, 1.2f, -0.95f)));
    }

    // The rack's beds stand against its back and get shallower going up. The first two spaces of each layer are its
    // back row, so once the rack is turned they are on the wall side, behind the front row, still on their own
    // layer's soil.
    [Fact]
    public void TheRacksBackRowOfPlantSpacesEndsUpByTheWall()
    {
        for (var i = 0; i < RackParts.Spots.Count; i++)
        {
            var spot = Facing.Turned(RackParts.Spots[i]);
            var soil = RackFile.Parts.Single(part => part.Name == $"Soil0_{i / Rack.SpacesPerLayer + 1}");
            var points = soil.Meshes.SelectMany(mesh => mesh.Positions).Select(position => Facing.Turned(position + soil.Pivot)).ToList();

            Assert.InRange(spot.X, points.Min(point => point.X), points.Max(point => point.X));
            Assert.InRange(spot.Z, points.Min(point => point.Z), points.Max(point => point.Z));

            if (i % Rack.SpacesPerLayer >= 2) continue;

            var front = Facing.Turned(RackParts.Spots[i + 2]);

            Assert.True(spot.Z > 0f, $"back row space {i} at {spot}");
            Assert.True(spot.Z > front.Z, $"back row space {i} at {spot}, front row space {i + 2} at {front}");
        }
    }

    // The collider is fitted to the box around the turned model. Its back goes against the wall, and the rack still
    // fits the 2 m by 2 m spot it stands in.
    [Fact]
    public void TheRacksColliderTurnsWithItAndStaysInItsSpot()
    {
        var box = RackFile.Bounds();
        var turned = Facing.Turned(box);

        Near(new Vector3(-box.Max.X, box.Min.Y, -box.Max.Z), turned.Min);
        Near(new Vector3(-box.Min.X, box.Max.Y, -box.Min.Z), turned.Max);
        Assert.InRange(turned.Max.Z, 0.9f, 1.05f);
        Assert.InRange(turned.Min.Z, -1.1f, 0f);
        Assert.InRange(turned.Min.X, -1.1f, 0f);
        Assert.InRange(turned.Max.X, 0f, 1.1f);
    }

    // The pump and heater box sits at the right end of each station, towards the back. Turned, it is on the right as
    // you face the station (+X in the game) and on the wall side.
    [Theory]
    [InlineData("Small")]
    [InlineData("Medium")]
    [InlineData("Large")]
    public void TheStationsHeaterBoxIsOnTheRightTowardsTheWall(string size)
    {
        var model = Station(size);
        var gauge = model.Parts.SelectMany(part => part.Meshes.Where(mesh => model.Materials[mesh.Material].Name == "Gauge").SelectMany(mesh => mesh.Positions.Select(position => Facing.Turned(position + part.Pivot)))).ToList();

        Assert.NotEmpty(gauge);
        Assert.True(gauge.Average(point => point.X) > 0.3f, $"gauge at x {gauge.Average(point => point.X)}");
        Assert.True(gauge.Average(point => point.Z) > 0f, $"gauge at z {gauge.Average(point => point.Z)}");
    }
}
