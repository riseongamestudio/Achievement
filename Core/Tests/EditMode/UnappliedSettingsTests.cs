using NUnit.Framework;
using UnityEngine;
using RiseOn.Achievement.Editor;
namespace RiseOn.Achievement.Tests {
    public sealed class UnappliedSettingsTests {
        [Test] public void DiscardRestoresAuthoringButPreservesBootSettings() {
            var settings = ScriptableObject.CreateInstance<AchievementSettings>();
            try {
                settings.definitions.Add(new AchievementDefinition { symbol = "Win" });
                settings.appliedAuthoring = AchievementArtifacts.Authoring(settings);
                var applied = settings.appliedAuthoring;
                Assert.That(AchievementArtifacts.HasPending(settings), Is.False);
                settings.definitions[0].symbol = "Edited"; settings.definitions.Clear();
                settings.boot.Enabled = false;
                Assert.That(AchievementArtifacts.HasPending(settings), Is.True);
                AchievementArtifacts.Discard(settings);
                Assert.That(AchievementArtifacts.Authoring(settings), Is.EqualTo(applied));
                Assert.That(AchievementArtifacts.HasPending(settings), Is.False);
                Assert.That(settings.boot.Enabled, Is.False);
                Assert.That(settings.definitions.Count, Is.EqualTo(1));
            } finally { Object.DestroyImmediate(settings); }
        }
    }
}