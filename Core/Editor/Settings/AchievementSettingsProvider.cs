using System;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Editor {
    internal sealed class AchievementSettingsProvider : SettingsProvider {
        private PropertyTree tree;
        private SectionRows rows = new();
        private AchievementSettings drawn;
        private CodeRename.Plan preview;
        private string signature;
        private string message;
        private Vector2 scroll;
        private bool pageDrawn;
        private bool reloading;
        private readonly AchievementSimulation simulation;
        public override void OnActivate(string searchContext, UnityEngine.UIElements.VisualElement root) { reloading = false; AssemblyReloadEvents.beforeAssemblyReload += Reloading; }
        private void Reloading() { reloading = true; }
        internal AchievementSettingsProvider() : base("Project/RiseOn/Achievement", SettingsScope.Project) { label = "Achievement"; simulation = new AchievementSimulation(Repaint); }
        [SettingsProvider] private static SettingsProvider Create() { return new AchievementSettingsProvider(); }
#if RISEON_ACHIEVEMENT_CLOUD
        [MenuItem("RiseOn/Achievement/Local", priority = 1000)]
#else
        [MenuItem("RiseOn/Achievement", priority = 1000)]
#endif
        internal static void Open() { SettingsService.OpenProjectSettings("Project/RiseOn/Achievement"); }
        internal static void CreateAsset() {
            if (AchievementSettings.Current != null) return;
            LocalAuthoringFiles.RequirePath(AchievementSettings.AssetPath, true);
            Directory.CreateDirectory(Path.GetDirectoryName(AchievementSettings.AssetPath)); AssetDatabase.Refresh(); LocalAuthoringFiles.RequirePath(AchievementSettings.AssetPath, true);
            var settings = ScriptableObject.CreateInstance<AchievementSettings>(); settings.appliedAuthoring = AchievementArtifacts.Authoring(settings); AssetDatabase.CreateAsset(settings, AchievementSettings.AssetPath); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
        }
        public override void OnDeactivate() {
            AssemblyReloadEvents.beforeAssemblyReload -= Reloading;
            var settings = AchievementSettings.Current;
            if (pageDrawn && !reloading && AchievementArtifacts.HasPending(settings)) {
                try {
                    var canDiscard = !string.IsNullOrEmpty(settings.appliedAuthoring);
                    if (EditorUtility.DisplayDialog("Unapplied Achievement catalog", "Apply writes the catalog. Renamed usages require Preview renames and Refactor on this page first. Discard restores only unapplied authoring edits; scripts and runtime settings are unchanged.", "Apply catalog", canDiscard ? "Discard unapplied edits" : "Keep unapplied edits")) AchievementArtifacts.Apply(settings);
                    else if (canDiscard) AchievementArtifacts.Discard(settings);
                } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
            pageDrawn = false; rows = new SectionRows(); tree?.Dispose(); tree = null; }
        public override void OnGUI(string searchContext) {
            pageDrawn = true;
            var settings = AchievementSettings.Current;
            var previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Min(110, EditorGUIUtility.currentViewWidth * .36f);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DebugModule.DrawIssues();
            if (message != null) EditorGUILayout.HelpBox(message, MessageType.Info);
            foreach (var issue in AchievementArtifacts.Issues()) issue.Draw();
            RiseOn.Bootstrap.Editor.BootSettingsNavigation.DrawLink(AchievementSdk.Boot);
            DebugModule.Draw();
            if (settings == null) { EditorGUILayout.EndScrollView(); EditorGUIUtility.labelWidth = previousLabelWidth; return; }
            if (tree == null || drawn != settings) { tree?.Dispose(); drawn = settings; tree = PropertyTree.Create(settings); }
            tree.UpdateTree();
            using (var section = Section.Foldout("Achievement.Definitions", "Definitions", "Stable GUIDs retain progress after a key rename. Target changes require explicit saved-state migration.", buttons: 1, padded: false, onFold: (expanded, recursive) => {
                if (!recursive) return;
                foreach (var row in settings.definitions) SessionState.SetBool("Achievement.Definition." + row.guid, expanded);
                foreach (var property in tree.GetPropertyAtPath(nameof(AchievementSettings.definitions)).Children) Section.SetExpandedRecursively(property, expanded);
            }, showArrow: settings.definitions.Count > 0)) {
                if (section.Button(0, SdfIconType.Plus, "Add achievement")) { Undo.RecordObject(settings, "Add achievement"); var suffix = 1; while (settings.definitions.Any(row => row.symbol == "Achievement" + suffix)) suffix++; settings.definitions.Add(new AchievementDefinition { symbol = "Achievement" + suffix }); Changed(settings); }
                if (section.Open) {
                    var definitions = settings.definitions.ToArray();
                    rows.Draw(definitions.Length, i => {
                        var index = i; var row = definitions[i];
                        using var item = Section.NamedFoldout("Achievement.Definition." + row.guid, row.symbol, out var renamed, "The key names this achievement in generated code.", onFold: (expanded, recursive) => {
                            if (recursive) Section.SetExpandedRecursively(tree.GetPropertyAtPath(nameof(AchievementSettings.definitions)).Children[index], expanded);
                        });
                        if (renamed != null) { Undo.RecordObject(settings, "Rename achievement"); row.symbol = renamed; Changed(settings); }
                        if (!item.Open) return;
                        var property = tree.GetPropertyAtPath(nameof(AchievementSettings.definitions)).Children[i];
                        EditorGUI.BeginChangeCheck();
                        property.Children[nameof(AchievementDefinition.target)].Draw(new GUIContent("Target steps"));
                        property.Children[nameof(AchievementDefinition.hidden)].Draw(new GUIContent("Hidden", "Hidden achievements become visible after their first step."));
                        property.Children[nameof(AchievementDefinition.schema)].Draw(new GUIContent("State schema"));
                        if (EditorGUI.EndChangeCheck()) { tree.ApplyChanges(); Changed(settings); }
                        EditorGUILayout.SelectableLabel(row.guid, EditorStyles.miniLabel, GUILayout.Height(18));
                    }, "An empty catalog is valid. Add a definition when your game needs one.", (from, to) => {
                        Undo.RecordObject(settings, "Reorder achievements");
                        var moved = settings.definitions[from];
                        settings.definitions.RemoveAt(from);
                        settings.definitions.Insert(to, moved);
                        Changed(settings);
                    }, i => {
                        var index = settings.definitions.IndexOf(definitions[i]);
                        if (index >= 0) Remove(this, settings, index);
                    }, "Preview usages and retained state before removing", marksFirstRow: true);
                }
            }
            EditorGUILayout.HelpBox("Apply emits typed keys and one Data slot. Target/schema edits require an explicit Data import migration; existing state is never reset.", MessageType.Info);
            if (GUILayout.Button("Preview renames")) Run(() => { preview = CodeRename.Preview(KeysType(), Renames(settings, false)); signature = Signature(settings); message = preview.Paths.Count is 0 ? "No usages need renaming." : string.Join("\n", preview.Paths); });
            if (preview != null && GUILayout.Button("Refactor usages and apply catalog")) Run(() => { if (signature != Signature(settings)) throw new InvalidOperationException("Definitions changed. Preview again."); AchievementArtifacts.Refactor(settings, preview); preview = null; message = "Renamed usages and applied catalog."; });
            if (GUILayout.Button("Apply catalog")) Run(() => { AchievementArtifacts.Apply(settings); message = "Applied catalog. In Data settings, Apply preservation after the generated assembly compiles."; });
            if (!string.IsNullOrEmpty(settings.appliedAuthoring) && AchievementArtifacts.HasPending(settings) && GUILayout.Button("Discard unapplied catalog edits")) Run(() => { AchievementArtifacts.Discard(settings); preview = null; tree.UpdateTree(); });
            if (settings.definitions.Any(value => !string.IsNullOrEmpty(value.previousSymbol)) && GUILayout.Button("Undo applied rename and usages")) Run(() => {
                if (AchievementArtifacts.HasPending(settings)) throw new InvalidOperationException("Apply or discard unapplied catalog edits before undoing an applied rename. For pending names, Preview and Refactor their usages first.");
                if (!EditorUtility.DisplayDialog("Undo applied rename and usages", "Reverse the last applied key rename in the catalog and source usages? Apply or discard unapplied catalog edits first; pending names require Preview and Refactor. Boot settings are preserved. Review source changes separately from asset Undo.", "Undo rename and usages", "Cancel")) return;
                var reverse = Renames(settings, true);
                if (reverse.Length > 0) AchievementArtifacts.Refactor(settings, CodeRename.Preview(KeysType(), reverse), true);
                else { Undo.RecordObject(settings, "Revert Achievement names"); foreach (var row in settings.definitions.Where(x => !string.IsNullOrEmpty(x.appliedSymbol))) row.symbol = row.appliedSymbol; Changed(settings); }
                preview = null;
            });
            if (tree.ApplyChanges()) Changed(settings);
            using (var section = Section.Foldout("Achievement.Simulation", "Simulation", "Uses the local Data Editor fixture. No Auth session or native service is required.", open: false)) {
                if (section.Open) simulation.Draw();
            }
            EditorGUILayout.EndScrollView(); EditorGUIUtility.labelWidth = previousLabelWidth;

            static void Remove(AchievementSettingsProvider context, AchievementSettings settings, int index) {
                context.Run(() => {
                    var row = settings.definitions[index];
                    if (!string.IsNullOrEmpty(row.appliedSymbol)) {
                        var usages = CodeRename.Preview(KeysType(), new[] { (row.appliedSymbol, "RemovedAchievement_" + row.guid) }).Paths.Where(path => !string.Equals(Path.GetFullPath(path), Path.GetFullPath(AchievementArtifacts.SourcePath), StringComparison.OrdinalIgnoreCase)).ToArray();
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