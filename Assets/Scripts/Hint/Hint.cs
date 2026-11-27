using System.Collections.Generic;
using UnityEngine;

public class Hint
{
    private static readonly Vector2Int[] Directions = new Vector2Int[]
    {
        Direction2D.Up, Direction2D.Down, Direction2D.Left, Direction2D.Right
    };

    // Fallback when the main search hits its limit: weighted A* (f = g + w * h) trades a slightly longer
    // route for a much smaller search. Tried in this order; each gets twice the main search's limit.
    private static readonly int[] FallbackWeights = new int[] { 2, 5, 10 };

    // Ordered by estimated total cost, then insertion order (no hash key: only used by the fallback).
    private static readonly IComparer<State> FallbackComparer = Comparer<State>.Create((a, b) =>
    {
        int cmp = a.EstimatedTotalCost.CompareTo(b.EstimatedTotalCost);
        return cmp != 0 ? cmp : a.Sequence.CompareTo(b.Sequence);
    });

    // Estimated total cost, then state hash, then insertion order. The last key keeps distinct positions
    // that tie on cost and hash in the set (previously one of them was silently dropped, which could hide
    // the only route to the solution, e.g. level 28).
    private static readonly IComparer<State> OpenSetComparer = Comparer<State>.Create((a, b) =>
    {
        int cmp = a.EstimatedTotalCost.CompareTo(b.EstimatedTotalCost);
        if (cmp != 0)
        {
            return cmp;
        }

        cmp = a.GetHashCode().CompareTo(b.GetHashCode());
        return cmp != 0 ? cmp : a.Sequence.CompareTo(b.Sequence);
    });

    private const int EmptyCell = -1;
    private const int StaticCell = 0;

    private readonly int width;
    private readonly int height;
    private readonly Board board;
    private readonly Vector2Int[] pawns;
    private readonly Vector2Int[] blocks;
    private readonly int maxExpandedStates;

    // Scratch buffers reused by every simulated move (cell index = x * height + y).
    private readonly int[] cells;
    private Vector2Int[] positionsByPawn;
    private bool[] pawnPresent;

    public Hint(Board board) : this(board, 0)
    {
    }

    /// <param name="maxExpandedStates">Stop and report no hint after this many expanded states; 0 or less means no limit.</param>
    public Hint(Board board, int maxExpandedStates)
    {
        this.board = board;
        this.width = board.Width;
        this.height = board.Height;
        this.maxExpandedStates = maxExpandedStates;

        pawns = new Vector2Int[board.Pawns.Length];
        for (int i = 0; i < pawns.Length; i++)
        {
            pawns[i] = board.Pawns[i].Position;
        }

        blocks = new Vector2Int[board.Blocks.Length];
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i] = board.Blocks[i].Position;
        }

        cells = new int[width * height];
        positionsByPawn = new Vector2Int[pawns.Length];
        pawnPresent = new bool[pawns.Length];
    }

    /// <summary>
    /// First move of a route to the solution: the regular search first; if that hits its limit, the faster
    /// weighted searches. Returns Direction2D.None when no route is found. Pure C#: safe to run off the main thread.
    /// </summary>
    public Vector2Int GetHint()
    {
        Vector2Int direction = GetAStarHint(out bool limitReached);
        if (!limitReached || maxExpandedStates <= 0)
        {
            return direction;
        }

        for (int i = 0; i < FallbackWeights.Length; i++)
        {
            direction = GetWeightedHint(FallbackWeights[i], maxExpandedStates * 2);
            if (direction != Direction2D.None)
            {
                return direction;
            }
        }

        return Direction2D.None;
    }

    public Vector2Int GetAStarHint()
    {
        return GetAStarHint(out _);
    }

    private Vector2Int GetAStarHint(out bool limitReached)
    {
        limitReached = false;

        var start = new State(0, Heuristic(pawns), pawns, Direction2D.None, null);
        var openSet = new SortedSet<State>(OpenSetComparer);
        var visited = new HashSet<State>();
        int expanded = 0;
        long sequence = 0;

        start.Sequence = sequence++;
        openSet.Add(start);

        while (openSet.Count > 0)
        {
            var current = openSet.Min;
            openSet.Remove(current);

            // The same position can be queued more than once; only the first (cheapest) copy is explored.
            if (visited.Contains(current))
            {
                continue;
            }

            if (IsGoal(current))
            {
                return ReconstructFirstMove(current);
            }

            visited.Add(current);

            expanded++;
            if (maxExpandedStates > 0 && expanded > maxExpandedStates)
            {
                limitReached = true;
                return Direction2D.None; // Search too large for the regular search.
            }

            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int direction = Directions[d];
                var nextBlocks = SimulateMove(current.Pawns, direction);
                var next = new State(current.CostSoFar + 1, current.CostSoFar + 1 + Heuristic(nextBlocks), nextBlocks, direction, current);

                if (visited.Contains(next))
                {
                    continue;
                }

                next.Sequence = sequence++;
                openSet.Add(next);
            }
        }

        return Direction2D.None; // No solution found
    }

    private Vector2Int GetWeightedHint(int weight, int maxStates)
    {
        var start = new State(0, weight * Heuristic(pawns), pawns, Direction2D.None, null);
        var openSet = new SortedSet<State>(FallbackComparer);
        var visited = new HashSet<State>();
        int expanded = 0;
        long sequence = 0;

        start.Sequence = sequence++;
        openSet.Add(start);

        while (openSet.Count > 0)
        {
            var current = openSet.Min;
            openSet.Remove(current);

            if (visited.Contains(current))
            {
                continue;
            }

            if (IsGoal(current))
            {
                return ReconstructFirstMove(current);
            }

            visited.Add(current);

            expanded++;
            if (expanded > maxStates)
            {
                return Direction2D.None;
            }

            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int direction = Directions[d];
                var nextBlocks = SimulateMove(current.Pawns, direction);
                var next = new State(current.CostSoFar + 1, current.CostSoFar + 1 + weight * Heuristic(nextBlocks), nextBlocks, direction, current);

                if (visited.Contains(next))
                {
                    continue;
                }

                next.Sequence = sequence++;
                openSet.Add(next);
            }
        }

        return Direction2D.None;
    }

    private bool IsGoal(State state)
    {
        int matchCount = 0;

        for (int i = 0; i < board.Targets.Length; i++)
        {
            if (board.Targets[i].Position.x == state.Pawns[i].x
             && board.Targets[i].Position.y == state.Pawns[i].y)
            {
                matchCount++;
            }
        }

        return matchCount == board.Targets.Length;
    }

    private Vector2Int ReconstructFirstMove(State state)
    {
        while (state.Parent != null && state.Parent.Parent != null)
        {
            state = state.Parent;
        }

        return state.MoveDirection;
    }

    private int Heuristic(Vector2Int[] blocks)
    {
        int total = 0;
        for (int i = 0; i < board.Targets.Length; i++)
        {
            total += Manhattan(blocks[i], board.Targets[i].Position);
        }
        return total;
    }

    private int Manhattan(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    // Same rules and sweep order as before, on a reused int grid instead of a new Vector3Int grid + LINQ:
    // each pawn moves at most one cell, statics and pawns block, and a pawn placed under a static is dropped.
    private Vector2Int[] SimulateMove(Vector2Int[] movablePawns, Vector2Int direction)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = EmptyCell;
        }

        for (int i = 0; i < movablePawns.Length; i++)
        {
            cells[movablePawns[i].x * height + movablePawns[i].y] = i + 1;
        }

        for (int i = 0; i < blocks.Length; i++)
        {
            cells[blocks[i].x * height + blocks[i].y] = StaticCell;
        }

        int dx = direction.x;
        int dy = direction.y;

        if (Direction2D.Left == direction)
        {
            for (int x = 1; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Move(x, y, dx, dy);
                }
            }
        }
        else if (Direction2D.Right == direction)
        {
            for (int x = width - 2; x >= 0; x--)
            {
                for (int y = 0; y < height; y++)
                {
                    Move(x, y, dx, dy);
                }
            }
        }
        else if (Direction2D.Up == direction)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = height - 2; y >= 0; y--)
                {
                    Move(x, y, dx, dy);
                }
            }
        }
        else if (Direction2D.Down == direction)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 1; y < height; y++)
                {
                    Move(x, y, dx, dy);
                }
            }
        }

        if (positionsByPawn.Length < movablePawns.Length)
        {
            positionsByPawn = new Vector2Int[movablePawns.Length];
            pawnPresent = new bool[movablePawns.Length];
        }

        for (int i = 0; i < movablePawns.Length; i++)
        {
            pawnPresent[i] = false;
        }

        int count = 0;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int z = cells[x * height + y];
                if (z > 0)
                {
                    positionsByPawn[z - 1] = new Vector2Int(x, y);
                    pawnPresent[z - 1] = true;
                    count++;
                }
            }
        }

        // Ordered by pawn index, like the previous OrderBy(z).
        var result = new Vector2Int[count];
        int next = 0;
        for (int i = 0; i < movablePawns.Length; i++)
        {
            if (pawnPresent[i])
            {
                result[next++] = positionsByPawn[i];
            }
        }

        return result;
    }

    private void Move(int x, int y, int dx, int dy)
    {
        int z = cells[x * height + y];

        if (z > 0)
        {
            int nx = x + dx;
            int ny = y + dy;

            if (nx >= 0 && nx < width && ny >= 0 && ny < height && cells[nx * height + ny] < 0)
            {
                cells[x * height + y] = EmptyCell;
                cells[nx * height + ny] = z;
            }
        }
    }
}
