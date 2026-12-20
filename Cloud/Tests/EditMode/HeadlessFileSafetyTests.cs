using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Achievement.Cloud.Editor;

namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class HeadlessFileSafetyTests {
        [Test] public void OccupiedSettingsAndOrphanMetadataAreNeverReplaced() {
            var folder = Path.Combine(Path.GetTempPath(), "riseon-authoring-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "settings.asset");
            try {
                File.WriteAllText(path, "user settings"); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(path, true));
                Assert.That(File.ReadAllText(path), Is.EqualTo("user settings"));
                File.Delete(path); File.WriteAllText(path + ".meta", "user guid"); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(path, true));
                Assert.That(File.ReadAllText(path + ".meta"), Is.EqualTo("user guid"));
                File.Delete(path + ".meta"); Directory.CreateDirectory(path); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(path, true)); Directory.Delete(path);
                File.WriteAllText(path, "parent file"); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(Path.Combine(path, "child.asset")));
            } finally { if (File.Exists(path)) File.Delete(path); if (File.Exists(path + ".meta")) File.Delete(path + ".meta"); Directory.Delete(folder); }
        }
        [Test] public void ProductionReadbackChecksEveryPredictedHashAndMissingOutput() {
            var path = Path.Combine(Path.GetTempPath(), "riseon-readback-" + Guid.NewGuid().ToString("N") + ".txt");
            try {
                File.WriteAllText(path, "actual output"); var entries = new List<FileChange> { new(path, "before", "", "create") };
                var actual = LocalAuthoringFiles.Readback(entries); Assert.That(actual[0].afterHash, Is.EqualTo(LocalAuthoringFiles.Hash(path))); Assert.That(actual[0].beforeHash, Is.EqualTo("before")); Assert.That(entries[0].afterHash, Is.Empty);
                entries[0].afterHash = new string('0', 64); Assert.Throws<IOException>(() => LocalAuthoringFiles.Readback(entries));
                File.Delete(path); entries[0].afterHash = ""; Assert.Throws<IOException>(() => LocalAuthoringFiles.Readback(entries));
            } finally { if (File.Exists(path)) File.Delete(path); }
        }
        [TestCase(AchievementCloudSetupAction.Create)] [TestCase(AchievementCloudSetupAction.ApplyCatalog)] [TestCase(AchievementCloudSetupAction.Validate)] [TestCase(AchievementCloudSetupAction.PreviewCatalog)]
        public void ProductionBackendRequiresCoreMutationScope(string id) => Assert.Throws<InvalidOperationException>(() => new AchievementCloudSetupBackend().Apply(id));

        [Test] public void ExistingStagingFileOrItsMetadataIsNeverOverwritten() {
            var folder = Path.Combine(Path.GetTempPath(), "achievement-staging-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
            var source = Path.Combine(folder, "Generated.cs"); var assembly = Path.Combine(folder, "Generated.asmdef");
            try {
                File.WriteAllText(source + ".staged", "user-owned staging file");
                Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequireGenerated(source, assembly));
                Assert.That(File.ReadAllText(source + ".staged"), Is.EqualTo("user-owned staging file"));
                File.Delete(source + ".staged"); File.WriteAllText(source + ".staged.meta", "user-owned staging metadata");
                Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequireGenerated(source, assembly));
                Assert.That(File.ReadAllText(source + ".staged.meta"), Is.EqualTo("user-owned staging metadata"));
            } finally { if (File.Exists(source + ".staged")) File.Delete(source + ".staged"); if (File.Exists(source + ".staged.meta")) File.Delete(source + ".staged.meta"); Directory.Delete(folder); }
        }
        [Test] public void UnownedGameSourceOrAssemblyInGeneratedDirectoryFailsClosed() {
            const string source = "Assets/Generated/Owned.cs", assembly = "Assets/Generated/Owned.asmdef";
            Assert.DoesNotThrow(() => LocalAuthoringFiles.RequireOwnedEntries(source, assembly, new[] { source, assembly, source + ".meta" }));
            foreach (var foreign in new[] { "Assets/Generated/Game.cs", "Assets/Generated/Foreign.asmdef", "Assets/Generated/Foreign.asmref" })
                Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequireOwnedEntries(source, assembly, new[] { source, assembly, foreign }));
        }
    }
}