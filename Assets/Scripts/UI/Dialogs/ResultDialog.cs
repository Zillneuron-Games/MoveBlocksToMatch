using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.UILayout;

public class ResultDialog : ADialog
{
    private int steps;
    private int bestSteps;
    private int minimalSteps;
    private bool isNextLevelAvailable;
    private Action onClickRestart;
    private Action onClickMenu;
    private Action onClickNext;
    private SoundManager soundManager;

    [SerializeField]
    private GameObject[] stars;

    [SerializeField]
    private TMP_Text stepsText;

    [SerializeField]
    private TMP_Text bestStepsText;

    [SerializeField]
    private TMP_Text minimalStepsText;

    [SerializeField]
    private TMP_Text restartButtonText;

    [SerializeField]
    private TMP_Text menuButtonText;

    [SerializeField]
    private TMP_Text nextButtonText;

    [SerializeField]
    private Button nextButton;

    public static ADialogParameters CreateDialogParameters(int steps, int bestSteps, int minimalSteps, bool isNextLevelAvailable, string restartButtonName, string menuButtonName, string nextButtonName, Action onClickRestart, Action onClickMenu, Action onClickNext)
    {
        return new ResultDialogParameters(steps, bestSteps, minimalSteps, isNextLevelAvailable, restartButtonName, menuButtonName, nextButtonName, onClickRestart, onClickMenu, onClickNext);
    }

    public override void SetUp(ADialogParameters parameters)
    {
        ResultDialogParameters currentParameters = parameters as ResultDialogParameters;

        steps = currentParameters.Steps;        
        bestSteps = currentParameters.BestSteps;
        minimalSteps = currentParameters.MinimalSteps;
        isNextLevelAvailable = currentParameters.IsNextLevelAvailable;
        onClickRestart = currentParameters.OnClickRestart;
        onClickMenu = currentParameters.OnClickMenu;
        onClickNext = currentParameters.OnClickNext;

        stepsText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.Steps)} : {steps}";
        minimalStepsText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.MinimalSteps)} : {minimalSteps}";
        bestStepsText.text = $"{LocalizationManager.Instance.GetPhrase(PhraseCollection.BestSteps)} : {bestSteps}";

        restartButtonText.text = currentParameters.RestartButtonName;
        menuButtonText.text = currentParameters.MenuButtonName;
        nextButtonText.text = currentParameters.NextButtonName;

        int starsCount = AccountService.Instance.GetLevelStars(minimalSteps, steps);

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].SetActive(i < starsCount);
        }
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        nextButton.interactable = isNextLevelAvailable;

        if (!gameObject.activeSelf)
        {
            soundManager = SoundManager.Instance;
            soundManager.SetMusicPausedForResult(true);
            soundManager.PlayWinSound();
        }

        gameObject.SetActive(true);
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (soundManager != null)
        {
            soundManager.SetMusicPausedForResult(false);
            soundManager = null;
        }
    }

    public void OnClick_Restart()
    {
        onClickRestart();
    }

    public void OnClick_Menu()
    {
        onClickMenu();
    }

    public void OnClick_Next()
    {
        onClickNext();
    }
}
