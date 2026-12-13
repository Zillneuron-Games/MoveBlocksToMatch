using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.UILayout;

public class GameplayView : ACompleteView
{
    private Canvas canvas;

    private const float BoardClearance = 64f;

    [SerializeField] private RectTransform boardGrid;
    [SerializeField] private RectTransform boardTiles;
    [SerializeField] private RectTransform boardElements;
    [SerializeField] private RectTransform[] boardHud = System.Array.Empty<RectTransform>();
    [SerializeField] private RectTransform[] boardControls = System.Array.Empty<RectTransform>();

    private RectTransform boardViewport;
    private RectTransform gameplaySafeArea;
    private readonly Vector3[] safeAreaCorners = new Vector3[4];
    private AuthoredPose[] boardLayers;
    private AuthoredPose[] hudBoundaries;
    private AuthoredPose[] controlBoundaries;
    private Rect fittedViewport;
    private Rect fittedSafeArea;
    private bool boardFitPending;

    [SerializeField]
    private GameplayManager gameplayManager;

    [SerializeField]
    private PurchaseManager purchaseManager;

    [SerializeField]
    private TMP_Text stepsLabelText;

    [SerializeField]
    private TMP_Text stepsText;

    [SerializeField]
    private TMP_Text levelLabelText;

    [SerializeField]
    private TMP_Text levelText;

    [SerializeField]
    private TMP_Text hintsCountText;

    [SerializeField]
    private Image hintIndicator;

    [SerializeField]
    private Sprite hintIndicatorBackground;

    [SerializeField]
    private Sprite noHintIndicatorBackground;

    [SerializeField]
    private DirectionalHintIndicator directionalHint;

    [SerializeField]
    private GameObject dialogDimmer;

    [SerializeField]
    private FirstLevelTutorial tutorial;

    internal bool CanPresentTutorial => isActiveAndEnabled && !paused && !IsDialogVisible &&
        canvas != null && canvas.isActiveAndEnabled;

    // How Escape/Back closes the dialog currently open over this view (null = Escape does nothing there).
    private System.Action closeOpenDialog;

    protected override void OnConstruct()
    {
        base.OnConstruct();

        ResetHintVisualization();
    }

    protected override void OnInitialize()
    {
        base.OnInitialize();

        canvas = GetComponentInParent<Canvas>(true);
        CacheBoardLayout();
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        canvas.enabled = true;
        boardFitPending = true;

        gameplayManager.onStartingLevel -= HandleStartingLevel;
        gameplayManager.onStartingLevel += HandleStartingLevel;

        gameplayManager.onStartGame -= StartGame;
        gameplayManager.onStartGame += StartGame;

        gameplayManager.onStepsUpdate -= UpdateSteps;
        gameplayManager.onStepsUpdate += UpdateSteps;

        gameplayManager.onBoardMoveAccepted -= HandleBoardMoveAccepted;
        gameplayManager.onBoardMoveAccepted += HandleBoardMoveAccepted;

        gameplayManager.onShowHint -= ShowHint;
        gameplayManager.onShowHint += ShowHint;

        gameplayManager.onShowMenu -= ShowMenu;
        gameplayManager.onShowMenu += ShowMenu;

        gameplayManager.onShowSettings -= ShowSettings;
        gameplayManager.onShowSettings += ShowSettings;

        gameplayManager.onShowError -= ShowError;
        gameplayManager.onShowError += ShowError;

        gameplayManager.onWinGame -= WinGame;
        gameplayManager.onWinGame += WinGame;

        gameplayManager.onEndGame -= EndGame;
        gameplayManager.onEndGame += EndGame;

        gameplayManager.onQuitGame -= QuitGame;
        gameplayManager.onQuitGame += QuitGame;

        if (tutorial != null)
        {
            tutorial.BeginView(this, gameplayManager, canvas, boardControls, InputManager.Instance,
                AccountService.Instance, DataStoreService.Instance);
        }

        gameplayManager.StartGame();

        InputManager.Instance.eventEscapeWhileDisabled -= HandleEscapeWhileDialogOpen;
        InputManager.Instance.eventEscapeWhileDisabled += HandleEscapeWhileDialogOpen;

        AccountService.Instance.OnInventoryChanged -= HandleInventoryChanged;
        AccountService.Instance.OnInventoryChanged += HandleInventoryChanged;

        UpdateHints();
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        tutorial?.EndView();
        ResetHintVisualization();
        gameplayManager.onStartingLevel -= HandleStartingLevel;
        gameplayManager.onStartGame -= StartGame;
        gameplayManager.onStepsUpdate -= UpdateSteps;
        gameplayManager.onBoardMoveAccepted -= HandleBoardMoveAccepted;
        gameplayManager.onShowHint -= ShowHint;
        gameplayManager.onShowMenu -= ShowMenu;
        gameplayManager.onShowSettings -= ShowSettings;
        gameplayManager.onShowError -= ShowError;
        gameplayManager.onWinGame -= WinGame;
        gameplayManager.onEndGame -= EndGame;
        gameplayManager.onQuitGame -= QuitGame;
        InputManager.Instance.eventEscapeWhileDisabled -= HandleEscapeWhileDialogOpen;
        AccountService.Instance.OnInventoryChanged -= HandleInventoryChanged;
        closeOpenDialog = null;

        canvas.enabled = false;
    }

    private void CacheBoardLayout()
    {
        boardViewport = transform as RectTransform;
        if (boardViewport == null || !IsBoardSibling(boardGrid) || !IsBoardSibling(boardTiles) ||
            !IsBoardSibling(boardElements) || !HasBoardBoundaries(boardHud) || !HasBoardBoundaries(boardControls))
        {
            return;
        }

        var safeArea = GetComponentInParent<SafeAreaController>();
        gameplaySafeArea = safeArea != null ? (RectTransform)safeArea.transform : null;
        boardLayers = new[] { new AuthoredPose(boardGrid), new AuthoredPose(boardTiles), new AuthoredPose(boardElements) };
        hudBoundaries = System.Array.ConvertAll(boardHud, rect => new AuthoredPose(rect));
        controlBoundaries = System.Array.ConvertAll(boardControls, rect => new AuthoredPose(rect));
        boardFitPending = true;
    }

    private bool IsBoardSibling(RectTransform rect)
    {
        return rect != null && rect.parent == boardViewport;
    }

    private bool HasBoardBoundaries(RectTransform[] boundaries)
    {
        return boundaries != null && boundaries.Length > 0 && System.Array.TrueForAll(boundaries, IsBoardSibling);
    }

    private void OnEnable()
    {
        // CanvasScaler settles the Canvas in preWillRenderCanvases.
        Canvas.willRenderCanvases += RefreshBoardFit;
        RefreshHintSuspension();
    }

    private void RefreshBoardFit()
    {
        if (canvas != null && canvas.isActiveAndEnabled)
        {
            UpdateBoardFit();
        }
    }

    private void UpdateBoardFit()
    {
        if (boardLayers == null)
        {
            return;
        }

        Rect viewport = boardViewport.rect;
        Rect safe = SafeAreaInBoardSpace(viewport);
        if (!HasArea(safe) || (!boardFitPending && fittedViewport.Equals(viewport) && fittedSafeArea.Equals(safe)))
        {
            return;
        }

        Rect authored = CombinedBounds(boardLayers, viewport);

        // Read resting bounds, so a button's press or tilt doesn't become part of the fit.
        float bottom = safe.yMin;
        foreach (var control in controlBoundaries)
        {
            bottom = Mathf.Max(bottom, control.BoundsIn(viewport).yMax + BoardClearance);
        }

        float hudBottom = safe.yMax;
        foreach (var hud in hudBoundaries)
        {
            hudBottom = Mathf.Min(hudBottom, hud.BoundsIn(viewport).yMin);
        }

        Rect available = Rect.MinMaxRect(safe.xMin, bottom, safe.xMax, hudBottom - BoardClearance);

        if (!TryFitBoard(authored, available, out float fit, out Vector2 center))
        {
            return;
        }

        foreach (var layer in boardLayers)
        {
            layer.ApplyFit(viewport, authored.center, center, fit);
        }

        fittedViewport = viewport;
        fittedSafeArea = safe;
        boardFitPending = false;
    }

    private Rect SafeAreaInBoardSpace(Rect viewport)
    {
        if (gameplaySafeArea == null)
        {
            return viewport;
        }

        // Project the project's existing SafeArea. Its controller already applies the device insets.
        gameplaySafeArea.GetWorldCorners(safeAreaCorners);
        var toBoard = boardViewport.worldToLocalMatrix;
        Vector2 lower = toBoard.MultiplyPoint3x4(safeAreaCorners[0]);
        Vector2 upper = lower;
        for (int i = 1; i < safeAreaCorners.Length; i++)
        {
            Vector2 point = toBoard.MultiplyPoint3x4(safeAreaCorners[i]);
            lower = Vector2.Min(lower, point);
            upper = Vector2.Max(upper, point);
        }

        lower = Vector2.Max(lower, viewport.min);
        upper = Vector2.Min(upper, viewport.max);
        return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
    }

    private static Rect CombinedBounds(AuthoredPose[] poses, Rect viewport)
    {
        Rect bounds = poses[0].BoundsIn(viewport);
        for (int i = 1; i < poses.Length; i++)
        {
            Rect next = poses[i].BoundsIn(viewport);
            bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, next.xMin), Mathf.Min(bounds.yMin, next.yMin),
                Mathf.Max(bounds.xMax, next.xMax), Mathf.Max(bounds.yMax, next.yMax));
        }

        return bounds;
    }

    internal static bool TryFitBoard(Rect authored, Rect available, out float fit, out Vector2 center)
    {
        fit = 1f;
        center = authored.center;
        if (!HasArea(authored) || !HasArea(available))
        {
            return false;
        }

        fit = Mathf.Min(1f, Mathf.Min(available.width / authored.width, available.height / authored.height));
        if (!(fit > 0f))
        {
            return false;
        }

        Vector2 extent = authored.size * (fit * 0.5f);
        Vector2 minCenter = available.min + extent;
        // Floating-point roundoff can cross the two limits by a fraction when a dimension fits exactly.
        Vector2 maxCenter = Vector2.Max(minCenter, available.max - extent);
        center = new Vector2(Mathf.Clamp(center.x, minCenter.x, maxCenter.x),
            Mathf.Clamp(center.y, minCenter.y, maxCenter.y));
        return true;
    }

    private static bool HasArea(Rect rect)
    {
        return rect.width > 0f && rect.height > 0f &&
            float.IsFinite(rect.xMin) && float.IsFinite(rect.xMax) &&
            float.IsFinite(rect.yMin) && float.IsFinite(rect.yMax);
    }

    private readonly struct AuthoredPose
    {
        private readonly RectTransform rect;
        private readonly Vector2 position;
        private readonly Vector3 scale;
        private readonly Quaternion rotation;

        public AuthoredPose(RectTransform rect)
        {
            this.rect = rect;
            position = rect.anchoredPosition;
            scale = rect.localScale;
            rotation = rect.localRotation;
        }

        private Vector2 PivotIn(Rect parent)
        {
            Vector2 anchor = rect.anchorMin + Vector2.Scale(rect.anchorMax - rect.anchorMin, rect.pivot);
            return parent.min + Vector2.Scale(parent.size, anchor) + position;
        }

        public Rect BoundsIn(Rect parent)
        {
            Rect local = rect.rect;
            Vector2 center = PivotIn(parent) + (Vector2)(rotation * Vector3.Scale(local.center, scale));
            Vector2 horizontal = rotation * new Vector3(local.width * scale.x * 0.5f, 0f, 0f);
            Vector2 vertical = rotation * new Vector3(0f, local.height * scale.y * 0.5f, 0f);
            Vector2 extent = new Vector2(Mathf.Abs(horizontal.x) + Mathf.Abs(vertical.x),
                Mathf.Abs(horizontal.y) + Mathf.Abs(vertical.y));
            return Rect.MinMaxRect(center.x - extent.x, center.y - extent.y, center.x + extent.x, center.y + extent.y);
        }

        public void ApplyFit(Rect parent, Vector2 origin, Vector2 center, float fit)
        {
            Vector2 offset = (center - origin) + (PivotIn(parent) - origin) * (fit - 1f);
            Vector2 fittedPosition = position + offset;
            Vector3 fittedScale = scale * fit;
            if (!rect.anchoredPosition.Equals(fittedPosition))
            {
                rect.anchoredPosition = fittedPosition;
            }

            if (!rect.localScale.Equals(fittedScale))
            {
                rect.localScale = fittedScale;
            }
        }
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= RefreshBoardFit;
        directionalHint?.Suspend();
        tutorial?.SuspendPresentation();
    }

    protected override void OnPause()
    {
        base.OnPause();

        directionalHint?.Suspend();
        tutorial?.SuspendPresentation();
        InputManager.Instance.Disable();
    }

    protected override void OnResume()
    {
        base.OnResume();

        // ViewContext resumes the view after each close, even if an underlying modal remains.
        RefreshHintSuspension();
        tutorial?.RefreshLabel();
        if (IsDialogVisible)
        {
            return;
        }

        closeOpenDialog = null;
        InputManager.Instance.Enable();
    }

    private void HandleEscapeWhileDialogOpen()
    {
        System.Action close = closeOpenDialog;
        closeOpenDialog = null;
        close?.Invoke();
    }

    private void UpdateHints()
    {
        int hintsCount = AccountService.Instance.Hints;
        hintsCountText.text = hintsCount.ToString();
        hintIndicator.sprite = hintsCount > 0 ? hintIndicatorBackground : noHintIndicatorBackground;
    }

    private void HandleInventoryChanged(InventoryData inventory)
    {
        UpdateHints();
    }

    private void StartGame(int level, int steps)
    {
        stepsLabelText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.Steps)} :";
        stepsText.text = steps.ToString();
        levelLabelText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.Level)} :";
        levelText.text = level.ToString();
        tutorial?.OnBoardReady(level);
    }

    private void HandleStartingLevel()
    {
        ClearHintVisualization();
        tutorial?.PrepareAttempt();
    }

    private void HandleBoardMoveAccepted()
    {
        ClearHintVisualization();
        tutorial?.OnMoveAccepted();
    }

    private void UpdateSteps(int steps)
    {
        stepsText.text = steps.ToString();
    }

    private void ShowHint(EDirection direction)
    {
        if (directionalHint != null)
        {
            Vector2 swipe = HintSwipeDirection(direction);
            RefreshHintSuspension();
            directionalHint.Show(swipe);
            tutorial?.SetOrdinaryHintActive(swipe != Vector2.zero);
        }
    }

    private bool IsDialogVisible => dialogDimmer != null && dialogDimmer.activeInHierarchy;

    private void RefreshHintSuspension()
    {
        if (directionalHint == null)
        {
            return;
        }

        if (paused || !isActiveAndEnabled || IsDialogVisible)
        {
            directionalHint.Suspend();
        }
        else
        {
            directionalHint.Resume();
        }
    }

    internal static Vector2 HintSwipeDirection(EDirection direction)
    {
        // GameplayManager maps screen input to the rotated logical board axes.
        switch (direction)
        {
            case EDirection.Up: return Vector2.right;
            case EDirection.Down: return Vector2.left;
            case EDirection.Left: return Vector2.up;
            case EDirection.Right: return Vector2.down;
            default: return Vector2.zero;
        }
    }

    private void ResetHintVisualization()
    {
        if (gameplayManager != null)
        {
            gameplayManager.CancelHintSearch();
        }

        ClearHintVisualization();
    }

    private void ClearHintVisualization()
    {
        tutorial?.SetOrdinaryHintActive(false);
        if (directionalHint != null)
        {
            directionalHint.Clear();
        }
    }

    private void ShowMenu(int minimalSteps, int bestSteps)
    {
        string restartText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Restart);
        string menuText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Menu);
        string cancelText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Cancel);

        ADialogParameters parameters = MenuDialog.CreateDialogParameters(
            minimalSteps,
            bestSteps,
            restartText,
            menuText,
            cancelText,
            () => { ViewContext.Instance.HideDialog<MenuDialog>(); RestartGame(); },
            () => { ViewContext.Instance.HideDialog<MenuDialog>(); BackToMainMenu(); },
            () => { ViewContext.Instance.HideDialog<MenuDialog>(); CloseDialog(); });

        ViewContext.Instance.OpenDialog<MenuDialog>(parameters);
        closeOpenDialog = () => { ViewContext.Instance.HideDialog<MenuDialog>(); CloseDialog(); };
    }

    private void ShowSettings()
    {
        ADialogParameters parameters = SettingsDialog.CreateDialogParameters(
            () => { ViewContext.Instance.HideDialog<SettingsDialog>(); CloseDialog(); });

        ViewContext.Instance.OpenDialog<SettingsDialog>(parameters);
        closeOpenDialog = () => { ViewContext.Instance.HideDialog<SettingsDialog>(); CloseDialog(); };
    }

    private void ShowError(EErrorType errorType)
    {
        tutorial?.EndAttempt();
        string messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorDefault); 
        
        switch (errorType)
        {
            case EErrorType.AvailableSteps: messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorAvailableSteps); break;
            case EErrorType.StepsCount: messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorStepsCount); break;
        }

        bool isLevelOneSameRow = errorType == EErrorType.AvailableSteps && gameplayManager.CurrentLevelId == 1;
        if (isLevelOneSameRow)
        {
            messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.LevelOneNoSolutionBody);
        }
        
        string okText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Restart);

        ADialogParameters parameters = GameOverDialog.CreateDialogParameters(
            messageText,
            okText,
            () => { ViewContext.Instance.HideDialog<GameOverDialog>(); RestartGame(); },
            useInsetBody: isLevelOneSameRow);

        ViewContext.Instance.OpenDialog<GameOverDialog>(parameters);
    }

    private void WinGame(int steps, int bestSteps, int minimalSteps, bool isNextLevelAvailable)
    {
        tutorial?.EndAttempt();
        ClearHintVisualization();

        string stepsText = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.Steps)} : {steps}";
        string minimalStepsText = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.MinimalSteps)} : {minimalSteps}";
        string bestStepsText = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.BestSteps)} : {bestSteps}";
        string restartText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Restart);
        string menuText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Menu);
        string nextText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Next);

        ADialogParameters parameters = ResultDialog.CreateDialogParameters(
            steps,
            bestSteps,
            minimalSteps,
            isNextLevelAvailable,
            restartText,
            menuText,
            nextText,
            () => { ViewContext.Instance.HideDialog<ResultDialog>(); RestartGame(); },
            () => { ViewContext.Instance.HideDialog<ResultDialog>(); BackToMainMenu(); },
            () => { ViewContext.Instance.HideDialog<ResultDialog>(); NextGame(); });

        ViewContext.Instance.OpenDialog<ResultDialog>(parameters);
    }

    private void EndGame()
    {
        tutorial?.EndAttempt();
        ClearHintVisualization();
    }

    private void QuitGame()
    {
        ChangeActivityToPrevious();
    }

    private void BackToMainMenu()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Quit);
        InputManager.Instance.ButtonPressed(this, args);
    }

    private void RestartGame()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Reload);
        InputManager.Instance.ButtonPressed(this, args);
    }

    private void NextGame()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Next);
        InputManager.Instance.ButtonPressed(this, args);
    }

    private void CloseDialog()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Escape);
        InputManager.Instance.ButtonPressed(this, args);
    }

    #region Buttons

    public void OnClick_Undo()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Back);
        InputManager.Instance.ButtonPressed(this, args);
    }

    public void OnClick_Settings()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Settings);
        InputManager.Instance.ButtonPressed(this, args);
    }

    public void OnClick_Hint()
    {
        AccountService account = AccountService.Instance;
        if (!account.IsReady)
        {
            return;
        }

        if (account.Hints == 0)
        {
            ADialogParameters parameters = ShopDialog.CreateDialogParameters(purchaseManager);
            ViewContext.Instance.OpenDialog<ShopDialog>(parameters);
            closeOpenDialog = () => ViewContext.Instance.HideDialog<ShopDialog>();
            return;
        }

        InputEventArgs args = new InputEventArgs(EInputEvent.Hint);
        InputManager.Instance.ButtonPressed(this, args);
    }

    public void OnClick_Menu()
    {
        InputEventArgs args = new InputEventArgs(EInputEvent.Menu);
        InputManager.Instance.ButtonPressed(this, args);
    }

    #endregion Buttons
}
