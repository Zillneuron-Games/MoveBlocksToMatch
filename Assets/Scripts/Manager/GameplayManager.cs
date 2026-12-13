using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.UILayout;

public class GameplayManager : MonoBehaviour, ITileObjectProvider
{
    #region Events

    public event Action onStartingLevel;
    public event Action<int, int> onStartGame;
    public event Action<int> onStepsUpdate;
    public event Action onBoardMoveAccepted;
    public event Action<EDirection> onShowHint;
    public event Action onShowSettings;
    public event Action<int, int> onShowMenu;
    public event Action<EErrorType> onShowError;
    public event Action<int, int, int, bool> onWinGame;
    public event Action onEndGame;
    public event Action onQuitGame;

    #endregion Events

    #region Variables

    private int nextLevelId;
    private int levelsCount;
    private bool hintUsed;

    // Changes on every move, undo and new game; a hint computed for an older board is discarded.
    private int boardVersion;
    private Task<Vector2Int> hintSearch;
    private EErrorType lastError;

    #region Inspector

    public GameObject inscriptionRed;
    public GameObject inscriptionBlue;
    public GameObject inscriptionYellow;

    public GameObject targetRed;
    public GameObject targetBlue;
    public GameObject targetYellow;

    public GameObject[] mobileBlocks;
    public GameObject[] staticBlocks;

    public GameObjectRow[] gridBlocks;

    #endregion Inspector

    private EGameplayState gameplayState;
    private LevelStartData gameStartData;
    private GameBoardGrid gameBoardGrid;
    private bool levelOneGuidanceMatches;

    private AGame currentGame;

    internal int CurrentLevelId => currentGame?.Id ?? 0;
    internal bool LevelOneGuidanceMatches => levelOneGuidanceMatches;

    internal bool TryGetSettledLevelOneBoard(out int version, out int steps, out Vector2Int red, out Vector2Int blue)
    {
        version = boardVersion;
        steps = 0;
        red = blue = default;
        if (gameplayState != EGameplayState.Gameplay || CurrentLevelId != 1)
        {
            return false;
        }

        steps = currentGame.StepsCount;
        Pawn[] pawns = currentGame.GetBoardState().Pawns;
        red = pawns[0].Position;
        blue = pawns[1].Position;
        return true;
    }

    #endregion Variables

    private void Awake()
    {
        gameplayState = EGameplayState.Start;
    }

    private void Start()
    {
        InputManager.Instance.eventInput -= HandleInputEvent;
        InputManager.Instance.eventInput += HandleInputEvent;

        levelsCount = SettingsManager.Instance.Settings.LevelsCount;
        ViewContext.Instance.Construct();
    }

    private void Update()
    {
        switch (gameplayState)
        {
            case EGameplayState.Gameplay: UpdateGame(); break;
            case EGameplayState.Transit: UpdateTransit(); break;
            case EGameplayState.Pause: UpdatePause(); break;
        }
    }

    private void OnDestroy()
    {
        InputManager.Instance.eventInput -= HandleInputEvent;
    }

    public void StartGame()
    {
        StartCoroutine(LoadScene());
    }
    
    public void SetNextLevel(int levelId)
    {
        nextLevelId = levelId;
    }

    public void CancelHintSearch()
    {
        // A search already running on a worker can finish, but only the current request can publish a hint.
        hintSearch = null;
    }

    private IEnumerator LoadScene()
    {
        gameStartData = LevelStartData.CreateInstance(nextLevelId);

        gameBoardGrid = new GameBoardGrid(7, 5, this);

        CreateGame(gameStartData.NextToLoadGame);

        yield return new WaitForEndOfFrame();

        InputManager.Instance.Enable();
    }

    private void ChangeGameplayState(EGameplayState gameplayState)
    {
        this.gameplayState = gameplayState;

        switch (gameplayState)
        {
            case EGameplayState.Gameplay:; break;
            case EGameplayState.Pause:;break;
            case EGameplayState.End: ; break;
            case EGameplayState.Error: ; break;
            case EGameplayState.Win: ; break;
            case EGameplayState.Transit: ; break;
        }
    }

    private void CreateGame(int gameId)
    {
        // A win schedules EndGame after the results delay; a Restart/Next inside that delay
        // must not let it fire on the new level (it would switch the new level to End).
        CancelInvoke(nameof(EndGame));
        boardVersion++;
        CancelHintSearch();
        hintUsed = true;
        onStartingLevel?.Invoke();

        if (currentGame != null)
        {
            DestroyGame();
            gameBoardGrid.Clear();
        }

        HideAllElements();

        LevelData gameData = gameStartData.GetGameData(gameId);
        levelOneGuidanceMatches = gameId == 1 && LevelOneGuidance.MatchesLayout(gameData);

        LevelDataDynamic gameDataDynamic = gameStartData.GetGameDataDynamic(gameId);

        if (gameData.IsDoubleGame)
        {
            int indexCounter = 1;

            SortedDictionary<int, Vector2Int> allBlocksPositions = new SortedDictionary<int, Vector2Int>();

            InscriptionBlock inscriptionBlockRed = new InscriptionBlock(indexCounter, inscriptionRed, gameBoardGrid[(int)gameData.Red.x, (int)gameData.Red.y]);
            allBlocksPositions.Add(indexCounter, gameData.Red);
            indexCounter++;

            InscriptionBlock inscriptionBlockBlue = new InscriptionBlock(indexCounter, inscriptionBlue, gameBoardGrid[(int)gameData.Blue.x, (int)gameData.Blue.y]);
            allBlocksPositions.Add(indexCounter, gameData.Blue);
            indexCounter++;

            TargetBlock targetBlockRed = new TargetBlock(indexCounter, targetRed, gameBoardGrid[(int)gameData.RedTarget.x, (int)gameData.RedTarget.y]);
            indexCounter++;

            TargetBlock targetBlockBlue = new TargetBlock(indexCounter, targetBlue, gameBoardGrid[(int)gameData.BlueTarget.x, (int)gameData.BlueTarget.y]);
            indexCounter++;

            List<MobileBlock> mobileBlocks = null;

            if (gameData.Mobiles != null && gameData.Mobiles.Count > 0)
            {
                mobileBlocks = new List<MobileBlock>();

                int mobileBlocksIndexCounter = 0;

                foreach (Vector2Int pos in gameData.Mobiles)
                {
                    MobileBlock tempBlock = new MobileBlock(indexCounter, this.mobileBlocks[mobileBlocksIndexCounter], gameBoardGrid[(int)pos.x, (int)pos.y]);
                    mobileBlocks.Add(tempBlock);
                    allBlocksPositions.Add(indexCounter, pos);
                    indexCounter++;
                    mobileBlocksIndexCounter++;
                }
            }

            List<StaticBlock> staticBlocks = null;

            if (gameData.Statics != null && gameData.Statics.Count > 0)
            {
                staticBlocks = new List<StaticBlock>();

                int staticBlocksIndexCounter = 0;

                foreach (Vector2 pos in gameData.Statics)
                {
                    StaticBlock tempBlock = new StaticBlock(indexCounter, this.staticBlocks[staticBlocksIndexCounter], gameBoardGrid[(int)pos.x, (int)pos.y]);
                    staticBlocks.Add(tempBlock);
                    indexCounter++;
                    staticBlocksIndexCounter++;
                }
            }

            Stack<GameplayStep> allStepsContainer = new Stack<GameplayStep>();
            allStepsContainer.Push(new GameplayStep(0, EDirection.None, allBlocksPositions));

            currentGame = new DoubleGame(gameBoardGrid, gameData.Id, gameDataDynamic.BestAttempt/*, gameDataDynamic.BestCoins*/, gameData.MinimumStepsCount, gameDataDynamic.NumberOfGamesPlayed, inscriptionBlockRed, inscriptionBlockBlue, targetBlockRed, targetBlockBlue, mobileBlocks, staticBlocks, allStepsContainer);
        }
        else
        {
            int indexCounter = 1;

            SortedDictionary<int, Vector2Int> allBlocksPositions = new SortedDictionary<int, Vector2Int>();

            InscriptionBlock inscriptionBlockRed = new InscriptionBlock(indexCounter, inscriptionRed, gameBoardGrid[(int)gameData.Red.x, (int)gameData.Red.y]);
            allBlocksPositions.Add(indexCounter, gameData.Red);
            indexCounter++;

            InscriptionBlock inscriptionBlockBlue = new InscriptionBlock(indexCounter, inscriptionBlue, gameBoardGrid[(int)gameData.Blue.x, (int)gameData.Blue.y]);
            allBlocksPositions.Add(indexCounter, gameData.Blue);
            indexCounter++;

            InscriptionBlock inscriptionBlockGreen = new InscriptionBlock(indexCounter, inscriptionYellow, gameBoardGrid[(int)gameData.Green.x, (int)gameData.Green.y]);
            allBlocksPositions.Add(indexCounter, gameData.Green);
            indexCounter++;

            TargetBlock targetBlockRed = new TargetBlock(indexCounter, targetRed, gameBoardGrid[(int)gameData.RedTarget.x, (int)gameData.RedTarget.y]);
            indexCounter++;

            TargetBlock targetBlockBlue = new TargetBlock(indexCounter, targetBlue, gameBoardGrid[(int)gameData.BlueTarget.x, (int)gameData.BlueTarget.y]);
            indexCounter++;

            TargetBlock targetBlockGreen = new TargetBlock(indexCounter, targetYellow, gameBoardGrid[(int)gameData.GreenTarget.x, (int)gameData.GreenTarget.y]);
            indexCounter++;

            List<MobileBlock> mobileBlocks = null;

            if (gameData.Mobiles != null && gameData.Mobiles.Count > 0)
            {
                mobileBlocks = new List<MobileBlock>();

                int mobileBlocksIndexCounter = 0;

                foreach (Vector2Int pos in gameData.Mobiles)
                {
                    MobileBlock tempBlock = new MobileBlock(indexCounter, this.mobileBlocks[mobileBlocksIndexCounter], gameBoardGrid[(int)pos.x, (int)pos.y]);
                    mobileBlocks.Add(tempBlock);
                    allBlocksPositions.Add(indexCounter, pos);
                    indexCounter++;
                    mobileBlocksIndexCounter++;
                }
            }

            List<StaticBlock> staticBlocks = null;

            if (gameData.Statics != null && gameData.Statics.Count > 0)
            {
                staticBlocks = new List<StaticBlock>();

                int staticBlocksIndexCounter = 0;

                foreach (Vector2 pos in gameData.Statics)
                {
                    StaticBlock tempBlock = new StaticBlock(indexCounter, this.staticBlocks[staticBlocksIndexCounter], gameBoardGrid[(int)pos.x, (int)pos.y]);
                    staticBlocks.Add(tempBlock);
                    indexCounter++;
                    staticBlocksIndexCounter++;
                }
            }

            Stack<GameplayStep> allStepsContainer = new Stack<GameplayStep>();
            allStepsContainer.Push(new GameplayStep(0, EDirection.None, allBlocksPositions));

            currentGame = new TripleGame(gameBoardGrid, gameData.Id, gameDataDynamic.BestAttempt/*, gameDataDynamic.BestCoins*/, gameData.MinimumStepsCount, gameDataDynamic.NumberOfGamesPlayed, inscriptionBlockRed, inscriptionBlockBlue, inscriptionBlockGreen, targetBlockRed, targetBlockBlue, targetBlockGreen, mobileBlocks, staticBlocks, allStepsContainer);
        }

        currentGame.PutBlockObjects();

        currentGame.eventFinalTransform += HandleFinalTransform;
        currentGame.eventBlocksMatch += HandleBlocksMatch;
        currentGame.eventTransitOver += HandleTransitOver;
        currentGame.eventError += HandleError;

        OnStartGame();
        ChangeGameplayState(EGameplayState.Gameplay);
    }

    private void DestroyGame()
    {
        // A restart can arrive mid-slide: finish it instantly so no block keeps a lifted pose or moves afterwards.
        currentGame.StopBlockMotion();
        currentGame.RemoveBlockObjects();

        currentGame.eventFinalTransform -= HandleFinalTransform;
        currentGame.eventBlocksMatch -= HandleBlocksMatch;
        currentGame.eventTransitOver -= HandleTransitOver;
        currentGame.eventError -= HandleError;

        currentGame = null;
    }

    private void EndGame()
    {
        OnEndGame();
        ChangeGameplayState(EGameplayState.End);
    }

    #region Update methods

    private void UpdateGame()
    {

    }

    private void UpdateTransit()
    {
        currentGame.MoveBlockObjects(Time.deltaTime);
    }

    private void UpdatePause()
    {

    }

    #endregion Update methods

    #region Handlers

    private void HandleInputEvent(object sender, InputEventArgs args)
    {
        if (gameplayState == EGameplayState.Transit)
        {
            return;
        }

        switch (args.InputEvent)
        {
            case EInputEvent.Up:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    currentGame.MoveBlocks(EDirection.Left);
                    args.Handled = true;
                }
                break;

            case EInputEvent.Down:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    currentGame.MoveBlocks(EDirection.Right);
                    args.Handled = true;
                }
                break;

            case EInputEvent.Left:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    currentGame.MoveBlocks(EDirection.Down);
                    args.Handled = true;
                }
                break;

            case EInputEvent.Right:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    currentGame.MoveBlocks(EDirection.Up);
                    args.Handled = true;
                }
                break;

            case EInputEvent.Back:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    currentGame.MoveBlocks(EDirection.None);
                }
                break;

            case EInputEvent.Escape:
                switch (gameplayState)
                {
                    case EGameplayState.Gameplay: currentGame.MoveBlocks(EDirection.None); break;
                    case EGameplayState.Pause: OnStartGame(); ChangeGameplayState(EGameplayState.Gameplay); break;
                    case EGameplayState.End: HandleMenuButtonClick(); break;
                }
                break;

            case EInputEvent.Hint:
                HandleHintButtonClick();
                break;

            // Each shortcut only acts in the state where its on-screen button exists
            // (keyboard M/N/G could otherwise open menus over dialogs or skip to a locked level).
            case EInputEvent.Menu:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    HandleMenuButtonClick();
                }
                break;

            case EInputEvent.Next:
                if (gameplayState == EGameplayState.Win || gameplayState == EGameplayState.End)
                {
                    HandleNextButtonClick();
                }
                break;

            case EInputEvent.Settings:
                if (gameplayState == EGameplayState.Gameplay)
                {
                    HandleSettingsButtonClick();
                }
                break;

            case EInputEvent.Play:
                if (gameplayState == EGameplayState.Pause)
                {
                    HandlePlayButtonClick();
                }
                break;

            case EInputEvent.Reload:
                HandleReloadButtonClick();
                break;
            case EInputEvent.Quit:
                HandleQuitClick();
                break;

        }
    }

    private void HandleFinalTransform(object sender, EventArgs args)
    {
        boardVersion++;
        ChangeGameplayState(EGameplayState.Transit);
        onBoardMoveAccepted?.Invoke();
    }

    private void HandleTransitOver(object sender, EventArgs args)
    {
        hintUsed = true;
        OnStepsUpdate();
        ChangeGameplayState(EGameplayState.Gameplay);
    }

    private void HandleBlocksMatch(object sender, EventArgs args)
    {
        CancelHintSearch();
        OnWinGame();

        ChangeGameplayState(EGameplayState.Win);

        gameStartData.UpdateDynamicData(currentGame.DynamicData);

        Invoke(nameof(EndGame), SettingsManager.Instance.Settings.ResultsDelay);
    }

    private void HandleError(object sender, GameErrorEventArgs args)
    {
        lastError = args.ErrorType;

        OnShowError();
        ChangeGameplayState(EGameplayState.Error);
    }

    private async void HandleHintButtonClick()
    {
        AccountService account = AccountService.Instance;
        if (!hintUsed || hintSearch != null || gameplayState != EGameplayState.Gameplay || !account.IsReady || account.Hints == 0 || onShowHint == null || currentGame == null)
        {
            return;
        }

        // The search runs off the main thread so large levels never freeze the game.
        AGame game = currentGame;
        int version = boardVersion;
        Board board = game.GetBoardState();
        int maxStates = SettingsManager.Instance.Settings.HintMaxSearchStates;

        Task<Vector2Int> search = Task.Run(() => new Hint(board, maxStates).GetHint());
        hintSearch = search;
        EDirection direction;
        try
        {
            Vector2Int found = await search;
            if (hintSearch != search)
            {
                return;
            }

            direction = ToEDirection(found);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return;
        }
        finally
        {
            if (hintSearch == search)
            {
                hintSearch = null;
            }
        }

        // Back on the main thread: drop the result if the board changed or the game left play meanwhile.
        if (this == null || currentGame != game || boardVersion != version || gameplayState != EGameplayState.Gameplay || !hintUsed)
        {
            return;
        }

        if (direction == EDirection.None || !account.TrySpendHints())
        {
            return;
        }

        hintUsed = false;
        OnShowHint(direction);
    }

    private void HandleMenuButtonClick()
    {
        OnShowMenu();
        ChangeGameplayState(EGameplayState.Pause);
    }

    private void HandleNextButtonClick()
    {
        // On the last level there is no next one (the setter would ignore it and this would replay the level).
        if (!gameStartData.HasNextLevel)
        {
            return;
        }

        gameStartData.NextToLoadGame = gameStartData.NextToLoadGame + 1;
        CreateGame(gameStartData.NextToLoadGame);
    }

    private void HandleSettingsButtonClick()
    {
        OnShowSettings();
        ChangeGameplayState(EGameplayState.Pause);
    }

    private void HandlePlayButtonClick()
    {
        OnStartGame();
        ChangeGameplayState(EGameplayState.Gameplay);
    }

    private void HandleReloadButtonClick()
    {
        CreateGame(gameStartData.NextToLoadGame);
    }

    private void HandleQuitClick()
    {
        OnQuitGame();
    }

    #endregion

    #region Evennts

    private void OnStartGame()
    {
        Action<int, int> temp = onStartGame;

        if (temp != null)
        {
            temp(currentGame.Id, currentGame.StepsCount);
        }
    }

    private void OnStepsUpdate()
    {
        Action<int> temp = onStepsUpdate;

        if (temp != null)
        {
            temp(currentGame.StepsCount);
        }
    }

    private void OnShowHint(EDirection direction)
    {
        Action<EDirection> temp = onShowHint;

        if (temp != null)
        {
            temp(direction);
        }
    }

    private void OnShowMenu()
    {
        Action<int, int> temp = onShowMenu;

        if (temp != null)
        {
            temp(currentGame.MinimumStepsCount, currentGame.BestStepsCount);
        }
    }

    private void OnShowSettings()
    {
        Action temp = onShowSettings;

        if (temp != null)
        {
            temp();
        }
    }

    private void OnShowError()
    {
        Action<EErrorType> temp = onShowError;

        if (temp != null)
        {
            temp(lastError);
        }
        
    }
    
    private void OnWinGame()
    {
        Action<int, int, int, bool> temp = onWinGame;

        if (temp != null)
        {
            temp(currentGame.StepsCount, currentGame.BestStepsCount, currentGame.MinimumStepsCount, gameStartData.HasNextLevel);
        }
    }

    private void OnEndGame()
    {
        Action temp = onEndGame;

        if (temp != null)
        {
            temp();
        }
    }

    private void OnQuitGame()
    {
        Action temp = onQuitGame;

        if (temp != null)
        {
            temp();
        }        
    }

    #endregion Events

    public GameObject GetTileObject(int x, int y)
    {
        return gridBlocks[y].elements[x];
    }

    private void HideAllElements()
    {
        inscriptionRed.SetActive(false);
        inscriptionBlue.SetActive(false);
        inscriptionYellow.SetActive(false);

        targetRed.SetActive(false);
        targetBlue.SetActive(false);
        targetYellow.SetActive(false);

        for (int i = 0; i < mobileBlocks.Length; i++)
        {
            mobileBlocks[i].SetActive(false);
        }

        for (int i = 0; i < staticBlocks.Length; i++)
        {
            staticBlocks[i].SetActive(false);
        }
    }

    private static EDirection ToEDirection(Vector2Int direction)
    {
        if (direction == Direction2D.Up)
        {
            return EDirection.Up;
        }
        else if (direction == Direction2D.Down)
        {
            return EDirection.Down;
        }
        else if (direction == Direction2D.Left)
        {
            return EDirection.Left;
        }
        else if (direction == Direction2D.Right)
        {
            return EDirection.Right;
        }

        return EDirection.None;
    }
}
