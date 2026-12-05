using System;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RiseOn.Achievement.Editor;
using UnityEngine;

namespace RiseOn.Achievement.Tests {
    public sealed class AchievementArtifactTests {
        private AchievementSettings settings;
        [SetUp] public void Setup() { settings = ScriptableObject.CreateInstance<AchievementSettings>(); }
        [TearDown] public void Teardown() { UnityEngine.Object.DestroyImmediate(settings); }

        [Test]
        public void EmptyCatalogRegistersRealDataSlotWithoutFakeAchievement() {
            var text = Encoding.UTF8.GetString(AchievementArtifacts.Generate(settings));
            StringAssert.Contains("RiseOn.Data.DataSlot", text);
            StringAssert.Contains(settings.stateGuid, text);
            StringAssert.DoesNotContain("FirstWin =", text);
        }

        [Test]
        public void OutputIsDeterministicAndUsesProgressTypes() {
            settings.definitions.Add(new AchievementDefinition { symbol = "FirstWin", target = 1 });
            settings.definitions.Add(new AchievementDefinition { symbol = "WinTen", target = 10 });
            var before = AchievementArtifacts.Generate(settings); settings.definitions.Reverse();
            CollectionAssert.AreEqual(before, AchievementArtifacts.Generate(settings));
            var text = Encoding.UTF8.GetString(before);
            StringAssert.Contains("ProgressAchievementKey WinTen", text);
            StringAssert.Contains("AchievementKey FirstWin", text);
            Assert.IsTrue(before.Take(3).SequenceEqual(new byte[] { 239, 187, 191 }));
            Assert.IsFalse(text.EndsWith("\n", StringComparison.Ordinal));
            Assert.IsFalse(text.Replace("\r\n", "").Contains("\n"));
        }

        [TestCase("null")]
        [TestCase("class")]
        [TestCase("Register")]
        [TestCase("AchievementKeys")]
        [TestCase("1Win")]
        [TestCase("Win Ten")]
        public void InvalidNamesBlockGeneration(string name) {
            settings.definitions.Add(new AchievementDefinition { symbol = name });
            Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Generate(settings));
        }

        [Test]
        public void InvalidGuidTargetSchemaAndDuplicateIdentityBlockGeneration() {
            var row = new AchievementDefinition { target = 0 }; settings.definitions.Add(row);
            Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Generate(settings));
            row.target = 1; row.schema = 0;
            Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Generate(settings));
            row.schema = 1; row.guid = "invalid";
            Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Generate(settings));
            row.guid = settings.stateGuid;
            Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Generate(settings));
            row.guid = Guid.NewGuid().ToString("N"); settings.definitions.Add(new AchievementDefinition { symbol = "Another", guid = row.guid });
            Assert.Throws<InvalidOperationException>(() => AchievementArtifacts.Generate(settings));
        }

        [Test]
        public void RenameKeepsSlotAndDefinitionIdentity() {
            var row = new AchievementDefinition { symbol = "FirstWin" }; settings.definitions.Add(row);
            var first = Encoding.UTF8.GetString(AchievementArtifacts.Generate(settings)); row.symbol = "FirstVictory";
            var renamed = Encoding.UTF8.GetString(AchievementArtifacts.Generate(settings));
            StringAssert.Contains(row.guid, first); StringAssert.Contains(row.guid, renamed);
            StringAssert.Contains(settings.stateGuid, renamed);
        }
    }
}