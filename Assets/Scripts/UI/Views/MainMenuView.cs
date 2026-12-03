using System;
using TMPro;
using UnityEngine;
using Zillneuron.UILayout;
using Zillneuron.Blockmates.Services.SignIn;

public class MainMenuView : ACompleteView
{
    private Canvas canvas;
    private bool launched;

    [SerializeField]
    private GameplayManager gameplayManager;

    [SerializeField]
    private PurchaseManager purchaseManager;

    [SerializeField]
    private TMP_Text playText;

    [SerializeField]
    private TMP_Text levelText;
    
    protected override void OnInitialize()
    {
        base.OnInitialize();

        canvas = GetComponentInParent<Canvas>(true);
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        canvas.enabled = true;
        launched = true;

        // A signed-in player's startup sync can finish after this screen is shown (see AccountService.InitializeAsync).
        AccountService.Instance.OnLevelsChanged -= HandleLevelsChanged;
        AccountService.Instance.OnLevelsChanged += HandleLevelsChanged;
        AccountService.Instance.OnSettingsChanged -= HandleSettingsChanged;
        AccountService.Instance.OnSettingsChanged += HandleSettingsChanged;
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        launched = false;
        AccountService.Instance.OnLevelsChanged -= HandleLevelsChanged;
        AccountService.Instance.OnSettingsChanged -= HandleSettingsChanged;

        canvas.enabled = false;
    }

    private void HandleLevelsChanged(LevelDataDynamic[] levels)
    {
        UpdateViewElements();
    }

    private async void HandleSettingsChanged(SettingsData settings)
    {
        ELanguageCode language = (ELanguageCode)settings.LanguageCode;
        if (LocalizationManager.Instance.IsLoaded(language))
        {
            return;
        }

        try
        {
            // Shares the load SettingsDialog starts when the player changes language here.
            await LocalizationManager.Instance.Initialize(language);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            return;
        }

        if (launched)
        {
            UpdateViewElements();
        }
    }

    protected override void SetTexts()
    {
        base.SetTexts();

        playText.text = LocalizationManager.Instance.GetPhrase(PhraseCollection.Play);
        levelText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.Level)} {AccountService.Instance.NextLevel}"; 
    }

    public void Play_ButtonHandler()
    {
        gameplayManager.SetNextLevel(AccountService.Instance.NextLevel);

        ChangeActivityToNext<GameplayView>();
    }

    public void Levels_ButtonHandler()
    {
        ChangeActivityToNext<LevelsView>();
    }

    public void Settings_ButtonHandler()
    {
        SettingsDialogParameters parameters = new SettingsDialogParameters(
            () => { ViewContext.Instance.HideDialog<SettingsDialog>(); });

        ViewContext.Instance.OpenDialog<SettingsDialog>(parameters); 
    }

    public void Shop_ButtonHandler()
    {
        ADialogParameters parameters = ShopDialog.CreateDialogParameters(purchaseManager);
        ViewContext.Instance.OpenDialog<ShopDialog>(parameters);
    }

    public void RemoveAds_ButtonHandler()
    {
        ADialogParameters parameters = ShopDialog.CreateDialogParameters(purchaseManager);
        ViewContext.Instance.OpenDialog<ShopDialog>(parameters);
    }
}
