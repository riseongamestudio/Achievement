using System.IO;
using NUnit.Framework;
using RiseOn.Core.TestSupport;
using RiseOn.Achievement.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Achievement.Tests {
    [Category("UnityRequired")]
    public sealed class ScopedCreationTests {
        [Test] public void CreatingSettingsDoesNotSaveAnUnrelatedDirtyAsset() {
            if (AchievementSettings.Current) Assert.Ignore("This creation fixture needs no existing settings; keep the consumer asset unchanged.");
            const string unrelatedPath = "Assets/AchievementSettingsUnrelatedDirtyProbe.asset";
            using var files = new FileGuard(AchievementSettings.AssetPath, unrelatedPath);
            Assert.That(File.Exists(AchievementSettings.AssetPath), Is.False); Assert.That(File.Exists(unrelatedPath), Is.False);
            var unrelated = ScriptableObject.CreateInstance<AchievementSettings>(); AssetDatabase.CreateAsset(unrelated, unrelatedPath);
            var bytes = File.ReadAllBytes(unrelatedPath); unrelated.name = "An unsaved user draft"; EditorUtility.SetDirty(unrelated);
            AchievementSettingsProvider.CreateAsset();
            Assert.That(AchievementSettings.Current, Is.Not.Null); Assert.That(File.ReadAllBytes(unrelatedPath), Is.EqualTo(bytes)); Assert.That(EditorUtility.IsDirty(unrelated), Is.True);
        }
    }
}