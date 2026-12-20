using System.IO;
using NUnit.Framework;
using RiseOn.Core.TestSupport;
using RiseOn.Achievement.Cloud.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Achievement.Cloud.Tests {
    [Category("UnityRequired")]
    public sealed class ScopedCreationTests {
        [Test] public void CreatingSettingsDoesNotSaveAnUnrelatedDirtyAsset() {
            if (AchievementCloudSettings.Current) Assert.Ignore("This creation fixture needs no existing settings; keep the consumer asset unchanged.");
            const string unrelatedPath = "Assets/AchievementCloudSettingsUnrelatedDirtyProbe.asset";
            using var files = new FileGuard(AchievementCloudSettings.AssetPath, unrelatedPath);
            Assert.That(File.Exists(AchievementCloudSettings.AssetPath), Is.False); Assert.That(File.Exists(unrelatedPath), Is.False);
            var unrelated = ScriptableObject.CreateInstance<AchievementCloudSettings>(); AssetDatabase.CreateAsset(unrelated, unrelatedPath);
            var bytes = File.ReadAllBytes(unrelatedPath); unrelated.name = "An unsaved user draft"; EditorUtility.SetDirty(unrelated);
            CloudSettingsProvider.CreateAsset();
            Assert.That(AchievementCloudSettings.Current, Is.Not.Null); Assert.That(File.ReadAllBytes(unrelatedPath), Is.EqualTo(bytes)); Assert.That(EditorUtility.IsDirty(unrelated), Is.True);
        }
    }
}