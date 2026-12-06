#pragma warning disable RODA001 // Editor source artifacts, not player saves.
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Achievement.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Tests {
    public static class RenameUndoKeys { public static readonly int Current = 1; public static readonly int Other = 2; }
    public sealed class RenameUndoTests {
        [TestCase(false)] [TestCase(true)]
        public void UndoRequiresResolvedDraftAndPreservesOtherUsages(bool pending) {
            var settings = ScriptableObject.CreateInstance<AchievementSettings>();
            var paths = new[] { AchievementArtifacts.SourcePath, AchievementArtifacts.AssemblyPath };
            var originals = paths.ToDictionary(path => path, path => File.Exists(path) ? File.ReadAllBytes(path) : null);
            var usage = "Assets/Editor/RenameUndoUsage_" + Guid.NewGuid().ToString("N") + ".cs";
            AssetDatabase.StartAssetEditing();
            try {
                settings.definitions.Add(new AchievementDefinition { symbol = "Current", previousSymbol = "Earlier" });
                settings.definitions.Add(new AchievementDefinition { symbol = "Other" });
                AchievementArtifacts.Apply(settings);
                File.WriteAllText(usage, "internal static class RenameUndoUsage { internal static int A => global::RiseOn.Achievement.Tests.RenameUndoKeys.Current; internal static int B => global::RiseOn.Achievement.Tests.RenameUndoKeys.Other; }");
                var plan = AchievementRename.Preview(typeof(RenameUndoKeys), new[] { ("Current", "Earlier") });
                Assert.That(plan.Paths.Select(Path.GetFullPath), Does.Contain(Path.GetFullPath(usage)), "Preview must include a real source usage.");
                var applied = EditorJsonUtility.ToJson(settings);
                var appliedBytes = paths.ToDictionary(path => path, File.ReadAllBytes);
                var usageBytes = File.ReadAllBytes(usage);
                if (!pending) {
                    settings.boot.Enabled = false;
                    Assert.That(AchievementArtifacts.HasPending(settings), Is.False);
                    AchievementArtifacts.Refactor(settings, plan, true);
                    Assert.That(settings.definitions[0].symbol, Is.EqualTo("Earlier"));
                    Assert.That(settings.definitions[0].appliedSymbol, Is.EqualTo("Earlier"));
                    Assert.That(settings.definitions[0].previousSymbol, Is.Null.Or.Empty);
                    Assert.That(settings.definitions[1].symbol, Is.EqualTo("Other"));
                    Assert.That(settings.boot.Enabled, Is.False);
                    Assert.That(AchievementArtifacts.HasPending(settings), Is.False);
                    StringAssert.Contains("RenameUndoKeys.Earlier", File.ReadAllText(usage));
                    StringAssert.Contains("RenameUndoKeys.Other", File.ReadAllText(usage));
                    StringAssert.Contains(" Earlier =", File.ReadAllText(AchievementArtifacts.SourcePath));
                    return;
                }
                foreach (var change in new[] { "PendingName", "NewRow", "RemovedRow", "Schema", "Target", "Hidden", "StateGuid" }) {
                    EditorJsonUtility.FromJsonOverwrite(applied, settings);
                    switch (change) {
                        case "PendingName": settings.definitions[1].symbol = "PendingOther"; break;
                        case "NewRow": settings.definitions.Add(new AchievementDefinition { symbol = "NewOther" }); break;
                        case "RemovedRow": settings.definitions.RemoveAt(1); break;
                        case "Schema": settings.definitions[1].schema++; break;
                        case "Target": settings.definitions[1].target++; break;
                        case "Hidden": settings.definitions[1].hidden = true; break;
                        case "StateGuid": settings.stateGuid = Guid.NewGuid().ToString("N"); break;
                    }
                    var draft = EditorJsonUtility.ToJson(settings);
                    var error = Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Refactor(settings, plan, true), change);
                    StringAssert.Contains("Apply or discard", error.Message);
                    Assert.That(EditorJsonUtility.ToJson(settings), Is.EqualTo(draft), change);
                    CollectionAssert.AreEqual(usageBytes, File.ReadAllBytes(usage), change);
                    foreach (var file in appliedBytes) CollectionAssert.AreEqual(file.Value, File.ReadAllBytes(file.Key), change + ": " + file.Key);
                }
            } finally {
                try {
                    foreach (var file in originals) { if (file.Value == null) File.Delete(file.Key); else File.WriteAllBytes(file.Key, file.Value); }
                    File.Delete(usage); File.Delete(usage + ".meta");
                    UnityEngine.Object.DestroyImmediate(settings);
                } finally { AssetDatabase.StopAssetEditing(); AssetDatabase.Refresh(); }
            }
        }
    }
}