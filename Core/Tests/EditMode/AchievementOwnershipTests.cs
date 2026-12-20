using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RiseOn.Achievement.Editor;
using RiseOn.Core.Editor;

namespace RiseOn.Achievement.Tests {
    public sealed class AchievementOwnershipTests {
        static AchievementDefinition Row() => new() { guid = "0123456789abcdef0123456789abcdef", symbol = "FirstWin", appliedSymbol = "FirstWin", target = 1, appliedTarget = 1, schema = 1, appliedSchema = 1 };
        static AchievementSetupBackend.AppliedCatalog Snapshot() => new() { stateGuid = "fedcba9876543210fedcba9876543210", definitions = new() { Row() } };
        [Test] public void AppliedSnapshotAndPureGeneratorAreStableWithoutLoadingPlayerState() {
            var prior = Snapshot(); var restored = AchievementSetupBackend.Previous(ActionInput.Serialize(prior));
            Assert.That(AchievementArtifacts.Generate(restored.stateGuid, restored.definitions), Is.EqualTo(AchievementArtifacts.Generate(prior.stateGuid, prior.definitions)));
        }
        [TestCase("{}")] [TestCase("{\"definitions\":null,\"stateGuid\":\"invalid\"}")]
        [TestCase("{\"unknown\":true,\"definitions\":[],\"stateGuid\":\"fedcba9876543210fedcba9876543210\"}")]
        [TestCase("{\"definitions\":[],\"definitions\":[],\"stateGuid\":\"fedcba9876543210fedcba9876543210\"}")]
        public void CorruptUnknownOrDuplicateAppliedSnapshotFailsClosed(string json) => Assert.Throws<InvalidOperationException>(() => AchievementSetupBackend.Previous(json));
        [TestCase("slot")] [TestCase("rename")] [TestCase("remove")] [TestCase("target")] [TestCase("schema")]
        public void PersistentIdentityAndMigrationSensitiveChangesAreRefused(string edit) {
            var prior = Snapshot(); var rows = new List<AchievementDefinition> { Row() }; var slot = prior.stateGuid;
            if (edit == "slot") slot = "11111111111111111111111111111111";
            if (edit == "rename") { rows[0].symbol = "Renamed"; rows[0].appliedSymbol = "Renamed"; }
            if (edit == "remove") rows.Clear();
            if (edit == "target") { rows[0].target = 10; rows[0].appliedTarget = 10; }
            if (edit == "schema") { rows[0].schema = 2; rows[0].appliedSchema = 2; }
            Assert.Throws<InvalidOperationException>(() => AchievementSetupBackend.RequireStable(prior, slot, rows));
        }
        [Test] public void VisibilityAndNewDefinitionsDoNotResetExistingIdentity() {
            var prior = Snapshot(); var rows = new List<AchievementDefinition> { Row(), new() { symbol = "NewKey" } }; rows[0].hidden = true;
            Assert.DoesNotThrow(() => AchievementSetupBackend.RequireStable(prior, prior.stateGuid, rows));
        }
        [Test] public void UnownedSourceAndAssemblyBytesAreNeverAccepted() {
            var path = Path.Combine(Path.GetTempPath(), "achievement-ownership-" + Guid.NewGuid().ToString("N"));
            try { File.WriteAllText(path, "game owned source"); var bytes = File.ReadAllBytes(path); Assert.DoesNotThrow(() => AchievementSetupBackend.RequireOwnedFile(path, bytes)); Assert.Throws<InvalidOperationException>(() => AchievementSetupBackend.RequireOwnedFile(path, new byte[] { 1 })); Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes)); }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}