using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

[TestFixture]
public class GameplayHintTests
{
    [Test]
    public void ReconstructingGameplayClearsArrowsAndDiscardsPendingHint()
    {
        var root = new GameObject("Gameplay hint test") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            GameplayManager manager = root.AddComponent<GameplayManager>();
            GameplayView view = root.AddComponent<GameplayView>();
            var arrow = new GameObject("Hint arrow", typeof(Image));
            arrow.transform.SetParent(root.transform);

            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameplayView).GetField("gameplayManager", privateInstance).SetValue(view, manager);
            typeof(GameplayView).GetField("directionImages", privateInstance).SetValue(view, new[] { arrow.GetComponent<Image>() });
            FieldInfo pendingHint = typeof(GameplayManager).GetField("hintSearch", privateInstance);
            pendingHint.SetValue(manager, new TaskCompletionSource<Vector2Int>().Task);

            view.Construct();

            Assert.That(arrow.activeSelf, Is.False);
            Assert.That(pendingHint.GetValue(manager), Is.Null);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
