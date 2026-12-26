using System;
using System.Numerics;

namespace HydroponicsExpanded.Core;

/// <summary>
/// Which way the models face. The model files have their front at +Z, and the game's furniture has its front at -Z,
/// with the wall behind it at +Z. So each model is turned half way round about its upright axis, and everything hung
/// on it (plant spots, lamps, lights, moving parts, the collider) turns with it. The turn is part of the model the
/// game copies for every piece, so pieces already placed turn too when the save loads.
/// </summary>
public static class Facing
{
    /// <summary>How far each model is turned about its upright axis, in degrees.</summary>
    public const float Yaw = 180f;

    private static readonly Quaternion Turn = Quaternion.CreateFromYawPitchRoll(Yaw * MathF.PI / 180f, 0f, 0f);

    /// <summary>Where a point of the model (in Unity's axes, as the model file is read) ends up once the model is turned.</summary>
    public static Vector3 Turned(Vector3 point) => Vector3.Transform(point, Turn);

    /// <summary>The box around the model once it is turned. Its lowest and highest corners swap round, so they are taken afresh.</summary>
    public static (Vector3 Min, Vector3 Max) Turned((Vector3 Min, Vector3 Max) box)
    {
        var (a, b) = (Turned(box.Min), Turned(box.Max));

        return (Vector3.Min(a, b), Vector3.Max(a, b));
    }
}
