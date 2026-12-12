using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zillneuron.Blockmates.Services.SignIn;

[TestFixture]
public class GameplayHintTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly EInputEvent[] Swipes = { EInputEvent.Up, EInputEvent.Down, EInputEvent.Left, EInputEvent.Right };

    private GameObject root;
    private GameplayManager manager;
    private GameplayView view;
    private DirectionalHintIndicator overlay;
    private Image image;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Gameplay hint test") { hideFlags = HideFlags.HideAndDontSave };
        manager = root.AddComponent<GameplayManager>();
        view = root.AddComponent<GameplayView>();
        var arrow = new GameObject("Hint arrow", typeof(Image));
        arrow.transform.SetParent(root.transform);
        overlay = arrow.AddComponent<DirectionalHintIndicator>();
        image = arrow.GetComponent<Image>();
        var cell = new GameObject("Hint cell", typeof(RectTransform)).GetComponent<RectTransform>();
        cell.SetParent(root.transform, false);
        SetField(overlay, "arrowImage", image);
        SetField(overlay, "cellReference", cell);
        SetField(view, "gameplayManager", manager);
        SetField(view, "directionalHint", overlay);
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static IEnumerable<TestCaseData> MovePairs()
    {
        foreach (EInputEvent hint in Swipes)
        {
            foreach (EInputEvent move in Swipes)
            {
                yield return new TestCaseData(hint, move);
            }
        }
    }

    [TestCaseSource(nameof(MovePairs))]
    public void AcceptedSwipeClearsEveryHintBeforeTheBlocksFinishMoving(EInputEvent hint, EInputEvent move)
    {
        using var harness = new GameplayTestHarness();
        TestGame game = CreateGame(harness, GameplayTestHarness.P(2, 1), GameplayTestHarness.P(4, 3));
        StartHint(hint);
        string initial = game.Snapshot();

        SendInput(move);

        Assert.That(game.Snapshot(), Is.Not.EqualTo(initial));
        Assert.That(game.FinalTransformEvents, Is.EqualTo(1));
        Assert.That(game.TransitOverEvents, Is.Zero);
        Assert.That(image.enabled, Is.False);
        overlay.Resume();
        overlay.Advance(10f);
        Assert.That(image.enabled, Is.False);
    }

    [TestCase(EInputEvent.Up, 0, 1, 0, 3)]
    [TestCase(EInputEvent.Down, 6, 1, 6, 3)]
    [TestCase(EInputEvent.Left, 2, 0, 4, 0)]
    [TestCase(EInputEvent.Right, 2, 4, 4, 4)]
    public void BlockedSwipeKeepsTheHint(EInputEvent move, int redX, int redY, int blueX, int blueY)
    {
        using var harness = new GameplayTestHarness();
        TestGame game = CreateGame(harness, GameplayTestHarness.P(redX, redY), GameplayTestHarness.P(blueX, blueY));
        StartHint(move);
        string initial = game.Snapshot();
        var position = image.rectTransform.anchoredPosition;

        SendInput(move);
        overlay.Advance(.05f);

        Assert.That(game.Snapshot(), Is.EqualTo(initial));
        Assert.That(game.FinalTransformEvents, Is.Zero);
        Assert.That(image.enabled, Is.True);
        Assert.That(image.rectTransform.anchoredPosition, Is.Not.EqualTo(position));
    }

    [Test]
    public void UndoWithoutHistoryKeepsHintAndUndoWithHistoryClearsIt()
    {
        using var harness = new GameplayTestHarness();
        TestGame game = CreateGame(harness, GameplayTestHarness.P(2, 1), GameplayTestHarness.P(4, 3));
        string initial = game.Snapshot();
        StartHint(EInputEvent.Right);

        SendInput(EInputEvent.Back);
        Assert.That(game.Snapshot(), Is.EqualTo(initial));
        Assert.That(image.enabled, Is.True);

        SendInput(EInputEvent.Right);
        game.FinishTransit();
        SetField(manager, "gameplayState", EGameplayState.Gameplay);
        StartHint(EInputEvent.Right);
        SendInput(EInputEvent.Back);
        Assert.That(game.Snapshot(), Is.EqualTo(initial));
        Assert.That(image.enabled, Is.False);
    }

    [Test]
    public void WinningMoveClearsHintBeforeCompletionAndCannotRestoreIt()
    {
        using var harness = new GameplayTestHarness();
        TestGame game = CreateGame(harness, GameplayTestHarness.P(2, 1), GameplayTestHarness.P(4, 3),
            GameplayTestHarness.P(2, 2), GameplayTestHarness.P(4, 4));
        StartHint(EInputEvent.Up);

        SendInput(EInputEvent.Right);
        Assert.That(game.WinEvents, Is.Zero);
        Assert.That(image.enabled, Is.False);

        game.FinishTransit();
        Assert.That(game.WinEvents, Is.EqualTo(1));
        overlay.Resume();
        overlay.Advance(5f);
        Assert.That(image.enabled, Is.False);
    }

    [Test]
    public void NestedModalClosureRetainsSuspensionUntilTheDimmerCloses()
    {
        var dimmer = new GameObject("Dialog dimmer");
        dimmer.transform.SetParent(root.transform);
        dimmer.SetActive(false);
        SetField(view, "dialogDimmer", dimmer);
        var inputInstance = typeof(InputManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        object priorInput = inputInstance.GetValue(null);
        var input = root.AddComponent<InputManager>();
        inputInstance.SetValue(null, input);
        try
        {
            StartHint(EInputEvent.Down);
            var position = image.rectTransform.anchoredPosition;
            var alpha = image.color.a;
            var rotation = image.rectTransform.localRotation;

            view.Pause();
            dimmer.SetActive(true);
            view.Pause();
            view.Resume();
            overlay.Advance(12f);
            Assert.That(image.enabled, Is.False);
            Assert.That(typeof(InputManager).GetField("isActive", PrivateInstance).GetValue(input), Is.False);

            dimmer.SetActive(false);
            view.Resume();
            Assert.That(image.enabled, Is.True);
            Assert.That(image.rectTransform.anchoredPosition, Is.EqualTo(position));
            Assert.That(image.rectTransform.localRotation, Is.EqualTo(rotation));
            Assert.That(image.color.a, Is.EqualTo(alpha));
        }
        finally
        {
            inputInstance.SetValue(null, priorInput);
        }
    }

    [Test]
    public void DisablingAndReenablingViewPreservesTheHint()
    {
        StartHint(EInputEvent.Left);
        var position = image.rectTransform.anchoredPosition;
        var disable = typeof(GameplayView).GetMethod("OnDisable", PrivateInstance);
        disable.Invoke(view, null);
        overlay.Advance(10f);
        Assert.That(image.enabled, Is.False);
        typeof(GameplayView).GetMethod("OnEnable", PrivateInstance).Invoke(view, null);
        try
        {
            Assert.That(image.enabled, Is.True);
            Assert.That(image.rectTransform.anchoredPosition, Is.EqualTo(position));
        }
        finally
        {
            disable.Invoke(view, null);
        }
    }

    [Test]
    public void ReconstructingGameplayHidesOverlayAndDiscardsPendingHint()
    {
        StartHint(EInputEvent.Right);
        FieldInfo pendingHint = typeof(GameplayManager).GetField("hintSearch", PrivateInstance);
        pendingHint.SetValue(manager, new TaskCompletionSource<Vector2Int>().Task);

        view.Construct();

        Assert.That(image.enabled, Is.False);
        Assert.That(pendingHint.GetValue(manager), Is.Null);
        overlay.Resume();
        overlay.Advance(10f);
        Assert.That(image.enabled, Is.False);
    }

    [UnityTest]
    public IEnumerator RealHintSpendHappensOnceAcrossRepeatsAndResumption()
    {
        using var harness = new GameplayTestHarness();
        using var account = new AccountTestRig();
        using var accountOverride = new SingletonOverride<AccountService>(account.Account);
        Task initialize = account.Account.InitializeAsync();
        yield return AccountTestRig.Await(initialize);
        AccountTestRig.Check(initialize);
        Task play = account.Account.PlayAsGuestAsync();
        yield return AccountTestRig.Await(play);
        AccountTestRig.Check(play);
        account.Account.SetHints(3);

        CreateGame(harness, GameplayTestHarness.P(2, 1), GameplayTestHarness.P(4, 3),
            GameplayTestHarness.P(2, 2), GameplayTestHarness.P(4, 4));
        SetField(manager, "hintUsed", true);
        var show = (Action<EDirection>)typeof(GameplayView).GetMethod("ShowHint", PrivateInstance)
            .CreateDelegate(typeof(Action<EDirection>), view);
        int publications = 0;
        manager.onShowHint += direction => { publications++; show(direction); };

        SendInput(EInputEvent.Hint);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (publications == 0 && clock.Elapsed.TotalSeconds < 15)
        {
            yield return null;
        }

        Assert.That(publications, Is.EqualTo(1));
        Assert.That(account.Account.Hints, Is.EqualTo(2));
        overlay.Advance(30f);
        overlay.Suspend();
        overlay.Advance(10f);
        overlay.Resume();
        Assert.That(image.enabled, Is.True);
        SendInput(EInputEvent.Hint);
        Assert.That(typeof(GameplayManager).GetField("hintSearch", PrivateInstance).GetValue(manager), Is.Null);
        Assert.That(publications, Is.EqualTo(1));
        Assert.That(account.Account.Hints, Is.EqualTo(2));
        yield return account.Drain();
    }

    private TestGame CreateGame(GameplayTestHarness harness, Vector2Int red, Vector2Int blue,
        Vector2Int? redTarget = null, Vector2Int? blueTarget = null)
    {
        TestGame game = harness.CreateGame(GameplayTestHarness.MakeLevel(50, 10, red, blue,
            redTarget ?? GameplayTestHarness.P(5, 0), blueTarget ?? GameplayTestHarness.P(5, 4)));
        SetField(manager, "currentGame", game.Game);
        SetField(manager, "gameplayState", EGameplayState.Gameplay);
        game.Game.eventFinalTransform += (EventHandler<EventArgs>)typeof(GameplayManager)
            .GetMethod("HandleFinalTransform", PrivateInstance).CreateDelegate(typeof(EventHandler<EventArgs>), manager);
        manager.onBoardMoveAccepted += (Action)typeof(GameplayView).GetMethod("ClearHintVisualization", PrivateInstance)
            .CreateDelegate(typeof(Action), view);
        return game;
    }

    private void StartHint(EInputEvent hint)
    {
        EDirection logical = hint switch
        {
            EInputEvent.Up => EDirection.Left,
            EInputEvent.Down => EDirection.Right,
            EInputEvent.Left => EDirection.Down,
            _ => EDirection.Up,
        };
        typeof(GameplayView).GetMethod("ShowHint", PrivateInstance).Invoke(view, new object[] { logical });
        overlay.Advance(.36f);
        Assert.That(image.enabled, Is.True);
    }

    private void SendInput(EInputEvent input)
    {
        typeof(GameplayManager).GetMethod("HandleInputEvent", PrivateInstance)
            .Invoke(manager, new object[] { this, new InputEventArgs(input) });
    }

    private static void SetField(object receiver, string name, object value)
    {
        receiver.GetType().GetField(name, PrivateInstance).SetValue(receiver, value);
    }
}

