using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Data;
using RiseOn.Data.TestSupport;
using UnityEngine.TestTools;

namespace RiseOn.Achievement.FaultTests {
    public sealed class AchievementFaultTests {
        [UnityTest]
        public IEnumerator WriteFailureRetainsCommittedProgress() {
            var task = Scenario(); while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception.GetBaseException();
            static async Task Scenario() {
                AchievementSdk.Shutdown(); AchievementCatalog.Clear();
                var state = new DataKey<AchievementState>(Guid.NewGuid(), "WriteFailureFixture", 1);
                var key = new ProgressAchievementKey(Guid.NewGuid(), "Progress", 10, false);
                await using var save = await TestSave.OpenAsync(state);
                AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { key });
                Assert.IsTrue(AchievementSdk.Open().IsSuccess);
                Assert.IsTrue((await AchievementSdk.IncrementAsync(key, 3)).IsSuccess);
                var version = AchievementSdk.Load().Version;
                var events = 0; AchievementSdk.Changed += Count; void Count(AchievementChange _) => events++;
                var path = save.FilePath;
#pragma warning disable RODA001 // Lock only this disposable fixture's committed file.
                var before = File.ReadAllBytes(path);
                using (var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                    var failure = await AchievementSdk.IncrementAsync(key, 8);
                    Assert.AreEqual(AchievementCode.DataFailure, failure.Code);
                    Assert.AreEqual(nameof(DataCode.WriteFailed), failure.Error.VendorCode);
                    Assert.AreEqual(version, AchievementSdk.Load().Version);
                    Assert.AreEqual(3, AchievementSdk.Load().Entries.Single().Steps);
                    Assert.AreEqual(0, events, "Nothing changed on the disk.");
                }
                CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
#pragma warning restore RODA001
                // The same step works once the disk does.
                Assert.IsTrue((await AchievementSdk.IncrementAsync(key, 8)).IsSuccess);
                Assert.AreEqual(8, AchievementSdk.Load().Entries.Single().Steps);
                Assert.AreEqual(1, events);
                AchievementSdk.Changed -= Count;
                // Flush reports the failed write once, then the save is healthy again.
                Assert.AreEqual(DataCode.WriteFailed, (await DataSdk.FlushAsync()).Code);
                Assert.IsTrue((await DataSdk.FlushAsync()).IsSuccess);
                AchievementSdk.Shutdown();
            }
        }
    }
}