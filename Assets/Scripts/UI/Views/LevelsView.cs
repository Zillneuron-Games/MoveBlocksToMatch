using TMPro;
using UnityEngine;
using Zillneuron.UILayout;
using Zillneuron.Blockmates.Services.SignIn;

public class LevelsView : ACompleteView, ILevelSelector
{
    private LevelDataDynamic[] levels;
    private int nextGameId;

    private Canvas canvas;

    [SerializeField]
    private GameplayManager gameplayManager;

    [SerializeField]
    private LevelPanel[] levelPanels;

    protected override void OnInitialize()
    {
        base.OnInitialize();

        canvas = GetComponentInParent<Canvas>(true);
    }

    protected override void ConstructFragments()
    {
        base.ConstructFragments();

        for (int i = 0; i < levelPanels.Length; i++)
        {
            levelPanels[i].Construct(this);
        }
    }

    protected override void LaunchFragments()
    {
        base.LaunchFragments();

        levels = AccountService.Instance.LevelsDynamics;
        nextGameId = AccountService.Instance.NextLevel;

        for (int i = 0; i < levelPanels.Length; i++)
        {
            levelPanels[i].Launch();
        }
    }

    protected override void FinishFragments()
    {
        base.FinishFragments();

        for (int i = 0; i < levelPanels.Length; i++)
        {
            levelPanels[i].Finish();
        }
    }

    protected override void DestructFragments()
    {
        base.DestructFragments();

        for (int i = 0; i < levelPanels.Length; i++)
        {
            levelPanels[i].Destruct();
        }
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        canvas.enabled = true;
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        canvas.enabled = false;
    }

    public void Select(int level)
    {
        gameplayManager.SetNextLevel(level);

        ChangeActivityToNextAndReplace<GameplayView>();
    }

    public bool Unlocked(int level, out int starsCount)
    {
        if (level <= nextGameId)
        {
            starsCount = AccountService.Instance.GetLevelStars(level);
            return true;
        }

        starsCount = 0;
        return false;
    }

    public void Back_ButtonHandler()
    {
        ChangeActivityToPrevious();
    }
}
