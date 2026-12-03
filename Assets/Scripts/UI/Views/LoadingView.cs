using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using Zillneuron.UILayout;
using Zillneuron.Blockmates.Services.SignIn;

public class LoadingView : StartView
{
    private bool needsWelcome;
    private float loadingBarTargetProgress = 0.16f;
    private float logoMoveDuration = 0.5f;
    private Canvas canvas;


    [SerializeField]
    private RectTransform logo;

    [SerializeField]
    public Vector2 logoTargetPosition;

    [SerializeField]
    private LoadingBar loadingBar;

    protected override void OnInitialize()
    {
        base.OnInitialize();

        canvas = GetComponentInParent<Canvas>(true);
    }

    protected override void OnLaunch()
    {
        canvas.enabled = true;

        base.OnLaunch();
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        canvas.enabled = false;
    }

    protected override void Start()
    {
        base.Start();

        StartLoadingBarProgress();
        InitializeServices();
    }

    protected async void InitializeServices()
    {
        // async void: an exception here used to leave the game on the loading bar forever.
        try
        {
            await InitializeServicesAsync();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            await ShowStartupErrorAsync();
        }
    }

    private async Task InitializeServicesAsync()
    {
        SetLoadingBarTarget(0.2f);

        await AccountService.Instance.InitializeAsync();

        needsWelcome = AccountService.Instance.NeedsWelcome;

        SetLoadingBarTarget(0.4f);

        if (needsWelcome)
        {
            await Task.Delay(100);

            SetLoadingBarTarget(0.6f);

            await Task.Delay(100);

            SetLoadingBarTarget(0.8f);

            await Task.Delay(100);

            SetLoadingBarTarget(1.0f);
        }
        else
        {
            SetLoadingBarTarget(0.6f);

            await Task.Delay(100);
            
            SetLoadingBarTarget(0.8f);

            await LocalizationManager.Instance.Initialize(AccountService.Instance.LanguageCode);

            SetLoadingBarTarget(1.0f);
        }
    }

    // Never moves the bar backwards (a retry starts the steps again).
    private void SetLoadingBarTarget(float progress)
    {
        loadingBarTargetProgress = Mathf.Max(loadingBarTargetProgress, progress);
    }

    private async Task ShowStartupErrorAsync()
    {
        // The failure can happen in the first frame, before GameplayManager.Start has constructed the views.
        while (this != null && !ViewContext.Instance.IsInitialized)
        {
            await Task.Yield();
        }

        if (this == null)
        {
            return;
        }

        // Translations may be what failed to load, so this message is not localized (as in WelcomeView).
        ADialogParameters parameters = GameOverDialog.CreateDialogParameters(
            "Something went wrong while starting the game. Please try again.",
            "Retry",
            () =>
            {
                ViewContext.Instance.HideDialog<GameOverDialog>();
                InitializeServices();
            });

        ViewContext.Instance.OpenDialog<GameOverDialog>(parameters);
    }

    private void StartLoadingBarProgress()
    {
        StartCoroutine(UpdateLoadingBar());
    }

    private IEnumerator UpdateLoadingBar()
    {
        float currentProgress = loadingBarTargetProgress;

        while (currentProgress < 1)
        {
            yield return null;

            currentProgress = Mathf.MoveTowards(currentProgress, loadingBarTargetProgress, Time.deltaTime);

            loadingBar.SetFillPercentage(currentProgress);
        }

        loadingBar.Hide();
        StartMoveLogo();
    }

    public void StartMoveLogo()
    {
        StartCoroutine(MoveLogoSmoothly());
    }

    private IEnumerator MoveLogoSmoothly()
    {
        Vector2 startPos = logo.anchoredPosition;
        float elapsedTime = 0;

        while (elapsedTime < logoMoveDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsedTime / logoMoveDuration);
            logo.anchoredPosition = Vector2.Lerp(startPos, logoTargetPosition, t);
            yield return null;
        }

        logo.anchoredPosition = logoTargetPosition;

        if (needsWelcome)
        {
            ChangeActivityToNext<WelcomeView>();
        }
        else
        {
            ChangeActivityToNext<MainMenuView>();
        }
    }
}
