using System;
using TMPro;
using UnityEngine;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.UILayout;

public class MenuDialog : ADialog
{
    private int minimalSteps;
    private int bestSteps;
    private Action onClickRestart;
    private Action onClickMenu;
    private Action onClickCancel;


    [SerializeField]
    private GameObject[] stars;

    [SerializeField]
    private TMP_Text minimalStepsText;

    [SerializeField]
    private TMP_Text bestStepsText;

    [SerializeField]
    private TMP_Text restartButtonText;

    [SerializeField]
    private TMP_Text menuButtonText;

    public static ADialogParameters CreateDialogParameters(int minimalSteps, int bestSteps, string restartButtonName, string menuButtonName, string cancelButtonName, Action onClickRestart, Action onClickMenu, Action onClickCancel)
    {
        return new MenuDialogParameters(minimalSteps, bestSteps, restartButtonName, menuButtonName, cancelButtonName, onClickRestart, onClickMenu, onClickCancel);
    }

    public override void SetUp(ADialogParameters parameters)
    {
        MenuDialogParameters currentParameters = parameters as MenuDialogParameters;

        minimalSteps = currentParameters.MinimalSteps;
        bestSteps = currentParameters.BestSteps;
        onClickRestart = currentParameters.OnClickRestart;
        onClickMenu = currentParameters.OnClickMenu;
        onClickCancel = currentParameters.OnClickCancel;

        minimalStepsText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.MinimalSteps)} : {minimalSteps}";
        bestStepsText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.BestSteps)} : {bestSteps}";
        restartButtonText.text = currentParameters.RestartButtonName;
        menuButtonText.text = currentParameters.MenuButtonName;

        int starsCount = AccountService.Instance.GetLevelStars(minimalSteps, bestSteps);

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].SetActive(i < starsCount);
        }
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        gameObject.SetActive(true);
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        gameObject.SetActive(false);
    }

    public void OnClick_Restart()
    {
        onClickRestart();
    }

    public void OnClick_Menu()
    {
        onClickMenu();
    }

    public void OnClick_Cancel()
    {
        onClickCancel();
    }
}
