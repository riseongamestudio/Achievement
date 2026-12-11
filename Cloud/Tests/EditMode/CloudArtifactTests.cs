using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RiseOn.Achievement.Cloud.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class CloudArtifactTests {
        private ScriptableObject core;
        private bool created;
        private string previous;
        private AchievementCloudSettings settings;
        [SetUp] public void Setup() {
            core = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CloudArtifacts.CorePath);
            if (core == null) { core = ScriptableObject.CreateInstance(typeof(AchievementSdk).Assembly.GetType("RiseOn.Achievement.AchievementSettings", true)); Directory.CreateDirectory(Path.GetDirectoryName(CloudArtifacts.CorePath)); AssetDatabase.CreateAsset(core, CloudArtifacts.CorePath); created = true; }
            previous = EditorJsonUtility.ToJson(core);
            JsonUtility.FromJsonOverwrite("{\"definitions\":[{\"guid\":\"05f2e232e45a45a0bbe94e07cb4cb3bb\",\"symbol\":\"FirstWin\",\"target\":1,\"schema\":1},{\"guid\":\"edebcbb49faf48ebb71e6d0f48169c57\",\"symbol\":\"WinTen\",\"target\":10,\"schema\":1}]}", core);
            settings = ScriptableObject.CreateInstance<AchievementCloudSettings>();
            foreach (var key in CloudArtifacts.Keys()) settings.mappings.Add(new MappingSettings { key = key.guid, androidId = "android." + key.name, iosId = "ios." + key.name });
        }
        [TearDown] public void Teardown() { if (created) AssetDatabase.DeleteAsset(CloudArtifacts.CorePath); else EditorJsonUtility.FromJsonOverwrite(previous, core); UnityEngine.Object.DestroyImmediate(settings); }
        [Test] public void GenerationIsDeterministicAndOrderIndependent() { var first = CloudArtifacts.Generate(settings); settings.mappings.Reverse(); var second = CloudArtifacts.Generate(settings); CollectionAssert.AreEqual(first.source, second.source); CollectionAssert.AreEqual(first.assembly, second.assembly); Assert.AreEqual(first.fingerprint, second.fingerprint); Assert.IsTrue(first.source.Take(3).SequenceEqual(new byte[] { 239, 187, 191 })); Assert.AreNotEqual(10, first.source.Last()); }
        [Test] public void GeneratedBindingPreservesRuntimeRegistrationWithoutAssemblyAttribute() { var generated = CloudArtifacts.Generate(settings); StringAssert.DoesNotContain("[assembly: global::UnityEngine.Scripting.AlwaysLinkAssembly]", System.Text.Encoding.UTF8.GetString(generated.source)); }
        [Test] public void CoreRenameKeepsBindingByGuid() { var first = CloudArtifacts.Generate(settings); using var serialized = new SerializedObject(core); serialized.FindProperty("definitions").GetArrayElementAtIndex(0).FindPropertyRelative("symbol").stringValue = "FirstWinRenamed"; serialized.ApplyModifiedPropertiesWithoutUndo(); var next = CloudArtifacts.Generate(settings); CollectionAssert.AreEqual(first.source, next.source); Assert.AreEqual(first.fingerprint, next.fingerprint); }
        [Test] public void CoreTargetEditInvalidatesFingerprint() { var first = CloudArtifacts.Generate(settings); using var serialized = new SerializedObject(core); serialized.FindProperty("definitions").GetArrayElementAtIndex(1).FindPropertyRelative("target").longValue = 11; serialized.ApplyModifiedPropertiesWithoutUndo(); Assert.AreNotEqual(first.fingerprint, CloudArtifacts.Generate(settings).fingerprint); }
        [Test] public void IdAndBannerEditsInvalidateFingerprint() { var first = CloudArtifacts.Generate(settings).fingerprint; settings.mappings[0].iosId += ".changed"; var second = CloudArtifacts.Generate(settings).fingerprint; Assert.AreNotEqual(first, second); settings.gameCenterBanner = true; Assert.AreNotEqual(second, CloudArtifacts.Generate(settings).fingerprint); }
        [Test] public void MissingAndDuplicateCoreKeysAreRejected() { settings.mappings[0].key = Guid.NewGuid().ToString("N"); Assert.Throws<InvalidOperationException>(() => CloudArtifacts.Generate(settings)); settings.mappings[0].key = settings.mappings[1].key; Assert.Throws<InvalidOperationException>(() => CloudArtifacts.Generate(settings)); }
        [Test] public void MissingVendorConstantFailsWithoutFallingBackToCopiedId() { settings.mappings[0].androidConstant = "MissingVendor.Achievements.Id"; Assert.Throws<InvalidOperationException>(() => CloudArtifacts.Generate(settings)); }
        [Test] public void NullAndEmptyOptionalFieldsHaveSameFingerprint() { settings.mappings[0].androidConstant = null; settings.mappings[0].iosId = null; var first = CloudArtifacts.Generate(settings); settings.mappings[0].androidConstant = ""; settings.mappings[0].iosId = ""; var second = CloudArtifacts.Generate(settings); Assert.AreEqual(first.fingerprint, second.fingerprint); CollectionAssert.AreEqual(first.source, second.source); }
        [Test] public void BootHasNoPublicConstructor() { Assert.IsEmpty(typeof(AchievementCloudBootStep).GetConstructors()); Assert.AreSame(AchievementCloudSdk.Boot, AchievementCloudSdk.Boot); }
    }
}