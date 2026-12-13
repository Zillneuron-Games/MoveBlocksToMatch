using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zillneuron.Blockmates.Services.SignIn;

[DisallowMultipleComponent]
public sealed class FirstLevelTutorial : MonoBehaviour
{
    [SerializeField] private TutorialHandIndicator hand;
    [SerializeField] private Button skipButton;
    [SerializeField] private TMP_Text skipLabel;

    private const float PulseDuration = 0.8f;

    private GameplayView view;
    private GameplayManager gameplay;
    private InputManager input;
    private AccountService account;
    private DataStoreService store;
    private Canvas canvas;
    private RectTransform[] controls;
    private bool[] controlWasActive;

    private int levelId;
    private bool boardReady;
    private string attemptProfile;
    private bool eligibilityDirty;
    private bool boardDirty;
    private bool active;
    private bool ordinaryHint;
    private bool applicationPaused;
    private bool reportedUnknownBoard;
    private int introMoves;
    private int previousSteps;
    private int settledVersion;
    private Vector2 direction;

    private float pulseElapsed;
    private bool pulsing;
    private Vector3 redScale;
    private Vector3 blueScale;

    internal void BeginView(GameplayView owner, GameplayManager manager, Canvas gameplayCanvas,
        RectTransform[] ordinaryControls, InputManager inputManager, AccountService selectedAccount, DataStoreService localStore)
    {
        EndView();
        view = owner;
        gameplay = manager;
        canvas = gameplayCanvas;
        controls = ordinaryControls;
        controlWasActive = new bool[controls.Length];
        input = inputManager;
        account = selectedAccount;
        store = localStore;
        account.OnAccountChanged += OnAccountChanged;
        account.OnLevelsChanged += OnLevelsChanged;

        // The paper and shadow are decorative. Route taps over the authored button rect.
        if (!skipButton.TryGetComponent<Graphic>(out _))
        {
            var hitTarget = skipButton.gameObject.AddComponent<Image>();
            hitTarget.color = Color.clear;
            hitTarget.canvasRenderer.cullTransparentMesh = false;
        }

        skipButton.onClick.AddListener(Skip);
        RefreshLabel();
    }

    internal void EndView()
    {
        EndAttempt();
        if (account != null)
        {
            account.OnAccountChanged -= OnAccountChanged;
            account.OnLevelsChanged -= OnLevelsChanged;
            account = null;
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(Skip);
        }
    }

    internal void PrepareAttempt()
    {
        EndAttempt();
        boardReady = false;
        ordinaryHint = false;
        reportedUnknownBoard = false;
        introMoves = 0;
        previousSteps = 0;
        settledVersion = -1;
    }

    internal void OnBoardReady(int level)
    {
        if (boardReady)
        {
            return; // Menu and Settings also publish onStartGame.
        }

        boardReady = true;
        levelId = level;
        eligibilityDirty = true;
        boardDirty = true;
    }

    internal void OnMoveAccepted()
    {
        hand?.Clear();
        RestorePulse();
        boardDirty = true;
    }

    internal void SetOrdinaryHintActive(bool value)
    {
        ordinaryHint = value;
        if (value)
        {
            hand?.SetSuspended(true);
        }
    }

    internal void SuspendPresentation()
    {
        hand?.SetSuspended(true);
        if (active)
        {
            SetSkipVisible(false);
        }
    }

    internal void EndAttempt()
    {
        levelId = 0;
        attemptProfile = null;
        eligibilityDirty = false;
        boardDirty = false;
        StopVisuals();
    }

    internal void RefreshLabel()
    {
        if (skipLabel != null && account != null)
        {
            skipLabel.text = LocalizationManager.Instance.GetPhrase(PhraseCollection.TutorialSkip);
        }
    }

    private void OnAccountChanged(string _) => eligibilityDirty = true;

    private void OnLevelsChanged(LevelDataDynamic[] _) => eligibilityDirty = true;

    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        if (paused)
        {
            SuspendPresentation();
        }
    }

    private void LateUpdate() => Advance(Time.unscaledDeltaTime);

    internal void Advance(float deltaTime)
    {
        if (levelId != 1 || account == null)
        {
            return;
        }

        if (eligibilityDirty && account.IsReady)
        {
            RecheckEligibility();
        }

        if (!active)
        {
            return;
        }

        if (applicationPaused || !view.CanPresentTutorial || !account.IsReady)
        {
            SuspendPresentation();
            return;
        }

        SetSkipVisible(true);
        if (boardDirty && gameplay.TryGetSettledLevelOneBoard(out int version, out int steps, out var red, out var blue))
        {
            boardDirty = false;
            if (settledVersion != version)
            {
                Settle(version, steps, red, blue);
            }
        }

        if (pulsing)
        {
            pulseElapsed += deltaTime;
            if (pulseElapsed >= PulseDuration)
            {
                RestorePulse();
                hand.Show(direction);
            }
            else
            {
                float progress = pulseElapsed / PulseDuration;
                float scale = 1f + 0.09f * Mathf.Sin(Mathf.PI * progress);
                gameplay.targetRed.transform.localScale = redScale * scale;
                gameplay.targetBlue.transform.localScale = blueScale * scale;
            }
        }

        hand.SetSuspended(ordinaryHint || pulsing || boardDirty);
    }

    private void RecheckEligibility()
    {
        eligibilityDirty = false;
        string profile = account.PlayerId;
        if (string.IsNullOrEmpty(profile))
        {
            return;
        }

        if (attemptProfile != null && attemptProfile != profile)
        {
            EndAttempt();
            return;
        }

        attemptProfile = profile;
        var levels = account.LevelsDynamics;
        bool completed = levels.Length > 0 && ProgressRules.IsCompletedScore(levels[0].BestAttempt);
        if (completed || store.HasSkippedLevelOneTutorial(profile))
        {
            EndAttempt();
            return;
        }

        if (!active)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                controlWasActive[i] = controls[i].gameObject.activeSelf;
                controls[i].gameObject.SetActive(false);
            }

            active = true;
            boardDirty = true;
        }
    }

    private void Settle(int version, int steps, Vector2Int red, Vector2Int blue)
    {
        settledVersion = version;
        direction = gameplay.LevelOneGuidanceMatches ? LevelOneGuidance.ScreenDirection(red, blue) : Vector2.zero;
        if (direction == Vector2.zero && !reportedUnknownBoard && Debug.isDebugBuild)
        {
            reportedUnknownBoard = true;
            Debug.LogWarning("Tutorial guidance is unavailable for this Level 1 layout or settled board.", this);
        }

        bool teachingMove = steps > previousSteps && introMoves < 2;
        previousSteps = steps;
        if (teachingMove && ++introMoves == 2)
        {
            redScale = gameplay.targetRed.transform.localScale;
            blueScale = gameplay.targetBlue.transform.localScale;
            pulseElapsed = 0f;
            pulsing = true;
            return;
        }

        hand.Show(direction);
    }

    private void RestorePulse()
    {
        if (!pulsing)
        {
            return;
        }

        pulsing = false;
        gameplay.targetRed.transform.localScale = redScale;
        gameplay.targetBlue.transform.localScale = blueScale;
    }

    private void SetSkipVisible(bool visible)
    {
        if (skipButton != null && skipButton.gameObject.activeSelf != visible)
        {
            skipButton.gameObject.SetActive(visible);
            input?.SetTutorialSkipArea(visible ? (RectTransform)skipButton.transform : null, canvas);
        }
    }

    private void Skip()
    {
        if (active && !applicationPaused && view.CanPresentTutorial && account.IsReady &&
            account.PlayerId == attemptProfile && store.TrySkipLevelOneTutorial(attemptProfile))
        {
            EndAttempt();
        }
    }

    private void StopVisuals()
    {
        hand?.Clear();
        RestorePulse();
        SetSkipVisible(false);
        if (!active)
        {
            return;
        }

        for (int i = 0; i < controls.Length; i++)
        {
            controls[i].gameObject.SetActive(controlWasActive[i]);
        }

        active = false;
    }
}

