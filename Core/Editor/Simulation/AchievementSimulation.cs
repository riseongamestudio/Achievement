using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Core.Editor;
using RiseOn.Data;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Editor {
    internal sealed class AchievementSimulation {
        private readonly Action repaint;
        private readonly SectionRows rows = new();
        private string status = "Open the Data fixture explicitly. Editor saves are isolated from player saves.";
        private bool busy;
        private long total;
        internal bool Busy => busy;
        internal string Status => status;
        internal AchievementSimulation(Action repaint) { this.repaint = repaint ?? throw new ArgumentNullException(nameof(repaint)); }
        internal void Draw() {
            EditorGUILayout.HelpBox(status, MessageType.Info);
            if (EditorApplication.isPlaying) { EditorGUILayout.HelpBox("Use the Achievement panel in Debug while playing. Simulation cannot reopen the runtime store.", MessageType.Info); return; }
            using (new EditorGUI.DisabledScope(busy)) {
                if (GUILayout.Button("Open local fixture")) _ = RunAsync(async () => { AchievementSdk.Shutdown(); var boot = await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None); status = boot.Failure?.Message ?? boot.Reason ?? boot.Source; if (boot.AllowsDependents) status = AchievementSdk.Open().ToString(); });
                total = EditorGUILayout.LongField("Total steps", total);
                var snapshot = AchievementSdk.Load();
                using (var section = Section.Foldout("Achievement.Simulation.Entries", "Achievements", padded: false, showArrow: snapshot.Entries.Count > 0)) {
                    if (section.Open) rows.Draw(snapshot.Entries.Count, index => {
                        var entry = snapshot.Entries[index];
                        using var item = Section.Foldout("Achievement.Simulation.Entry." + entry.Key.Id.ToString("N"), entry.Key.Name, listItem: true);
                        if (!item.Open) return;
                        EditorGUILayout.LabelField("Steps", $"{entry.Steps}/{entry.Key.Target}");
                        EditorGUILayout.LabelField("State", $"Completed {entry.Completed}, visible {entry.Visible}");
                        if (GUILayout.Button("Unlock")) _ = RunAsync(async () => status = (await AchievementSdk.UnlockAsync(entry.Key)).ToString());
                        if (entry.Key is ProgressAchievementKey progress && GUILayout.Button("Set total")) { var requestedTotal = total; _ = RunAsync(async () => status = (await AchievementSdk.IncrementAsync(progress, requestedTotal)).ToString()); }
                    }, "Open the local fixture to inspect achievements.", marksFirstRow: true);
                }
                if (GUILayout.Button("Reset Achievement fixture")) _ = RunAsync(async () => {
                    if (!EditorUtility.DisplayDialog("Reset Achievement fixture", "Reset only the Achievement Data slot in the Editor fixture?", "Reset", "Cancel")) return;
                    var key = AchievementCatalog.StateKey ?? throw new InvalidOperationException("Apply and open the fixture first.");
                    var read = DataSdk.Load(key); status = (await DataSdk.ResetAsync(key, read.Version)).ToString();
                });
                if (GUILayout.Button("Open Data settings")) SettingsService.OpenProjectSettings("Project/RiseOn/Data");
            }
        }
        internal async Task RunAsync(Func<Task> action) {
            if (busy || EditorApplication.isPlayingOrWillChangePlaymode) return;
            busy = true;
            try { await action(); }
            catch (Exception error) { status = error.ToString(); }
            finally { busy = false; repaint(); }
        }
    }
    [InitializeOnLoad] internal static class AchievementEditorLifetime {
        static AchievementEditorLifetime() { AssemblyReloadEvents.beforeAssemblyReload += AchievementSdk.Shutdown; EditorApplication.quitting += AchievementSdk.Shutdown; EditorApplication.playModeStateChanged += state => { if (state is PlayModeStateChange.ExitingEditMode or PlayModeStateChange.ExitingPlayMode) AchievementSdk.Shutdown(); }; }
    }
}