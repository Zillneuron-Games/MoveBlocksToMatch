using NUnit.Framework;
using static GameplayTestHarness;

/// <summary>Undo (EDirection.None), step counting, level completion, best steps and the error rules of AGame.</summary>
[TestFixture]
public class UndoAndCompletionTests
{
    private GameplayTestHarness harness;

    [SetUp]
    public void SetUp()
    {
        harness = new GameplayTestHarness();
    }

    [TearDown]
    public void TearDown()
    {
        harness.Dispose();
    }

    private TestGame Build(Vector2Int red, Vector2Int blue, Vector2Int redTarget, Vector2Int blueTarget, Vector2Int[] mobiles = null, Vector2Int[] statics = null, int id = 50, int best = 0)
    {
        return harness.CreateGame(MakeLevel(id, 10, red, blue, redTarget, blueTarget, mobiles, statics), bestAttempt: best);
    }

    // ---------- Undo ----------

    [Test]
    public void UndoRestoresPreviousPositionsAndStepCount()
    {
        TestGame g = Build(P(0, 0), P(3, 2), P(6, 4), P(6, 3));
        g.Move(EDirection.Right);
        string afterFirst = g.Snapshot();
        g.Move(EDirection.Up);

        Assert.IsTrue(g.Move(EDirection.None));

        Assert.AreEqual(afterFirst, g.Snapshot());
        Assert.AreEqual(1, g.Game.StepsCount);
        g.AssertInvariants("undo");
    }

    [Test]
    public void UndoAtStartDoesNothing()
    {
        TestGame g = Build(P(0, 0), P(3, 2), P(6, 4), P(6, 3));
        string start = g.Snapshot();

        Assert.IsFalse(g.Move(EDirection.None), "undo with no move made must not start a transit");

        Assert.AreEqual(start, g.Snapshot());
        Assert.AreEqual(0, g.Game.StepsCount);
        Assert.AreEqual(1, g.History.Count);
        g.AssertInvariants("undo at start");
    }

    [Test]
    public void UndoAllTheWayBackThenOneMoreIsANoOp()
    {
        TestGame g = Build(P(0, 0), P(3, 2), P(6, 4), P(6, 3));
        string start = g.Snapshot();
        g.Move(EDirection.Right);
        g.Move(EDirection.Up);
        g.Move(EDirection.Right);

        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(g.Move(EDirection.None), "undo " + (i + 1));
            g.AssertInvariants("undo " + (i + 1));
        }

        Assert.AreEqual(start, g.Snapshot());
        Assert.AreEqual(0, g.Game.StepsCount);
        Assert.IsFalse(g.Move(EDirection.None));
        Assert.AreEqual(start, g.Snapshot());
    }

    [Test]
    public void NoOpMoveIsNotRecordedSoUndoSkipsIt()
    {
        TestGame g = Build(P(0, 4), P(1, 4), P(6, 0), P(5, 0));
        string start = g.Snapshot();
        Assert.IsTrue(g.Move(EDirection.Right));   // blue (2,4), red follows to (1,4)
        Assert.IsFalse(g.Move(EDirection.Up));     // both already at the top wall

        g.Move(EDirection.None);

        Assert.AreEqual(start, g.Snapshot());
        Assert.AreEqual(0, g.Game.StepsCount);
    }

    /// <summary>
    /// Regression: undoing a chain move where the leading block comes first in resolve order (red ahead of blue)
    /// used to free the tile red had just been restored onto, leaving red on an "Empty" tile.
    /// </summary>
    [Test]
    public void UndoOfChainMoveKeepsTileOccupancyConsistent_RedLeading()
    {
        TestGame g = Build(P(2, 3), P(2, 2), P(6, 4), P(6, 3));
        g.Move(EDirection.Up);    // red (2,4), blue (2,3)
        Assert.AreEqual("2,4;2,3", g.Snapshot());

        g.Move(EDirection.None);

        Assert.AreEqual("2,3;2,2", g.Snapshot());
        g.AssertInvariants("undo of red-led chain");
    }

    /// <summary>Consequence of the same defect: after the bad undo a grey block could slide onto red's tile.</summary>
    [Test]
    public void AfterUndoOfChainNoTwoBlocksCanShareATile()
    {
        // Static at (3,3) holds red in place on the next move to the right.
        TestGame g = Build(P(2, 3), P(2, 2), P(6, 4), P(6, 3), mobiles: new[] { P(1, 3) }, statics: new[] { P(3, 3) });
        g.Move(EDirection.Up);    // red (2,4), blue (2,3), grey (1,4)
        g.Move(EDirection.None);  // back to red (2,3), blue (2,2), grey (1,3)
        g.Move(EDirection.Right); // red is blocked by the static, blue goes to (3,2); grey must stay behind red

        Assert.AreEqual("2,3;3,2;1,3", g.Snapshot());
        g.AssertInvariants("move after undo");
    }

    [Test]
    public void UndoOfMovesWithGreyBlocksKeepsOccupancyConsistent()
    {
        TestGame g = Build(P(1, 1), P(3, 1), P(6, 4), P(6, 3), mobiles: new[] { P(2, 1), P(4, 1) });
        string start = g.Snapshot();
        g.Move(EDirection.Right);   // whole row x = 1..4 shifts right
        g.Move(EDirection.Right);
        g.Move(EDirection.Up);

        g.Move(EDirection.None);
        g.AssertInvariants("undo 1");
        g.Move(EDirection.None);
        g.AssertInvariants("undo 2");
        g.Move(EDirection.None);
        g.AssertInvariants("undo 3");

        Assert.AreEqual(start, g.Snapshot());
    }

    // ---------- Completion ----------

    [Test]
    public void WinWhenEveryColoredBlockIsOnItsOwnTarget()
    {
        TestGame g = Build(P(1, 0), P(1, 2), P(2, 0), P(2, 2));

        g.Game.MoveBlocks(EDirection.Right);
        Assert.AreEqual(0, g.WinEvents, "completion is only checked after the slide has landed");
        g.FinishTransit();

        Assert.AreEqual(1, g.WinEvents);
        Assert.AreEqual(1, g.Game.StepsCount);
        Assert.AreEqual(0, g.Errors.Count);
    }

    [Test]
    public void NoWinWhenColorsAreOnEachOthersTargets()
    {
        TestGame g = Build(P(1, 0), P(1, 2), P(2, 2), P(2, 0));

        g.Move(EDirection.Right);

        Assert.AreEqual(0, g.WinEvents);
    }

    [Test]
    public void NoWinWithOnlyOneColorOnTarget()
    {
        TestGame g = Build(P(1, 0), P(1, 2), P(2, 0), P(4, 4));

        g.Move(EDirection.Right);

        Assert.AreEqual(0, g.WinEvents);
    }

    [Test]
    public void GreyBlockOnTheRedTargetIsNotAWin()
    {
        // After the move: grey (2,4) sits on red's target, blue (2,2) is on its target, red (1,0) is not.
        TestGame g = Build(P(0, 0), P(1, 2), P(2, 4), P(2, 2), mobiles: new[] { P(1, 4) });

        g.Move(EDirection.Right);

        Assert.AreEqual("1,0;2,2;2,4", g.Snapshot());
        Assert.AreEqual(0, g.WinEvents);
    }

    [Test]
    public void TripleGameNeedsGreenOnTargetToo()
    {
        LevelData level = MakeLevel(50, 10, P(1, 0), P(1, 2), P(2, 0), P(2, 2), green: P(1, 4), greenTarget: P(3, 4));
        TestGame g = harness.CreateGame(level);

        g.Move(EDirection.Right);
        Assert.AreEqual(0, g.WinEvents, "red and blue on target, green one tile short");

        g.Move(EDirection.Right); // all three move to x = 3: green lands, red and blue leave their targets
        Assert.AreEqual(0, g.WinEvents);
    }

    [Test]
    public void TripleGameWinsWhenAllThreeLand()
    {
        LevelData level = MakeLevel(50, 10, P(1, 0), P(1, 2), P(2, 0), P(2, 2), green: P(1, 4), greenTarget: P(2, 4));
        TestGame g = harness.CreateGame(level);

        g.Move(EDirection.Right);

        Assert.AreEqual(1, g.WinEvents);
    }

    [TestCase(0, 1)]
    [TestCase(5, 1)]
    [TestCase(1, 1)]
    [TestCase(int.MaxValue, 1)]
    public void BestStepsAfterWinIsTheLowerOfOldBestAndThisWin(int previousBest, int expectedBest)
    {
        TestGame g = Build(P(1, 0), P(1, 2), P(2, 0), P(2, 2), best: previousBest);

        g.Move(EDirection.Right);

        Assert.AreEqual(1, g.WinEvents);
        Assert.AreEqual(expectedBest, g.Game.BestStepsCount);
        Assert.AreEqual(expectedBest, g.Game.DynamicData.BestAttempt);
    }

    [Test]
    public void BestStepsIsKeptWhenThisWinIsWorse()
    {
        // Win in 3: right, up, down? Use a level that needs three moves: red (0,0)->(3,0), blue (0,2)->(3,2).
        TestGame g = Build(P(0, 0), P(0, 2), P(3, 0), P(3, 2), best: 2);

        g.Move(EDirection.Right);
        g.Move(EDirection.Right);
        g.Move(EDirection.Right);

        Assert.AreEqual(1, g.WinEvents);
        Assert.AreEqual(3, g.Game.StepsCount);
        Assert.AreEqual(2, g.Game.BestStepsCount);
    }

    /// <summary>Regression: level 1 starts with the "unlocked, not completed" sentinel int.MaxValue; the menu showed it as the best score.</summary>
    [Test]
    public void BestStepsIsZeroBeforeAnyWinEvenWithTheLevelOneSentinel()
    {
        TestGame g = Build(P(0, 0), P(0, 2), P(3, 0), P(3, 2), id: 1, best: int.MaxValue);

        Assert.AreEqual(0, g.Game.BestStepsCount);
    }

    [Test]
    public void WinFiresExactlyOnceForTheWinningMove()
    {
        TestGame g = Build(P(1, 0), P(1, 2), P(2, 0), P(2, 2));
        g.Move(EDirection.Right);

        Assert.AreEqual(1, g.WinEvents);
        Assert.AreEqual(1, g.TransitOverEvents);
    }

    // ---------- Errors ----------

    [Test]
    public void LevelOneErrorsWhenRedAndBlueShareAColumn()
    {
        // Red is held by a static at (1,0); blue slides from x = 3 to x = 2 = red's column.
        TestGame g = Build(P(2, 0), P(3, 1), P(6, 4), P(6, 3), statics: new[] { P(1, 0) }, id: 1);

        g.Move(EDirection.Left);

        Assert.AreEqual("2,0;2,1", g.Snapshot());
        CollectionAssert.AreEqual(new[] { EErrorType.AvailableSteps }, g.Errors);
    }

    [Test]
    public void SameColumnIsNotAnErrorOnOtherLevels()
    {
        TestGame g = Build(P(2, 0), P(3, 1), P(6, 4), P(6, 3), statics: new[] { P(1, 0) }, id: 2);

        g.Move(EDirection.Left);

        Assert.AreEqual(0, g.Errors.Count);
    }

    [Test]
    public void TooManyStepsErrorAfterMaximumSteps()
    {
        int maximum = harness.Settings.MaximumSteps;
        Assert.Greater(maximum, 0);
        TestGame g = Build(P(0, 0), P(0, 2), P(6, 4), P(6, 3));
        g.FrameDelta = 1f;

        // Shuttle right/left: every move is effective and never wins. Bounded by maximum + 1 iterations.
        for (int i = 0; i < maximum; i++)
        {
            Assert.IsTrue(g.Move(i % 2 == 0 ? EDirection.Right : EDirection.Left));
        }

        Assert.AreEqual(maximum, g.Game.StepsCount);
        Assert.AreEqual(0, g.Errors.Count, "reaching exactly the maximum is allowed");

        g.Move(EDirection.Right);

        CollectionAssert.AreEqual(new[] { EErrorType.StepsCount }, g.Errors);
        g.AssertInvariants("after maximum");
    }
}
