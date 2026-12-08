using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Data;
using UnityEngine.TestTools;

namespace RiseOn.Achievement.Tests {
    public sealed class AchievementLocalTests {
        private static readonly DataKey<AchievementState> state = new(new Guid("e9b2576c57144795b962169cf4d29344"), "AchievementTestState", 1);
        private static readonly AchievementKey win = new(new Guid("845f00e4f3394b60ade27b1394de7492"), "FirstWin", 1, false);
        private static readonly ProgressAchievementKey ten = new(new Guid("846f00e4f3394b60ade27b1394de7492"), "WinTen", 10, true);
        private static readonly ProgressAchievementKey maximum = new(new Guid("847f00e4f3394b60ade27b1394de7492"), "Maximum", long.MaxValue, false);
        private DataKey[] previousKeys;
        private static string Primary => Path.GetFullPath("Library/RiseOn/DataSimulation/Store/" + state.Id.ToString("N") + ".data");

        [UnitySetUp]
        public IEnumerator Setup() { return Run(async () => {
            AchievementSdk.Shutdown(); AchievementCatalog.Clear();
            previousKeys = DataCatalog.Keys.ToArray();
            var flush = await DataSdk.FlushAsync();
            Assert.That(flush.IsSuccess || flush.Code is DataCode.NotInitialized, Is.True, flush.ToString());
            typeof(DataCatalog).GetMethod("Clear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            // Only this test slot is removed, inside the disposable project's Editor fixture.
#pragma warning disable RODA001
            var directory = Path.GetDirectoryName(Primary);
            if (Directory.Exists(directory)) foreach (var path in Directory.GetFiles(directory, state.Id.ToString("N") + ".data*")) File.Delete(path);
#pragma warning restore RODA001
            DataCatalog.RegisterGenerated(state);
            var boot = await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None);
            Assert.IsTrue(boot.AllowsDependents, boot.Failure?.Message ?? boot.Reason);
            AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { win, ten, maximum });
        }); }

        [UnityTearDown]
        public IEnumerator Teardown() { return Run(async () => {
            try { await DataSdk.FlushAsync(); }
            finally {
                AchievementSdk.Shutdown(); AchievementCatalog.Clear();
                typeof(DataCatalog).GetMethod("Clear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
                foreach (var key in previousKeys ?? Array.Empty<DataKey>()) DataCatalog.RegisterGenerated(key);
            }
        }); }

        [Test]
        public void GettersDoNotBoot() {
            Assert.AreEqual(AchievementCode.NotInitialized, AchievementSdk.Load().Result.Code);
            Assert.Throws<InvalidOperationException>(() => AchievementSdk.ObserveChanges(_ => { }));
        }

        [Test]
        public void MissingStateAndHiddenDefinitions() {
            Assert.IsTrue(AchievementSdk.Open().IsSuccess);
            var snapshot = AchievementSdk.Load();
            Assert.AreEqual(3, snapshot.Entries.Count);
            Assert.IsTrue(snapshot.Entries.Single(x => x.Key == win).Visible);
            Assert.IsFalse(snapshot.Entries.Single(x => x.Key == ten).Visible);
            Assert.IsTrue(snapshot.Entries.All(x => x.Steps is 0 && !x.Completed));
            Assert.AreEqual(DataCode.Missing, snapshot.Result.Data.Code);
        }

        [UnityTest]
        public IEnumerator AbsoluteTotalsAndLongBoundary() { return Run(async () => {
            AchievementSdk.Open();
            var initial = AchievementSdk.Load().Version;
            Assert.AreEqual(AchievementCode.NoChange, (await AchievementSdk.IncrementAsync(ten, 0)).Code);
            Assert.AreEqual(initial, AchievementSdk.Load().Version);
            Assert.AreEqual(AchievementCode.CommittedLocal, (await AchievementSdk.IncrementAsync(ten, 4)).Code);
            var version = AchievementSdk.Load().Version;
            Assert.AreEqual(AchievementCode.NoChange, (await AchievementSdk.IncrementAsync(ten, 4)).Code);
            Assert.AreEqual(AchievementCode.NoChange, (await AchievementSdk.IncrementAsync(ten, 2)).Code);
            Assert.AreEqual(version, AchievementSdk.Load().Version);
            Assert.IsTrue(AchievementSdk.Load().Entries.Single(x => x.Key == ten).Visible);
            Assert.IsTrue((await AchievementSdk.UnlockAsync(ten)).IsSuccess);
            Assert.IsTrue((await AchievementSdk.UnlockAsync(win)).IsSuccess);
            Assert.IsTrue((await AchievementSdk.IncrementAsync(maximum, long.MaxValue)).IsSuccess);
            Assert.IsTrue(AchievementSdk.Load().Entries.All(x => x.Completed));
        }); }

        [UnityTest]
        public IEnumerator InvalidRequestsNeverWrite() { return Run(async () => {
            AchievementSdk.Open(); var version = AchievementSdk.Load().Version;
            Assert.AreEqual(AchievementCode.InvalidProgress, (await AchievementSdk.IncrementAsync(ten, -1)).Code);
            Assert.AreEqual(AchievementCode.InvalidProgress, (await AchievementSdk.IncrementAsync(ten, 11)).Code);
            Assert.AreEqual(AchievementCode.InvalidProgress, (await AchievementSdk.IncrementAsync(ten, long.MaxValue)).Code);
            Assert.AreEqual(AchievementCode.InvalidKey, (await AchievementSdk.UnlockAsync(null)).Code);
            Assert.AreEqual(AchievementCode.InvalidKey, (await AchievementSdk.UnlockAsync(new AchievementKey(Guid.NewGuid(), "Other", 1, false))).Code);
            Assert.AreEqual(version, AchievementSdk.Load().Version);
        }); }

        [UnityTest]
        public IEnumerator QueueSerializesAbsoluteTotals() { return Run(async () => {
            AchievementSdk.Open(); var seen = new List<long>();
            using var observer = AchievementSdk.ObserveChanges(change => seen.Add(change.Snapshot.Entries.Single(x => x.Key == ten).Steps));
            var pending = new[] { AchievementSdk.IncrementAsync(ten, 5), AchievementSdk.IncrementAsync(ten, 2), AchievementSdk.IncrementAsync(ten, 10), AchievementSdk.IncrementAsync(ten, 7), AchievementSdk.UnlockAsync(win) };
            var results = await Task.WhenAll(pending);
            Assert.IsTrue(results.All(x => x.IsSuccess));
            CollectionAssert.AreEqual(new long[] { 0, 5, 10, 10 }, seen);
            Assert.AreEqual(10, AchievementSdk.Load().Entries.Single(x => x.Key == ten).Steps);
        }); }

        [UnityTest]
        public IEnumerator ObserverCanEnqueueWithoutOvertakingExistingWrites() { return Run(async () => {
            AchievementSdk.Open(); Task<AchievementResult> reentrant = null;
            var seen = new List<long>();
            using var observer = AchievementSdk.ObserveChanges(change => {
                var steps = change.Snapshot.Entries.Single(x => x.Key == ten).Steps; seen.Add(steps);
                if (steps is 2) reentrant = AchievementSdk.IncrementAsync(ten, 8);
            });
            var first = AchievementSdk.IncrementAsync(ten, 2);
            var second = AchievementSdk.IncrementAsync(ten, 5);
            await Task.WhenAll(first, second); Assert.IsNotNull(reentrant); await reentrant;
            CollectionAssert.AreEqual(new long[] { 0, 2, 5, 8 }, seen);
        }); }

        [UnityTest]
        public IEnumerator CancelWaiterKeepsAcceptedCommitAndMainThread() { return Run(async () => {
            AchievementSdk.Open(); var thread = Thread.CurrentThread.ManagedThreadId;
            using var canceledBefore = new CancellationTokenSource(); canceledBefore.Cancel();
            Assert.AreEqual(AchievementCode.Canceled, (await AchievementSdk.UnlockAsync(win, canceledBefore.Token)).Code);
            Assert.IsFalse(AchievementSdk.Load().Entries.Single(x => x.Key == win).Completed);
            using var canceled = new CancellationTokenSource();
            var pending = AchievementSdk.IncrementAsync(ten, 6, canceled.Token);
            await Task.Run(() => canceled.Cancel());
            var result = await pending;
            Assert.IsTrue(result.Code is AchievementCode.Canceled or AchievementCode.CommittedLocal);
            await AchievementSdk.IncrementAsync(ten, 6);
            Assert.AreEqual(thread, Thread.CurrentThread.ManagedThreadId);
            Assert.AreEqual(6, AchievementSdk.Load().Entries.Single(x => x.Key == ten).Steps);
        }); }

        [UnityTest]
        public IEnumerator ImportReplaysChosenSnapshotWithoutMerging() { return Run(async () => {
            AchievementSdk.Open(); await AchievementSdk.IncrementAsync(ten, 8);
            var seen = new List<AchievementChange>(); var thread = Thread.CurrentThread.ManagedThreadId;
            using var observer = AchievementSdk.ObserveChanges(change => { Assert.AreEqual(thread, Thread.CurrentThread.ManagedThreadId); seen.Add(change); });
            Assert.AreEqual(1, seen.Count); Assert.AreEqual(8, seen[0].Snapshot.Entries.Single(x => x.Key == ten).Steps);
            var imported = new AchievementState { Entries = new() { [ten.Id.ToString("N")] = new AchievementProgress { Steps = 3, Target = 10, Schema = 1 } } };
            var bytes = DataSdk.EncodeSnapshot(state, imported); Assert.IsTrue(bytes.IsSuccess);
            Assert.IsTrue((await DataSdk.ImportAsync(state, 1, bytes.Value, DataSdk.Load(state).Version, "SnapshotSelection")).IsSuccess);
            Assert.AreEqual(2, seen.Count); Assert.AreEqual("SnapshotSelection", seen[1].Cause);
            Assert.AreEqual(3, seen[1].Snapshot.Entries.Single(x => x.Key == ten).Steps);
            observer.Dispose(); await AchievementSdk.IncrementAsync(ten, 4); Assert.AreEqual(2, seen.Count);
        }); }

        [UnityTest]
        public IEnumerator ImportRacingMutationUsesDataVersion() { return Run(async () => {
            AchievementSdk.Open();
            var imported = new AchievementState { Entries = new() { [win.Id.ToString("N")] = new AchievementProgress { Steps = 1, Target = 1, Schema = 1 } } };
            var bytes = DataSdk.EncodeSnapshot(state, imported).Value;
            var import = DataSdk.ImportAsync(state, 1, bytes, DataSdk.Load(state).Version, "SnapshotSelection");
            var local = AchievementSdk.IncrementAsync(ten, 7);
            Assert.IsTrue((await import).IsSuccess); Assert.IsTrue((await local).IsSuccess);
            var snapshot = AchievementSdk.Load();
            Assert.IsTrue(snapshot.Entries.Single(x => x.Key == win).Completed);
            Assert.AreEqual(7, snapshot.Entries.Single(x => x.Key == ten).Steps);
        }); }

        [UnityTest]
        public IEnumerator RenameRetainsGuidAndTargetChangeNeedsMigration() { return Run(async () => {
            AchievementSdk.Open(); await AchievementSdk.IncrementAsync(ten, 4); AchievementSdk.Shutdown(); AchievementCatalog.Clear();
            var renamed = new ProgressAchievementKey(ten.Id, "TenVictories", 10, true);
            AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { renamed });
            Assert.IsTrue(AchievementSdk.Open().IsSuccess); Assert.AreEqual(4, AchievementSdk.Load().Entries.Single().Steps);
            AchievementSdk.Shutdown(); AchievementCatalog.Clear();
            AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { new ProgressAchievementKey(ten.Id, "TenVictories", 20, true, 2) });
            Assert.AreEqual(AchievementCode.MigrationRequired, AchievementSdk.Open().Code);
            var version = DataSdk.Load(state).Version;
            Assert.AreEqual(AchievementCode.MigrationRequired, (await AchievementSdk.UnlockAsync(AchievementCatalog.Definitions.Single())).Code);
            Assert.AreEqual(version, DataSdk.Load(state).Version);
            var migrated = DataSdk.Load(state).Value; migrated.Entries[ten.Id.ToString("N")].Target = 20; migrated.Entries[ten.Id.ToString("N")].Schema = 2;
            var bytes = DataSdk.EncodeSnapshot(state, migrated).Value;
            Assert.IsTrue((await DataSdk.ImportAsync(state, 1, bytes, version, "ExplicitMigration")).IsSuccess);
            Assert.IsTrue(AchievementSdk.Open().IsSuccess); Assert.AreEqual(4, AchievementSdk.Load().Entries.Single().Steps);
        }); }

        [UnityTest]
        public IEnumerator InvalidStoredStateIsNotReset() { return Run(async () => {
            var invalid = new AchievementState { Entries = new() { [ten.Id.ToString("N")] = new AchievementProgress { Steps = -1, Target = 10, Schema = 1 } } };
            Assert.IsTrue((await DataSdk.SaveAsync(state, invalid, DataSdk.Load(state).Version)).IsSuccess);
            var version = DataSdk.Load(state).Version;
            Assert.AreEqual(AchievementCode.InvalidState, AchievementSdk.Open().Code);
            Assert.AreEqual(AchievementCode.InvalidState, (await AchievementSdk.UnlockAsync(win)).Code);
            Assert.AreEqual(version, DataSdk.Load(state).Version);
            Assert.AreEqual(-1, DataSdk.Load(state).Value.Entries[ten.Id.ToString("N")].Steps);
        }); }

        [UnityTest]
        public IEnumerator RestartBackupRecoveryAndCorruptionRemainExplicit() { return Run(async () => {
            AchievementSdk.Open(); await AchievementSdk.IncrementAsync(ten, 3); await AchievementSdk.IncrementAsync(ten, 7);
            await DataSdk.FlushAsync(); AchievementSdk.Shutdown();
#pragma warning disable RODA001 // Fault injection in the disposable test slot.
            File.WriteAllBytes(Primary, new byte[] { 1, 2, 3 });
            Assert.IsTrue((await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
            Assert.IsTrue(AchievementSdk.Open().IsSuccess); Assert.AreEqual(3, AchievementSdk.Load().Entries.Single(x => x.Key == ten).Steps);
            AchievementSdk.Shutdown();
            File.WriteAllBytes(Primary, new byte[] { 1 }); File.WriteAllBytes(Primary + ".bak", new byte[] { 2 });
            Assert.IsFalse((await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
            var failure = AchievementSdk.Open(); Assert.AreEqual(AchievementCode.DataFailure, failure.Code); Assert.AreEqual(DataCode.Corrupt, failure.Data.Code);
            Assert.AreEqual(AchievementCode.DataFailure, (await AchievementSdk.UnlockAsync(win)).Code);
            CollectionAssert.AreEqual(new byte[] { 1 }, File.ReadAllBytes(Primary));
#pragma warning restore RODA001
        }); }

        [UnityTest]
        public IEnumerator IoReadFailureIsNotTreatedAsMissing() { return Run(async () => {
            AchievementSdk.Open(); await AchievementSdk.UnlockAsync(win); await DataSdk.FlushAsync(); AchievementSdk.Shutdown();
#pragma warning disable RODA001 // Fault injection in the disposable test slot.
            using (var locked = new FileStream(Primary, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                Assert.IsFalse((await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
                var failure = AchievementSdk.Open();
                Assert.AreEqual(AchievementCode.DataFailure, failure.Code); Assert.AreEqual(DataCode.ReadFailed, failure.Data.Code);
            }
#pragma warning restore RODA001
        }); }

        [UnityTest]
        public IEnumerator UnsupportedEnvelopeSchemaRemainsAnError() { return Run(async () => {
            AchievementSdk.Open(); await AchievementSdk.IncrementAsync(ten, 3); await DataSdk.FlushAsync(); AchievementSdk.Shutdown();
#pragma warning disable RODA001 // Future-format injection in the disposable fixture.
            var bytes = File.ReadAllBytes(Primary); Array.Copy(BitConverter.GetBytes(2), 0, bytes, 4, 4); File.WriteAllBytes(Primary, bytes);
            Assert.IsFalse((await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None)).AllowsDependents);
            var failure = AchievementSdk.Open();
            Assert.AreEqual(AchievementCode.DataFailure, failure.Code); Assert.AreEqual(DataCode.UnsupportedSchema, failure.Data.Code);
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Primary));
#pragma warning restore RODA001
        }); }

        [UnityTest]
        public IEnumerator WorkerThreadCannotReadOrMutate() { return Run(async () => {
            AchievementSdk.Open();
            var error = await Task.Run(() => { try { AchievementSdk.Load(); return null; } catch (Exception failure) { return failure; } });
            Assert.IsInstanceOf<InvalidOperationException>(error);
        }); }

        [Test]
        public void EmptyCatalogAndSubscriptionLifetime() {
            AchievementCatalog.Clear(); AchievementCatalog.RegisterGenerated(state, Array.Empty<AchievementKey>());
            Assert.IsTrue(AchievementSdk.Open().IsSuccess);
            var count = 0; using var observer = AchievementSdk.ObserveChanges(_ => count++);
            Assert.AreEqual(1, count); AchievementSdk.Shutdown();
            Assert.AreEqual(AchievementCode.NotInitialized, AchievementSdk.Load().Result.Code);
            observer.Dispose(); Assert.IsTrue(AchievementSdk.Open().IsSuccess); Assert.AreEqual(1, count);
        }

        private static IEnumerator Run(Func<Task> scenario) {
            var task = scenario(); while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception.GetBaseException();
            Assert.IsFalse(task.IsCanceled);
        }
    }
}