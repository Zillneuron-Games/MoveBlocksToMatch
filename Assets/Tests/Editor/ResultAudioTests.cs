using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[TestFixture]
public class ResultAudioTests
{
    [Test]
    public void WinEffectHasADedicatedNonLoopingAudioSource()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        try
        {
            SoundManager manager = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SoundManager>(true))
                .Single();
            var audio = new SerializedObject(manager);
            var winSound = (AudioSource)audio.FindProperty("winSound").objectReferenceValue;
            var buttonSound = (AudioSource)audio.FindProperty("buttonSound").objectReferenceValue;
            var music = (AudioSource)audio.FindProperty("backgroundMusic").objectReferenceValue;

            Assert.That(winSound, Is.Not.Null);
            Assert.That(buttonSound, Is.Not.Null);
            Assert.That(music, Is.Not.Null);
            Assert.That(winSound.resource, Is.InstanceOf<AudioClip>());
            Assert.That(winSound.resource, Is.Not.EqualTo(buttonSound.resource));
            Assert.That(winSound, Is.Not.EqualTo(music));
            Assert.That(winSound.playOnAwake, Is.False);
            Assert.That(winSound.loop, Is.False);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
