using System.Numerics;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

// A planter saved before its model was up is written with no turn at all, and it loads facing the wrong way from then
// on. Its spot still knows which way it should face.
public class LostTurnTests
{
    private static readonly Vector3 Spot = new(4f, 0f, -2.5f);
    private static readonly Quaternion SpotTurn = Quaternion.CreateFromYawPitchRoll(MathF.PI / 2f, 0f, 0f);
    private static readonly float[] At = { 4f, 0f, -2.5f };
    private static readonly float[] NoTurn = { 0f, 0f, 0f, 1f };

    private static void IsSpotTurn(float[]? turn)
    {
        Assert.NotNull(turn);
        Assert.Equal(new[] { SpotTurn.X, SpotTurn.Y, SpotTurn.Z, SpotTurn.W }, turn);
    }

    [Fact]
    public void APlanterSavedWithNoTurnTakesItsSpotsTurn() => IsSpotTurn(LostTurn.Fix(At, NoTurn, Spot, SpotTurn));

    // The same turn, written with every number negated.
    [Fact]
    public void NoTurnCountsWhicheverSignItIsWrittenWith() => IsSpotTurn(LostTurn.Fix(At, new[] { 0f, 0f, 0f, -1f }, Spot, SpotTurn));

    [Fact]
    public void APlanterWithATurnKeepsIt()
    {
        var other = Quaternion.CreateFromYawPitchRoll(MathF.PI, 0f, 0f);

        Assert.Null(LostTurn.Fix(At, new[] { other.X, other.Y, other.Z, other.W }, Spot, SpotTurn));
    }

    [Fact]
    public void ASpotWithNoTurnOfItsOwnChangesNothing() => Assert.Null(LostTurn.Fix(At, NoTurn, Spot, Quaternion.Identity));

    // Another mod can move a spot, and puts it in place later than this. The spot's turn as it is now may be the wrong one.
    [Fact]
    public void APlanterThatIsNotOnTheSpotIsLeftAlone() => Assert.Null(LostTurn.Fix(new[] { 4f, 0f, -1.5f }, NoTurn, Spot, SpotTurn));

    // With nothing saved the game leaves the model as it was placed.
    [Fact]
    public void ASaveWithoutAPlaceOrATurnIsLeftAlone()
    {
        Assert.Null(LostTurn.Fix(null, NoTurn, Spot, SpotTurn));
        Assert.Null(LostTurn.Fix(At, null, Spot, SpotTurn));
        Assert.Null(LostTurn.Fix(At, Array.Empty<float>(), Spot, SpotTurn));
    }
}
