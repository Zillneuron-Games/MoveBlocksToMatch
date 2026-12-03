using NUnit.Framework;
using static GameplayTestHarness;

/// <summary>
/// Movement rules of AGame.MoveBlocks on hand-built boards. Expected positions are worked out by hand from the rules
/// (board 7 x 5, EDirection.Up = +y, Right = +x; every colored and grey block tries to move exactly one tile;
/// a block may follow into a tile vacated in the same move; statics, walls and other blocks stop it; targets never block).
/// Targets are placed where the colored blocks cannot reach them in one move, so no test wins by accident.
/// </summary>
[TestFixture]
public class MovementRulesTests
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

    private TestGame Build(Vector2Int red, Vector2Int blue, Vector2Int[] mobiles = null, Vector2Int[] statics = null, int id = 50)
    {
        LevelData level = MakeLevel(id, 10, red, blue, P(6, 4), P(6, 3), mobiles, statics);
        return harness.CreateGame(level);
    }

    [TestCase(EDirection.Up, 3, 3)]
    [TestCase(EDirection.Down, 3, 1)]
    [TestCase(EDirection.Left, 2, 2)]
    [TestCase(EDirection.Right, 4, 2)]
    public void EachDirectionMovesOneTileAlongItsAxis(EDirection direction, int expectedX, int expectedY)
    {
        TestGame g = Build(P(3, 2), P(0, 0));

        g.Move(direction);

        Assert.AreEqual(P(expectedX, expectedY), g.PositionOf(g.Colored[0]));
        g.AssertInvariants(direction.ToString());
    }

    [Test]
    public void BlockMovesExactlyOneTileEvenWithFreeSpaceAhead()
    {
        TestGame g = Build(P(0, 0), P(0, 4));

        g.Move(EDirection.Right);

        Assert.AreEqual(P(1, 0), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(1, 4), g.PositionOf(g.Colored[1]));
    }

    [Test]
    public void MoveIntoWallChangesNothingAndCountsNoStep()
    {
        TestGame g = Build(P(3, 4), P(0, 4));
        string before = g.Snapshot();

        bool changed = g.Move(EDirection.Up);

        Assert.IsFalse(changed, "a move that moves no block must not start a transit");
        Assert.AreEqual(before, g.Snapshot());
        Assert.AreEqual(0, g.Game.StepsCount);
        Assert.AreEqual(0, g.FinalTransformEvents);
        Assert.AreEqual(1, g.History.Count, "no history entry for a no-op move");
        g.AssertInvariants("no-op");
    }

    [Test]
    public void BlockedBlockStaysWhileOthersMove()
    {
        TestGame g = Build(P(3, 4), P(0, 2));

        g.Move(EDirection.Up);

        Assert.AreEqual(P(3, 4), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(0, 3), g.PositionOf(g.Colored[1]));
        Assert.AreEqual(1, g.Game.StepsCount);
    }

    [Test]
    public void StaticBlockStopsMovement()
    {
        TestGame g = Build(P(2, 2), P(0, 0), statics: new[] { P(2, 3) });

        g.Move(EDirection.Up);

        Assert.AreEqual(P(2, 2), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(0, 1), g.PositionOf(g.Colored[1]));
        Assert.AreEqual(P(2, 3), g.Statics[0].CurrentTile.Position, "statics never move");
        g.AssertInvariants("static");
    }

    [Test]
    public void BlockFollowsIntoTileVacatedInTheSameMove_RedBehindBlue()
    {
        // Red is processed first but is blocked by blue; blue moves, then red follows in the next pass.
        TestGame g = Build(P(2, 2), P(2, 3));

        g.Move(EDirection.Up);

        Assert.AreEqual(P(2, 3), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(2, 4), g.PositionOf(g.Colored[1]));
        Assert.AreEqual(1, g.Game.StepsCount, "one step however many blocks moved");
    }

    [Test]
    public void BlockFollowsIntoTileVacatedInTheSameMove_BlueBehindRed()
    {
        TestGame g = Build(P(2, 3), P(2, 2));

        g.Move(EDirection.Up);

        Assert.AreEqual(P(2, 4), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(2, 3), g.PositionOf(g.Colored[1]));
    }

    [Test]
    public void ChainAgainstWallDoesNotMove()
    {
        TestGame g = Build(P(2, 3), P(2, 4));

        bool changed = g.Move(EDirection.Up);

        Assert.IsFalse(changed);
        Assert.AreEqual(P(2, 3), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(2, 4), g.PositionOf(g.Colored[1]));
    }

    [Test]
    public void ChainAgainstStaticDoesNotMove()
    {
        TestGame g = Build(P(2, 1), P(2, 2), statics: new[] { P(2, 3) });

        Assert.IsFalse(g.Move(EDirection.Up));
        Assert.AreEqual(P(2, 1), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(P(2, 2), g.PositionOf(g.Colored[1]));
    }

    [Test]
    public void LongChainOfColoredAndGreyBlocksAgainstWallDoesNotMove()
    {
        TestGame g = Build(P(3, 0), P(4, 0), mobiles: new[] { P(5, 0), P(6, 0) });

        Assert.IsFalse(g.Move(EDirection.Right));
        Assert.AreEqual("3,0;4,0;5,0;6,0", g.Snapshot());
    }

    [Test]
    public void ChainWithOneGapMovesUpToTheBlockAtTheWall()
    {
        // Blocks at x = 2,3,4 slide; the grey block already at the wall (x = 6) stays.
        TestGame g = Build(P(2, 0), P(3, 0), mobiles: new[] { P(4, 0), P(6, 0) });

        g.Move(EDirection.Right);

        Assert.AreEqual("3,0;4,0;5,0;6,0", g.Snapshot());
        g.AssertInvariants("gap chain");
    }

    [Test]
    public void GreyBlocksMoveAndPushNothing_TheyOnlyFollowTheSameRules()
    {
        TestGame g = Build(P(3, 1), P(0, 0), mobiles: new[] { P(4, 1) });

        g.Move(EDirection.Right);

        Assert.AreEqual("4,1;1,0;5,1", g.Snapshot());
    }

    [Test]
    public void TargetTilesDoNotBlockMovement()
    {
        // Blue's target sits at (1,2); red slides onto it. A target is not an obstacle and red on blue's target is not a win.
        LevelData level = MakeLevel(50, 10, P(1, 1), P(5, 0), P(6, 4), P(1, 2));
        TestGame g = harness.CreateGame(level);

        g.Move(EDirection.Up);

        Assert.AreEqual(P(1, 2), g.PositionOf(g.Colored[0]));
        Assert.AreEqual(0, g.WinEvents);
    }

    [Test]
    public void GreenBlockMovesInTripleGame()
    {
        LevelData level = MakeLevel(50, 10, P(0, 0), P(1, 0), P(6, 4), P(6, 3), green: P(2, 0), greenTarget: P(6, 2));
        Assert.IsFalse(level.IsDoubleGame);
        TestGame g = harness.CreateGame(level);

        g.Move(EDirection.Up);

        Assert.AreEqual("0,1;1,1;2,1", g.Snapshot());
        g.AssertInvariants("triple");
    }

    [Test]
    public void EveryEffectiveMoveAddsExactlyOneStepAndOneHistoryEntry()
    {
        TestGame g = Build(P(0, 0), P(0, 2));

        g.Move(EDirection.Right);   // both move: red (1,0), blue (1,2)
        g.Move(EDirection.Up);      // both move: red (1,1), blue (1,3)
        g.Move(EDirection.Up);      // both move: red (1,2), blue (1,4)
        g.Move(EDirection.Up);      // only red moves: red (1,3); blue is at the wall
        g.Move(EDirection.Up);      // nothing moves: red is stopped by blue

        Assert.AreEqual("1,3;1,4", g.Snapshot());
        Assert.AreEqual(4, g.Game.StepsCount);
        Assert.AreEqual(5, g.History.Count);
        Assert.AreEqual(4, g.FinalTransformEvents);
        Assert.AreEqual(4, g.TransitOverEvents);
        g.AssertInvariants("steps");
    }
}
