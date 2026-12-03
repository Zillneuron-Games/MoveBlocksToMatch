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

    // Reused on every frame of a slide instead of allocating a new list each frame.
    private readonly List<ABlock> slidingBlocks = new List<ABlock>();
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

    /// <summary>Best completed step count for display; 0 while the level is not completed (including the level 1 int.MaxValue sentinel).</summary>
    public int BestStepsCount
    {
        get { return gameDataDynamic.BestAttempt == int.MaxValue ? 0 : gameDataDynamic.BestAttempt; }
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
            case EDirection.Up: MoveTowards(ETileNeighborSide.Top, EDirection.Up); break;
            case EDirection.Down: MoveTowards(ETileNeighborSide.Bottom, EDirection.Down); break;
            case EDirection.Left: MoveTowards(ETileNeighborSide.Left, EDirection.Left); break;
            case EDirection.Right: MoveTowards(ETileNeighborSide.Right, EDirection.Right); break;
            case EDirection.None: MoveBack(); break;
        }
    }

    /// <summary>
    /// Moves every movable block one tile towards <paramref name="side"/> where that tile is free.
    /// Repeated passes let a block move into a tile another block has just left; each block moves at most once.
    /// </summary>
    private void MoveTowards(ETileNeighborSide side, EDirection direction)
    {
        bool isNewStepDone = false;

        List<ABlock> allMovableBlocks = new List<ABlock>();
        AddMovableBlocks(allMovableBlocks);

        for (int i = 0; i < allMovableBlocks.Count; i++)
        {
            foreach (ABlock block in allMovableBlocks)
            {
                if (!block.IsInTransit)
                {
                    if (block.CurrentTile.GetReferencePoint(side) != null && block.CurrentTile.GetReferencePoint(side).State == ETileState.Empty)
                    {
                        block.CurrentTile.GetReferencePoint(side).SetFull();
                        block.CurrentTile.SetEmpty();
                        block.ChangePoint(block.CurrentTile.GetReferencePoint(side));
                        block.TransitTransform();

                        if (!isNewStepDone)
                        {
                            isNewStepDone = true;
                        }
                    }
                }
            }
        }

        if (isNewStepDone)
        {
            isNewStepDone = false;

            stepsCounter++;

            if (backStepsCounter < backStepsMaximum)
            {
                backStepsCounter++;
            }

            SortedDictionary<int, Vector2Int> allBlocksPositions = new SortedDictionary<int, Vector2Int>();

            foreach (ABlock block in allMovableBlocks)
            {
                block.FinalTransform();

                allBlocksPositions.Add(block.Id, block.CurrentTile.Position);
            }

            GameplayStep nextStep = new GameplayStep(allMoves.Count, direction, allBlocksPositions);

            allMoves.Push(nextStep);

            SoundManager.Instance.PlayMoveSound();
            ThrowFinalTransformEvent();
        }
    }

    private void MoveBack()
    {
        if (backStepsCounter == 0)
        {
            return;
        }

        backStepsCounter--;

        if (allMoves.Count > 1)
        {
            allMoves.Pop();

            GameplayStep prevStep = allMoves.Peek();

            stepsCounter--;

            List<ABlock> allMovableBlocks = new List<ABlock>();
            AddMovableBlocks(allMovableBlocks);

            // Two passes: free every tile first, then occupy the restored ones. Freeing and occupying block by block
            // emptied a tile another block had just been restored onto (e.g. undoing a chain where red led blue),
            // leaving a block on an "empty" tile that a later move could slide a second block onto.
            foreach (ABlock block in allMovableBlocks)
            {
                block.CurrentTile.SetEmpty();
            }

            foreach (ABlock block in allMovableBlocks)
            {
                Vector2 blockPosition = prevStep.GetPositionById(block.Id);
                Tile tile = gameBoardGrid[(int)blockPosition.x, (int)blockPosition.y];

                block.ChangePoint(tile);
                block.CurrentTile.SetFull();
            }
        }

        SoundManager.Instance.PlayMoveSound();
        ThrowFinalTransformEvent();
    }

    public void PutBlockObjects()
    {
        List<ABlock> allBlocks = new List<ABlock>();
        AddAllBlocks(allBlocks);

        foreach (ABlock block in allBlocks)
        {
            block.AnchoredPosition = block.CurrentTile.AnchoredPosition;
            block.Show();
        }
    }

    public void RemoveBlockObjects()
    {
        List<ABlock> allBlocks = new List<ABlock>();
        AddAllBlocks(allBlocks);

        foreach (ABlock block in allBlocks)
        {
            block.Hide();
        }
    }

    public void MoveBlockObjects(float deltaTime)
    {
        List<ABlock> allBlocks = slidingBlocks;
        allBlocks.Clear();
        AddMovableBlocks(allBlocks);

        // Paper-like slide; the move counts as finished only when the last block has landed exactly on its cell.
        if (!AnimateBlocks(allBlocks, deltaTime))
        {
            return;
        }

        ThrowTransitOverEvent();

        if (AreInscriptionsOnTargets())
        {
            SoundManager.Instance.StopMoveSound();

            StartStoneMatchEffects();
            ThrowStonesMatchEvent();

            return;
        }

        if (stepsCounter > SettingsManager.Instance.Settings.MaximumSteps)
        {
            ThrowErrorEvent(EErrorType.StepsCount);
        }

        CheckLevelSpecificErrors();
    }

    /// <summary>Colored blocks, then grey (mobile) blocks: the order moves are resolved in.</summary>
    private void AddMovableBlocks(List<ABlock> blocks)
    {
        AddInscriptionBlocks(blocks);

        if (mobileBlocks != null && mobileBlocks.Count > 0)
        {
            foreach (MobileBlock block in mobileBlocks)
            {
                blocks.Add(block);
            }
        }
    }

    private void AddAllBlocks(List<ABlock> blocks)
    {
        AddInscriptionBlocks(blocks);
        AddTargetBlocks(blocks);

        if (mobileBlocks != null && mobileBlocks.Count > 0)
        {
            foreach (MobileBlock block in mobileBlocks)
            {
                blocks.Add(block);
            }
        }

        if (staticBlocks != null && staticBlocks.Count > 0)
        {
            foreach (StaticBlock block in staticBlocks)
            {
                blocks.Add(block);
            }
        }
    }

    protected void ThrowFinalTransformEvent()
    {
        EventHandler<EventArgs> tempFinalTransformEvent = eventFinalTransform;

        if (tempFinalTransformEvent != null)
        {
            tempFinalTransformEvent(this, EventArgs.Empty);
        }
    }

    protected void ThrowStonesMatchEvent()
    {
        gameDataDynamic.UpdateBestStep(stepsCounter);

        EventHandler<EventArgs> tempBlockMatchEvent = eventBlocksMatch;

        if (tempBlockMatchEvent != null)
        {
            tempBlockMatchEvent(this, EventArgs.Empty);
        }

    }

    protected void ThrowTransitOverEvent()
    {
        EventHandler<EventArgs> tempTransformOverEvent = eventTransitOver;

        if (tempTransformOverEvent != null)
        {
            tempTransformOverEvent(this, EventArgs.Empty);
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

    /// <summary>Adds the colored (inscription) blocks, red first.</summary>
    protected abstract void AddInscriptionBlocks(List<ABlock> blocks);

    /// <summary>Adds the target blocks in the same color order as the inscriptions.</summary>
    protected abstract void AddTargetBlocks(List<ABlock> blocks);

    protected abstract bool AreInscriptionsOnTargets();

    /// <summary>Extra end-of-move checks for particular levels; none by default.</summary>
    protected virtual void CheckLevelSpecificErrors()
    {
    }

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