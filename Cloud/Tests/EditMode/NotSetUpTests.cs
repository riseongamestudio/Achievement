using System;
using System.Linq;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using RiseOn.Debug;
using RiseOn.Debug.Editor;
using RiseOn.Achievement.Cloud.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class NotSetUpTests {
        [Test] public void StateByBuildTypeTable() {
            FreshEmptyRows();
            var settings = ScriptableObject.CreateInstance<AchievementCloudSettings>();
            try {
                settings.mappings.Add(new MappingSettings { key = "invalid", androidId = "started" });
                foreach (var type in new[] { DebugBuildType.Final, DebugBuildType.Tester, DebugBuildType.Marketing }) using (new RequestScope(type)) {
                    var absent = CloudArtifacts.Issues(BuildTarget.Android, null, true);
                    Assert.That(absent.Any(issue => issue.Blocking), Is.EqualTo(type is DebugBuildType.Final), "absent/" + type);
                    Assert.That(absent.Count(issue => issue.Message.Contains(": Not set up.")), Is.EqualTo(1));
                    var partial = CloudArtifacts.Issues(BuildTarget.Android, settings, true);
                    Assert.That(partial.Any(issue => issue.Blocking), Is.True, "incomplete/" + type);
                    Assert.That(CloudArtifacts.Issues(BuildTarget.Android, null, false).Any(issue => issue.Blocking), Is.False, "settings information/" + type);
                }
                CompleteRows();
            } finally { UnityEngine.Object.DestroyImmediate(settings); }

            static void FreshEmptyRows() {
                Assume.That(AchievementCloudSettings.Current, Is.Null, "This table needs a project without Achievement.Cloud settings.");
                using var outputs = new GeneratedFiles(CloudArtifacts.SourcePath, CloudArtifacts.AssemblyPath);
                try {
                    if (File.Exists(CloudArtifacts.SourcePath)) File.Delete(CloudArtifacts.SourcePath);
                    if (File.Exists(CloudArtifacts.AssemblyPath)) File.Delete(CloudArtifacts.AssemblyPath);
                    CloudSettingsProvider.CreateAsset();
                    var settings = AchievementCloudSettings.Current;
                    Assert.That(settings, Is.Not.Null);
                    Assert.That(settings.mappings, Is.Empty);
                    Assert.That(settings.appliedAuthoring, Is.EqualTo(CloudArtifacts.Authoring(settings)));
                    var initial = settings.appliedAuthoring;
                    foreach (var type in new[] { DebugBuildType.Final, DebugBuildType.Tester, DebugBuildType.Marketing }) using (new RequestScope(type)) {
                        Assert.That(CloudArtifacts.NotSetUp(settings, BuildTarget.Android), Is.True);
                        Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.EqualTo(type is DebugBuildType.Final), "fresh setup/" + type);
                        var information = CloudArtifacts.Issues(BuildTarget.Android, settings, false);
                        Assert.That(information.Any(issue => issue.Blocking), Is.False, "fresh settings information/" + type);
                        Assert.That(information.Count(issue => issue.Message.Contains(": Not set up.")), Is.EqualTo(1));
                        settings.mappings.Add(new MappingSettings { key = "unlinked" });
                        Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.True, "partial empty mapping/" + type);
                        settings.mappings.Clear();
                        settings.fingerprint = "previously-applied";
                        Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.True, "previous fingerprint/" + type);
                        settings.fingerprint = null;
                        settings.appliedAuthoring = "{\"mappings\":[{\"androidId\":\"previous\"}],\"gameCenterBanner\":false}";
                        Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.True, "previous authoring/" + type);
                        settings.appliedAuthoring = initial;
                        foreach (var path in new[] { CloudArtifacts.SourcePath, CloudArtifacts.AssemblyPath }) {
                            Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, "stale");
                            Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.True, "stale output/" + path + "/" + type);
                            Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, false).Any(issue => issue.Blocking), Is.True, "stale settings/" + path + "/" + type);
                            File.Delete(path);
                        }
                    }
                } finally { AssetDatabase.DeleteAsset(AchievementCloudSettings.AssetPath); }
            }

            static void CompleteRows() {
                var core = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CloudArtifacts.CorePath);
                var created = core == null;
                if (created) {
                    var type = typeof(RiseOn.Achievement.AchievementSdk).Assembly.GetType("RiseOn.Achievement.AchievementSettings");
                    core = ScriptableObject.CreateInstance(type); Directory.CreateDirectory(Path.GetDirectoryName(CloudArtifacts.CorePath)); AssetDatabase.CreateAsset(core, CloudArtifacts.CorePath);
                }
                var previous = EditorJsonUtility.ToJson(core);
                var settings = ScriptableObject.CreateInstance<AchievementCloudSettings>();
                try {
                    if (CloudArtifacts.Keys().Length is 0) {
                        using var serialized = new SerializedObject(core); var definitions = serialized.FindProperty("definitions"); definitions.arraySize = 1;
                        var row = definitions.GetArrayElementAtIndex(0); row.FindPropertyRelative("guid").stringValue = Guid.NewGuid().ToString("N"); row.FindPropertyRelative("symbol").stringValue = "Fixture";
                        row.FindPropertyRelative("target").longValue = 1; row.FindPropertyRelative("schema").intValue = 1; serialized.ApplyModifiedPropertiesWithoutUndo();
                    }
                    foreach (var key in CloudArtifacts.Keys()) settings.mappings.Add(new MappingSettings { key = key.guid, androidId = "fixture." + key.guid, iosId = "fixture." + key.guid });
                    var generated = CloudArtifacts.Generate(settings); settings.fingerprint = generated.fingerprint;
                    using var outputs = new GeneratedFiles(CloudArtifacts.SourcePath, CloudArtifacts.AssemblyPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(CloudArtifacts.SourcePath)); File.WriteAllBytes(CloudArtifacts.SourcePath, generated.source); File.WriteAllBytes(CloudArtifacts.AssemblyPath, generated.assembly);
                    using var google = new GoogleSetupScope();
                    foreach (var type in new[] { DebugBuildType.Final, DebugBuildType.Tester, DebugBuildType.Marketing }) using (new RequestScope(type)) {
                        Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.False, "complete/" + type);
                        settings.fingerprint = "stale";
                        Assert.That(CloudArtifacts.Issues(BuildTarget.Android, settings, true).Any(issue => issue.Blocking), Is.True, "stale/" + type);
                        settings.fingerprint = generated.fingerprint;
                    }
                } finally {
                    UnityEngine.Object.DestroyImmediate(settings);
                    if (created) AssetDatabase.DeleteAsset(CloudArtifacts.CorePath); else EditorJsonUtility.FromJsonOverwrite(previous, core);
                }
            }
        }

        private sealed class GoogleSetupScope : IDisposable {
            private readonly Type type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType("GooglePlayGames.PlayGamesSettings")).First(value => value != null);
            private readonly FieldInfo field;
            private readonly object previous;
            private readonly ScriptableObject temporary;
            internal GoogleSetupScope() {
                field = type.GetField("sInstance", BindingFlags.Static | BindingFlags.NonPublic); previous = field.GetValue(null);
                temporary = ScriptableObject.CreateInstance(type); type.GetProperty("AppId").SetValue(temporary, "123"); field.SetValue(null, temporary);
            }
            public void Dispose() { field.SetValue(null, previous); UnityEngine.Object.DestroyImmediate(temporary); }
        }
        private sealed class GeneratedFiles : IDisposable {
            private readonly string[] paths;
            private readonly byte[][] original;
            internal GeneratedFiles(params string[] paths) { this.paths = paths; original = paths.Select(path => File.Exists(path) ? File.ReadAllBytes(path) : null).ToArray(); }
            public void Dispose() {
                for (var index = 0; index < paths.Length; index++) {
                    if (original[index] == null) { if (File.Exists(paths[index])) File.Delete(paths[index]); }
                    else File.WriteAllBytes(paths[index], original[index]);
                }
            }
        }
        private sealed class RequestScope : IDisposable {
            private readonly FieldInfo field = typeof(DebugBuild).GetField("activeRequest", BindingFlags.Static | BindingFlags.NonPublic);
            private readonly object previous;
            internal RequestScope(DebugBuildType type) {
                previous = field.GetValue(null);
                var request = Activator.CreateInstance(field.FieldType, true);
                field.FieldType.GetField("type", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(request, type);
                field.SetValue(null, request);
            }
            public void Dispose() { field.SetValue(null, previous); }
        }
    }
}