using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Data;
using UnityEngine;
namespace RiseOn.Achievement {
    public static partial class AchievementSdk {
        public static AchievementBootStep Boot { get; } = new();
        private static AchievementSession session;
        internal static AchievementResult Open() {
            Shutdown();
            if (AchievementCatalog.StateKey == null || AchievementCatalog.Definitions == null) return new(AchievementCode.InvalidCatalog, "Boot", "Apply the Achievement catalog before booting.");
            session = new AchievementSession(AchievementCatalog.StateKey, AchievementCatalog.Definitions);
            var result = session.Open();
            Application.quitting += Shutdown;
            return result;
        }
        public static AchievementSnapshot Load() { return session?.Load() ?? new(new(AchievementCode.NotInitialized, "Load"), Array.Empty<AchievementEntry>()); }
        public static Task<AchievementResult> UnlockAsync(AchievementKey key, CancellationToken token = default) { return session?.Mutate(key, key?.Target ?? 0, "Unlock", token) ?? Task.FromResult(new AchievementResult(AchievementCode.NotInitialized, "Unlock")); }
        public static Task<AchievementResult> IncrementAsync(ProgressAchievementKey key, long totalSteps, CancellationToken token = default) { return session?.Mutate(key, totalSteps, "Increment", token) ?? Task.FromResult(new AchievementResult(AchievementCode.NotInitialized, "Increment")); }
        public static IDisposable ObserveChanges(Action<AchievementChange> observer) { return (session ?? throw new InvalidOperationException("Boot Achievement before observing changes.")).Observe(observer); }
        internal static void Shutdown() { Application.quitting -= Shutdown; session?.Dispose(); session = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { Shutdown(); AchievementCatalog.Clear(); }
    }
}