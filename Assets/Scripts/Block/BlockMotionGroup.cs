using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Animates every block of one move together: one shared duration, so all blocks
/// land in the same frame, and the group only reports completion when the last one has landed.
/// Driven by the caller each frame with Time.deltaTime, so it respects Time.timeScale.
/// </summary>
public sealed class BlockMotionGroup
{
    private readonly List<ABlock> movingBlocks = new List<ABlock>();
    private BlockMotionSettings settings;
    private float cellSize;
    private float duration;
    private float elapsed;
    private bool isRunning;

    public bool IsRunning
    {
        get { return isRunning; }
    }

    public void Begin(IList<ABlock> blocks, float cellSize, BlockMotionSettings settings)
    {
        Stop();

        this.settings = settings;
        this.cellSize = Mathf.Max(1f, cellSize);

        float longestDistance = 0f;
        // Indexed loop: foreach over IList<T> boxes the enumerator (one allocation per slide).
        for (int i = 0; i < blocks.Count; i++)
        {
            ABlock block = blocks[i];
            float distance = block.BeginMotion();
            if (distance > 0f)
            {
                movingBlocks.Add(block);
                longestDistance = Mathf.Max(longestDistance, distance);
            }
        }

        duration = settings != null ? settings.GetDuration(longestDistance / this.cellSize) : 0f;
        elapsed = 0f;
        isRunning = true;
    }

    /// <summary>Advances the motion. Returns true once every block has landed exactly on its cell.</summary>
    public bool Advance(float deltaTime)
    {
        if (!isRunning)
        {
            return true;
        }

        elapsed += Mathf.Max(0f, deltaTime);
        if (movingBlocks.Count == 0 || duration <= 0f || elapsed >= duration)
        {
            Stop();
            return true;
        }

        float progress = elapsed / duration;
        foreach (ABlock block in movingBlocks)
        {
            block.ApplyMotion(progress, cellSize, settings);
        }

        return false;
    }

    /// <summary>Ends any running motion, snapping every block to its exact final cell, rotation and scale.</summary>
    public void Stop()
    {
        foreach (ABlock block in movingBlocks)
        {
            block.CompleteMotion();
        }

        movingBlocks.Clear();
        isRunning = false;
    }
}
