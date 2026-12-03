using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.UILayout;

public class GameplayView : ACompleteView
{
    private Canvas canvas;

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
    private Image[] directionImages = System.Array.Empty<Image>();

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
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        canvas.enabled = true;

        gameplayManager.onStartingLevel -= ClearHintVisualization;
        gameplayManager.onStartingLevel += ClearHintVisualization;

        gameplayManager.onStartGame -= StartGame;
        gameplayManager.onStartGame += StartGame;

        gameplayManager.onStepsUpdate -= UpdateSteps;
        gameplayManager.onStepsUpdate += UpdateSteps;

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

        ResetHintVisualization();
        gameplayManager.onStartingLevel -= ClearHintVisualization;
        gameplayManager.onStartGame -= StartGame;
        gameplayManager.onStepsUpdate -= UpdateSteps;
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

    private void OnDisable()
    {
        ResetHintVisualization();
    }

    protected override void OnPause()
    {
        base.OnPause();

        InputManager.Instance.Disable();
    }

    protected override void OnResume()
    {
        base.OnResume();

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
    }

    private void UpdateSteps(int steps)
    {
        ClearHintVisualization();
        stepsText.text = steps.ToString();
    }

    private void ShowHint(EDirection direction)
    {
        ClearHintVisualization();
        if (isActiveAndEnabled)
        {
            directionImages[(int)direction].gameObject.SetActive(true);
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
        foreach (Image directionImage in directionImages)
        {
            if (directionImage != null)
            {
                directionImage.gameObject.SetActive(false);
            }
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
        string messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorDefault); 
        
        switch (errorType)
        {
            case EErrorType.AvailableSteps: messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorAvailableSteps); break;
            case EErrorType.StepsCount: messageText = LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorStepsCount); break;
        }
        
        string okText = LocalizationManager.Instance.GetPhrase(PhraseCollection.Restart);

        ADialogParameters parameters = GameOverDialog.CreateDialogParameters(
            messageText,
            okText,
            () => { ViewContext.Instance.HideDialog<GameOverDialog>(); RestartGame(); });

        ViewContext.Instance.OpenDialog<GameOverDialog>(parameters);
    }

    private void WinGame(int steps, int bestSteps, int minimalSteps, bool isNextLevelAvailable)
    {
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
