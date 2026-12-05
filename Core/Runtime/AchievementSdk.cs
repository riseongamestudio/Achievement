using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Data;
using UnityEngine;
#if UNITY_EDITOR || DEBUG_TOOLS
using RiseOn.Debug;
using UnityEngine.UIElements;
#endif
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
#if UNITY_EDITOR || DEBUG_TOOLS
        [DebugElement("Achievement / Local achievements")]
        private static VisualElement DebugAchievements() {
            var view = new VisualElement();
            var status = new Label(); view.Add(status);
            var rows = new VisualElement(); view.Add(rows);
            foreach (var key in AchievementCatalog.Definitions ?? Array.Empty<AchievementKey>()) {
                var label = new Label(); rows.Add(label);
                rows.Add(new Button(async () => status.text = (await UnlockAsync(key)).ToString()) { text = "Unlock " + key.Name });
                if (key is ProgressAchievementKey progress) {
                    var total = new LongField("Total steps"); rows.Add(total);
                    rows.Add(new Button(async () => status.text = (await IncrementAsync(progress, total.value)).ToString()) { text = "Set " + key.Name + " total" });
                }
                label.schedule.Execute(() => {
                    var snapshot = Load(); var entry = snapshot.Entries.FirstOrDefault(x => x.Key.Id == key.Id);
                    label.text = entry == null ? key.Name + ": " + snapshot.Result : $"{key.Name}: {entry.Steps}/{key.Target}, completed {entry.Completed}, visible {entry.Visible}";
                }).Every(250);
            }
            return view;
        }
#endif
    }
}