using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Zillneuron.Utilities;

/// <summary>
/// Isolated environment for gameplay tests.
/// Builds real AGame instances (DoubleGame/TripleGame and the real block classes) on hidden, never-saved
/// GameObjects, with a test-only SettingsManager (the project's GlobalSettings asset, read-only) and a silent
/// SoundManager swapped into the singletons for the duration of the test. No AccountService, PlayerPrefs,
/// cloud, ads, purchases or scene objects are touched; everything is destroyed and restored on Dispose.
/// </summary>
internal sealed class GameplayTestHarness : IDisposable, ITileObjectProvider
{
    public const int BoardWidth = 7;   // GameplayManager.LoadScene: new GameBoardGrid(7, 5, this)
    public const int BoardHeight = 5;
    public const float CellSize = 100f;
    public const string GlobalSettingsPath = "Assets/Settings/GlobalSettings.asset";

    private readonly GameObject root;
    private readonly GameObject[,] tileObjects = new GameObject[BoardWidth, BoardHeight];
    private readonly List<GameObject> blockObjects = new List<GameObject>();
    private int nextPooledBlock;
    private readonly IDisposable settingsOverride;
    private readonly IDisposable soundOverride;

    public GlobalSettings Settings { get; }

    public GameplayTestHarness()
    {
        Settings = AssetDatabase.LoadAssetAtPath<GlobalSettings>(GlobalSettingsPath);
        Assert.IsNotNull(Settings, "GlobalSettings asset not found at " + GlobalSettingsPath);

        root = new GameObject("GameplayTestHarness") { hideFlags = HideFlags.HideAndDontSave };

        // Inactive holder: components added here never run Awake, so no singleton bootstrap
        // (SoundManager.OnInstanceCreated would otherwise reach AccountService).
        GameObject services = new GameObject("Services") { hideFlags = HideFlags.HideAndDontSave };
        services.SetActive(false);
        services.transform.SetParent(root.transform, false);

        SettingsManager settingsManager = services.AddComponent<SettingsManager>();
        typeof(SettingsManager).GetField("globalSettings", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(settingsManager, Settings);
        SoundManager soundManager = services.AddComponent<SoundManager>(); // soundOn defaults to false: PlayMoveSound is a no-op.

        settingsOverride = new SingletonOverride<SettingsManager>(settingsManager);
        soundOverride = new SingletonOverride<SoundManager>(soundManager);

        GameObject board = new GameObject("Board", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
        board.transform.SetParent(root.transform, false);
        for (int x = 0; x < BoardWidth; x++)
        {
            for (int y = 0; y < BoardHeight; y++)
            {
                GameObject tile = new GameObject($"Tile {x},{y}", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
                tile.transform.SetParent(board.transform, false);
                ((RectTransform)tile.transform).anchoredPosition = new Vector2(x * CellSize, y * CellSize);
                tileObjects[x, y] = tile;
            }
        }
    }

    public GameObject GetTileObject(int x, int y)
    {
        return tileObjects[x, y];
    }

    public GameBoardGrid CreateGrid()
    {
        return new GameBoardGrid(BoardWidth, BoardHeight, this);
    }

    /// <summary>
    /// Block GameObjects are pooled like the scene's fixed set in GameplayManager: <see cref="ReleaseBlockObjects"/>
    /// makes every object available again for the next game, as CreateGame reuses the same scene objects.
    /// </summary>
    public GameObject CreateBlockObject(string name)
    {
        if (nextPooledBlock < blockObjects.Count)
        {
            GameObject pooled = blockObjects[nextPooledBlock++];
            pooled.name = name;
            return pooled;
        }

        GameObject block = new GameObject(name, typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
        block.transform.SetParent(root.transform, false);
        block.SetActive(false);
        blockObjects.Add(block);
        nextPooledBlock++;
        return block;
    }

    public void ReleaseBlockObjects()
    {
        nextPooledBlock = 0;
    }

    public IReadOnlyList<GameObject> BlockObjects => blockObjects;

    /// <summary>
    /// Builds a game the way GameplayManager.CreateGame does: ids 1..n in the order red, blue, (green), targets,
    /// mobiles, statics; the history starts with one step holding the colored and mobile start positions.
    /// </summary>
    public TestGame CreateGame(LevelData data, GameBoardGrid grid = null, int bestAttempt = 0, int playedNumber = 0)
    {
        grid = grid ?? CreateGrid();
        int id = 1;
        var positions = new SortedDictionary<int, Vector2Int>();
        var inscriptions = new List<InscriptionBlock>();
        var targets = new List<TargetBlock>();

        inscriptions.Add(new InscriptionBlock(id, CreateBlockObject("Red"), grid[data.Red.x, data.Red.y]));
        positions.Add(id++, data.Red);
        inscriptions.Add(new InscriptionBlock(id, CreateBlockObject("Blue"), grid[data.Blue.x, data.Blue.y]));
        positions.Add(id++, data.Blue);
        if (!data.IsDoubleGame)
        {
            inscriptions.Add(new InscriptionBlock(id, CreateBlockObject("Green"), grid[data.Green.x, data.Green.y]));
            positions.Add(id++, data.Green);
        }

        targets.Add(new TargetBlock(id++, CreateBlockObject("RedTarget"), grid[data.RedTarget.x, data.RedTarget.y]));
        targets.Add(new TargetBlock(id++, CreateBlockObject("BlueTarget"), grid[data.BlueTarget.x, data.BlueTarget.y]));
        if (!data.IsDoubleGame)
        {
            targets.Add(new TargetBlock(id++, CreateBlockObject("GreenTarget"), grid[data.GreenTarget.x, data.GreenTarget.y]));
        }

        List<MobileBlock> mobiles = null;
        if (data.Mobiles != null && data.Mobiles.Count > 0)
        {
            mobiles = new List<MobileBlock>();
            foreach (Vector2Int p in data.Mobiles)
            {
                mobiles.Add(new MobileBlock(id, CreateBlockObject("Mobile"), grid[p.x, p.y]));
                positions.Add(id++, p);
            }
        }

        List<StaticBlock> statics = null;
        if (data.Statics != null && data.Statics.Count > 0)
        {
            statics = new List<StaticBlock>();
            foreach (Vector2Int p in data.Statics)
            {
                statics.Add(new StaticBlock(id++, CreateBlockObject("Static"), grid[p.x, p.y]));
            }
        }

        var history = new Stack<GameplayStep>();
        history.Push(new GameplayStep(0, EDirection.None, positions));

        AGame game = data.IsDoubleGame
            ? new DoubleGame(grid, data.Id, bestAttempt, data.MinimumStepsCount, playedNumber, inscriptions[0], inscriptions[1], targets[0], targets[1], mobiles, statics, history)
            : (AGame)new TripleGame(grid, data.Id, bestAttempt, data.MinimumStepsCount, playedNumber, inscriptions[0], inscriptions[1], inscriptions[2], targets[0], targets[1], targets[2], mobiles, statics, history);

        game.PutBlockObjects();
        return new TestGame(game, grid, inscriptions, targets, mobiles ?? new List<MobileBlock>(), statics ?? new List<StaticBlock>(), history);
    }

    public void Dispose()
    {
        foreach (GameObject block in blockObjects)
        {
            if (block != null)
            {
                UnityEngine.Object.DestroyImmediate(block);
            }
        }

        blockObjects.Clear();
        soundOverride.Dispose();
        settingsOverride.Dispose();
        UnityEngine.Object.DestroyImmediate(root);
    }

    public static LevelData LoadLevel(int id)
    {
        TextAsset json = Resources.Load<TextAsset>("Data/" + id);
        Assert.IsNotNull(json, $"Resources/Data/{id}.json is missing");
        return JsonUtility.FromJson<LevelData>(json.text);
    }

    public static LevelData MakeLevel(int id, int minimumSteps, Vector2Int red, Vector2Int blue, Vector2Int redTarget, Vector2Int blueTarget,
                                      Vector2Int[] mobiles = null, Vector2Int[] statics = null, Vector2Int? green = null, Vector2Int? greenTarget = null)
    {
        return new LevelData
        {
            Id = id,
            MinimumStepsCount = minimumSteps,
            Red = red,
            Blue = blue,
            Green = green ?? new Vector2Int(0, 0),
            RedTarget = redTarget,
            BlueTarget = blueTarget,
            GreenTarget = greenTarget ?? new Vector2Int(0, 0),
            Mobiles = mobiles == null ? new List<Vector2Int>() : new List<Vector2Int>(mobiles),
            Statics = statics == null ? new List<Vector2Int>() : new List<Vector2Int>(statics),
        };
    }

    public static Vector2Int P(int x, int y)
    {
        return new Vector2Int(x, y);
    }
}

/// <summary>A real AGame plus handles to its blocks, with helpers to drive and observe it like GameplayManager does.</summary>
internal sealed class TestGame
{
    public readonly AGame Game;
    public readonly GameBoardGrid Grid;
    public readonly List<InscriptionBlock> Colored;
    public readonly List<TargetBlock> Targets;
    public readonly List<MobileBlock> Mobiles;
    public readonly List<StaticBlock> Statics;
    public readonly Stack<GameplayStep> History;

    public int WinEvents;
    public int FinalTransformEvents;
    public int TransitOverEvents;
    public readonly List<EErrorType> Errors = new List<EErrorType>();

    public TestGame(AGame game, GameBoardGrid grid, List<InscriptionBlock> colored, List<TargetBlock> targets, List<MobileBlock> mobiles, List<StaticBlock> statics, Stack<GameplayStep> history)
    {
        Game = game;
        Grid = grid;
        Colored = colored;
        Targets = targets;
        Mobiles = mobiles;
        Statics = statics;
        History = history;

        game.eventBlocksMatch += (s, e) => WinEvents++;
        game.eventFinalTransform += (s, e) => FinalTransformEvents++;
        game.eventTransitOver += (s, e) => TransitOverEvents++;
        game.eventError += (s, e) => Errors.Add(e.ErrorType);
    }

    public IEnumerable<ABlock> Movable
    {
        get
        {
            foreach (InscriptionBlock b in Colored) yield return b;
            foreach (MobileBlock b in Mobiles) yield return b;
        }
    }

    /// <summary>Colored then mobile positions, as "x,y;x,y;..." for exact comparisons.</summary>
    public string Snapshot()
    {
        var parts = new List<string>();
        foreach (ABlock b in Movable)
        {
            parts.Add(b.CurrentTile.Position.x + "," + b.CurrentTile.Position.y);
        }

        return string.Join(";", parts);
    }

    public Vector2Int PositionOf(ABlock block)
    {
        return block.CurrentTile.Position;
    }

    /// <summary>
    /// One player move as GameplayManager performs it: MoveBlocks, then (if the move started a transit)
    /// drive MoveBlockObjects until the slide lands. Returns true if the move changed the board.
    /// </summary>
    public bool Move(EDirection direction)
    {
        int before = FinalTransformEvents;
        Game.MoveBlocks(direction);
        if (FinalTransformEvents == before)
        {
            return false;
        }

        FinishTransit();
        return true;
    }

    /// <summary>Frame time used to drive slides; stress tests use a large value so each slide lands in one frame.</summary>
    public float FrameDelta = 1f / 60f;

    public void FinishTransit()
    {
        int landed = TransitOverEvents;
        // Bounded: a slide lasts at most BlockMotionSettings.MaxDuration (well under a second).
        for (int frame = 0; frame < 600 && TransitOverEvents == landed; frame++)
        {
            Game.MoveBlockObjects(FrameDelta);
        }

        Assert.AreEqual(landed + 1, TransitOverEvents, "Slide did not land within 600 frames");
    }

    public bool IsWon => WinEvents > 0;

    /// <summary>
    /// Structural invariants that must hold after every move and undo: every block is on a tile inside the board,
    /// no two blocks share a tile, statics never move, a tile is Full exactly when a colored, mobile or static block is on it
    /// (targets never occupy), and no block is left in transit.
    /// </summary>
    private Tile[,] tiles;

    private Tile TileAt(int x, int y)
    {
        if (tiles == null)
        {
            tiles = new Tile[GameplayTestHarness.BoardWidth, GameplayTestHarness.BoardHeight];
            for (int i = 0; i < GameplayTestHarness.BoardWidth; i++)
            {
                for (int j = 0; j < GameplayTestHarness.BoardHeight; j++)
                {
                    tiles[i, j] = Grid[i, j];
                }
            }
        }

        return tiles[x, y];
    }

    public void AssertInvariants(string context)
    {
        string problem = FindInvariantViolation();
        if (problem != null)
        {
            Assert.Fail(context + ": " + problem);
        }
    }

    /// <summary>Returns a description of the first broken invariant, or null. Messages are only built on failure (this runs millions of times in stress tests).</summary>
    public string FindInvariantViolation()
    {
        var occupied = new HashSet<Vector2Int>();
        foreach (ABlock b in Movable)
        {
            if (b.CurrentTile == null) return "block without tile";
            if (b.IsInTransit) return "block left in transit";
            Vector2Int p = b.CurrentTile.Position;
            if (p.x < 0 || p.x >= GameplayTestHarness.BoardWidth || p.y < 0 || p.y >= GameplayTestHarness.BoardHeight) return "block out of bounds " + p.x + "," + p.y;
            if (!occupied.Add(p)) return "two blocks on " + p.x + "," + p.y;
        }

        foreach (StaticBlock s in Statics)
        {
            if (!occupied.Add(s.CurrentTile.Position)) return "static overlaps a block";
        }

        for (int x = 0; x < GameplayTestHarness.BoardWidth; x++)
        {
            for (int y = 0; y < GameplayTestHarness.BoardHeight; y++)
            {
                Tile tile = TileAt(x, y);
                if (tile.Position.x != x || tile.Position.y != y) return "grid lookup returned the wrong tile";
                bool full = tile.State == ETileState.Full;
                if (occupied.Contains(new Vector2Int(x, y)) != full) return "tile " + x + "," + y + " state " + tile.State + " does not match occupancy";
            }
        }

        if (Game.StepsCount + 1 != History.Count) return "history depth " + History.Count + " must be steps " + Game.StepsCount + " + 1 (start position)";
        return null;
    }

    public static EDirection FromLetter(char c)
    {
        switch (c)
        {
            case 'U': return EDirection.Up;
            case 'D': return EDirection.Down;
            case 'L': return EDirection.Left;
            case 'R': return EDirection.Right;
        }

        throw new ArgumentException("Unknown move letter " + c);
    }

    private static readonly MethodInfo ToEDirectionMethod = typeof(GameplayManager).GetMethod("ToEDirection", BindingFlags.Static | BindingFlags.NonPublic);

    /// <summary>Maps a hint with GameplayManager's own (private) mapping, so the test follows hints exactly as the game shows them.</summary>
    public static EDirection FromHint(Vector2Int hint)
    {
        Assert.IsNotNull(ToEDirectionMethod, "GameplayManager.ToEDirection not found");
        return (EDirection)ToEDirectionMethod.Invoke(null, new object[] { hint });
    }
}
