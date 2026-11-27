using System;
using UnityEngine;

/// <summary>
/// Tunables for the "paper sliding on a table" block motion.
/// Distances are in cells, so the feel stays the same if the board is resized.
/// </summary>
[Serializable]
public sealed class BlockMotionSettings
{
    [Header("Timing")]
    [SerializeField, Min(0.01f), Tooltip("Seconds per cell travelled (before clamping).")]
    private float durationPerCell = 0.2f;

    [SerializeField, Min(0.01f), Tooltip("Shortest a move may take, in seconds.")]
    private float minDuration = 0.16f;

    [SerializeField, Min(0.01f), Tooltip("Longest a move may take, in seconds.")]
    private float maxDuration = 0.36f;

    [Header("Glide and landing")]
    [SerializeField, Tooltip("Easing of the glide, 0..1 in both axes. Ease-in-out by default.")]
    private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [SerializeField, Range(0f, 0.2f), Tooltip("How far past the target cell the block slides before settling back, in cells.")]
    private float overshoot = 0.03f;

    [SerializeField, Range(0f, 0.6f), Tooltip("Part of the move spent settling back from the overshoot.")]
    private float settleFraction = 0.3f;

    [Header("Paper lift")]
    [SerializeField, Tooltip("Lift amount over the whole move, 0..1. Must start and end at 0.")]
    private AnimationCurve liftCurve = CreateDefaultLiftCurve();

    [SerializeField, Range(0f, 0.15f), Tooltip("Extra scale at the top of the lift (0.04 = 4%).")]
    private float liftScale = 0.04f;

    [SerializeField, Range(0f, 0.2f), Tooltip("Upward screen offset at the top of the lift, in cells. 0 keeps it purely top-down.")]
    private float liftHeight = 0f;

    [SerializeField, Min(0f), Tooltip("How much further the shadow drops at the top of the lift, in pixels.")]
    private float shadowDrop = 6f;

    [SerializeField, Range(0f, 1f), Tooltip("How much the shadow fades at the top of the lift (0.25 = 25% fainter).")]
    private float shadowFade = 0.25f;

    [Header("Tilt")]
    [SerializeField, Range(0f, 10f), Tooltip("Peak tilt in degrees while gliding. Returns to 0 on landing.")]
    private float tiltAngle = 3f;

    [SerializeField, Range(0f, 5f), Tooltip("Small counter-wobble in degrees while settling. 0 disables it.")]
    private float wobbleAngle = 0.8f;

    public float DurationPerCell
    {
        get { return durationPerCell; }
    }

    public float MinDuration
    {
        get { return minDuration; }
    }

    public float MaxDuration
    {
        get { return Mathf.Max(minDuration, maxDuration); }
    }

    public AnimationCurve MovementCurve
    {
        get { return movementCurve; }
    }

    public float Overshoot
    {
        get { return overshoot; }
    }

    public float SettleFraction
    {
        get { return settleFraction; }
    }

    public AnimationCurve LiftCurve
    {
        get { return liftCurve; }
    }

    public float LiftScale
    {
        get { return liftScale; }
    }

    public float LiftHeight
    {
        get { return liftHeight; }
    }

    public float ShadowDrop
    {
        get { return shadowDrop; }
    }

    public float ShadowFade
    {
        get { return shadowFade; }
    }

    public float TiltAngle
    {
        get { return tiltAngle; }
    }

    public float WobbleAngle
    {
        get { return wobbleAngle; }
    }

    public float GetDuration(float distanceInCells)
    {
        if (distanceInCells <= 0f)
        {
            return 0f;
        }

        return Mathf.Clamp(distanceInCells * durationPerCell, minDuration, MaxDuration);
    }

    private static AnimationCurve CreateDefaultLiftCurve()
    {
        // Rises quickly, peaks just before the middle of the glide, and is back down before the settle ends.
        return new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 3f),
            new Keyframe(0.35f, 1f, 0f, 0f),
            new Keyframe(0.85f, 0f, -1.5f, 0f),
            new Keyframe(1f, 0f, 0f, 0f));
    }
}
