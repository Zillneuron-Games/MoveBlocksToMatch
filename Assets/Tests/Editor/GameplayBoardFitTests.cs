using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[TestFixture]
public class GameplayBoardFitTests
{
    [TestCase(-80, -100, 160, 200, 1f, 10f, 20f)]
    [TestCase(-80, -100, 160, 165, 1f, 10f, 5f)]
    [TestCase(-80, -40, 160, 80, 2f / 3f, 10f, 0f)]
    [TestCase(-30, -100, 60, 200, 0.6f, 0f, 20f)]
    [TestCase(-30, -20, 60, 40, 1f / 3f, 10f, 0f)]
    public void FitsUsingTheLimitingDimensionAndClampsTheCenter(float x, float y, float width, float height,
        float expectedScale, float expectedX, float expectedY)
    {
        var authored = new Rect(-40, -40, 100, 120);
        var available = new Rect(x, y, width, height);

        Assert.That(GameplayView.TryFitBoard(authored, available, out float fit, out Vector2 center), Is.True);
        Assert.That(fit, Is.EqualTo(expectedScale).Within(0.0001f));
        AssertPosition(center, new Vector2(expectedX, expectedY));
    }

    [TestCase(0f, 1f)]
    [TestCase(1f, -1f)]
    [TestCase(float.NaN, 1f)]
    [TestCase(1f, float.PositiveInfinity)]
    public void RejectsUnavailableGeometry(float width, float height)
    {
        var valid = new Rect(0f, 0f, 100f, 100f);
        var invalid = new Rect(0f, 0f, width, height);

        Assert.That(GameplayView.TryFitBoard(valid, invalid, out _, out _), Is.False);
        Assert.That(GameplayView.TryFitBoard(invalid, valid, out _, out _), Is.False);
    }

    [Test]
    public void AppliesOneFitToSiblingLayersAndRestoresTheirAuthoredPoses()
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameplayView view = null;
        try
        {
            var root = new GameObject("Gameplay test canvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(root, preview);
            var canvas = root.GetComponent<Canvas>();
            var viewport = MakeRect((RectTransform)root.transform, "Viewport", 0.5f, new Vector2(300f, 340f), Vector2.zero);
            var grid = MakeRect(viewport, "Grid", 0.5f, new Vector2(100f, 120f), new Vector2(5f, 10f));
            var tiles = MakeRect(viewport, "Board", 0.5f, new Vector2(80f, 100f), new Vector2(5f, 6f));
            var elements = MakeRect(viewport, "Elements", 0.5f, new Vector2(60f, 80f), new Vector2(8f, 6f));
            elements.localScale = new Vector3(0.9f, 1f, 1f);
            elements.localRotation = Quaternion.Euler(0f, 0f, 4f);
            var block = MakeRect(elements, "Block", 0.5f, new Vector2(10f, 10f), new Vector2(10f, -20f));
            var hud = MakeRect(viewport, "HUD", 1f, new Vector2(100f, 20f), new Vector2(0f, -5f));
            var control = MakeRect(viewport, "Control", 0f, new Vector2(40f, 20f), new Vector2(0f, 5f));
            view = viewport.gameObject.AddComponent<GameplayView>();
            Bind(view, "boardGrid", grid);
            Bind(view, "boardTiles", tiles);
            Bind(view, "boardElements", elements);
            Bind(view, "boardHud", new[] { hud });
            Bind(view, "boardControls", new[] { control });
            Invoke(view, "OnInitialize");
            Invoke(view, "OnEnable");

            Canvas.ForceUpdateCanvases();
            AssertPosition(grid.anchoredPosition, new Vector2(5f, 10f));

            viewport.sizeDelta = new Vector2(300f, 280f);
            Canvas.ForceUpdateCanvases();
            AssertPosition(grid.anchoredPosition, new Vector2(5f, 1f));
            Assert.That(grid.localScale.x, Is.EqualTo(1f));
            AssertPosition(tiles.anchoredPosition - grid.anchoredPosition, new Vector2(0f, -4f));

            viewport.sizeDelta = new Vector2(300f, 238f);
            canvas.enabled = false;
            Canvas.ForceUpdateCanvases();
            Assert.That(grid.localScale.x, Is.EqualTo(1f));
            canvas.enabled = true;
            Canvas.ForceUpdateCanvases();
            const float fit = 2f / 3f;
            Assert.That(grid.localScale.x, Is.EqualTo(fit).Within(0.0001f));
            Assert.That(grid.localScale.y, Is.EqualTo(fit).Within(0.0001f));
            AssertPosition(tiles.anchoredPosition - grid.anchoredPosition, new Vector2(0f, -4f) * fit);
            AssertPosition(elements.anchoredPosition - grid.anchoredPosition, new Vector2(3f, -4f) * fit);
            Assert.That(elements.localScale.x, Is.EqualTo(0.9f * fit).Within(0.0001f));
            Assert.That(elements.localRotation, Is.EqualTo(Quaternion.Euler(0f, 0f, 4f)));
            AssertPosition(block.anchoredPosition, new Vector2(10f, -20f));

            Vector2 compactPosition = elements.anchoredPosition;
            viewport.sizeDelta = new Vector2(300f, 340f);
            Canvas.ForceUpdateCanvases();
            AssertPosition(grid.anchoredPosition, new Vector2(5f, 10f));
            AssertPosition(elements.anchoredPosition, new Vector2(8f, 6f));
            Assert.That(elements.localScale, Is.EqualTo(new Vector3(0.9f, 1f, 1f)));

            viewport.sizeDelta = new Vector2(300f, 238f);
            Canvas.ForceUpdateCanvases();
            Canvas.ForceUpdateCanvases();
            AssertPosition(elements.anchoredPosition, compactPosition);
        }
        finally
        {
            if (view != null)
            {
                Invoke(view, "OnDisable");
            }
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    [Test]
    public void BoardRestoresTheApprovedPoseAfterUsingTheCustomSafeArea()
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameplayView view = null;
        try
        {
            var root = new GameObject("Hint test canvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(root, preview);
            var referenceSize = new Vector2(1500f, 3230.0586f);
            var safe = MakeRect((RectTransform)root.transform, "Custom SafeArea", 0.5f, referenceSize, Vector2.zero);
            safe.gameObject.AddComponent<SafeAreaController>();
            var viewport = MakeRect(safe, "Gameplay", 0.5f, referenceSize, Vector2.zero);
            var grid = MakeRect(viewport, "Grid", 0.5f, new Vector2(1440f, 2005f), new Vector2(0f, 68f));
            var tiles = MakeRect(viewport, "Board", 0.5f, new Vector2(1394f, 1936f), new Vector2(0f, 64f));
            var elements = MakeRect(viewport, "Elements", 0.5f, new Vector2(1394f, 1936f), new Vector2(0f, 64f));
            var steps = MakeRect(viewport, "Steps", 1f, new Vector2(610f, 188f), new Vector2(-410f, -200f));
            var level = MakeRect(viewport, "Level", 1f, new Vector2(610f, 188f), new Vector2(392f, -200f));
            var control = MakeRect(viewport, "Control", 0f, new Vector2(300f, 300f), new Vector2(0f, 224f));
            view = viewport.gameObject.AddComponent<GameplayView>();
            Bind(view, "boardGrid", grid);
            Bind(view, "boardTiles", tiles);
            Bind(view, "boardElements", elements);
            Bind(view, "boardHud", new[] { steps, level });
            Bind(view, "boardControls", new[] { control });
            Invoke(view, "OnInitialize");
            Invoke(view, "OnEnable");
            Canvas.ForceUpdateCanvases();

            AssertPosition(grid.anchoredPosition, new Vector2(0f, 68f));
            Assert.That(grid.localScale, Is.EqualTo(Vector3.one));

            safe.sizeDelta = new Vector2(1380f, 2635f);
            viewport.sizeDelta = new Vector2(1500f, 2635f);
            viewport.anchoredPosition = new Vector2(30f, 0f);
            Canvas.ForceUpdateCanvases();
            Vector2 compactPosition = grid.anchoredPosition;
            Assert.That(grid.localScale.x * grid.rect.width, Is.LessThanOrEqualTo(safe.rect.width + 0.001f));
            Canvas.ForceUpdateCanvases();
            AssertPosition(grid.anchoredPosition, compactPosition);
            safe.sizeDelta = viewport.sizeDelta = referenceSize;
            viewport.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            AssertPosition(grid.anchoredPosition, new Vector2(0f, 68f));
            Assert.That(grid.localScale, Is.EqualTo(Vector3.one));
        }
        finally
        {
            if (view != null)
            {
                Invoke(view, "OnDisable");
            }
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }


    private static RectTransform MakeRect(RectTransform parent, string name, float anchorY, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, anchorY);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Bind(GameplayView view, string name, object value)
    {
        typeof(GameplayView).GetField(name, PrivateInstance).SetValue(view, value);
    }

    private static void Invoke(GameplayView view, string name)
    {
        typeof(GameplayView).GetMethod(name, PrivateInstance).Invoke(view, null);
    }

    private static void AssertPosition(Vector2 actual, Vector2 expected)
    {
        Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.0001f));
        Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.0001f));
    }
}


