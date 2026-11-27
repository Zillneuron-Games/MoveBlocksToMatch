
public class State
{
    public Vector2Int[] Pawns;
    public int CostSoFar; // g
    public int EstimatedTotalCost; // f = g + h
    public State Parent;
    public Vector2Int MoveDirection;

    // Insertion order in the solver's open set; breaks ties between distinct positions.
    public long Sequence;

    // The hash is read on every comparison in the solver's sorted open set, so it is computed once.
    // Pawns is never modified after a State is created.
    private int hash;
    private bool hashComputed;

    public State(int cost, int estimated, Vector2Int[] pawns, Vector2Int moveDir, State parent)
    {
        Pawns = pawns;
        CostSoFar = cost;
        EstimatedTotalCost = estimated;
        Parent = parent;
        MoveDirection = moveDir;
    }

    public override bool Equals(object obj)
    {
        if (obj is not State other)
        {
            return false;
        }

        // Both null?
        if (Pawns == null && other.Pawns == null)
        {
            return true;
        }

        // One null?
        if (Pawns == null || other.Pawns == null)
        {
            return false;
        }

        // Compare array content (same result as SequenceEqual, without boxing).
        if (Pawns.Length != other.Pawns.Length)
        {
            return false;
        }

        for (int i = 0; i < Pawns.Length; i++)
        {
            if (!Pawns[i].Equals(other.Pawns[i]))
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        if (Pawns == null)
        {
            return 0;
        }

        if (!hashComputed)
        {
            // Combine hash codes of all points
            unchecked
            {
                int value = 17;
                foreach (var block in Pawns)
                {
                    value = value * 31 + block.GetHashCode();
                }
                hash = value;
            }

            hashComputed = true;
        }

        return hash;
    }
}
