using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class LevelData
{
    public int Id;
    public int StageId;
    public int GameId;
    public int MinimumStepsCount;

    public Vector2Int Red;
    public Vector2Int Blue;
    public Vector2Int Green;

    public Vector2Int RedTarget;
    public Vector2Int BlueTarget;
    public Vector2Int GreenTarget;

    public List<Vector2Int> Mobiles;
    public List<Vector2Int> Statics;

    public LevelData()
    {
        Id = 0;
        MinimumStepsCount = 0;

        Red = new Vector2Int();
        Blue = new Vector2Int();
        Green = new Vector2Int();

        RedTarget = new Vector2Int();
        BlueTarget = new Vector2Int();
        GreenTarget = new Vector2Int();

        Mobiles = null;
        Statics = null;
    }

    public bool IsDoubleGame
    {
        get { return Green == GreenTarget; }
    }
}

