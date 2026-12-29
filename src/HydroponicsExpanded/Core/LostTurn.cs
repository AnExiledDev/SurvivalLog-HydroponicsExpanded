using System;
using System.Numerics;

namespace HydroponicsExpanded.Core;

/// <summary>
/// The game saves the turn of a piece's model. When the model is not up yet at that moment it writes no turn at all,
/// and the piece faces the wrong way on every load after that. A placed piece always takes its spot's turn, so the
/// spot has the right one.
/// </summary>
public static class LostTurn
{
    // The game's limit for calling a saved turn no turn (AgentManager.IsSaveRotationIdentity).
    private const float SameTurn = 0.999999f;
    private const float OnTheSpot = 0.05f;

    /// <summary>The turn to load the piece with, or null to load it as it was saved.</summary>
    public static float[]? Fix(float[]? position, float[]? rotation, Vector3 spot, Quaternion spotTurn)
    {
        if (position is not { Length: >= 3 } || rotation is not { Length: >= 4 }) return null;
        if (MathF.Abs(rotation[3]) <= SameTurn || MathF.Abs(spotTurn.W) > SameTurn) return null;
        if (Vector3.Distance(new Vector3(position[0], position[1], position[2]), spot) > OnTheSpot) return null;

        return new[] { spotTurn.X, spotTurn.Y, spotTurn.Z, spotTurn.W };
    }
}
