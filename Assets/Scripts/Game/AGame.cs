using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class AGame
{
    #region Events

    public event EventHandler<EventArgs> eventBlocksMatch;
    public event EventHandler<EventArgs> eventFinalTransform;
    public event EventHandler<EventArgs> eventTransitOver;
    public event EventHandler<GameErrorEventArgs> eventError;

    #endregion Events

    #region Variables

    protected int id;
    protected int stepsCounter;
    protected int coinsCounter;

    protected int stepsMinimum;
    protected int playedNumber;

    protected int backStepsCounter;
    protected int backStepsMaximum;

    protected InscriptionBlock inscriptionBlockRed;
    protected InscriptionBlock inscriptionBlockBlue;

    protected TargetBlock targetBlockRed;
    protected TargetBlock targetBlockBlue;

    protected List<MobileBlock> mobileBlocks;
    protected List<StaticBlock> staticBlocks;

    protected Stack<GameplayStep> allMoves;

    protected GameBoardGrid gameBoardGrid;
    protected LevelDataDynamic gameDataDynamic;

    private readonly BlockMotionGroup blockMotion = new BlockMotionGroup();
    private float cellSize;

    #endregion Variables

    #region Properties

    public int Id
    {
        get { return id; }
    }

    public int StepsCount
    {
        get { return stepsCounter; }
    }

    public int CoinsCount
    {
        get { return coinsCounter; }
    }

    public int BestStepsCount
    {
        get { return gameDataDynamic.BestAttempt; }
    }

    public int MinimumStepsCount
    {
        get { return stepsMinimum; }
    }

    public LevelDataDynamic DynamicData
    {
        get
        {
            return gameDataDynamic;
        }
    }

    #endregion Properties

    #region Constructors

    public AGame(GameBoardGrid gameBoardGrid, int id, int stepsBest/*, int coinsBest*/, int stepsMinimum, int playedNumber, InscriptionBlock inscriptionBlockRed, InscriptionBlock inscriptionBlockBlue,
                        TargetBlock targetBlockRed, TargetBlock targetBlockBlue, List<MobileBlock> mobileBlocks, List<StaticBlock> staticBlocks, Stack<GameplayStep> allMoves)
    {
        this.gameBoardGrid = gameBoardGrid;
        this.id = id;
        this.stepsCounter = 0;
        this.coinsCounter = 0;

        this.stepsMinimum = stepsMinimum;
        this.playedNumber = playedNumber;

        this.backStepsCounter = 0;
        this.backStepsMaximum = SettingsManager.Instance.Settings.MaximumSteps;

        this.inscriptionBlockRed = inscriptionBlockRed;
        this.inscriptionBlockBlue = inscriptionBlockBlue;

        this.targetBlockRed = targetBlockRed;
        this.targetBlockBlue = targetBlockBlue;

        this.mobileBlocks = mobileBlocks;
        this.staticBlocks = staticBlocks;

        this.gameDataDynamic = new LevelDataDynamic(id, stepsBest/*, coinsBest*/, playedNumber + 1);

        this.allMoves = allMoves;
    }

    #endregion Constructors

    #region Methods

    public void MoveBlocks(EDirection direction)
    {
        switch (direction)
        {
            case EDirection.Up: MoveUP(); break;
            case EDirection.Down: MoveDOWN(); break;
            case EDirection.Left: MoveLEFT(); break;
            case EDirection.Right: MoveRIGHT(); break;
            case EDirection.None: MoveBACK(); break;
        }
    }

    protected void ThrowFinalTransformEvent()
    {
        EventHandler<EventArgs> tempFinalTransformEvent = eventFinalTransform;

        if (tempFinalTransformEvent != null)
        {
            tempFinalTransformEvent(this, new EventArgs());
        }
    }

    protected void ThrowStonesMatchEvent()
    {
        gameDataDynamic.UpdateBestStep(stepsCounter);
        CalculateCoins();

        EventHandler<EventArgs> tempBlockMatchEvent = eventBlocksMatch;

        if (tempBlockMatchEvent != null)
        {
            tempBlockMatchEvent(this, new EventArgs());
        }

    }

    protected void ThrowTransitOverEvent()
    {
        EventHandler<EventArgs> tempTransformOverEvent = eventTransitOver;

        if (tempTransformOverEvent != null)
        {
            tempTransformOverEvent(this, new EventArgs());
        }

    }

    protected void ThrowErrorEvent(EErrorType errorKey)
    {
        EventHandler<GameErrorEventArgs> tempErrorEvent = eventError;

        if (tempErrorEvent != null)
        {
            tempErrorEvent(this, new GameErrorEventArgs(errorKey));
        }

    }

    protected void CalculateCoins()
    {
        float levelNumber = id;
        float gameMinimalSteps = stepsMinimum;
        float playerSteps = StepsCount;

        if (stepsMinimum > StepsCount)
        {
            //BugReport.Instance.MinimumSteps(id, stepsMinimum, StepsCount);

            gameMinimalSteps = StepsCount;
            playerSteps = stepsMinimum;
        }

        float mainFactorFloat = levelNumber + 3 * gameMinimalSteps - playerSteps;

        coinsCounter = mainFactorFloat > (levelNumber / 2.0f) ? (int)mainFactorFloat : (int)(levelNumber / 2.0f);
    }

    protected abstract void MoveUP();

    protected abstract void MoveDOWN();

    protected abstract void MoveLEFT();

    protected abstract void MoveRIGHT();

    protected abstract void MoveBACK();

    public abstract void PutBlockObjects();

    public abstract void RemoveBlockObjects();

    public abstract void MoveBlockObjects(float deltaTime);

    public abstract Board GetBoardState();

    protected abstract void StartStoneMatchEffects();

    /// <summary>
    /// Animates the given blocks from where they are to their current tiles.
    /// Starts a new slide on the first call of a transit; returns true once every block has landed exactly on its cell.
    /// </summary>
    protected bool AnimateBlocks(List<ABlock> blocks, float deltaTime)
    {
        if (!blockMotion.IsRunning)
        {
            blockMotion.Begin(blocks, GetCellSize(), SettingsManager.Instance.Settings.BlockMotion);
        }

        return blockMotion.Advance(deltaTime);
    }

    /// <summary>Stops any running slide and snaps every block to its cell. Safe to call at any time.</summary>
    public void StopBlockMotion()
    {
        blockMotion.Stop();
    }

    private float GetCellSize()
    {
        if (cellSize <= 0f)
        {
            Tile first = gameBoardGrid[0, 0];
            Tile second = gameBoardGrid[1, 0];
            if (first != null && second != null)
            {
                cellSize = Vector3.Distance(first.AnchoredPosition, second.AnchoredPosition);
            }
        }

        return cellSize;
    }

    #endregion Methods
}