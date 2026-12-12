using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

[TestFixture]
public class DirectionalHintIndicatorTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private GameObject board;
    private Image image;
    private DirectionalHintIndicator indicator;

    [SetUp]
    public void SetUp()
    {
        board = new GameObject("Hint board", typeof(RectTransform));
        var cell = new GameObject("Cell", typeof(RectTransform)).GetComponent<RectTransform>();
        cell.SetParent(board.transform, false);
        cell.sizeDelta = Vector2.one * 272f;
        var arrow = new GameObject("Hint", typeof(Image));
        arrow.transform.SetParent(board.transform, false);
        image = arrow.GetComponent<Image>();
        indicator = arrow.AddComponent<DirectionalHintIndicator>();
        typeof(DirectionalHintIndicator).GetField("arrowImage", PrivateInstance).SetValue(indicator, image);
        typeof(DirectionalHintIndicator).GetField("cellReference", PrivateInstance).SetValue(indicator, cell);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(board);
    }

    [TestCase(EDirection.Up, 1f, 0f)]
    [TestCase(EDirection.Down, -1f, 0f)]
    [TestCase(EDirection.Left, 0f, 1f)]
    [TestCase(EDirection.Right, 0f, -1f)]
    public void PreservesScreenSwipeDirection(EDirection logical, float x, float y)
    {
        Vector2 screen = GameplayView.HintSwipeDirection(logical);
        indicator.Show(screen);
        AssertVector(screen, new Vector2(x, y));
        AssertVector(image.rectTransform.localRotation * Vector3.left, screen);
        AssertVector(image.rectTransform.anchoredPosition, -102f * screen);
        AssertVector(image.rectTransform.sizeDelta, Vector2.one * 408f);
        Assert.That(image.raycastTarget, Is.False);
        indicator.Advance(.8f);
        AssertVector(image.rectTransform.anchoredPosition, 102f * screen);
    }

    [Test]
    public void FadesMovesAndFinishesAfterTwoCycles()
    {
        typeof(DirectionalHintIndicator).GetField("loopContinuously", PrivateInstance).SetValue(indicator, false);
        indicator.Show(Vector2.right);
        Assert.That(image.color.a, Is.Zero);
        indicator.Advance(.075f);
        Assert.That(image.color.a, Is.EqualTo(.425f).Within(.001f));
        AssertVector(image.rectTransform.anchoredPosition, Vector2.left * 102f);
        indicator.Advance(.4f);
        Assert.That(image.color.a, Is.EqualTo(.85f).Within(.001f));
        AssertVector(image.rectTransform.anchoredPosition, Vector2.zero);
        indicator.Advance(.725f);
        Assert.That(image.color.a, Is.EqualTo(.425f).Within(.001f));
        AssertVector(image.rectTransform.anchoredPosition, Vector2.right * 102f);
        indicator.Advance(.23f);
        Assert.That(image.enabled, Is.True);
        AssertVector(image.rectTransform.anchoredPosition, Vector2.left * 102f);
        indicator.Advance(1.30f);
        AssertHidden();
    }

    [Test]
    public void ReplacementAndRepeatedClearRestoreTheRestingState()
    {
        indicator.Show(Vector2.right);
        indicator.Advance(.8f);
        indicator.Show(Vector2.up);
        Assert.That(image.color.a, Is.Zero);
        AssertVector(image.rectTransform.anchoredPosition, Vector2.down * 102f);
        indicator.Advance(.8f);
        AssertVector(image.rectTransform.anchoredPosition, Vector2.up * 102f);
        indicator.Clear();
        indicator.Clear();
        indicator.Advance(1f);
        AssertHidden();
        indicator.Show(Vector2.down);
        indicator.Advance(.15f);
        Assert.That(image.enabled, Is.True);
        AssertVector(image.rectTransform.anchoredPosition, Vector2.up * 102f);
    }

    [Test]
    public void BoardParentMovesAndScalesTheHintWithoutChangingLocalProgress()
    {
        indicator.Show(Vector2.right);
        indicator.Advance(.8f);
        var local = image.rectTransform.anchoredPosition;
        board.transform.localPosition = new Vector3(-36f, 63f);
        board.transform.localScale = Vector3.one * .916f;
        AssertVector(image.rectTransform.anchoredPosition, local);
        AssertVector(image.transform.position, new Vector2(-36f + .916f * 102f, 63f));
        Assert.That(image.rectTransform.sizeDelta.x * image.rectTransform.lossyScale.x, Is.EqualTo(408f * .916f).Within(.001f));
    }

    [Test]
    public void ContinuousModeRemainsVisibleAfterThirtySeconds()
    {
        indicator.Show(Vector2.right);
        indicator.Advance(1.349f);
        Assert.That(image.color.a, Is.EqualTo(.25f).Within(.001f));
        AssertVector(image.rectTransform.anchoredPosition, Vector2.right * 102f);
        indicator.Advance(.002f);
        Assert.That(image.color.a, Is.EqualTo(.25f).Within(.001f));
        AssertVector(image.rectTransform.anchoredPosition, Vector2.left * 102f);

        for (int i = 0; i < 1200; i++)
        {
            indicator.Advance(.025f);
            Assert.That(image.enabled, Is.True);
            Assert.That(image.color.a, Is.InRange(.25f, .85f));
            Assert.That(image.rectTransform.anchoredPosition.x, Is.InRange(-102f, 102f));
        }
    }

    [Test]
    public void SuspensionPreservesPoseAndClearPreventsResurrection()
    {
        indicator.Show(Vector2.up);
        indicator.Advance(.42f);
        var position = image.rectTransform.anchoredPosition;
        var opacity = image.color.a;

        indicator.Suspend();
        indicator.Suspend();
        indicator.Advance(30f);
        Assert.That(image.enabled, Is.False);
        indicator.Resume();
        indicator.Resume();
        Assert.That(image.enabled, Is.True);
        Assert.That(image.color.a, Is.EqualTo(opacity));
        AssertVector(image.rectTransform.anchoredPosition, position);
        AssertVector(image.rectTransform.localRotation * Vector3.left, Vector2.up);

        indicator.Suspend();
        indicator.Clear();
        indicator.Resume();
        indicator.Advance(30f);
        AssertHidden();
    }

    [Test]
    public void ADisabledBoardCanvasFreezesThePresentation()
    {
        var canvas = board.AddComponent<Canvas>();
        typeof(DirectionalHintIndicator).GetField("canvas", PrivateInstance).SetValue(indicator, canvas);
        indicator.Show(Vector2.right);
        indicator.Advance(.3f);
        var position = image.rectTransform.anchoredPosition;
        var opacity = image.color.a;
        canvas.enabled = false;
        indicator.Advance(30f);
        Assert.That(image.enabled, Is.False);
        canvas.enabled = true;
        indicator.Advance(0f);
        Assert.That(image.enabled, Is.True);
        Assert.That(image.color.a, Is.EqualTo(opacity));
        AssertVector(image.rectTransform.anchoredPosition, position);
    }

    private void AssertHidden()
    {
        Assert.That(image.enabled, Is.False);
        Assert.That(image.color.a, Is.Zero);
        AssertVector(image.rectTransform.anchoredPosition, Vector2.zero);
    }

    private static void AssertVector(Vector2 actual, Vector2 expected)
    {
        Assert.That(actual.x, Is.EqualTo(expected.x).Within(.001f));
        Assert.That(actual.y, Is.EqualTo(expected.y).Within(.001f));
    }
}

