using System;
using System.IO;
using System.Linq;
using RiseOn.Utils.Editor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Editor {
    internal sealed class AchievementSettingsProvider : SettingsProvider {
        private PropertyTree tree;
        private AchievementSettings drawn;
        private AchievementRename.Plan preview;
        private string signature;
        private string message;
        private Vector2 scroll;
        internal AchievementSettingsProvider() : base("Project/RiseOn/Achievement", SettingsScope.Project) { label = "Achievement"; }
        [SettingsProvider] private static SettingsProvider Create() { return new AchievementSettingsProvider(); }
        [MenuItem("RiseOn/Achievement/Settings")] internal static void Open() { SettingsService.OpenProjectSettings("Project/RiseOn/Achievement"); }
        internal static void CreateAsset() {
            if (AchievementSettings.Current != null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(AchievementSettings.AssetPath));
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AchievementSettings>(), AchievementSettings.AssetPath); AssetDatabase.SaveAssets();
        }
        public override void OnDeactivate() { tree?.Dispose(); tree = null; }
        public override void OnGUI(string searchContext) {
            var settings = AchievementSettings.Current;
            EditorGUIUtility.labelWidth = Mathf.Min(110, EditorGUIUtility.currentViewWidth * .36f);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (message != null) EditorGUILayout.HelpBox(message, MessageType.Info);
            foreach (var issue in AchievementArtifacts.Issues()) issue.Draw();
            if (settings == null) { EditorGUILayout.EndScrollView(); return; }
            if (tree == null || drawn != settings) { tree?.Dispose(); drawn = settings; tree = PropertyTree.Create(settings); }
            tree.UpdateTree();
            using (var section = Section.Foldout("Achievement.Definitions", "Definitions", "Stable GUIDs retain progress after a key rename. Target changes require explicit saved-state migration.", buttons: 1, onFold: (expanded, recursive) => {
                if (!recursive) return;
                foreach (var row in settings.definitions) SessionState.SetBool("Achievement.Definition." + row.guid, expanded);
                foreach (var property in tree.GetPropertyAtPath(nameof(AchievementSettings.definitions)).Children) Section.SetExpandedRecursively(property, expanded);
            })) {
                if (section.Button(0, SdfIconType.Plus, "Add achievement")) { Undo.RecordObject(settings, "Add achievement"); var suffix = 1; while (settings.definitions.Any(row => row.symbol == "Achievement" + suffix)) suffix++; settings.definitions.Add(new AchievementDefinition { symbol = "Achievement" + suffix }); Changed(settings); }
                if (section.Open) {
                    if (settings.definitions.Count is 0) EditorGUILayout.HelpBox("An empty catalog is valid. Add a definition when your game needs one.", MessageType.Info);
                    for (var i = 0; i < settings.definitions.Count; i++) {
                        var index = i; var row = settings.definitions[i];
                        using (var item = Section.Foldout("Achievement.Definition." + row.guid, row.symbol, "Hidden achievements become visible after their first step.", buttons: 1, onFold: (expanded, recursive) => { if (recursive) Section.SetExpandedRecursively(tree.GetPropertyAtPath(nameof(AchievementSettings.definitions)).Children[index], expanded); })) {
                            if (item.Button(0, SdfIconType.X, "Preview usages and retained state before removing")) Remove(this, settings, index);
                            if (item.Open) {
                                var property = tree.GetPropertyAtPath(nameof(AchievementSettings.definitions)).Children[i];
                                EditorGUI.BeginChangeCheck();
                                property.Children[nameof(AchievementDefinition.symbol)].Draw(new GUIContent("Key"));
                                property.Children[nameof(AchievementDefinition.target)].Draw(new GUIContent("Target steps"));
                                property.Children[nameof(AchievementDefinition.hidden)].Draw(new GUIContent("Hidden"));
                                property.Children[nameof(AchievementDefinition.schema)].Draw(new GUIContent("State schema"));
                                if (EditorGUI.EndChangeCheck()) { tree.ApplyChanges(); Changed(settings); }
                                EditorGUILayout.SelectableLabel(row.guid, EditorStyles.miniLabel, GUILayout.Height(18));
                            }
                        }
                    }
                    EditorGUILayout.HelpBox("Apply emits typed keys and one Data slot. Target/schema edits require an explicit Data import migration; existing state is never reset.", MessageType.Info);
                    if (GUILayout.Button("Preview renames")) Run(() => { preview = AchievementRename.Preview(KeysType(), Renames(settings, false)); signature = Signature(settings); message = preview.Paths.Count is 0 ? "No usages need renaming." : string.Join("\n", preview.Paths); });
                    if (preview != null && GUILayout.Button("Refactor usages and Apply")) Run(() => { if (signature != Signature(settings)) throw new InvalidOperationException("Definitions changed. Preview again."); AchievementArtifacts.Refactor(settings, preview); preview = null; message = "Renamed usages and applied catalog."; });
                    if (GUILayout.Button("Apply")) Run(() => { AchievementArtifacts.Apply(settings); message = "Applied catalog. In Data settings, Apply preservation after the generated assembly compiles."; });
                    if (GUILayout.Button("Revert names")) Run(() => {
                        var reverse = Renames(settings, true);
                        if (reverse.Length > 0) AchievementArtifacts.Refactor(settings, AchievementRename.Preview(KeysType(), reverse), true);
                        else { Undo.RecordObject(settings, "Revert Achievement names"); foreach (var row in settings.definitions.Where(x => !string.IsNullOrEmpty(x.appliedSymbol))) row.symbol = row.appliedSymbol; Changed(settings); }
                        preview = null;
                    });
                }
            }
            using (var section = Section.Foldout("Achievement.Boot", "Boot", "Add AchievementSdk.Boot to the boot plan. It requires DataSdk.Boot.", onFold: (expanded, recursive) => { if (recursive) Section.SetExpandedRecursively(tree.GetPropertyAtPath(nameof(AchievementSettings.boot)), expanded); })) {
                if (section.Open) { tree.GetPropertyAtPath(nameof(AchievementSettings.boot)).Draw(new GUIContent("Local preload")); if (GUILayout.Button("Open boot plan")) SettingsService.OpenProjectSettings("Project/RiseOn/Bootstrapper"); }
            }
            using (var section = Section.Foldout("Achievement.Simulation", "Simulation", "Uses the local Data Editor fixture. No Auth session or native service is required.")) {
                if (section.Open) { if (GUILayout.Button("Open simulation")) AchievementSimulation.Open(); if (GUILayout.Button("Open Data")) SettingsService.OpenProjectSettings("Project/RiseOn/Data"); }
            }
            if (tree.ApplyChanges()) Changed(settings);
            EditorGUILayout.EndScrollView();

            static void Remove(AchievementSettingsProvider context, AchievementSettings settings, int index) {
                context.Run(() => {
                    var row = settings.definitions[index];
                    if (!string.IsNullOrEmpty(row.appliedSymbol)) {
                        var usages = AchievementRename.Preview(KeysType(), new[] { (row.appliedSymbol, "RemovedAchievement_" + row.guid) }).Paths.Where(path => !string.Equals(Path.GetFullPath(path), Path.GetFullPath(AchievementArtifacts.SourcePath), StringComparison.OrdinalIgnoreCase)).ToArray();
                        if (usages.Length > 0) { context.message = "Remove usages first:\n" + string.Join("\n", usages); return; }
                    }
                    var progress = AchievementSdk.Load().Entries.FirstOrDefault(x => x.Key.Id.ToString("N") == row.guid);
                    if (!EditorUtility.DisplayDialog("Remove achievement", $"Remove {row.symbol}?\nGUID: {row.guid}\nData slot: {settings.stateGuid}\nSteps: {progress?.Steps.ToString() ?? "not loaded"}\nStored state is retained; no rewards run.", "Remove", "Cancel")) return;
                    Undo.RecordObject(settings, "Remove achievement"); settings.definitions.RemoveAt(index); context.Changed(settings); GUIUtility.ExitGUI();
                });
            }
            static Type KeysType() { return AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("RiseOn.Achievement.Generated.AchievementKeys")).FirstOrDefault(x => x != null) ?? throw new InvalidOperationException("Apply the initial catalog before renaming keys."); }
            static (string From, string To)[] Renames(AchievementSettings settings, bool reverse) { return settings.definitions.Where(x => reverse ? !string.IsNullOrEmpty(x.previousSymbol) && x.previousSymbol != x.appliedSymbol : !string.IsNullOrEmpty(x.appliedSymbol) && x.appliedSymbol != x.symbol).Select(x => reverse ? (x.appliedSymbol, x.previousSymbol) : (x.appliedSymbol, x.symbol)).ToArray(); }
            static string Signature(AchievementSettings settings) { return settings.stateGuid + string.Join("|", settings.definitions.Select(x => x.guid + x.symbol + x.target + x.hidden + x.schema)); }
        }
        private void Changed(AchievementSettings settings) { EditorUtility.SetDirty(settings); DeferredSave.Request(settings); preview = null; tree?.UpdateTree(); }
        private void Run(Action action) { try { action(); } catch (Exception error) when (error is not ExitGUIException) { message = error.ToString(); } }

    }
}