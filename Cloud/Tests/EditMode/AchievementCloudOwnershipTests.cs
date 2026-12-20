using System;
using System.IO;
using NUnit.Framework;
using RiseOn.Achievement.Cloud.Editor;
using RiseOn.Core.Editor;

namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class AchievementCloudOwnershipTests {
        static AchievementCloudSetupBackend.AppliedBindings Snapshot() => new() { mappings = new() { new MappingSettings { key = "0123456789abcdef0123456789abcdef", androidId = "explicit-android-resource", iosId = "explicit-ios-resource" } }, gameCenterBanner = true };
        static CloudArtifacts.CoreKey[] Keys() => new[] { new CloudArtifacts.CoreKey { guid = "0123456789abcdef0123456789abcdef", name = "FirstWin", target = 1, schema = 1 } };
        [Test] public void AppliedBindingsAndPureGeneratorDoNotNeedAccountsOrPlayerState() {
            var prior = Snapshot(); var restored = AchievementCloudSetupBackend.Previous(ActionInput.Serialize(prior));
            var expected = CloudArtifacts.Generate(prior.gameCenterBanner, prior.mappings, Keys()); var actual = CloudArtifacts.Generate(restored.gameCenterBanner, restored.mappings, Keys());
            Assert.That(actual.source, Is.EqualTo(expected.source)); Assert.That(actual.assembly, Is.EqualTo(expected.assembly)); Assert.That(actual.fingerprint, Is.EqualTo(expected.fingerprint));
        }
        [TestCase("{}")] [TestCase("{\"mappings\":null,\"gameCenterBanner\":false}")]
        [TestCase("{\"mappings\":[],\"gameCenterBanner\":false,\"unknown\":true}")]
        [TestCase("{\"mappings\":[],\"mappings\":[],\"gameCenterBanner\":false}")]
        public void CorruptUnknownOrDuplicateAppliedSnapshotFailsClosed(string json) => Assert.Throws<InvalidOperationException>(() => AchievementCloudSetupBackend.Previous(json));
        [Test] public void DuplicateOrMissingMappingIdentityIsRejected() {
            var prior = Snapshot(); prior.mappings.Add(prior.mappings[0]); Assert.Throws<InvalidOperationException>(() => AchievementCloudSetupBackend.Previous(ActionInput.Serialize(prior)));
            prior = Snapshot(); prior.mappings[0].key = "invalid"; Assert.Throws<InvalidOperationException>(() => AchievementCloudSetupBackend.Previous(ActionInput.Serialize(prior)));
        }
        [Test] public void UnownedSourceAndAssemblyBytesAreNeverAccepted() {
            var path = Path.Combine(Path.GetTempPath(), "achievement-cloud-ownership-" + Guid.NewGuid().ToString("N"));
            try { File.WriteAllText(path, "game owned assembly"); var bytes = File.ReadAllBytes(path); Assert.DoesNotThrow(() => AchievementCloudSetupBackend.RequireOwnedFile(path, bytes)); Assert.Throws<InvalidOperationException>(() => AchievementCloudSetupBackend.RequireOwnedFile(path, new byte[] { 2 })); Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes)); }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
        [Test] public void OnlyCanonicalStoredFingerprintCanBeUsedInReadOnlyOwnershipReconstruction() {
            var fingerprint = Convert.ToBase64String(new byte[32]); Assert.That(AchievementCloudSetupBackend.ValidFingerprint(fingerprint), Is.True);
            foreach (var invalid in new[] { "", "invalid", fingerprint + "\n", Convert.ToBase64String(new byte[31]) }) Assert.That(AchievementCloudSetupBackend.ValidFingerprint(invalid), Is.False);
        }
        [Test] public void ChangingLiteralIdsProducesAReviewedNewBindingWithoutContactingPlatforms() {
            var prior = Snapshot(); var before = CloudArtifacts.Generate(prior.gameCenterBanner, prior.mappings, Keys()); prior.mappings[0].androidId = "new-explicit-resource";
            var after = CloudArtifacts.Generate(prior.gameCenterBanner, prior.mappings, Keys()); Assert.That(after.fingerprint, Is.Not.EqualTo(before.fingerprint)); Assert.That(after.source, Is.Not.EqualTo(before.source));
        }
    }
}