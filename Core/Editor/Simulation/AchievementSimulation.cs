using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Data;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Editor {
    internal sealed class AchievementSimulation : EditorWindow {
        private string status = "Open the Data fixture explicitly. Editor saves are isolated from player saves.";
        private bool busy;
        private long total;
        private Vector2 scroll;
        [MenuItem("RiseOn/Achievement/Simulation")] internal static void Open() { GetWindow<AchievementSimulation>("Achievement Simulation"); }
        private void OnGUI() {
            EditorGUIUtility.labelWidth = Mathf.Min(110, position.width * .36f);
            EditorGUILayout.HelpBox(status, MessageType.Info);
            if (EditorApplication.isPlaying) { EditorGUILayout.HelpBox("Use the Achievement panel in Debug while playing. Simulation cannot reopen the runtime store.", MessageType.Info); return; }
            using (new EditorGUI.DisabledScope(busy)) {
                if (GUILayout.Button("Open local fixture")) Run(this, async () => { AchievementSdk.Shutdown(); var boot = await DataSdk.Boot.ExecuteAsync(null, CancellationToken.None); status = boot.Failure?.Message ?? boot.Reason ?? boot.Source; if (boot.AllowsDependents) status = AchievementSdk.Open().ToString(); });
                total = EditorGUILayout.LongField("Total steps", total);
                scroll = EditorGUILayout.BeginScrollView(scroll);
                var snapshot = AchievementSdk.Load();
                foreach (var entry in snapshot.Entries) {
                    EditorGUILayout.LabelField(entry.Key.Name, $"{entry.Steps}/{entry.Key.Target}");
                    EditorGUILayout.LabelField("State", $"Completed {entry.Completed}, visible {entry.Visible}");
                    if (GUILayout.Button("Unlock " + entry.Key.Name)) Run(this, async () => status = (await AchievementSdk.UnlockAsync(entry.Key)).ToString());
                    if (entry.Key is ProgressAchievementKey progress && GUILayout.Button("Set total for " + entry.Key.Name)) Run(this, async () => status = (await AchievementSdk.IncrementAsync(progress, total)).ToString());
                }
                EditorGUILayout.EndScrollView();
                if (GUILayout.Button("Reset Achievement fixture")) Run(this, async () => {
                    if (!EditorUtility.DisplayDialog("Reset Achievement fixture", "Reset only the Achievement Data slot in the Editor fixture?", "Reset", "Cancel")) return;
                    var key = AchievementCatalog.StateKey ?? throw new InvalidOperationException("Apply and open the fixture first.");
                    var read = DataSdk.Load(key); status = (await DataSdk.ResetAsync(key, read.Version)).ToString();
                });
            }

            static async void Run(AchievementSimulation context, Func<Task> action) { context.busy = true; try { await action(); } catch (Exception error) { context.status = error.ToString(); } finally { context.busy = false; context.Repaint(); } }
        }

    }
    [InitializeOnLoad] internal static class AchievementEditorLifetime {
        static AchievementEditorLifetime() { AssemblyReloadEvents.beforeAssemblyReload += AchievementSdk.Shutdown; EditorApplication.quitting += AchievementSdk.Shutdown; EditorApplication.playModeStateChanged += state => { if (state is PlayModeStateChange.ExitingEditMode or PlayModeStateChange.ExitingPlayMode) AchievementSdk.Shutdown(); }; }
    }
}