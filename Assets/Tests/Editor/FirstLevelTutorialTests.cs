using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.UILayout;

public class FirstLevelTutorialTests
{
    private static readonly EDirection[] Moves = { EDirection.Up, EDirection.Down, EDirection.Left, EDirection.Right };

    [Test]
    public void EveryReachableGuidanceEntryShortensTheRealEngineSolution()
    {
        using var harness = new GameplayTestHarness();
        LevelData level = GameplayTestHarness.LoadLevel(1);
        Assert.That(LevelOneGuidance.MatchesLayout(level), Is.True);
        var start = (Red: level.Red, Blue: level.Blue);
        var goal = (Red: level.RedTarget, Blue: level.BlueTarget);
        var grid = harness.CreateGrid();
        var states = new HashSet<(Vector2Int Red, Vector2Int Blue)> { start };
        var search = new Queue<(Vector2Int Red, Vector2Int Blue)>();
        var edges = new Dictionary<((Vector2Int, Vector2Int), EDirection), (Vector2Int, Vector2Int)>();
        var predecessors = new Dictionary<(Vector2Int, Vector2Int), List<(Vector2Int, Vector2Int)>>();
        search.Enqueue(start);
        while (search.TryDequeue(out var state))
        {
            if (state == goal)
            {
                continue;
            }

            foreach (EDirection direction in Moves)
            {
                harness.ReleaseBlockObjects();
                grid.Clear();
                level.Red = state.Red;
                level.Blue = state.Blue;
                var test = harness.CreateGame(level, grid);
                test.FrameDelta = 1f;
                if (!test.Move(direction) || test.Errors.Count > 0)
                {
                    continue;
                }

                var next = (test.PositionOf(test.Colored[0]), test.PositionOf(test.Colored[1]));
                edges.Add((state, direction), next);
                if (!predecessors.TryGetValue(next, out var incoming))
                {
                    incoming = new List<(Vector2Int, Vector2Int)>();
                    predecessors.Add(next, incoming);
                }
                incoming.Add(state);
                if (states.Add(next))
                {
                    search.Enqueue(next);
                }
            }
        }

        var distances = new Dictionary<(Vector2Int, Vector2Int), int> { [goal] = 0 };
        search.Enqueue(goal);
        while (search.TryDequeue(out var state))
        {
            if (!predecessors.TryGetValue(state, out var incoming))
            {
                continue;
            }
            foreach (var previous in incoming)
            {
                if (distances.TryAdd(previous, distances[state] + 1))
                {
                    search.Enqueue(previous);
                }
            }
        }

        Assert.That(states, Has.Count.EqualTo(162));
        Assert.That(distances, Has.Count.EqualTo(162));
        Assert.That(distances[start], Is.EqualTo(8));
        Assert.That(LevelOneGuidance.ScreenDirection(goal.Red, goal.Blue), Is.EqualTo(Vector2.zero));
        for (int red = 0; red < 35; red++)
        {
            for (int blue = 0; blue < 35; blue++)
            {
                var state = (new Vector2Int(red / 5, red % 5), new Vector2Int(blue / 5, blue % 5));
                Vector2 suggested = LevelOneGuidance.ScreenDirection(state.Item1, state.Item2);
                if (!distances.TryGetValue(state, out int remaining) || remaining == 0)
                {
                    Assert.That(suggested, Is.EqualTo(Vector2.zero), state.ToString());
                    continue;
                }
                var direction = Moves.Single(move => GameplayView.HintSwipeDirection(move) == suggested);
                Assert.That(edges.TryGetValue((state, direction), out var next), Is.True, state.ToString());
                Assert.That(distances[next], Is.EqualTo(remaining - 1), state.ToString());
            }
        }

        level = GameplayTestHarness.LoadLevel(1);
        level.RedTarget += Direction2D.Up;
        Assert.That(LevelOneGuidance.MatchesLayout(level), Is.False);
    }

    [TestCase(EInputEvent.Up, 0, 1)]
    [TestCase(EInputEvent.Down, 0, 1)]
    [TestCase(EInputEvent.Left, 0, 1)]
    [TestCase(EInputEvent.Right, 1, 0)]
    public void OpeningMoveSelectsTheNextCueOnSettlement(EInputEvent opening, int x, int y)
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        Assert.That(fixture.Direction, Is.EqualTo(Vector2.up));
        Assert.That(fixture.Send(opening), Is.True);
        Assert.That(fixture.Hand.enabled, Is.False);
        fixture.Tick(.2f);
        Assert.That(fixture.Hand.enabled, Is.False, "The accepted move is still in transit.");
        fixture.Land();
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(1));
        Assert.That(fixture.Direction, Is.EqualTo(new Vector2(x, y)));
        Assert.That(fixture.Hand.enabled, Is.True);
    }

    [Test]
    public void OnlyAnEligibleReadyLevelOneProfileSeesTheTutorial()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.SetReady(false);
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        fixture.SetReady(true);
        fixture.Tick(.2f);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True, "The incomplete sentinel is eligible.");
        fixture.SetCompletion(8);
        fixture.Tick(.2f);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False, "Late progress removes the active tutorial.");
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        fixture.SelectNewProfile();
        fixture.StartLevel(2);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
        fixture.SelectNewProfile();
        fixture.Tick(.2f);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False, "An old board cannot reactivate for a new profile.");
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void SkipPreservesBoardHistoryHintsAndControlsAtEveryStage(int stage)
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.Controls.Single(control => control.name == "UndoButton").GetComponent<Button>().interactable = false;
        var states = fixture.Controls.Select(x => (x.gameObject.activeSelf, x.GetComponent<Button>().interactable)).ToArray();
        fixture.StartLevel();
        if (stage >= 1) fixture.Play(EInputEvent.Up);
        if (stage >= 2) fixture.Play(EInputEvent.Up);
        if (stage >= 3) fixture.Tick(.8f);
        var board = fixture.Positions();
        int steps = fixture.Game.StepsCount;
        int hints = fixture.Account.Hints;
        string player = fixture.Account.PlayerId;
        Assert.That(fixture.Controls.All(c => !c.gameObject.activeSelf), Is.True);
        fixture.Skip.onClick.Invoke();
        Assert.That(fixture.Hand.enabled, Is.False);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        Assert.That(fixture.Controls.Select(x => (x.gameObject.activeSelf, x.GetComponent<Button>().interactable)), Is.EqualTo(states));
        Assert.That(fixture.Positions(), Is.EqualTo(board));
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(steps));
        Assert.That(fixture.Account.Hints, Is.EqualTo(hints));
        Assert.That(fixture.Account.LevelsDynamics[0].BestAttempt, Is.EqualTo(int.MaxValue));
        Assert.That(fixture.Store.HasSkippedLevelOneTutorial(player), Is.True);
        Assert.That(fixture.Manager.targetRed.transform.localScale, Is.EqualTo(fixture.TargetScale));
        if (steps > 0)
        {
            fixture.Play(EInputEvent.Back);
            Assert.That(fixture.Game.StepsCount, Is.EqualTo(steps - 1), "The existing Undo history survives Skip.");
        }
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        fixture.SelectNewProfile();
        Assert.That(fixture.Store.TrySkipLevelOneTutorial(player), Is.False);
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
        fixture.Store.Delete(player);
        Assert.That(fixture.Store.HasSkippedLevelOneTutorial(player), Is.False);
    }

    [Test]
    public void PulseYieldsToTheNextMoveAndGuidanceContinues()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        fixture.Play(EInputEvent.Left);
        fixture.Play(EInputEvent.Up);
        fixture.Tick(.2f);
        Assert.That(fixture.Hand.enabled, Is.False);
        Assert.That(fixture.Manager.targetRed.transform.localScale.x, Is.GreaterThan(fixture.TargetScale.x));
        Assert.That(fixture.Manager.targetBlue.transform.localScale.x, Is.EqualTo(fixture.Manager.targetRed.transform.localScale.x).Within(.0001f));

        fixture.Send(EInputEvent.Left);
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(2));
        Assert.That(fixture.Pulsing, Is.True);
        Assert.That(fixture.Send(fixture.SuggestedInput), Is.True);
        Assert.That(fixture.Manager.targetRed.transform.localScale, Is.EqualTo(fixture.TargetScale));
        Assert.That(fixture.Hand.enabled, Is.False);
        fixture.Land();
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(3));
        Assert.That(fixture.Hand.enabled, Is.True);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
        Assert.That(fixture.Store.HasSkippedLevelOneTutorial(fixture.Account.PlayerId), Is.False);
    }

    [Test]
    public void FailureAndRestartRetainEligibilityAndAWinUsesTheResultFlow()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        for (int i = 0; i < 5 && !fixture.Failure.gameObject.activeSelf; i++)
        {
            fixture.Play(EInputEvent.Up);
        }
        Assert.That(fixture.Failure.gameObject.activeSelf, Is.True);
        Assert.That(fixture.Failure.Message, Is.EqualTo("The blocks are on the same row. No sequence of moves can bring them to their matching targets."));
        Assert.That(fixture.Hand.enabled, Is.False);
        Assert.That(fixture.Store.HasSkippedLevelOneTutorial(fixture.Account.PlayerId), Is.False);
        fixture.Failure.OnClick_Ok();
        fixture.Tick(.2f);
        Assert.That(fixture.Hand.enabled, Is.True);
        Assert.That(fixture.Direction, Is.EqualTo(Vector2.up));
        fixture.FollowToWin();
        Assert.That(fixture.Result.gameObject.activeSelf, Is.True);
        Assert.That(fixture.Hand.enabled, Is.False);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(8));
        Assert.That(fixture.Account.LevelsDynamics[0].BestAttempt, Is.EqualTo(8));
        Assert.That(fixture.Store.HasSkippedLevelOneTutorial(fixture.Account.PlayerId), Is.False);
        Assert.That(fixture.Account.Hints, Is.EqualTo(3));
    }

    [TestCase("EN", "The blocks are on the same row. No sequence of moves can bring them to their matching targets.", "Restart")]
    [TestCase("FR", "Les blocs sont sur la même ligne. Aucune suite de déplacements ne peut les amener sur leurs cibles respectives.", "Rejouer")]
    [TestCase("ES", "Los bloques están en la misma fila. Ninguna secuencia de movimientos puede llevarlos a sus objetivos del mismo color.", "Repetir")]
    public void SameRowUsesTheCenteredLocalizedBodyAndExistingRestart(string language, string body, string restart)
    {
        using var fixture = new TutorialSceneFixture(language);
        var dialog = new SerializedObject(fixture.Failure);
        var message = (TMP_Text)dialog.FindProperty("messageText").objectReferenceValue;
        var label = (TMP_Text)dialog.FindProperty("okButtonText").objectReferenceValue;
        var rect = message.rectTransform;
        var ordinary = (rect.anchorMin, rect.anchorMax, rect.sizeDelta, rect.anchoredPosition);
        fixture.StartLevel();
        for (int i = 0; i < 5 && !fixture.Failure.gameObject.activeSelf; i++)
        {
            fixture.Play(EInputEvent.Up);
        }

        Assert.That(fixture.Failure.gameObject.activeSelf, Is.True);
        Assert.That(message.text, Is.EqualTo(body));
        Assert.That(message.alignment, Is.EqualTo(TextAlignmentOptions.Center));
        Assert.That(label.text, Is.EqualTo(restart));
        Assert.That(rect.anchorMin.x, Is.Zero);
        Assert.That(rect.anchorMax.x, Is.EqualTo(1f));
        Assert.That(rect.sizeDelta.x, Is.LessThan(0f));

        fixture.Failure.OnClick_Ok();
        fixture.StartLevel(2);
        fixture.Call(fixture.View, "ShowError", EErrorType.AvailableSteps);
        Assert.That(message.text, Is.EqualTo(LocalizationManager.Instance.GetPhrase(PhraseCollection.ErrorAvailableSteps)));
        Assert.That(message.alignment, Is.EqualTo(TextAlignmentOptions.Center));
        Assert.That((rect.anchorMin, rect.anchorMax, rect.sizeDelta, rect.anchoredPosition), Is.EqualTo(ordinary));
    }

    [Test]
    public void LeavingAnIncompleteAttemptDoesNotPersistItsTeachingStage()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        fixture.Play(EInputEvent.Up);
        fixture.Play(EInputEvent.Up);
        fixture.Tick(.85f);
        fixture.Play(fixture.SuggestedInput);
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(3));
        fixture.Tutorial.EndAttempt();
        Assert.That(fixture.Hand.enabled, Is.False);
        Assert.That(fixture.Store.HasSkippedLevelOneTutorial(fixture.Account.PlayerId), Is.False);
        fixture.StartLevel();
        Assert.That(fixture.Game.StepsCount, Is.Zero);
        Assert.That(fixture.Direction, Is.EqualTo(Vector2.up));
        Assert.That(fixture.Hand.enabled, Is.True);
    }

    [Test]
    public void SkipAfterModalResumesAnInterruptedPulseRestoresBothTargets()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        fixture.Play(EInputEvent.Up);
        fixture.Play(EInputEvent.Up);
        fixture.Tick(.25f);
        var pulsed = fixture.Manager.targetRed.transform.localScale;
        fixture.View.Pause();
        fixture.Tick(2f);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        Assert.That(fixture.Manager.targetRed.transform.localScale, Is.EqualTo(pulsed));
        fixture.View.Resume();
        fixture.Tick(0f);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
        Assert.That(fixture.Pulsing, Is.True);
        var board = fixture.Positions();
        fixture.Skip.onClick.Invoke();
        Assert.That(fixture.Manager.targetRed.transform.localScale, Is.EqualTo(fixture.TargetScale));
        Assert.That(fixture.Manager.targetBlue.transform.localScale, Is.EqualTo(fixture.TargetScale));
        Assert.That(fixture.Game.StepsCount, Is.EqualTo(2));
        Assert.That(fixture.Positions(), Is.EqualTo(board));
        Assert.That(fixture.Controls.All(c => c.gameObject.activeSelf), Is.True);
    }

    [Test]
    public void LocalSkipSurvivesStoreRecreationAndGuestSlotDeletionKeepsLinkedSkip()
    {
        using var fixture = new TutorialSceneFixture("EN");
        const string guest = PlayerPrefsSandbox.GuestId;
        const string guestPreference = "tutorial_level_1_v1_skipped_" + guest;
        string linked = fixture.Account.PlayerId;
        bool hadGuestPreference = PlayerPrefs.HasKey(guestPreference);
        int savedGuestPreference = PlayerPrefs.GetInt(guestPreference);
        var serviceObject = new GameObject("Fresh test data store") { hideFlags = HideFlags.HideAndDontSave };
        serviceObject.SetActive(false);
        try
        {
            PlayerPrefs.DeleteKey(guestPreference);
            fixture.Store.SelectAccount(guest);
            Assert.That(fixture.Store.TrySkipLevelOneTutorial(guest), Is.True);
            Assert.That(fixture.Store.HasSkippedLevelOneTutorial(linked), Is.False);
            var reloaded = serviceObject.AddComponent<DataStoreService>();
            reloaded.SelectAccount(guest);
            Assert.That(reloaded.HasSkippedLevelOneTutorial(guest), Is.True);
            reloaded.SelectAccount(linked);
            Assert.That(reloaded.TrySkipLevelOneTutorial(linked), Is.True);
            reloaded.Delete(guest);
            Assert.That(reloaded.HasSkippedLevelOneTutorial(guest), Is.False);
            Assert.That(reloaded.HasSkippedLevelOneTutorial(linked), Is.True);
        }
        finally
        {
            fixture.Store.SelectAccount(linked);
            if (hadGuestPreference) PlayerPrefs.SetInt(guestPreference, savedGuestPreference);
            else PlayerPrefs.DeleteKey(guestPreference);
            PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(serviceObject);
        }
    }

    [Test]
    public void ModalSuspendsTheSamePhaseAndOrdinaryArrowHasPriority()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        fixture.Tick(.28f);
        Vector2 handPosition = fixture.Hand.rectTransform.anchoredPosition;
        fixture.View.Pause();
        fixture.Tick(3f);
        Assert.That(fixture.Hand.enabled, Is.False);
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.False);
        fixture.View.Resume();
        fixture.Tick(0f);
        Assert.That(fixture.Hand.enabled, Is.True);
        Assert.That(fixture.Hand.rectTransform.anchoredPosition, Is.EqualTo(handPosition));
        fixture.Call(fixture.View, "ShowHint", EDirection.Down);
        fixture.Tick(.2f);
        Assert.That(fixture.Arrow.enabled, Is.True);
        Assert.That(fixture.Hand.enabled, Is.False);
        fixture.Call(fixture.View, "ClearHintVisualization");
        fixture.Tick(.2f);
        Assert.That(fixture.Arrow.enabled, Is.False);
        Assert.That(fixture.Hand.enabled, Is.True);
        fixture.Call(fixture.View, "ShowHint", EDirection.Down);
        fixture.Skip.onClick.Invoke();
        Assert.That(fixture.Arrow.enabled, Is.True, "Skip leaves an independent ordinary hint active.");
        Assert.That(fixture.Account.Hints, Is.EqualTo(3));
    }

    [Test]
    public void SkipKeepsAuthoredGeometryAcrossActivationAndBoardRefits()
    {
        using var fixture = new TutorialSceneFixture("EN");
        var skip = (RectTransform)fixture.Skip.transform;
        var viewport = (RectTransform)fixture.View.transform;
        var safeArea = (RectTransform)viewport.parent;
        var hitTarget = fixture.Skip.GetComponent<Graphic>();
        Assert.That(hitTarget, Is.Not.Null);
        Assert.That(hitTarget.raycastTarget, Is.True);
        Assert.That(hitTarget.color.a, Is.Zero);
        Assert.That(fixture.Skip.targetGraphic.raycastTarget, Is.False);

        // An authored rail can differ from the combined resting bounds of ordinary controls.
        skip.anchoredPosition += new Vector2(19f, 13f);
        skip.sizeDelta += new Vector2(43f, 21f);
        var authored = CaptureLayout(skip);
        viewport.sizeDelta += new Vector2(1200f, 2200f);
        Canvas.ForceUpdateCanvases();
        fixture.Call(fixture.View, "RefreshBoardFit");
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
        Assert.That(CaptureLayout(skip), Is.EqualTo(authored));

        safeArea.anchorMin += new Vector2(.02f, .04f);
        viewport.sizeDelta += new Vector2(-150f, 180f);
        Canvas.ForceUpdateCanvases();
        fixture.Call(fixture.View, "RefreshBoardFit");
        Assert.That(CaptureLayout(skip), Is.EqualTo(authored));

        var grid = (RectTransform)viewport.Find("Grid");
        var fittedBoard = CaptureLayout(grid);
        fixture.Skip.onClick.Invoke();
        fixture.Call(fixture.View, "RefreshBoardFit");
        Assert.That(fixture.Controls.All(control => control.gameObject.activeSelf), Is.True);
        Assert.That(CaptureLayout(grid), Is.EqualTo(fittedBoard));

        fixture.SelectNewProfile();
        fixture.StartLevel();
        Assert.That(fixture.Skip.gameObject.activeSelf, Is.True);
        Assert.That(CaptureLayout(skip), Is.EqualTo(authored));
        Assert.That(CaptureLayout(grid), Is.EqualTo(fittedBoard));

        static (Vector2, Vector2, Vector2, Vector2, Vector2, Vector3) CaptureLayout(RectTransform rect) =>
            (rect.anchorMin, rect.anchorMax, rect.pivot, rect.anchoredPosition, rect.sizeDelta, rect.localScale);
    }

    [Test]
    public void SkipFingerRemainsExcludedAfterDragOutHideMultiTouchAndCancel()
    {
        using var fixture = new TutorialSceneFixture("EN");
        fixture.StartLevel();
        var input = fixture.Input;
        input.TrackTutorialTouch(7, TouchPhase.Began, true, true);
        input.TrackTutorialTouch(8, TouchPhase.Began, false, false);
        input.SetTutorialSkipArea(null, null);
        input.TrackTutorialTouch(7, TouchPhase.Moved, false, true);
        Assert.That(input.IsTutorialSwipeFinger(7), Is.False);
        input.TrackTutorialTouch(7, TouchPhase.Ended, false, true);
        input.TrackTutorialTouch(8, TouchPhase.Moved, false, true);
        Assert.That(input.IsTutorialSwipeFinger(8), Is.False);
        input.TrackTutorialTouch(9, TouchPhase.Began, false, true);
        Assert.That(input.IsTutorialSwipeFinger(9), Is.True);
        input.TrackTutorialTouch(9, TouchPhase.Canceled, false, true);
        Assert.That(input.IsTutorialSwipeFinger(9), Is.False);
        input.TrackTutorialTouch(10, TouchPhase.Began, false, true);
        fixture.Call(input, "OnApplicationFocus", false);
        Assert.That(input.IsTutorialSwipeFinger(10), Is.False);
    }
}

// Uses the saved scene, real board, real view callbacks and local persistence on a temporary account.
// The ordinary service startup (and therefore external services) is intentionally bypassed in Edit Mode.
internal sealed class TutorialSceneFixture : IDisposable
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private readonly AccountTestRig rig;
    private readonly List<string> profiles = new();
    private readonly Stack<IDisposable> singletonOverrides = new();
    private readonly FieldInfo inputField = typeof(InputManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
    private readonly object priorInput;
    private readonly Stack<DialogBackgroundController> dimmers;
    private readonly DialogBackgroundController[] priorDimmers;
    private readonly ViewContext dialogs;
    public Scene Scene { get; }
    public GameObject[] Roots { get; }
    public GameplayView View { get; }
    public GameplayManager Manager { get; }
    public InputManager Input { get; }
    public AccountService Account => rig.Account;
    public DataStoreService Store { get; }
    public FirstLevelTutorial Tutorial { get; }
    public TutorialHandIndicator HandController { get; }
    public Image Hand { get; }
    public DirectionalHintIndicator ArrowController { get; }
    public Image Arrow { get; }
    public Button Skip { get; }
    public GameOverDialog Failure { get; }
    public ResultDialog Result { get; }
    public RectTransform[] Controls { get; }
    public RectTransform[] Hud { get; }
    public Vector3 TargetScale { get; private set; }
    public AGame Game => Get<AGame>(Manager, "currentGame");
    public Vector2 Direction => Get<Vector2>(Tutorial, "direction");
    public bool Pulsing => Get<bool>(Tutorial, "pulsing");
    public EInputEvent SuggestedInput => Direction == Vector2.up ? EInputEvent.Up : Direction == Vector2.down
        ? EInputEvent.Down : Direction == Vector2.left ? EInputEvent.Left : EInputEvent.Right;

    public TutorialSceneFixture(string language)
    {
        rig = new AccountTestRig();
        Store = Get<DataStoreService>(rig, "store");
        Scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        Roots = Scene.GetRootGameObjects();
        foreach (var root in Roots)
        {
            root.SetActive(root.name is "Main Camera" or "BackgroundCanvas" or "GameplayCanvas" or "DialogsCanvas");
        }
        priorInput = inputField.GetValue(null);
        dimmers = (Stack<DialogBackgroundController>)typeof(DialogBackgroundController)
            .GetField("dialogs", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        priorDimmers = dimmers.Reverse().ToArray();
        dimmers.Clear();

        View = One<GameplayView>();
        Tutorial = One<FirstLevelTutorial>();
        Manager = One<GameplayManager>();
        Input = One<InputManager>();
        dialogs = One<ViewContext>();
        Failure = One<GameOverDialog>();
        Result = One<ResultDialog>();
        HandController = One<TutorialHandIndicator>();
        Hand = HandController.GetComponent<Image>();
        ArrowController = One<DirectionalHintIndicator>();
        Arrow = ArrowController.GetComponent<Image>();
        Skip = Get<Button>(Tutorial, "skipButton");
        Controls = Get<RectTransform[]>(View, "boardControls");
        Hud = Get<RectTransform[]>(View, "boardHud");

        try
        {
            inputField.SetValue(null, Input);
            singletonOverrides.Push(new SingletonOverride<AccountService>(Account));
            singletonOverrides.Push(new SingletonOverride<DataStoreService>(Store));
            singletonOverrides.Push(new SingletonOverride<ViewContext>(dialogs));
            singletonOverrides.Push(new SingletonOverride<SoundManager>(One<SoundManager>()));
            var loc = One<LocalizationManager>();
            singletonOverrides.Push(new SingletonOverride<LocalizationManager>(loc));
            var translations = JsonUtility.FromJson<TranslationData>(
                File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Translations", language + ".json")));
            Set(loc, "translations", translations.Phrases.ToDictionary(p => p.Key, p => p.Value));
            var modalViews = All<ADialog>().ToDictionary(d => d.GetType().Name);
            Set(dialogs, "currentView", View);
            Set(dialogs, "dialogs", modalViews);
            foreach (var dialog in modalViews.Values) dialog.gameObject.SetActive(false);
            Get<GameObject>(View, "dialogDimmer").SetActive(false);
            Set(Manager, "gameBoardGrid", new GameBoardGrid(7, 5, Manager));
            Set(Account, "inventory", new InventoryData { HintsCount = 3 });
            Set(Account, "settings", SettingsData.CreateInitial());
            SelectNewProfile();
            SetReady(true);
            View.GetComponentInParent<Canvas>().enabled = true;
            Call(View, "OnInitialize");
            Call(View, "UpdateHints");
            Call(HandController, "Awake");
            Call(ArrowController, "Awake");
            Tutorial.BeginView(View, Manager, View.GetComponentInParent<Canvas>(), Controls, Input, Account, Store);
            Input.eventInput += Bind<EventHandler<InputEventArgs>>(Manager, "HandleInputEvent");
            Manager.onStartingLevel += Bind<Action>(View, "HandleStartingLevel");
            Manager.onStartGame += Bind<Action<int, int>>(View, "StartGame");
            Manager.onStepsUpdate += Bind<Action<int>>(View, "UpdateSteps");
            Manager.onBoardMoveAccepted += Bind<Action>(View, "HandleBoardMoveAccepted");
            Manager.onShowError += Bind<Action<EErrorType>>(View, "ShowError");
            Manager.onWinGame += Bind<Action<int, int, int, bool>>(View, "WinGame");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public T[] All<T>() where T : Component => Roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    private T One<T>() where T : Component => All<T>().Single();
    public void SetReady(bool ready) => Set(Account, "ready", ready);

    public void SetCompletion(int best)
    {
        var levels = new[] { new LevelDataDynamic(1, best, 1), new LevelDataDynamic(2, 0, 0) };
        Set(Account, "levelsDynamics", levels);
        Get<Action<LevelDataDynamic[]>>(Account, "OnLevelsChanged")?.Invoke(levels);
    }

    public void SelectNewProfile()
    {
        string profile = rig.Prefs.NewAccountId();
        profiles.Add(profile);
        Store.SelectAccount(profile);
        SetCompletion(int.MaxValue);
        Get<Action<string>>(Account, "OnAccountChanged")?.Invoke(Account.PlayerId);
    }

    public void StartLevel(int level = 1)
    {
        Set(Manager, "gameStartData", new LevelStartData(2, level,
            new[] { GameplayTestHarness.LoadLevel(1), GameplayTestHarness.LoadLevel(2) }, Account.LevelsDynamics));
        Call(Manager, "CreateGame", level);
        TargetScale = Manager.targetRed.transform.localScale;
        Tick(.2f);
    }

    public void Tick(float seconds)
    {
        Tutorial.Advance(seconds);
        HandController.Advance(seconds);
        ArrowController.Advance(seconds);
    }

    public bool Send(EInputEvent input) => (bool)Call(Input, "ThrowInputEvent", input);

    public void Land()
    {
        if (Get<EGameplayState>(Manager, "gameplayState") == EGameplayState.Transit)
        {
            Game.MoveBlockObjects(1f);
        }
        Tick(.02f);
    }

    public void Play(EInputEvent input)
    {
        Send(input);
        Land();
    }

    public void FollowToWin()
    {
        for (int i = 0; i < 8 && !Result.gameObject.activeSelf; i++)
        {
            if (Pulsing) Tick(.8f);
            Play(SuggestedInput);
        }
    }

    public Vector2Int[] Positions() => Game.GetBoardState().Pawns.Select(p => p.Position).ToArray();
    public object Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, Private).Invoke(obj, args);
    private static T Bind<T>(object obj, string method) where T : Delegate =>
        (T)obj.GetType().GetMethod(method, Private).CreateDelegate(typeof(T), obj);
    private static T Get<T>(object obj, string field) => (T)obj.GetType().GetField(field, Private).GetValue(obj);
    private static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj, value);

    public void Dispose()
    {
        if (Result != null && Result.gameObject.activeSelf) dialogs.HideDialog<ResultDialog>();
        if (Failure != null && Failure.gameObject.activeSelf) dialogs.HideDialog<GameOverDialog>();
        Tutorial?.EndView();
        if (Manager != null) Manager.CancelInvoke();
        if (Scene.IsValid()) EditorSceneManager.ClosePreviewScene(Scene);
        while (singletonOverrides.Count > 0) singletonOverrides.Pop().Dispose();
        inputField.SetValue(null, priorInput);
        dimmers.Clear();
        foreach (var dimmer in priorDimmers) dimmers.Push(dimmer);
        foreach (string profile in profiles) Store.Delete(profile);
        rig.Dispose();
    }
}
