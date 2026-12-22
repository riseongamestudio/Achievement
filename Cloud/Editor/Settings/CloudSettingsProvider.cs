using System;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;
using RiseOn.Core.Editor.SearchWindow;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Achievement.Cloud.Editor {
    internal sealed class CloudSettingsProvider : SettingsProvider {
        private PropertyTree tree;
        private readonly SectionRows mappingRows = new();
        private AchievementCloudSettings drawn;
        private Vector2 scroll;
        private bool pageDrawn;
        private bool reloading;
        public override void OnActivate(string searchContext, UnityEngine.UIElements.VisualElement root) { reloading = false; AssemblyReloadEvents.beforeAssemblyReload += Reloading; }
        private void Reloading() { reloading = true; }
        private string message;
        internal CloudSettingsProvider() : base("Project/RiseOn/Achievement/Cloud", SettingsScope.Project) { label = "Cloud"; }
        [SettingsProvider] private static SettingsProvider Create() { return new CloudSettingsProvider(); }
        [MenuItem("RiseOn/Achievement/Cloud", priority = 1001)] internal static void Open() { SettingsService.OpenProjectSettings("Project/RiseOn/Achievement/Cloud"); }
        internal static void CreateAsset() { if (AchievementCloudSettings.Current != null) return; LocalAuthoringFiles.RequirePath(AchievementCloudSettings.AssetPath, true); Directory.CreateDirectory(Path.GetDirectoryName(AchievementCloudSettings.AssetPath)); AssetDatabase.Refresh(); LocalAuthoringFiles.RequirePath(AchievementCloudSettings.AssetPath, true); var settings = ScriptableObject.CreateInstance<AchievementCloudSettings>(); settings.appliedAuthoring = CloudArtifacts.Authoring(settings); AssetDatabase.CreateAsset(settings, AchievementCloudSettings.AssetPath); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings); }
        public override void OnDeactivate() {
            AssemblyReloadEvents.beforeAssemblyReload -= Reloading;
            var settings = AchievementCloudSettings.Current;
            if (pageDrawn && !reloading && CloudArtifacts.HasPending(settings)) {
                try {
                    var canDiscard = !string.IsNullOrEmpty(settings.appliedAuthoring);
                    if (EditorUtility.DisplayDialog("Unapplied Achievement.Cloud bindings", "Apply writes the bindings. Discard restores only unapplied binding edits; scripts, Boot, and simulation settings are unchanged.", "Apply bindings", canDiscard ? "Discard unapplied edits" : "Keep unapplied edits")) CloudArtifacts.Apply(settings);
                    else if (canDiscard) CloudArtifacts.Discard(settings);
                } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
            pageDrawn = false; tree?.Dispose(); tree = null; }
        public override void OnGUI(string searchContext) {
            pageDrawn = true;
            var previous = EditorGUIUtility.labelWidth; EditorGUIUtility.labelWidth = Mathf.Min(110, EditorGUIUtility.currentViewWidth * .36f);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DebugModule.DrawIssues();
            if (message != null) EditorGUILayout.HelpBox(message, MessageType.Error);
            foreach (var issue in CloudArtifacts.Issues(EditorUserBuildSettings.activeBuildTarget)) issue.Draw();
            DebugModule.Draw();
            var settings = AchievementCloudSettings.Current;
            if (settings != null) {
                if (tree == null || drawn != settings) { tree?.Dispose(); drawn = settings; tree = PropertyTree.Create(settings); }
                tree.UpdateTree(); var keys = CloudArtifacts.Keys();
                using (var section = Section.Foldout("AchievementCloud.Mappings", "Mappings", "Choose core keys; progress and targets stay in Achievement. ID/target changes start a new receipt, without transferring ACKs.", buttons: 1, padded: false, onFold: (expanded, recursive) => { if (recursive) foreach (var row in settings.mappings) SessionState.SetBool("AchievementCloud.Mapping." + row.key, expanded); }, showArrow: settings.mappings.Count > 0)) {
                    if (section.Button(0, SdfIconType.Plus, "Choose a local Achievement key")) ChoiceSearchWindow.Open(GUILayoutUtility.GetLastRect(), "Add achievement mapping", keys.Where(key => settings.mappings.All(row => row.key != key.guid)).Select(key => new SearchChoice<CloudArtifacts.CoreKey>(key.name, key)), picked => { Undo.RecordObject(settings, "Add achievement mapping"); settings.mappings.Add(new MappingSettings { key = picked.guid }); Changed(settings); });
                    if (section.Open) {
                        mappingRows.Draw(settings.mappings.Count, i => {
                            var index = i; var row = settings.mappings[i]; var key = keys.FirstOrDefault(value => value.guid == row.key);
                            using (var item = Section.Foldout("AchievementCloud.Mapping." + row.key, key?.name ?? "Missing core key", "Mapped by stable core GUID. Removing a mapping retains the local progress and receipt.", open: false)) {
                                if (item.Open) {
                                    if (GUILayout.Button(key == null ? "Relink core key" : key.name + " · " + key.target + " steps")) ChoiceSearchWindow.Open(GUILayoutUtility.GetLastRect(), "Relink achievement", keys.Where(value => settings.mappings.All(other => other == row || other.key != value.guid)).Select(value => new SearchChoice<CloudArtifacts.CoreKey>(value.name, value)), picked => { Undo.RecordObject(settings, "Relink achievement key"); row.key = picked.guid; Changed(settings); });
                                    var property = tree.GetPropertyAtPath("mappings").Children[index];
                                    EditorGUI.BeginChangeCheck();
                                    property.Children["androidConstant"].Draw(new GUIContent("Android constant", "Optional fully qualified public vendor constant in an asmdef."));
                                    if (string.IsNullOrWhiteSpace(row.androidConstant)) property.Children["androidId"].Draw(new GUIContent("Android ID"));
                                    property.Children["iosId"].Draw(new GUIContent("iOS ID"));
                                    if (EditorGUI.EndChangeCheck()) { tree.ApplyChanges(); Changed(settings); }
                                }
                            }
                        }, "Choose a core Achievement key with +. Unmapped keys remain local.", (from, to) => {
                            Undo.RecordObject(settings, "Reorder achievement mappings"); var row = settings.mappings[from]; settings.mappings.RemoveAt(from); settings.mappings.Insert(to, row); Changed(settings);
                        }, i => { Undo.RecordObject(settings, "Remove achievement mapping"); settings.mappings.RemoveAt(i); Changed(settings); }, "Remove mapping and retain local progress");
                    }
                }
                using (var section = Section.Foldout("AchievementCloud.Reporting", "Reporting", "Banner policy and binding publication.")) {
                    if (section.Open) {
                        tree.GetPropertyAtPath("gameCenterBanner").Draw(new GUIContent("GC banners"));
                        EditorGUILayout.HelpBox("Apply after changing IDs or targets. Old ACKs never cover a new mapping; existing platform achievements cannot be lowered.", MessageType.Info);
                        if (!string.IsNullOrEmpty(settings.appliedAuthoring) && CloudArtifacts.HasPending(settings) && GUILayout.Button("Discard unapplied binding edits")) { CloudArtifacts.Discard(settings); tree.UpdateTree(); }
                        if (GUILayout.Button("Apply bindings")) Run(this, () => CloudArtifacts.Apply(settings));
                        if (GUILayout.Button("Open core catalog")) SettingsService.OpenProjectSettings("Project/RiseOn/Achievement");
                    }
                }
                using (var section = Section.Foldout("AchievementCloud.Boot", "Bootstrap", "Requires Achievement and Auth. Dispatch waits for BootstrapSdk.Completed.")) {
                    if (section.Open) { if (GUILayout.Button("Configure startup")) SettingsService.OpenProjectSettings("Project/RiseOn/Bootstrap"); }
                }
                using (var section = Section.Foldout("AchievementCloud.Simulation", "Simulation", "Uses the Auth simulation session and Achievement/Data fixture. No separate fake authentication.")) {
                    if (section.Open) {
                        var fixture = CloudSimulationSettings.instance;
                        ChoiceFieldUtility.Enum(new GUIContent("Report outcome"), fixture.outcome, value => { Undo.RecordObject(fixture, "Change achievement simulation"); fixture.outcome = value; fixture.Store(); });
                        var order = EditorGUILayout.IntField("Sorting order", fixture.sortingOrder);
                        if (order != fixture.sortingOrder) { Undo.RecordObject(fixture, "Change simulation sorting order"); fixture.sortingOrder = order; fixture.Store(); }
                        if (GUILayout.Button("Open Auth simulation")) SettingsService.OpenProjectSettings("Project/RiseOn/Auth");
                        if (GUILayout.Button("Open local fixture")) SettingsService.OpenProjectSettings("Project/RiseOn/Achievement");
                        if (GUILayout.Button("Retry pending")) RunAsync(this, async () => (await AchievementCloudSdk.RetryPendingAsync()).Result);
                        if (GUILayout.Button("Load platform data")) RunAsync(this, async () => (await AchievementCloudSdk.LoadAsync(true)).Result);
                        if (GUILayout.Button("Show achievements")) RunAsync(this, () => AchievementCloudSdk.ShowAsync());
                        EditorGUILayout.HelpBox(AchievementCloudSdk.Diagnostics?.Result.ToString() ?? "Boot the disposable Editor fixture to inspect pending progress.", MessageType.Info);
                    }
                }
                if (tree.ApplyChanges()) Changed(settings);
            }
            EditorGUILayout.EndScrollView(); EditorGUIUtility.labelWidth = previous;
            static void Changed(UnityEngine.Object settings) { EditorUtility.SetDirty(settings); DeferredSave.Request(settings); }
            static void Run(CloudSettingsProvider context, Action action) { try { action(); context.message = null; } catch (Exception error) { context.message = error.Message; } }
            static async void RunAsync(CloudSettingsProvider context, Func<System.Threading.Tasks.Task<CloudResult>> action) { try { context.message = (await action()).ToString(); } catch (Exception error) { context.message = error.Message; } }
        }
    }
}