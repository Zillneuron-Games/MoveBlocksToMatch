using System.Collections.Generic;
using UnityEngine;

public class GameplayStep
{
    #region Variables

    private SortedDictionary<int, Vector2Int> blocksPositions;

    #endregion Variables

    #region Properties


    #endregion Properties

    #region Constructors

    public GameplayStep(int chainIndex, EDirection direction, SortedDictionary<int, Vector2Int> blocksPositions)
    {
        this.blocksPositions = blocksPositions;
    }

    #endregion Constructors

    #region Methods

    public Vector2 GetPositionById(int id)
    {
        return blocksPositions[id];
    }

    #endregion Methods
}
