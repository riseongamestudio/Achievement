using System;
using System.Collections;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Data;
using RiseOn.Data.TestSupport;
using UnityEngine.TestTools;

namespace RiseOn.Achievement.PlayTests {
    public sealed class AchievementPlayTests {
        [UnityTest]
        public IEnumerator BootCommitImportAndRestart() {
            var task = Scenario(); while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception.GetBaseException();
            static async Task Scenario() {
                AchievementSdk.Shutdown(); AchievementCatalog.Clear();
                var state = new DataKey<AchievementState>(Guid.NewGuid(), "AchievementPlayFixture", 1);
                var progress = new ProgressAchievementKey(Guid.NewGuid(), "TenVictories", 10, true);
                await using var save = await TestSave.OpenAsync(state);
                AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { progress });
                Assert.IsTrue((await AchievementSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
                var thread = Thread.CurrentThread.ManagedThreadId; var changes = 0;
                Action<AchievementChange> count = _ => { Assert.AreEqual(thread, Thread.CurrentThread.ManagedThreadId); changes++; };
                AchievementSdk.Changed += count;
                Assert.AreEqual(AchievementCode.CommittedLocal, (await AchievementSdk.IncrementAsync(progress, 6)).Code);
                var imported = new AchievementState { Entries = new() { [progress.Id.ToString("N")] = new AchievementProgress { Steps = 2, Target = 10, Schema = 1 } } };
                var encoded = DataSdk.EncodeSnapshot(state, imported);
                Assert.IsTrue((await DataSdk.ImportAsync(state, 1, encoded.Value, DataSdk.Load(state).Version, "SelectedSnapshot")).IsSuccess);
                Assert.AreEqual(2, changes); Assert.AreEqual(2, AchievementSdk.Load().Entries.Single().Steps);
                AchievementSdk.Shutdown();
                Assert.IsTrue((await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
                Assert.IsTrue((await AchievementSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
                Assert.AreEqual(2, AchievementSdk.Load().Entries.Single().Steps);
                AchievementSdk.Shutdown();
                AchievementSdk.Changed -= count;
            }
        }
    }
}