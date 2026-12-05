using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Data;
using UnityEngine.TestTools;

namespace RiseOn.Achievement.FaultTests {
    public sealed class AchievementFaultTests {
        // Run in a separate Unity process: Data retains failed writes for Flush diagnostics.
        [UnityTest, Explicit("Run this fault injection alone in a fresh Unity process.")]
        public IEnumerator WriteFailureRetainsCommittedProgress() {
            var task = Scenario(); while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception.GetBaseException();
            static async Task Scenario() {
                AchievementSdk.Shutdown(); AchievementCatalog.Clear();
                var state = new DataKey<AchievementState>(Guid.NewGuid(), "WriteFailureFixture", 1);
                var key = new ProgressAchievementKey(Guid.NewGuid(), "Progress", 10, false);
                DataCatalog.RegisterGenerated(state);
                Assert.IsTrue((await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
                AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { key });
                Assert.IsTrue(AchievementSdk.Open().IsSuccess);
                Assert.IsTrue((await AchievementSdk.IncrementAsync(key, 3)).IsSuccess);
                var version = AchievementSdk.Load().Version;
                var events = 0; using var observer = AchievementSdk.ObserveChanges(_ => events++);
                var path = Path.GetFullPath("Library/RiseOn/DataSimulation/Store/" + state.Id.ToString("N") + ".data");
#pragma warning disable RODA001 // Lock only this disposable fixture's committed file.
                var before = File.ReadAllBytes(path);
                using (var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                    var failure = await AchievementSdk.IncrementAsync(key, 8);
                    Assert.AreEqual(AchievementCode.DataFailure, failure.Code);
                    Assert.AreEqual(DataCode.WriteFailed, failure.Data.Code);
                    Assert.AreEqual(version, AchievementSdk.Load().Version);
                    Assert.AreEqual(3, AchievementSdk.Load().Entries.Single().Steps);
                    Assert.AreEqual(1, events);
                }
                CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
#pragma warning restore RODA001
                AchievementSdk.Shutdown();
            }
        }
    }
}