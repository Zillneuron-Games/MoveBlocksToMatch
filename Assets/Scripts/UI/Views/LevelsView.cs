using UnityEngine;
using UnityEngine.UI;
using Zillneuron.UILayout;
using Zillneuron.Blockmates.Services.SignIn;

public class LevelsView : ACompleteView, ILevelSelector
{
    private int nextGameId;
    // Cached once per launch: AccountService.LastUnlockedLevel re-normalizes every level's progress on each call.
    private int lastUnlockedLevel;

    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private GraphicRaycaster raycaster;

    [SerializeField]
    private GameplayManager gameplayManager;

    [SerializeField]
    private LevelPanel[] levelPanels;

    protected override void OnConstruct()
    {
        base.OnConstruct();

        // Views are constructed during the loading screen. Building this canvas the first time cost ~127 ms on the
        // main thread (Editor), which used to land on the player's first tap of the Levels button. Pay it here
        // instead, fully hidden: the canvas ends up in the same state it is in after any visit to this view.
        PrepareCanvas();
        SetVisible(false);
        canvas.enabled = true;
    }

    protected override void OnInitialize()
    {
        base.OnInitialize();

        PrepareCanvas();
    }

    private void PrepareCanvas()
    {
        if (canvas != null)
        {
            return;
        }

        canvas = GetComponentInParent<Canvas>(true);

        // This canvas holds ~1,000 graphics (105 level panels). Switching the Canvas component off and on
        // re-registers every one of them, which made leaving this view a ~60 ms hitch. After the first launch the
        // canvas stays enabled and is hidden through a CanvasGroup instead (invisible, no raycasts).
        canvasGroup = canvas.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = canvas.gameObject.AddComponent<CanvasGroup>();
        }

        raycaster = canvas.GetComponent<GraphicRaycaster>();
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

        nextGameId = AccountService.Instance.NextLevel;
        lastUnlockedLevel = AccountService.Instance.LastUnlockedLevel;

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
        SetVisible(true);
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.blocksRaycasts = visible;

        if (raycaster != null)
        {
            raycaster.enabled = visible;
        }
    }

    public void Select(int level)
    {
        gameplayManager.SetNextLevel(level);

        ChangeActivityToNextAndReplace<GameplayView>();
    }

    public void Unlocked(int level, out bool unlocked, out bool nextToPLay, out int starsCount)
    {
        if (level <= nextGameId)
        {
            starsCount = AccountService.Instance.GetLevelStars(level);
            nextToPLay = lastUnlockedLevel == level;
            unlocked = true;
        }
        else
        {
            starsCount = 0;
            nextToPLay = false;
            unlocked = false;
        }
    }

    public void Back_ButtonHandler()
    {
        ChangeActivityToPrevious();
    }
}
