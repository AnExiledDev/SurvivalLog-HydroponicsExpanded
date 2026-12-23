using System;
using System.Collections.Generic;

namespace HydroponicsExpanded.Core;

/// <summary>
/// Where the weeding arm is at one moment: how far its cart is from the middle, how high the arm hangs, how far it has
/// turned aside (0 over the bed, 1 clear of it), how far the jaws are shut, and whether they hold a weed.
/// </summary>
public readonly record struct WeederPose(float Across, float Height, float Swing, float Shut, bool HoldsWeed);

/// <summary>How the Grow Rack's parts move while it has power.</summary>
public static class RackMotion
{
    public const int SprayFrames = 6;

    /// <summary>Degrees a second.</summary>
    public const float FanSpeed = 11f * Degrees;
    public const float PumpSpeed = -7f * Degrees;
    public const float MixerSpeed = -5f * Degrees;

    /// <summary>How far the feed in the glass column climbs in a second, as a share of its picture.</summary>
    public const float NutrientSpeed = -0.1f;

    /// <summary>The arm's height over its cart at rest.</summary>
    public const float ArmRest = 0.47f;

    private const float Degrees = 180f / (float)Math.PI;
    private const float FramesPerSecond = 14f;
    private const float SprayEvery = 12f;
    private const float SprayFor = 9f;
    private const float Round = 7f;

    // The arms on the three layers start at different points of their round, so they don't move together.
    private static readonly float[] Offsets = { 2.95f, 11.4f, 4.45f };
    private static readonly float[][] Stops = { new[] { -0.45f, 0.05f, 0.56f }, new[] { -0.45f, 0.05f, 0.56f }, new[] { 0f, 0.56f } };

    /// <summary>The drops to show, or -1 while the sprinklers rest.</summary>
    public static int SprayFrame(float clock) => clock % SprayEvery < SprayFor ? (int)(clock * FramesPerSecond) % SprayFrames : -1;

    /// <summary>The weeding arm on a layer, 1 at the bottom.</summary>
    public static WeederPose Weeder(int layer, float clock)
    {
        var stops = Stops[layer - 1];
        var at = clock + Offsets[layer - 1];
        var round = (int)(at / Round) % stops.Length;
        var time = at % Round;
        var last = stops[(round + stops.Length - 1) % stops.Length];

        return new WeederPose(
            Across: last + (stops[round] - last) * Ease(0f, 1.6f),
            Height: ArmRest - 0.23f * (Ease(2.5f, 3.1f) - Ease(3.5f, 4.1f)),
            Swing: 1f - Ease(1.7f, 2.5f) + Ease(4.1f, 4.9f),
            Shut: Ease(3.1f, 3.4f) - Ease(5f, 5.3f),
            HoldsWeed: time > 3.3f && time < 5.1f);

        float Ease(float from, float to)
        {
            var t = Math.Clamp((time - from) / (to - from), 0f, 1f);

            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>How far each jaw is open, in degrees.</summary>
    public static float JawAngle(float shut) => (0.5f - 0.42f * shut) * Degrees;

    /// <summary>How bright a lit part is, against what the model file gives it.</summary>
    public static float Glow(string material, bool hasPower, float time) => material switch
    {
        RackParts.Nutrient => hasPower ? 0.18f / 0.16f : 0.06f / 0.16f,
        _ when !hasPower => 0f,
        RackParts.Heat => (1.6f + 0.3f * MathF.Sin(2.2f * time)) / 1.8f,
        // The pest lamp flares up when something flies into it.
        RackParts.PestLight => (MathF.Sin(47f * time) * MathF.Sin(3.1f * time) > 0.86f ? 4f : 2f) / 2.2f,
        _ => 1f,
    };

    /// <summary>The materials whose glow changes while the power is on.</summary>
    public static readonly IReadOnlyList<string> Pulsing = new[] { RackParts.Heat, RackParts.PestLight };
}
