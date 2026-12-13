using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Validation of every shipped level (Resources/Data/1..N.json): structure, scene capacity, solvability by replaying
/// an independent shortest solution through the real AGame, and in-game hint reliability (following the real Hint
/// solver with the shipped search limit must finish the level). Levels are never modified.
/// </summary>
[TestFixture]
public class LevelDatabaseTests
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    private static GlobalSettings Settings => AssetDatabase.LoadAssetAtPath<GlobalSettings>(GameplayTestHarness.GlobalSettingsPath);

    private static int LevelCount => Settings.LevelsCount;

    public static IEnumerable<int> AllLevels()
    {
        int count = AssetDatabase.LoadAssetAtPath<GlobalSettings>(GameplayTestHarness.GlobalSettingsPath).LevelsCount;
        for (int id = 1; id <= count; id++)
        {
            yield return id;
        }
    }

    // ---------- Database shape ----------

    [Test]
    public void EveryConfiguredLevelExistsAndNoExtraLevelIsShipped()
    {
        for (int id = 1; id <= LevelCount; id++)
        {
            Assert.IsNotNull(Resources.Load<TextAsset>("Data/" + id), "missing level " + id);
        }

        Assert.IsNull(Resources.Load<TextAsset>("Data/" + (LevelCount + 1)), "a level beyond LevelsCount is shipped but unreachable");
        Assert.AreEqual(LevelCount, OracleSolutions.Shortest.Length, "oracle data must cover every level");
    }

    [Test]
    public void NoTwoLevelsHaveTheSameLayout()
    {
        var layouts = new Dictionary<string, int>();
        for (int id = 1; id <= LevelCount; id++)
        {
            LevelData l = GameplayTestHarness.LoadLevel(id);
            string key = JsonUtility.ToJson(new LevelData
            {
                Red = l.Red, Blue = l.Blue, Green = l.Green, RedTarget = l.RedTarget, BlueTarget = l.BlueTarget, GreenTarget = l.GreenTarget,
                Mobiles = l.Mobiles, Statics = l.Statics,
            });
            Assert.IsFalse(layouts.TryGetValue(key, out int other), $"level {id} duplicates level {other}");
            layouts[key] = id;
        }
    }

    [TestCaseSource(nameof(AllLevels))]
    public void LevelStructureIsValid(int id)
    {
        LevelData l = GameplayTestHarness.LoadLevel(id);
        int w = GameplayTestHarness.BoardWidth, h = GameplayTestHarness.BoardHeight;

        Assert.AreEqual(id, l.Id, "Id must match the file name (progress is stored by Id)");
        Assert.Greater(l.MinimumStepsCount, 0, "MinimumStepsCount");

        var colored = new List<Vector2Int> { l.Red, l.Blue };
        var targets = new List<Vector2Int> { l.RedTarget, l.BlueTarget };
        if (l.IsDoubleGame)
        {
            // Convention used by LevelData.IsDoubleGame: a two-color level stores Green == GreenTarget (both 0,0).
            Assert.AreEqual(new Vector2Int(0, 0), l.Green, "two-color level: unused Green should be (0,0)");
        }
        else
        {
            colored.Add(l.Green);
            targets.Add(l.GreenTarget);
        }

        var mobiles = l.Mobiles ?? new List<Vector2Int>();
        var statics = l.Statics ?? new List<Vector2Int>();
        var all = new List<Vector2Int>();
        all.AddRange(colored);
        all.AddRange(mobiles);
        all.AddRange(statics);
        all.AddRange(targets);
        foreach (Vector2Int p in all)
        {
            Assert.That(p.x >= 0 && p.x < w && p.y >= 0 && p.y < h, $"position {p.x},{p.y} outside the {w}x{h} board");
        }

        var occupied = new HashSet<Vector2Int>();
        foreach (Vector2Int p in colored) Assert.IsTrue(occupied.Add(p), $"colored blocks overlap at {p.x},{p.y}");
        foreach (Vector2Int p in mobiles) Assert.IsTrue(occupied.Add(p), $"grey block overlaps at {p.x},{p.y}");
        foreach (Vector2Int p in statics) Assert.IsTrue(occupied.Add(p), $"static overlaps at {p.x},{p.y}");

        var staticSet = new HashSet<Vector2Int>(statics);
        var targetSet = new HashSet<Vector2Int>();
        foreach (Vector2Int t in targets)
        {
            Assert.IsTrue(targetSet.Add(t), $"two targets on {t.x},{t.y}");
            Assert.IsFalse(staticSet.Contains(t), $"target {t.x},{t.y} is under a static block (unreachable)");
        }

        bool solvedAtStart = true;
        for (int i = 0; i < colored.Count; i++)
        {
            solvedAtStart &= colored[i] == targets[i];
        }

        Assert.IsFalse(solvedAtStart, "level starts already solved");
    }

    [Test]
    public void SceneHasEnoughBlockObjectsForTheLargestLevel()
    {
        string scene = File.ReadAllText(ScenePath).Replace("\r\n", "\n");
        int mobileCapacity = CountArrayEntries(scene, "mobileBlocks");
        int staticCapacity = CountArrayEntries(scene, "staticBlocks");

        int maxMobiles = 0, maxStatics = 0;
        for (int id = 1; id <= LevelCount; id++)
        {
            LevelData l = GameplayTestHarness.LoadLevel(id);
            maxMobiles = Math.Max(maxMobiles, l.Mobiles?.Count ?? 0);
            maxStatics = Math.Max(maxStatics, l.Statics?.Count ?? 0);
        }

        TestContext.WriteLine($"grey blocks: max {maxMobiles} of {mobileCapacity} scene objects; statics: max {maxStatics} of {staticCapacity}");
        Assert.LessOrEqual(maxMobiles, mobileCapacity, "GameplayManager.mobileBlocks is too short for a level");
        Assert.LessOrEqual(maxStatics, staticCapacity, "GameplayManager.staticBlocks is too short for a level");
    }

    /// <summary>
    /// The saved scene uses one arrow overlay and the inverse of the gameplay input mapping.
    /// </summary>
    [Test]
    public void HintArrowsMatchTheInputMapping()
    {
        var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        try
        {
            var views = new List<GameplayView>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                views.AddRange(root.GetComponentsInChildren<GameplayView>(true));
            }

            Assert.That(views, Has.Count.EqualTo(1));
            var view = new SerializedObject(views[0]);
            var indicators = views[0].GetComponentsInChildren<DirectionalHintIndicator>(true);
            Assert.That(indicators, Has.Length.EqualTo(1));
            Assert.That(view.FindProperty("directionalHint").objectReferenceValue, Is.SameAs(indicators[0]));
            Assert.That(indicators[0].transform.parent, Is.SameAs(view.FindProperty("boardElements").objectReferenceValue));
            Image arrow = indicators[0].GetComponent<Image>();
            Assert.That(AssetDatabase.GetAssetPath(arrow.sprite), Is.EqualTo("Assets/Art/UI/Gameplay/ArrowIcon.png"));
            Assert.That(arrow.raycastTarget, Is.False);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        Assert.That(GameplayView.HintSwipeDirection(EDirection.Up), Is.EqualTo(Vector2.right));
        Assert.That(GameplayView.HintSwipeDirection(EDirection.Down), Is.EqualTo(Vector2.left));
        Assert.That(GameplayView.HintSwipeDirection(EDirection.Left), Is.EqualTo(Vector2.up));
        Assert.That(GameplayView.HintSwipeDirection(EDirection.Right), Is.EqualTo(Vector2.down));
        using var fixture = new TutorialSceneFixture("EN");
        using var harness = new GameplayTestHarness();
        var directions = new[] { EDirection.Up, EDirection.Down, EDirection.Left, EDirection.Right };
        var input = new[] { EInputEvent.Right, EInputEvent.Left, EInputEvent.Up, EInputEvent.Down };
        for (int i = 0; i < directions.Length; i++)
        {
            fixture.StartLevel();
            harness.ReleaseBlockObjects();
            var expected = harness.CreateGame(GameplayTestHarness.LoadLevel(1));
            Assert.That(expected.Move(directions[i]), Is.True);
            fixture.Play(input[i]);
            var positions = fixture.Positions();
            Assert.That(positions[0], Is.EqualTo(expected.PositionOf(expected.Colored[0])));
            Assert.That(positions[1], Is.EqualTo(expected.PositionOf(expected.Colored[1])));
        }
    }

    // ---------- Solvability (independent oracle replayed through the real engine) ----------

    [TestCaseSource(nameof(AllLevels))]
    public void ShortestKnownSolutionSolvesTheLevelInTheRealEngine(int id)
    {
        LevelData level = GameplayTestHarness.LoadLevel(id);
        string solution = OracleSolutions.Shortest[id - 1];

        using (var harness = new GameplayTestHarness())
        {
            TestGame g = harness.CreateGame(level);
            for (int i = 0; i < solution.Length; i++)
            {
                Assert.AreEqual(0, g.WinEvents, $"won early, before move {i + 1}");
                Assert.IsTrue(g.Move(TestGame.FromLetter(solution[i])), $"move {i + 1} ({solution[i]}) did not change the board");
                Assert.AreEqual(0, g.Errors.Count, $"error after move {i + 1}");
                g.AssertInvariants($"level {id} move {i + 1}");
            }

            Assert.AreEqual(1, g.WinEvents, "the known solution must complete the level");
            Assert.AreEqual(solution.Length, g.Game.StepsCount);
            Assert.AreEqual(solution.Length, g.Game.BestStepsCount);
            Assert.LessOrEqual(solution.Length, level.MinimumStepsCount, "3 stars must be reachable: the configured minimum cannot be below the true minimum");
            if (solution.Length < level.MinimumStepsCount)
            {
                TestContext.WriteLine($"level {id}: configured minimum {level.MinimumStepsCount}, shortest solution {solution.Length}");
            }
        }
    }

    /// <summary>Data finding, not a failure: lists levels whose configured "minimal steps" is above the shortest solution.</summary>
    [Test]
    public void ReportConfiguredMinimumsAboveTheShortestSolution()
    {
        var lines = new List<string>();
        for (int id = 1; id <= LevelCount; id++)
        {
            int configured = GameplayTestHarness.LoadLevel(id).MinimumStepsCount;
            int shortest = OracleSolutions.Shortest[id - 1].Length;
            Assert.LessOrEqual(shortest, configured, "level " + id);
            if (shortest < configured)
            {
                lines.Add($"{id}:{configured}>{shortest}");
            }
        }

        TestContext.WriteLine($"{lines.Count} of {LevelCount} levels list a minimum above the shortest solution: " + string.Join(", ", lines));
    }

    // ---------- Hint reliability ----------

    /// <summary>
    /// From the start position, repeatedly ask the real Hint solver (shipped search limit) and play its move.
    /// Every hint must be available, must move something, must never trigger an error, and the level must be finished
    /// within a bounded number of moves (no hint loops).
    /// </summary>
    [TestCaseSource(nameof(AllLevels))]
    public void FollowingHintsFromTheStartFinishesTheLevel(int id)
    {
        LevelData level = GameplayTestHarness.LoadLevel(id);
        int limit = Settings.HintMaxSearchStates;
        int shortest = OracleSolutions.Shortest[id - 1].Length;
        int maxMoves = shortest * 3 + 30;
        long slowestMs = 0;

        using (var harness = new GameplayTestHarness())
        {
            TestGame g = harness.CreateGame(level);
            int moves = 0;
            while (g.WinEvents == 0)
            {
                Assert.Less(moves, maxMoves, $"hints did not finish the level within {maxMoves} moves (shortest {shortest})");
                var watch = Stopwatch.StartNew();
                Vector2Int hint = new Hint(g.Game.GetBoardState(), limit).GetHint();
                slowestMs = Math.Max(slowestMs, watch.ElapsedMilliseconds);
                EDirection direction = TestGame.FromHint(hint);

                Assert.AreNotEqual(EDirection.None, direction, $"no hint available after {moves} hinted moves");
                Assert.IsTrue(g.Move(direction), $"hint {direction} after {moves} moves did not move any block");
                Assert.AreEqual(0, g.Errors.Count, "a hinted move caused an error");
                moves++;
            }

            TestContext.WriteLine($"level {id}: solved by hints in {moves} moves (shortest {shortest}); slowest hint {slowestMs} ms");
        }
    }

    /// <summary>
    /// Hints from mid-game positions: a deterministic random walk (seeded by level id) of up to 6 moves, then hints to the end.
    /// A position from which the solver finds no route within its limit is reported, not failed (the game then shows no hint and spends none).
    /// </summary>
    [TestCaseSource(nameof(AllLevels))]
    public void FollowingHintsFromAMidGamePositionFinishesTheLevel(int id)
    {
        LevelData level = GameplayTestHarness.LoadLevel(id);
        int limit = Settings.HintMaxSearchStates;
        int shortest = OracleSolutions.Shortest[id - 1].Length;
        var random = new System.Random(1000 + id);

        using (var harness = new GameplayTestHarness())
        {
            TestGame g = harness.CreateGame(level);
            for (int i = 0; i < 6 && g.WinEvents == 0 && g.Errors.Count == 0; i++)
            {
                g.Move((EDirection)random.Next(4));
            }

            if (g.WinEvents > 0 || g.Errors.Count > 0)
            {
                Assert.Pass("random walk ended the game (win or level rule) before hints were needed");
            }

            int maxMoves = shortest * 3 + 40;
            int moves = 0;
            while (g.WinEvents == 0)
            {
                Assert.Less(moves, maxMoves, "hints did not finish the level (possible hint loop)");
                EDirection direction = TestGame.FromHint(new Hint(g.Game.GetBoardState(), limit).GetHint());
                if (direction == EDirection.None)
                {
                    Assert.AreEqual(0, moves, "a hint was available earlier on this route but not now");
                    Assert.Inconclusive($"no hint within {limit} states from position {g.Snapshot()} (game shows none and spends none)");
                }

                Assert.IsTrue(g.Move(direction), "hinted move did not move any block");
                Assert.AreEqual(0, g.Errors.Count, "a hinted move caused an error");
                moves++;
            }

            TestContext.WriteLine($"level {id}: from {g.Snapshot()} solved by hints in {moves} moves");
        }
    }

    [Test]
    public void HintIsNoneWhenTheBoardIsAlreadySolved()
    {
        using (var harness = new GameplayTestHarness())
        {
            LevelData level = GameplayTestHarness.MakeLevel(50, 1, new Vector2Int(1, 0), new Vector2Int(1, 2), new Vector2Int(2, 0), new Vector2Int(2, 2));
            TestGame g = harness.CreateGame(level);
            g.Move(EDirection.Right);
            Assert.AreEqual(1, g.WinEvents);

            Assert.AreEqual(Direction2D.None, new Hint(g.Game.GetBoardState(), Settings.HintMaxSearchStates).GetHint());
        }
    }

    [Test]
    public void HintIsNoneWhenNoRouteExists()
    {
        using (var harness = new GameplayTestHarness())
        {
            // Red is walled into a corner pocket by statics and can never reach (6,4).
            LevelData level = GameplayTestHarness.MakeLevel(50, 1, new Vector2Int(0, 0), new Vector2Int(3, 3), new Vector2Int(6, 4), new Vector2Int(3, 4),
                statics: new[] { new Vector2Int(1, 0), new Vector2Int(0, 1) });
            TestGame g = harness.CreateGame(level);

            Assert.AreEqual(Direction2D.None, new Hint(g.Game.GetBoardState(), Settings.HintMaxSearchStates).GetHint());
        }
    }

    // ---------- helpers ----------

    private static int CountArrayEntries(string scene, string field)
    {
        MatchCollection matches = Regex.Matches(scene, @"\n  " + field + @":\n((?:  - \{fileID: \d+\}\n)+)");
        Assert.AreEqual(1, matches.Count, field + " must appear exactly once in the scene");
        return Regex.Matches(matches[0].Groups[1].Value, "fileID").Count;
    }

}
