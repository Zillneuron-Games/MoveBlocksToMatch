using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Property-based and stress tests on the real AGame with deterministic seeds (failures are reproducible from the seed,
/// sequence and action numbers in the message). The properties are checked against observed state only:
/// - after every action the board invariants hold (GameplayTestHarness/TestGame.AssertInvariants);
/// - a no-op move changes nothing; an effective move changes the position and adds exactly one step;
/// - undo restores exactly the position recorded before the last effective move;
/// - the level is won exactly when every colored block stands on its own target;
/// - an error is raised exactly when the level 1 rule (red and blue in one column) is broken.
/// Games are created, interrupted and destroyed on one reused grid and object pool, like GameplayManager does.
/// </summary>
[TestFixture]
public class RandomizedGameplayTests
{
    private const int ActionsPerSequence = 40;
    private const double UndoProbability = 0.25;

    private static LevelData[] levels;

    [OneTimeSetUp]
    public void LoadLevels()
    {
        int count = AssetDatabase.LoadAssetAtPath<GlobalSettings>(GameplayTestHarness.GlobalSettingsPath).LevelsCount;
        levels = new LevelData[count];
        for (int i = 0; i < count; i++)
        {
            levels[i] = GameplayTestHarness.LoadLevel(i + 1);
        }
    }

    [TestCase(100, 101)]
    [TestCase(1000, 2024)]
    [TestCase(10000, 777)]
    [TestCase(1000, 31337)]
    [TestCase(1000, 9001)]
    [TestCase(10000, 4096)]
    [Timeout(900000)]
    public void RandomMoveAndUndoSequencesKeepTheGameConsistent(int sequences, int seed)
    {
        var random = new System.Random(seed);
        int effectiveMoves = 0, noOps = 0, undos = 0, wins = 0, levelRuleErrors = 0;

        using (var harness = new GameplayTestHarness())
        {
            GameBoardGrid grid = harness.CreateGrid();
            TestGame previous = null;

            for (int s = 0; s < sequences; s++)
            {
                LevelData level = levels[random.Next(levels.Length)];
                if (previous != null)
                {
                    Recycle(harness, previous, grid);
                }

                TestGame g = harness.CreateGame(level, grid);
                g.FrameDelta = 1f;
                previous = g;
                string where = "seed " + seed + ", sequence " + s + ", level " + level.Id;
                g.AssertInvariants(where + ", start");

                var positions = new Stack<string>();
                positions.Push(g.Snapshot());

                for (int a = 0; a < ActionsPerSequence; a++)
                {
                    // Messages are built only on failure: this loop runs up to 400,000 times.
                    int action = a;
                    string Context() => where + ", action " + action;
                    string before = g.Snapshot();

                    if (random.NextDouble() < UndoProbability)
                    {
                        bool changed = g.Move(EDirection.None);
                        if (positions.Count > 1)
                        {
                            if (!changed) Assert.Fail(Context() + ": undo with history must start a transit");
                            positions.Pop();
                            if (positions.Peek() != g.Snapshot()) Assert.Fail(Context() + ": undo did not restore the previous position " + positions.Peek() + ", got " + g.Snapshot());
                            undos++;
                        }
                        else
                        {
                            if (changed || before != g.Snapshot()) Assert.Fail(Context() + ": undo at the start position changed something");
                        }
                    }
                    else
                    {
                        var direction = (EDirection)random.Next(4);
                        bool changed = g.Move(direction);
                        string after = g.Snapshot();
                        if (changed)
                        {
                            if (before == after) Assert.Fail(Context() + ": transit without movement");
                            positions.Push(after);
                            effectiveMoves++;
                        }
                        else
                        {
                            if (before != after) Assert.Fail(Context() + ": no-op " + direction + " changed the board");
                            noOps++;
                        }
                    }

                    if (positions.Count - 1 != g.Game.StepsCount) Assert.Fail(Context() + ": step count " + g.Game.StepsCount + ", expected " + (positions.Count - 1));
                    string violation = g.FindInvariantViolation();
                    if (violation != null) Assert.Fail(Context() + ": " + violation);

                    bool onTargets = true;
                    for (int i = 0; i < g.Colored.Count; i++)
                    {
                        onTargets &= g.PositionOf(g.Colored[i]) == g.Targets[i].CurrentTile.Position;
                    }

                    if ((onTargets ? 1 : 0) != g.WinEvents) Assert.Fail(Context() + ": win events " + g.WinEvents + " but on targets = " + onTargets);

                    bool levelRule = level.Id == 1 && g.PositionOf(g.Colored[0]).x == g.PositionOf(g.Colored[1]).x;
                    if (levelRule != g.Errors.Count > 0) Assert.Fail(Context() + ": error iff the level 1 column rule is broken (rule " + levelRule + ", errors " + g.Errors.Count + ")");
                    if (levelRule && (g.Errors.Count != 1 || g.Errors[0] != EErrorType.AvailableSteps)) Assert.Fail(Context() + ": expected one AvailableSteps error");

                    if (onTargets || levelRule)
                    {
                        // GameplayManager stops accepting moves here (Win/Error state).
                        wins += onTargets ? 1 : 0;
                        levelRuleErrors += levelRule ? 1 : 0;
                        break;
                    }
                }
            }

            Recycle(harness, previous, grid);
        }

        TestContext.WriteLine($"{sequences} sequences (seed {seed}): {effectiveMoves} moves, {noOps} no-op moves, {undos} undos, {wins} wins, {levelRuleErrors} level-1 rule errors");
        Assert.Greater(effectiveMoves, sequences, "the generator must exercise real moves");
        Assert.Greater(undos, 0, "the generator must exercise undo");
    }

    /// <summary>
    /// Lifecycle stress: create a game, play a few moves, sometimes interrupt a slide half-way (restart/next/quit mid-move),
    /// then tear it down exactly like GameplayManager.DestroyGame + gameBoardGrid.Clear and start the next one.
    /// Checks there is no state carried over (occupancy, transit flags, poses) and no growth in block objects.
    /// </summary>
    [TestCase(10)]
    [TestCase(100)]
    [TestCase(500)]
    [Timeout(900000)]
    public void CreatePlayInterruptAndDestroyGamesRepeatedly(int cycles)
    {
        var random = new System.Random(cycles);
        int interrupted = 0;
        int largestLevelObjects = 0;
        foreach (LevelData l in levels)
        {
            largestLevelObjects = Math.Max(largestLevelObjects, (l.IsDoubleGame ? 4 : 6) + (l.Mobiles?.Count ?? 0) + (l.Statics?.Count ?? 0));
        }

        long memoryBefore = GC.GetTotalMemory(true);

        using (var harness = new GameplayTestHarness())
        {
            GameBoardGrid grid = harness.CreateGrid();
            for (int c = 0; c < cycles; c++)
            {
                // Alternate between restarting the same level and moving on, as Restart and Next do.
                LevelData level = levels[(c / 2) % levels.Length];
                TestGame g = harness.CreateGame(level, grid);
                g.FrameDelta = 1f;
                string context = $"cycle {c}, level {level.Id}";

                g.AssertInvariants(context + ", fresh game");
                Assert.AreEqual(0, g.Game.StepsCount, context);
                Assert.AreEqual(ExpectedStart(level), g.Snapshot(), context + ": start position must come from the level data only");
                foreach (ABlock block in g.Movable)
                {
                    Assert.IsTrue(block.CurrentTile != null && !block.IsInTransit, context);
                }

                for (int m = 0; m < 3 && g.WinEvents == 0 && g.Errors.Count == 0; m++)
                {
                    g.Move((EDirection)random.Next(4));
                }

                if (random.Next(2) == 0 && g.WinEvents == 0 && g.Errors.Count == 0)
                {
                    int before = g.FinalTransformEvents;
                    g.Game.MoveBlocks((EDirection)random.Next(4));
                    if (g.FinalTransformEvents > before)
                    {
                        g.Game.MoveBlockObjects(0.01f); // part-way through the slide
                        interrupted++;
                    }
                }

                g.Game.StopBlockMotion();
                foreach (ABlock block in g.Movable)
                {
                    var rect = (RectTransform)harnessObjectOf(block).transform;
                    Assert.AreEqual((Vector2)block.CurrentTile.AnchoredPosition, rect.anchoredPosition, context + ": block not snapped to its tile after stop");
                    Assert.AreEqual(Quaternion.identity, rect.localRotation, context + ": tilt left after stop");
                    Assert.AreEqual(Vector3.one, rect.localScale, context + ": lift scale left after stop");
                }

                Recycle(harness, g, grid);
                foreach (GameObject obj in harness.BlockObjects)
                {
                    Assert.IsFalse(obj.activeSelf, context + ": block object still visible after the game was destroyed");
                }
            }

            Assert.LessOrEqual(harness.BlockObjects.Count, largestLevelObjects, "block objects must be reused, not accumulated");
        }

        long memoryAfter = GC.GetTotalMemory(true);
        TestContext.WriteLine($"{cycles} cycles, {interrupted} interrupted mid-slide; managed memory {memoryBefore / 1024} KB -> {memoryAfter / 1024} KB");
    }

    [Test]
    public void BlockObjectPoolNeverGrowsBeyondTheLargestLevel()
    {
        int largest = 0;
        foreach (LevelData l in levels)
        {
            largest = Math.Max(largest, (l.IsDoubleGame ? 4 : 6) + (l.Mobiles?.Count ?? 0) + (l.Statics?.Count ?? 0));
        }

        using (var harness = new GameplayTestHarness())
        {
            GameBoardGrid grid = harness.CreateGrid();
            for (int c = 0; c < levels.Length * 2; c++)
            {
                TestGame g = harness.CreateGame(levels[c % levels.Length], grid);
                Recycle(harness, g, grid);
            }

            Assert.AreEqual(largest, harness.BlockObjects.Count, "objects are reused across games, as the scene's fixed set is");
        }
    }

    private static string ExpectedStart(LevelData level)
    {
        var parts = new List<string> { level.Red.x + "," + level.Red.y, level.Blue.x + "," + level.Blue.y };
        if (!level.IsDoubleGame)
        {
            parts.Add(level.Green.x + "," + level.Green.y);
        }

        if (level.Mobiles != null)
        {
            foreach (Vector2Int p in level.Mobiles)
            {
                parts.Add(p.x + "," + p.y);
            }
        }

        return string.Join(";", parts);
    }

    private static readonly System.Reflection.FieldInfo BlockObjectField =
        typeof(ABlock).GetField("blockObject", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    private static GameObject harnessObjectOf(ABlock block)
    {
        return (GameObject)BlockObjectField.GetValue(block);
    }

    /// <summary>GameplayManager.DestroyGame + gameBoardGrid.Clear(), then the scene objects are free for the next game.</summary>
    private static void Recycle(GameplayTestHarness harness, TestGame game, GameBoardGrid grid)
    {
        game.Game.StopBlockMotion();
        game.Game.RemoveBlockObjects();
        grid.Clear();
        harness.ReleaseBlockObjects();
    }
}
