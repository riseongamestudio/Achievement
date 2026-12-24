#pragma warning disable RODA001 // Deletes only this suite's GUID-scoped disposable Editor fixture.
using Cysharp.Threading.Tasks;
using System;
using RiseOn.Core;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;
using RiseOn.Data;
using RiseOn.Data.TestSupport;
using UnityEngine.TestTools;
namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class CloudSyncTests {
        private static readonly DataKey<AchievementState> state = new(new Guid("d47542589e30497ea13c210c7425a383"), "CloudTestState", 1);
        private static readonly ProgressAchievementKey key = new(new Guid("74b7dd4ffb764997aefda887224a912a"), "CloudProgress", 10, true);
        private TestSave save;
        private CloudIdentity identity;
        private FakePlatform platform;
        private CloudSession session;
        private readonly List<CloudSession> sessions = new();
        [UnitySetUp] public IEnumerator Setup() { return Run(async () => {
            CloudThread.Capture(); AchievementCloudSdk.Shutdown();
            // The core deliberately exposes no reset API. Reflection is confined to this Editor test fixture.
            typeof(AchievementSdk).GetMethod("Shutdown", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            typeof(AchievementCatalog).GetMethod("Clear", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            save = await TestSave.OpenAsync(state);
            AchievementCatalog.RegisterGenerated(state, new AchievementKey[] { key });
            Assert.IsTrue(AchievementSdk.Open().IsSuccess); // The boot step opens nothing in a project without Achievement settings.
            identity = new(true, AuthPlatform.Android, 1, "test-owner-a"); platform = new(); session = NewSession();
        }); }
        [UnityTearDown] public IEnumerator Teardown() { return Run(async () => { foreach (var current in sessions) current.Dispose(); sessions.Clear(); if (save != null) await save.DisposeAsync(); save = null; }); }
        private CloudSession NewSession(CloudMapping mapping = null, Func<long, Task<Result<CloudCode>>> validate = null) {
            var value = new CloudSession(platform, state, new[] { mapping ?? new CloudMapping(key.Id, 10, 1, "android.id", "ios.id") }, false, () => identity, validate ?? (_ => Task.FromResult(CloudResults.Of(CloudCode.Success, "Validate")))); sessions.Add(value); return value;
        }
        private static async Task Steps(long value) { Assert.IsTrue((await AchievementSdk.IncrementAsync(key, value)).IsSuccess); }
        private static async Task Import(long value) {
            var model = new AchievementState(); model.Entries[key.Id.ToString("N")] = new AchievementProgress { Steps = value, Target = 10, Schema = 1 };
            var bytes = DataSdk.EncodeSnapshot(state, model); Assert.IsTrue(bytes.IsSuccess);
            Assert.IsTrue((await DataSdk.ImportAsync(state, 1, bytes.Value, AchievementSdk.Load().Version, "Cloud test import")).IsSuccess);
        }
        private static CloudReceipt Receipt() { var snapshot = AchievementSdk.Load(); return CloudReceipt.Decode(DataSdk.ReadCommittedBytes(state, snapshot.Version).GetMetadata(CloudReceipt.Namespace).Bytes); }
        [UnityTest] public IEnumerator BootGateDoesNotDispatchBeforePlanCompletes() { return Run(async () => { await Steps(4); Assert.AreEqual(CloudCode.NotReady, (await session.Retry()).Code); Assert.IsEmpty(platform.sent); session.Ready(); Assert.IsTrue((await session.Retry()).IsSuccess); CollectionAssert.AreEqual(new long[] { 4 }, platform.sent); }); }
        [UnityTest] public IEnumerator FirstOfflineThenConnectSendsExistingProgress() { return Run(async () => { identity = new(false, AuthPlatform.Android, 1, null); await Steps(4); session.Ready(); Assert.AreEqual(CloudCode.NotAuthenticated, (await session.Retry()).Code); Assert.IsEmpty(platform.sent); identity = new(true, AuthPlatform.Android, 2, "test-owner-a"); session.Trigger(); Assert.IsTrue((await session.Retry()).IsSuccess); CollectionAssert.AreEqual(new long[] { 4 }, platform.sent); }); }
        [UnityTest] public IEnumerator LostAckResendsAbsoluteTotal() { return Run(async () => { platform.failure = true; await Steps(4); session.Ready(); Assert.AreEqual(CloudCode.PartialFailure, (await session.Retry()).Code); Assert.IsEmpty(Receipt().acknowledged); platform.failure = false; Assert.IsTrue((await session.Retry()).IsSuccess); Assert.IsTrue(platform.sent.Count >= 2); Assert.IsTrue(platform.sent.All(value => value is 4)); }); }
        [UnityTest] public IEnumerator RestartReadsPersistentAck() { return Run(async () => { await Steps(4); session.Ready(); await session.Retry(); var count = platform.sent.Count; session.Dispose(); session = NewSession(); session.Ready(); await session.Retry(); Assert.AreEqual(count, platform.sent.Count); Assert.AreEqual(4, Receipt().acknowledged.Single().Value); }); }
        [UnityTest] public IEnumerator OwnerClaimPrecedesNativeDispatch() { return Run(async () => { await Steps(4); platform.onReport = _ => { Assert.AreEqual(identity.owner, Receipt().owner); return Task.FromResult(CloudResults.Of(CloudCode.Success, "Report")); }; session.Ready(); Assert.IsTrue((await session.Retry()).IsSuccess); }); }
        [UnityTest] public IEnumerator AccountSwitchKeepsPendingWithoutSendingToB() { return Run(async () => { await Steps(4); session.Ready(); await session.Retry(); await Steps(7); var count = platform.sent.Count; identity = new(true, AuthPlatform.Android, 2, "test-owner-b"); var result = await session.Retry(); Assert.AreEqual(CloudCode.OwnerMismatch, result.Keys.Single().Code); Assert.IsTrue(result.Keys.Single().Pending); Assert.AreEqual(count, platform.sent.Count); }); }
        [UnityTest] public IEnumerator OldGenerationAckIsDiscarded() { return Run(async () => { await Steps(4); var pending = new TaskCompletionSource<Result<CloudCode>>(); platform.onReport = _ => pending.Task; session.Ready(); var sending = session.Retry(); identity = new(true, AuthPlatform.Android, 2, "test-owner-b"); pending.SetResult(CloudResults.Of(CloudCode.Success, "Report")); Assert.AreEqual(CloudCode.StaleSession, (await sending).Code); Assert.IsEmpty(Receipt().acknowledged); }); }
        [UnityTest] public IEnumerator NewLocalTotalRemainsPendingAfterOldAck() { return Run(async () => { await Steps(4); var pending = new TaskCompletionSource<Result<CloudCode>>(); var sent = new TaskCompletionSource<bool>(); platform.onReport = _ => { sent.TrySetResult(true); return pending.Task; }; session.Ready(); var sending = session.Retry(); await sent.Task; await Steps(8); pending.SetResult(CloudResults.Of(CloudCode.Success, "Report")); var result = await sending; Assert.AreEqual(4, Receipt().acknowledged.Single().Value); Assert.AreEqual(8, result.Keys.Single().LocalSteps); Assert.IsTrue(result.Keys.Single().Pending); platform.onReport = null; await session.Retry(); Assert.AreEqual(8, Receipt().acknowledged.Single().Value); }); }
        [UnityTest] public IEnumerator ImportDuringValidationDiscardsDispatchSnapshot() { return Run(async () => { await Steps(8); var waiting = new TaskCompletionSource<Result<CloudCode>>(); var calls = 0; session.Dispose(); session = NewSession(validate: _ => ++calls is 1 ? waiting.Task : Task.FromResult(CloudResults.Of(CloudCode.Success, "Validate"))); session.Ready(); var sending = session.Retry(); await Import(3); waiting.SetResult(CloudResults.Of(CloudCode.Success, "Validate")); Assert.IsTrue((await sending).IsSuccess); CollectionAssert.AreEqual(new long[] { 3 }, platform.sent); }); }
        [UnityTest] public IEnumerator ImportBeforeReadyUsesChosenLowerState() { return Run(async () => { await Steps(8); await Import(3); session.Ready(); await session.Retry(); CollectionAssert.AreEqual(new long[] { 3 }, platform.sent); }); }
        [UnityTest] public IEnumerator LowerImportDoesNotResetServerOrReceipt() { return Run(async () => { await Steps(8); session.Ready(); await session.Retry(); var count = platform.sent.Count; await Import(2); await session.Retry(); Assert.AreEqual(count, platform.sent.Count); Assert.AreEqual(8, Receipt().acknowledged.Single().Value); Assert.AreEqual(2, AchievementSdk.Load().Entries.Single().Steps); }); }
        [UnityTest] public IEnumerator MappingIdChangeDoesNotReuseReceipt() { return Run(async () => { await Steps(4); session.Ready(); await session.Retry(); session.Dispose(); var count = platform.sent.Count; session = NewSession(new(key.Id, 10, 1, "android.changed", "ios.id")); session.Ready(); await session.Retry(); Assert.AreEqual(count + 1, platform.sent.Count); Assert.AreEqual(1, Receipt().acknowledged.Count); }); }
        [UnityTest] public IEnumerator ZeroDoesNotReportOrReveal() { return Run(async () => { session.Ready(); await session.Retry(); Assert.IsEmpty(platform.sent); Assert.IsEmpty(Receipt().owner); }); }
        [UnityTest] public IEnumerator MappingTargetMismatchBlocksKey() { return Run(async () => { await Steps(4); session.Dispose(); session = NewSession(new(key.Id, 11, 1, "android.id", "ios.id")); session.Ready(); Assert.AreEqual(CloudCode.InvalidMapping, (await session.Retry()).Keys.Single().Code); Assert.IsEmpty(platform.sent); }); }
        [UnityTest] public IEnumerator MissingPlatformIdBlocksKey() { return Run(async () => { await Steps(4); session.Dispose(); session = NewSession(new(key.Id, 10, 1, "", "ios.id")); session.Ready(); Assert.AreEqual(CloudCode.InvalidMapping, (await session.Retry()).Keys.Single().Code); Assert.IsEmpty(platform.sent); }); }
        [UnityTest] public IEnumerator NativeDomainAndCodeSurvive() { return Run(async () => { await Steps(4); platform.failure = true; session.Ready(); var row = (await session.Retry()).Keys.Single(); Assert.AreEqual("Test.Native", row.Error.VendorDomain); Assert.AreEqual("quota-17", row.Error.VendorCode); Assert.IsTrue(row.Pending); }); }
        [UnityTest] public IEnumerator CorruptReceiptBlocksRatherThanStartingOver() { return Run(async () => { await Steps(4); var metadata = DataSdk.ReadCommittedBytes(state, AchievementSdk.Load().Version).GetMetadata(CloudReceipt.Namespace); Assert.IsTrue((await DataSdk.UpdateMetadataAsync(state, CloudReceipt.Namespace, new byte[] { 1, 2, 3 }, metadata.Version)).IsSuccess); session.Ready(); Assert.AreEqual(CloudCode.DataFailure, (await session.Retry()).Code); Assert.IsEmpty(platform.sent); }); }
        [UnityTest] public IEnumerator NotAuthenticatedLoadShowRetryNeverCallNative() { return Run(async () => { identity = new(false, AuthPlatform.Android, 3, null); session.Ready(); Assert.AreEqual(CloudCode.NotAuthenticated, (await session.Load(true)).Code); Assert.AreEqual(CloudCode.NotAuthenticated, (await session.Show()).Code); Assert.AreEqual(CloudCode.NotAuthenticated, (await session.Retry()).Code); Assert.AreEqual(0, platform.loads + platform.shows + platform.sent.Count); }); }
        [UnityTest] public IEnumerator LoadKeepsUnknownStateNullableAndLocalUnchanged() { return Run(async () => { await Steps(4); session.Ready(); await session.Retry(); var before = AchievementSdk.Load(); var result = await session.Load(true); var row = result.Achievements.Single(); Assert.IsNull(row.PercentComplete); Assert.IsNull(row.TotalSteps); Assert.IsNull(row.ImageBytes); Assert.IsTrue(platform.force); Assert.AreEqual(before.Version, AchievementSdk.Load().Version); }); }
        [UnityTest] public IEnumerator MissingPlatformRowReturnsPartialFailureWithoutInventingState() { return Run(async () => { session.Ready(); platform.loading = new(); platform.loading.SetResult(new(CloudResults.Of(CloudCode.Success, "Load"))); var result = await session.Load(true); Assert.AreEqual(CloudCode.PartialFailure, result.Code); Assert.AreEqual(CloudCode.InvalidMapping, result.Achievements.Single().DefinitionError.Code); Assert.IsNull(result.Achievements.Single().PercentComplete); }); }
        [UnityTest] public IEnumerator FailedLoadRetainsVendorFailureForMissingRow() { return Run(async () => { session.Ready(); platform.loading = new(); platform.loading.SetResult(new(CloudResults.Of(CloudCode.NativeFailure, "Load", domain: "Fixture.Offline", vendorCode: "7"))); var result = await session.Load(true); Assert.AreEqual(CloudCode.NativeFailure, result.Code); Assert.AreEqual("Fixture.Offline", result.Achievements.Single().StateError.Error.VendorDomain); Assert.AreEqual("7", result.Achievements.Single().DefinitionError.Error.VendorCode); Assert.IsNull(result.Achievements.Single().PercentComplete); }); }
        [UnityTest] public IEnumerator LoadOldSessionDoesNotExposeStaleData() { return Run(async () => { session.Ready(); platform.loading = new(); var loading = session.Load(true); identity = new(true, AuthPlatform.Android, 2, "test-owner-b"); platform.loading.SetResult(new(CloudResults.Of(CloudCode.Success, "Load"))); Assert.AreEqual(CloudCode.StaleSession, (await loading).Code); Assert.IsEmpty((await loading).Achievements); }); }
        [UnityTest] public IEnumerator DisposeDuringReportDoesNotAck() { return Run(async () => { await Steps(4); var pending = new TaskCompletionSource<Result<CloudCode>>(); platform.onReport = _ => pending.Task; session.Ready(); var sending = session.Retry(); session.Dispose(); pending.SetResult(CloudResults.Of(CloudCode.Success, "Report")); Assert.AreEqual(CloudCode.StaleSession, (await sending).Code); Assert.IsEmpty(Receipt().acknowledged); Assert.IsTrue(platform.disposed); }); }
        [UnityTest] public IEnumerator ConcurrentRetryCoalescesNativeDispatch() { return Run(async () => { await Steps(4); var pending = new TaskCompletionSource<Result<CloudCode>>(); platform.onReport = _ => pending.Task; session.Ready(); var first = session.Retry(); var second = session.Retry(); Assert.AreSame(first, second); pending.SetResult(CloudResults.Of(CloudCode.Success, "Report")); await first; Assert.AreEqual(1, platform.sent.Count); }); }
        [UnityTest] public IEnumerator CancelWaiterKeepsNativeOperationAndMainThreadCompletion() { return Run(async () => { var thread = Environment.CurrentManagedThreadId; var pending = new TaskCompletionSource<Result<CloudCode>>(); using var cancellation = new CancellationTokenSource(); var waiting = CloudThread.Wait(pending.Task, cancellation.Token); await Task.Run(() => cancellation.Cancel()); try { await waiting; Assert.Fail("The wait must be canceled."); } catch (OperationCanceledException) { } Assert.AreEqual(thread, Environment.CurrentManagedThreadId); Assert.IsFalse(pending.Task.IsCompleted); pending.SetResult(CloudResults.Of(CloudCode.Success, "Report")); }); }
        [TestCase(0L, 10L, 0)] [TestCase(1L, 3L, 33)] [TestCase(2L, 3L, 66)] [TestCase(long.MaxValue - 1, long.MaxValue, 99)] [TestCase(long.MaxValue, long.MaxValue, 100)]
        public void PercentIsFlooredWithoutOverflow(long steps, long target, int expected) { Assert.AreEqual(expected, CloudReceipt.Percent(steps, target)); }
        [TestCase(AuthPlatform.Android, "android.id")] [TestCase(AuthPlatform.IOS, "ios.id")]
        public void MappingUsesSelectedAuthPlatform(AuthPlatform platform, string expected) { Assert.AreEqual(expected, new CloudMapping(key.Id, 10, 1, "android.id", "ios.id").Id(platform)); }
        [TestCase(AuthPlatform.Unsupported)] [TestCase((AuthPlatform)999)]
        public void MappingRejectsUnsupportedAuthPlatform(AuthPlatform platform) { var mapping = new CloudMapping(key.Id, 10, 1, "android.id", "ios.id"); Assert.Throws<ArgumentOutOfRangeException>(() => mapping.Id(platform)); Assert.Throws<ArgumentOutOfRangeException>(() => mapping.ReceiptId(platform)); }
        [Test] public void ReceiptSerializationIsDeterministicAndStrict() { var a = new CloudReceipt { owner = "fixture" }; a.acknowledged.Add("b", 9); a.acknowledged.Add("a", 2); var b = new CloudReceipt { owner = "fixture" }; b.acknowledged.Add("a", 2); b.acknowledged.Add("b", 9); CollectionAssert.AreEqual(a.Encode(), b.Encode()); CollectionAssert.AreEquivalent(a.acknowledged, CloudReceipt.Decode(a.Encode()).acknowledged); Assert.Throws<InvalidDataException>(() => CloudReceipt.Decode(a.Encode().Concat(new byte[] { 0 }).ToArray())); }
        internal static IEnumerator Run(Func<Task> action) { var task = action(); while (!task.IsCompleted) yield return null; if (task.IsFaulted) throw task.Exception.GetBaseException(); if (task.IsCanceled) throw new OperationCanceledException(); }
        private sealed class FakePlatform : ICloudPlatform {
            internal readonly List<long> sent = new();
            internal bool failure, disposed, force;
            internal int loads, shows;
            internal Func<long, Task<Result<CloudCode>>> onReport;
            internal TaskCompletionSource<NativeLoad> loading;
            public UniTask<Result<CloudCode>> Report(CloudMapping mapping, long steps, bool banner) { sent.Add(steps); return onReport != null ? onReport(steps).AsUniTask() : UniTask.FromResult(CloudResults.Of(failure ? CloudCode.NativeFailure : CloudCode.Success, "Report", domain: "Test.Native", vendorCode: failure ? "quota-17" : null)); }
            public UniTask<NativeLoad> Load(bool force) { loads++; this.force = force; return loading != null ? loading.Task.AsUniTask() : UniTask.FromResult(new NativeLoad(CloudResults.Of(CloudCode.Success, "Load"), new[] { new NativeAchievement { id = "android.id", name = "Fixture", source = "Test", fresh = true } })); }
            public UniTask<Result<CloudCode>> Show() { shows++; return UniTask.FromResult(CloudResults.Of(CloudCode.Closed, "Show")); }
            public void Dispose() { disposed = true; }
        }
    }
}