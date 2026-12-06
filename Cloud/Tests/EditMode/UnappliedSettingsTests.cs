using NUnit.Framework;
using UnityEngine;
using RiseOn.Achievement.Cloud.Editor;
namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class UnappliedSettingsTests {
        [Test] public void DiscardRestoresAuthoringButPreservesBootSettings() {
            var settings = ScriptableObject.CreateInstance<AchievementCloudSettings>();
            try {
                settings.mappings.Add(new MappingSettings { key = "test", androidId = "first" });
                settings.appliedAuthoring = CloudArtifacts.Authoring(settings);
                var applied = settings.appliedAuthoring;
                Assert.That(CloudArtifacts.HasPending(settings), Is.False);
                settings.mappings[0].androidId = "edited"; settings.mappings.Clear();
                settings.boot.Enabled = false;
                Assert.That(CloudArtifacts.HasPending(settings), Is.True);
                CloudArtifacts.Discard(settings);
                Assert.That(CloudArtifacts.Authoring(settings), Is.EqualTo(applied));
                Assert.That(CloudArtifacts.HasPending(settings), Is.False);
                Assert.That(settings.boot.Enabled, Is.False);
                Assert.That(settings.mappings.Count, Is.EqualTo(1));
            } finally { Object.DestroyImmediate(settings); }
        }
    }
}