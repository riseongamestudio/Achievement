using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;
namespace RiseOn.Achievement {
    public static partial class AchievementSdk {
        public static AchievementBootStep Boot { get; } = new();
        private static AchievementSession session;
        internal static Result<AchievementCode> Open() {
            Shutdown();
            if (AchievementCatalog.StateKey == null || AchievementCatalog.Definitions == null) return AchievementResults.Of(AchievementCode.InvalidCatalog, "Boot", "Apply the Achievement catalog before booting.");
            session = new AchievementSession(AchievementCatalog.StateKey, AchievementCatalog.Definitions);
            var result = session.Open();
            Application.quitting += Shutdown;
            return result;
        }
        public static bool IsReady => session != null;
        public static AchievementSnapshot Load() { return session?.Load() ?? new(AchievementResults.Of(AchievementCode.NotInitialized, nameof(Load)), Array.Empty<AchievementEntry>()); }
        /// <summary>Completes when the unlock is saved on this device. Canceling stops only the wait.</summary>
        public static UniTask<Result<AchievementCode>> UnlockAsync(AchievementKey key, CancellationToken token = default) => MutateAsync(key, key?.Target ?? 0, nameof(UnlockAsync), token);
        public static UniTask<Result<AchievementCode>> IncrementAsync(ProgressAchievementKey key, long totalSteps, CancellationToken token = default) => MutateAsync(key, totalSteps, nameof(IncrementAsync), token);
        // A call made before the pack is open waits for its boot step.
        private static async UniTask<Result<AchievementCode>> MutateAsync(AchievementKey key, long total, string operation, CancellationToken token) {
            token.ThrowIfCancellationRequested();
            if (session == null && Boot.Result == null) {
                try { await Boot.WhenReady(token); }
                catch (InvalidOperationException) { } // The running boot has no Achievement step.
            }
            if (session == null) return AchievementResults.NotOpen(operation, Boot.Result);
            return await session.Mutate(key, total, operation, token);
        }
        public static IDisposable ObserveChanges(Action<AchievementChange> observer) { return (session ?? throw new InvalidOperationException("Boot Achievement before observing changes.")).Observe(observer); }
        internal static void Shutdown() { Application.quitting -= Shutdown; session?.Dispose(); session = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { Shutdown(); AchievementCatalog.Clear(); }
    }
}